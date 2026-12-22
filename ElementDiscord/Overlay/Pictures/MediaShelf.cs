using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using ElementDiscord.Chat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ElementDiscord.Overlay.Pictures;

// The pictures of the messages an element can show, and nothing older. Game thread; GIFs are unpacked beside it.
internal sealed class MediaShelf : IDisposable
{
  // GIFs that move at once.
  private const int MostClips = 6;

  private readonly PictureLoader _loader;
  private readonly Action _changed;
  private readonly Dictionary<string, Entry> _entries = new();
  private readonly HashSet<string> _uncovered = new();
  private readonly HashSet<string> _wanted = new();
  private readonly List<string> _gone = new();
  private readonly ConcurrentQueue<(Entry Entry, GifFile File, Action Failed)> _unpacked = new();
  private readonly Queue<(Entry Entry, Action Next)> _broken = new();
  private ChatLine[] _lines = Array.Empty<ChatLine>();
  private bool _disposed;

  public MediaShelf(PictureLoader loader, Action changed)
  {
    _loader = loader;
    _changed = changed;
  }

  public Texture Of(ChatMedia media)
  {
    if (media.Address.Length == 0)
      return null;
    if (_entries.TryGetValue(media.Address, out Entry entry))
      return entry.Clip != null ? entry.Clip.Texture : entry.Texture;
    _entries[media.Address] = entry = new Entry { Order = OrderOf(media) };
    Load(entry, media, media.Address, 0);
    return null;
  }

  public bool Covered(ChatMedia media) => media.Spoiler && !_uncovered.Contains(media.Address);

  public void Uncover(ChatMedia media)
  {
    if (_uncovered.Add(media.Address))
      _changed();
  }

  public void Tick(ChatLine[] lines, long nowMs)
  {
    if (!ReferenceEquals(lines, _lines))
    {
      _lines = lines;
      LetGo(lines);
    }
    if (_unpacked.TryDequeue(out var unpacked))
      PlayGif(unpacked.Entry, unpacked.File, unpacked.Failed);
    // Not from inside the player's own call.
    if (_broken.Count != 0)
    {
      var (entry, next) = _broken.Dequeue();
      entry.Clip?.Dispose();
      entry.Clip = null;
      next();
    }
    foreach (var pair in _entries)
      pair.Value.Clip?.Tick(nowMs);
  }

  public void Dispose()
  {
    _disposed = true;
    foreach (Entry entry in _entries.Values)
      entry.Dispose();
    _entries.Clear();
  }

  // next: which of the media's other addresses to try after this one.
  private void Load(Entry entry, ChatMedia media, string address, int next) =>
    _loader.Load(
      address,
      data =>
      {
        if (entry.Gone || _disposed)
          return;
        if (GifFile.Is(data))
          Task.Run(() => _unpacked.Enqueue((entry, GifFile.Read(data), () => LoadNext(entry, media, next))));
        else if (VideoClip.Is(data))
          PlayVideo(entry, media, data, next);
        else if (data != null && PictureDecoder.Whole(data) is { } texture)
        {
          entry.Texture = texture;
          _changed();
        }
        else
          LoadNext(entry, media, next);
      }
    );

  private void LoadNext(Entry entry, ChatMedia media, int next)
  {
    if (!entry.Gone && !_disposed && next < media.Others.Length)
      Load(entry, media, media.Others[next], next + 1);
  }

  private void PlayGif(Entry entry, GifFile file, Action failed)
  {
    if (entry.Gone || _disposed)
      return;
    if (file == null)
    {
      failed();
      return;
    }
    entry.Clip = new GifClip(file);
    Settle();
    _changed();
  }

  private void PlayVideo(Entry entry, ChatMedia media, byte[] data, int next)
  {
    try
    {
      entry.Clip = new VideoClip(
        data,
        () =>
        {
          Settle();
          _changed();
        },
        () => _broken.Enqueue((entry, () => LoadNext(entry, media, next)))
      );
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
    {
      LoadNext(entry, media, next);
    }
  }

  // The newest messages' clips move; when there are too many, the oldest stop on the picture they show.
  private void Settle()
  {
    while (true)
    {
      int moving = 0;
      Entry oldest = null;
      foreach (Entry entry in _entries.Values)
        if (entry.Clip?.Texture != null && !entry.Frozen)
        {
          moving++;
          if (oldest == null || entry.Order < oldest.Order)
            oldest = entry;
        }
      if (moving <= MostClips)
        return;
      oldest.Frozen = true;
      oldest.Clip.Freeze();
    }
  }

  // An ID counts up with time.
  private ulong OrderOf(ChatMedia media)
  {
    foreach (ChatLine line in _lines)
      if (line.Holds(media))
        return line.Id;
    return ulong.MaxValue;
  }

  private void LetGo(ChatLine[] lines)
  {
    _wanted.Clear();
    for (int i = Math.Max(0, lines.Length - ChatLine.Capacity); i < lines.Length; i++)
    {
      foreach (ChatMedia media in lines[i].Media)
        _wanted.Add(media.Address);
      foreach (ChatCard card in lines[i].Cards)
      {
        if (card.Image != null)
          _wanted.Add(card.Image.Address);
        if (card.Thumbnail != null)
          _wanted.Add(card.Thumbnail.Address);
      }
    }
    foreach (string address in _entries.Keys)
      if (!_wanted.Contains(address))
        _gone.Add(address);
    if (_gone.Count == 0)
      return;
    foreach (string address in _gone)
    {
      _entries[address].Dispose();
      _entries.Remove(address);
      _uncovered.Remove(address);
    }
    _gone.Clear();
    _changed();
  }

  private sealed class Entry : IDisposable
  {
    public Texture2D Texture;
    public IClip Clip;

    // Which message it is in, and whether its clip has stopped to leave room for newer ones.
    public ulong Order;
    public bool Frozen;

    // Let go while it was on its way.
    public bool Gone;

    public void Dispose()
    {
      Gone = true;
      Clip?.Dispose();
      if (Texture != null)
        Object.Destroy(Texture);
    }
  }
}
