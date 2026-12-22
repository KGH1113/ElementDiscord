using System;
using System.Collections.Generic;
using ElementDiscord.Chat;

namespace ElementDiscord.Discord.Messages;

// The newest messages of the channel, oldest first. Game thread. It keeps more than any element shows, so
// deleting one brings back the one above rather than leaving a hole.
internal sealed class MessageWindow
{
  public const int Capacity = 40;
  private const int Remembered = 64;

  private readonly List<ChatLine> _lines = new(Capacity + 1);

  // A page asked for before a deletion must not bring the message back.
  private readonly Queue<ulong> _deleted = new();

  public ChatLine[] Lines { get; private set; } = Array.Empty<ChatLine>();

  // Whether what shows may have changed; Publish then makes the new array.
  public bool Changed { get; private set; }

  public void Apply(MessageChange change)
  {
    switch (change.What)
    {
      case MessageChange.Change.Created:
        Add(change.Line);
        break;
      case MessageChange.Change.Updated:
        Update(change.Line);
        break;
      case MessageChange.Change.Deleted:
        Delete(change.Id);
        break;
      case MessageChange.Change.Page:
        Replace(change.Lines);
        break;
    }
  }

  // Stamps each new message with when it first shows.
  public ChatLine[] Publish(long nowMs)
  {
    Changed = false;
    foreach (ChatLine line in _lines)
      if (line.ArrivedMs == 0)
        line.ArrivedMs = nowMs;
    return Lines = _lines.ToArray();
  }

  public void Clear()
  {
    _lines.Clear();
    _deleted.Clear();
    Lines = Array.Empty<ChatLine>();
    Changed = false;
  }

  private void Add(ChatLine line)
  {
    if (_deleted.Contains(line.Id) || Find(line.Id) >= 0)
      return;
    int at = _lines.Count;
    while (at > 0 && _lines[at - 1].Id > line.Id)
      at--;
    if (at == 0 && _lines.Count == Capacity)
      return;
    _lines.Insert(at, line);
    if (_lines.Count > Capacity)
      _lines.RemoveAt(0);
    Changed = true;
  }

  // Discord also sends an update when a link's preview is ready, which brings its picture or changes nothing.
  private void Update(ChatLine update)
  {
    int at = Find(update.Id);
    if (at < 0)
      return;
    ChatLine old = _lines[at];
    // Lines are never changed once shown: this one takes the old one's place.
    ChatLine next = old.Clone();
    if (update.Text != null)
    {
      next.Text = update.Text;
      next.Mentioned = update.Mentioned;
      // Only a whole message says whether it still is one that cannot be read.
      next.Note = update.Note;
    }
    // One with a link's preview alone does not speak of what is attached.
    if (update.Media != null && (update.Text != null || old.Media.Length == 0))
      next.Media = update.Media;
    if (update.Name != null)
      next.Name = update.Name;
    if (next.Blank && old.Note == ChatNote.Unreadable)
      return;
    if (next.Blank)
    {
      _lines.RemoveAt(at);
      Changed = true;
      return;
    }
    if (
      next.Text == old.Text
      && next.Name == old.Name
      && next.Note == old.Note
      && ChatMedia.Same(next.Media, old.Media)
    )
      return;
    _lines[at] = next;
    Changed = true;
  }

  private void Delete(ulong id)
  {
    _deleted.Enqueue(id);
    if (_deleted.Count > Remembered)
      _deleted.Dequeue();
    int at = Find(id);
    if (at < 0)
      return;
    _lines.RemoveAt(at);
    Changed = true;
  }

  // The page is the truth for the time it covers: what it leaves out was deleted while nobody listened.
  private void Replace(ChatLine[] page)
  {
    if (page.Length == 0)
      return;
    for (int i = _lines.Count - 1; i >= 0; i--)
      if (_lines[i].Id >= page[0].Id && _lines[i].Id <= page[^1].Id && Array.FindIndex(page, line => line.Id == _lines[i].Id) < 0)
      {
        _lines.RemoveAt(i);
        Changed = true;
      }
    foreach (ChatLine line in page)
      if (Find(line.Id) >= 0)
        Update(line);
      else
        Add(line);
  }

  private int Find(ulong id) => _lines.FindIndex(line => line.Id == id);
}
