using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Replay;

// Turns live pages into the stored types.
// ReplayApi v2 serializes AddEvent synchronously on the game thread, so the delta and
// expiry it returns are reused buffers. Neither snapshots nor playback share them.
internal sealed class ReplayEncoder
{
  public const long MaxAgeMs = 86400000;

  private readonly ReplayDelta _change = new() { Retained = Array.Empty<int>(), Added = Array.Empty<ReplayLine>() };
  private readonly ReplayExpiry _expiry = new() { Ages = Array.Empty<int>() };

  public ReplayPage Page(ChatLine[] lines, long liveMs)
  {
    var page = new ReplayPage { Lines = new ReplayLine[lines.Length] };
    Fill(lines, 0, page.Lines, liveMs);
    return page;
  }

  // Null when both pages show the same rows. Call Release once the delta is stored.
  public ReplayDelta Change(ChatLine[] previous, ChatLine[] next, long liveMs)
  {
    Span<int> kept = stackalloc int[ChatLine.Capacity];
    int count = FindRetained(previous, next, kept);
    if (count == next.Length && count == previous.Length)
      return null;
    if (_change.Retained.Length != count)
      _change.Retained = new int[count];
    kept.Slice(0, count).CopyTo(_change.Retained);
    if (_change.Added.Length != next.Length - count)
      _change.Added = new ReplayLine[next.Length - count];
    Fill(next, count, _change.Added, liveMs);
    return _change;
  }

  // Do not keep names or messages alive once the chat window has moved on.
  public void Release()
  {
    foreach (ReplayLine line in _change.Added)
      line.Name = line.Text = null;
  }

  public ReplayExpiry Expiry(ChatLine[] lines, long liveMs)
  {
    if (_expiry.Ages.Length != lines.Length)
      _expiry.Ages = new int[lines.Length];
    for (int i = 0; i < lines.Length; i++)
      _expiry.Ages[i] = (int)Math.Max(0, Math.Min(MaxAgeMs, liveMs - lines[i].ArrivedMs));
    return _expiry;
  }

  // A moderation event can remove arbitrary rows. Survivors retain their
  // order, followed by the new rows, so a single walk is sufficient.
  private static int FindRetained(ChatLine[] previous, ChatLine[] next, Span<int> kept)
  {
    int count = 0;
    for (int i = 0; i < previous.Length && count < next.Length; i++)
      if (ReferenceEquals(previous[i], next[count]))
        kept[count++] = i;
    return count;
  }

  private static void Fill(ChatLine[] lines, int start, ReplayLine[] result, long liveMs)
  {
    for (int i = start; i < lines.Length; i++)
    {
      var line = lines[i];
      ReplayLine saved = result[i - start] ??= new ReplayLine();
      saved.Name = line.Name;
      saved.Text = Words(line);
      saved.Note = (int)line.Note;
      saved.Tint = line.Tint;
      saved.Color = line.Color;
      saved.App = line.App;
      saved.Mentioned = line.Mentioned;
      saved.SentMs = (line.Sent.ToUniversalTime().Ticks - DateTime.UnixEpoch.Ticks) / TimeSpan.TicksPerMillisecond;
      saved.AgeMs = Math.Max(0, liveMs - line.ArrivedMs);
    }
  }

  // Pictures by name only: their addresses hold Discord's IDs, and so do the keys of a server's emoji.
  private static string Words(ChatLine line)
  {
    string text = ChatEmoji.Unmark(line.Text);
    foreach (ChatMedia media in line.Media)
      if (media.Name.Length != 0)
        text += (text.Length == 0 ? "[" : " [") + media.Name + "]";
    foreach (ChatCard card in line.Cards)
      text = (text + " " + ChatEmoji.Unmark(card.Words)).Trim();
    return text.Length == 0 && line.Media.Length != 0 ? "[GIF]" : text;
  }
}
