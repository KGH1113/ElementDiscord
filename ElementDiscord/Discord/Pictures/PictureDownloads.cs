using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ElementDiscord.Chat;

namespace ElementDiscord.Discord.Pictures;

// Pictures from the servers PictureHosts trusts. No token goes with a request.
internal sealed class PictureDownloads : IPictureSource
{
  private const int MaxBytes = 8 * 1024 * 1024;
  private const int AtOnce = 4;

  private readonly HttpClient _client;
  private readonly SemaphoreSlim _room = new(AtOnce);
  private readonly CancellationTokenSource _cancel = new();
  private readonly ConcurrentQueue<(string Address, byte[] Data, string Trouble)> _done = new();
  private readonly Action<string> _log;
  private readonly HashSet<string> _said = new();

  public PictureDownloads(Action<string> log)
    : this(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }, log) { }

  public PictureDownloads(HttpMessageHandler handler, Action<string> log)
  {
    _client = new HttpClient(handler)
    {
      Timeout = TimeSpan.FromSeconds(20),
      MaxResponseContentBufferSize = MaxBytes,
    };
    _log = log;
  }

  public void Request(string address) => Task.Run(() => Fetch(address));

  public bool TryTake(out string address, out byte[] data)
  {
    bool took = _done.TryDequeue(out var next);
    (address, data) = (next.Address, next.Data);
    // Once a reason, and never the address, which tells who writes where.
    if (next.Trouble != null && _said.Add(next.Trouble))
      _log("Could not show a picture: " + next.Trouble + ".");
    return took;
  }

  public void Dispose() => ThreadPool.QueueUserWorkItem(_ => _cancel.Cancel());

  private async Task Fetch(string address)
  {
    byte[] data = null;
    string trouble = null;
    bool entered = false;
    try
    {
      await _room.WaitAsync(_cancel.Token).ConfigureAwait(false);
      entered = true;
      if (PictureHosts.Trusted(address))
      {
        using var response = await _client.GetAsync(address, _cancel.Token).ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
          data = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
        trouble = TroubleWith(response);
      }
      else
        trouble = "its server is not one that is asked";
    }
    catch (Exception error)
    {
      // A picture is a nicety: what stands in for it stays.
      trouble = error.GetBaseException().GetType().Name;
    }
    finally
    {
      if (entered)
        _room.Release();
    }
    _done.Enqueue((address, data, trouble));
  }

  // Null for a picture Unity can read, or a video.
  private static string TroubleWith(HttpResponseMessage response)
  {
    if (!response.IsSuccessStatusCode)
      return "the server answered " + (int)response.StatusCode;
    string type = response.Content.Headers.ContentType?.MediaType ?? "";
    return type.StartsWith("image/", StringComparison.Ordinal) && type is not ("image/png" or "image/jpeg" or "image/gif")
      ? "it came as " + type
      : null;
  }
}
