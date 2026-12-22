using System;

namespace ElementDiscord.Session;

// Whether anything shows the chat: a placed element, or a preview that read it moments ago. Game thread.
internal sealed class Attention
{
  // Covers rebuilding a view and moving between the two editors.
  private const long GraceMs = 5000;

  // A frame this long after the last is a pause, as when the player signs in in the browser: no time has passed.
  private const long PauseMs = 1000;

  private long _lastViewMs = long.MinValue / 2;
  private long _nowMs;

  public bool Placed { get; set; }

  public Attention(bool placed) => Placed = placed;

  public void Advance(long nowMs)
  {
    if (nowMs - _nowMs > PauseMs)
      _lastViewMs += nowMs - _nowMs;
    _nowMs = nowMs;
  }

  public void Viewed() => _lastViewMs = _nowMs;

  public bool Wanted => Placed || _nowMs - _lastViewMs <= GraceMs;
}
