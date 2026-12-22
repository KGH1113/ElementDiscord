using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using ElementDiscord.Chat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ElementDiscord.Overlay.Pictures;

// The pictures of the messages an element can show, and nothing older. Game thread; GIFs are unpacked beside it.
internal sealed class MediaShelf : IDisposable
{
  // GIFs that move at once. The others show their first frame.
  private const int MostClips = 4;

  private readonly PictureLoader _loader;
  private readonly Action _changed;
  private readonly Dictionary<string, Entry> _entries = new();
  private readonly HashSet<string> _uncovered = new();
  private readonly HashSet<string> _wanted = new();
  private readonly List<string> _gone = new();
  private readonly ConcurrentQueue<(Entry Entry, GifFile File, string Still)> _unpacked = new();
  private ChatLine[] _lines;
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
      return entry.Clip?.Texture ?? entry.Texture;
    _entries[media.Address] = entry = new Entry();
    Load(entry, media.Address, media.Still);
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
      Play(unpacked.Entry, unpacked.File, unpacked.Still);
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

  private void Load(Entry entry, string address, string still) =>
    _loader.Load(
      address,
      data =>
      {
        if (entry.Gone || _disposed)
          return;
        if (GifFile.Is(data))
          Task.Run(() => _unpacked.Enqueue((entry, GifFile.Read(data), still)));
        else if (data != null && PictureDecoder.Whole(data) is { } texture)
        {
          entry.Texture = texture;
          _changed();
        }
        else if (still.Length != 0)
          Load(entry, still, "");
      }
    );

  private void Play(Entry entry, GifFile file, string still)
  {
    if (entry.Gone || _disposed)
      return;
    // A bad file is no picture, like one that never came.
    if (file == null)
    {
      if (still.Length != 0)
        Load(entry, still, "");
      return;
    }
    int playing = 0;
    foreach (var pair in _entries)
      if (pair.Value.Clip != null)
        playing++;
    if (playing < MostClips)
      entry.Clip = new GifClip(file);
    else
      entry.Texture = PictureDecoder.From(file.Frames[0], file.Width, file.Height);
    _changed();
  }

  private void LetGo(ChatLine[] lines)
  {
    _wanted.Clear();
    for (int i = Math.Max(0, lines.Length - ChatLine.Capacity); i < lines.Length; i++)
      foreach (ChatMedia media in lines[i].Media)
        _wanted.Add(media.Address);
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
    public GifClip Clip;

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
