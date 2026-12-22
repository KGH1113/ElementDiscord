using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ElementDiscord.Chat;

namespace ElementDiscord.Discord.Avatars;

// People's pictures from Discord's public image server. No token goes with a request.
internal sealed class AvatarDownloads : IAvatarSource
{
  private const string Host = "https://cdn.discordapp.com/avatars/";
  private const int MaxBytes = 512 * 1024;
  private const int AtOnce = 3;

  private readonly HttpClient _client;
  private readonly SemaphoreSlim _room = new(AtOnce);
  private readonly CancellationTokenSource _cancel = new();
  private readonly ConcurrentQueue<(string Author, string Hash, byte[] Png)> _done = new();

  public AvatarDownloads()
    : this(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { }

  public AvatarDownloads(HttpMessageHandler handler) =>
    _client = new HttpClient(handler)
    {
      Timeout = TimeSpan.FromSeconds(15),
      MaxResponseContentBufferSize = MaxBytes,
    };

  public void Request(string authorId, string hash) => Task.Run(() => Fetch(authorId, hash));

  public bool TryTake(out string authorId, out string hash, out byte[] png)
  {
    bool took = _done.TryDequeue(out var next);
    (authorId, hash, png) = next;
    return took;
  }

  public void Dispose() => ThreadPool.QueueUserWorkItem(_ => _cancel.Cancel());

  private async Task Fetch(string author, string hash)
  {
    byte[] png = null;
    bool entered = false;
    try
    {
      await _room.WaitAsync(_cancel.Token).ConfigureAwait(false);
      entered = true;
      using var response = await _client
        .GetAsync(Host + author + "/" + hash + ".png?size=80", _cancel.Token)
        .ConfigureAwait(false);
      if (response.IsSuccessStatusCode)
        png = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
    }
    catch (Exception)
    {
      // A picture is a nicety: its letter stays instead.
    }
    finally
    {
      if (entered)
        _room.Release();
    }
    _done.Enqueue((author, hash, png));
  }
}
