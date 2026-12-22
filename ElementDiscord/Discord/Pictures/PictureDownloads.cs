using System;
using System.Collections.Concurrent;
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
  private readonly ConcurrentQueue<(string Address, byte[] Data)> _done = new();

  public PictureDownloads()
    : this(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { }

  public PictureDownloads(HttpMessageHandler handler) =>
    _client = new HttpClient(handler)
    {
      Timeout = TimeSpan.FromSeconds(20),
      MaxResponseContentBufferSize = MaxBytes,
    };

  public void Request(string address) => Task.Run(() => Fetch(address));

  public bool TryTake(out string address, out byte[] data)
  {
    bool took = _done.TryDequeue(out var next);
    (address, data) = next;
    return took;
  }

  public void Dispose() => ThreadPool.QueueUserWorkItem(_ => _cancel.Cancel());

  private async Task Fetch(string address)
  {
    byte[] data = null;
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
      }
    }
    catch (Exception)
    {
      // A picture is a nicety: what stands in for it stays.
    }
    finally
    {
      if (entered)
        _room.Release();
    }
    _done.Enqueue((address, data));
  }
}
