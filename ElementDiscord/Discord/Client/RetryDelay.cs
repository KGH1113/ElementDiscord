using System;

namespace ElementDiscord.Discord.Client;

// How long to wait before trying again: a second at first, doubling up to half a minute.
internal sealed class RetryDelay
{
  private const int FirstMs = 1000,
    LongestMs = 30000;
  private int _nextMs = FirstMs;

  public int Next()
  {
    int delay = _nextMs;
    _nextMs = Math.Min(LongestMs, _nextMs * 2);
    return delay;
  }

  public void Reset() => _nextMs = FirstMs;
}
