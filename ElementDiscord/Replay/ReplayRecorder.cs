using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Replay;

// Decides what of the live chat goes into a run: the page at its start, what changed
// after that, and when rows expired.
internal sealed class ReplayRecorder
{
  private readonly IReplayRun _run;
  private readonly Func<bool> _playing;
  private readonly ReplayWarning _warning;
  private readonly ReplayEncoder _encoder = new();
  private ChatLine[] _live = Array.Empty<ChatLine>();
  private ChatLine[] _recordable = Array.Empty<ChatLine>();
  private bool _enabled;

  // The newest message there was when recording was turned on: it and older ones stay out for good.
  private ulong _seenBefore;
  private long _liveMs;
  private long _lastExpiry = long.MinValue;

  public ReplayRecorder(IReplayRun run, Func<bool> playing, ReplayWarning warning)
  {
    _run = run;
    _playing = playing;
    _warning = warning;
  }

  public bool LimitReached { get; private set; }

  public bool Enabled
  {
    get => _enabled;
    set
    {
      if (_enabled == value)
        return;
      _enabled = value;
      // End a recorded conversation with a clear event. Messages seen while
      // disabled must not leak via retained indices or the next run's snapshot.
      if (value && _live.Length != 0)
        _seenBefore = Math.Max(_seenBefore, _live[^1].Id);
      if (!value && _recordable.Length != 0)
        WriteChange(_recordable, Array.Empty<ChatLine>());
      _recordable = Array.Empty<ChatLine>();
    }
  }

  public void Advance(long liveMs) => _liveMs = liveMs;

  public void Publish(ChatLine[] lines, long liveMs)
  {
    Advance(liveMs);
    _live = lines ?? Array.Empty<ChatLine>();
    if (!_enabled)
      return;

    var previous = _recordable;
    _recordable = Recordable();
    if (previous.Length != 0 || _recordable.Length != 0)
      WriteChange(previous, _recordable);
  }

  // Called only when a visible row times out. Multiple copies of the same overlay
  // share one marker. The default, untimed mode never writes these events.
  public void Expire()
  {
    if (!_enabled || _recordable.Length == 0 || _lastExpiry == _liveMs || !CanWrite())
      return;
    _lastExpiry = _liveMs;
    Write(_encoder.Expiry(_recordable, _liveMs));
  }

  // The page a new run starts with, or null to store none.
  public ReplayPage StartRun()
  {
    LimitReached = false;
    _lastExpiry = long.MinValue;
    if (!_enabled || _recordable.Length == 0)
      return null;
    return _encoder.Page(_recordable, _liveMs);
  }

  // The newest messages, as many as an element can show, that came after recording was turned on. Messages are
  // ordered by their IDs, which also grow from one channel to the next.
  private ChatLine[] Recordable()
  {
    int from = Math.Max(0, _live.Length - ChatLine.Capacity);
    while (from < _live.Length && _live[from].Id <= _seenBefore)
      from++;
    if (from == 0)
      return _live;
    if (from == _live.Length)
      return Array.Empty<ChatLine>();
    var rest = new ChatLine[_live.Length - from];
    Array.Copy(_live, from, rest, 0, rest.Length);
    return rest;
  }

  private void WriteChange(ChatLine[] previous, ChatLine[] next)
  {
    // Asked first, so that nothing is built while no run records.
    if (!CanWrite())
      return;
    var change = _encoder.Change(previous, next, _liveMs);
    if (change == null)
      return;
    Write(change);
    _encoder.Release();
  }

  private bool CanWrite()
  {
    try
    {
      return !_playing() && !LimitReached && _run.IsRecording;
    }
    catch (Exception)
    {
      Stop();
      return false;
    }
  }

  private void Write(object value)
  {
    try
    {
      if (!_run.AddEvent(value))
        LimitReached = true;
    }
    catch (Exception)
    {
      // Do not chain another delta onto an event that was never saved.
      Stop();
    }
  }

  private void Stop()
  {
    LimitReached = true;
    _warning.Raise();
  }
}
