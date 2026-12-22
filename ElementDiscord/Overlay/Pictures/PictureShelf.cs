using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ElementDiscord.Overlay.Pictures;

// Small pictures by address, the last ones used. Game thread.
internal sealed class PictureShelf : IDisposable
{
  private readonly PictureLoader _loader;
  private readonly Func<byte[], Texture2D> _decode;
  private readonly int _capacity;
  private readonly Action _changed;
  private readonly Dictionary<string, Picture> _pictures = new();
  private int _turn;

  // capacity: more than can show at once, so one on screen is never the one let go.
  public PictureShelf(PictureLoader loader, Func<byte[], Texture2D> decode, int capacity, Action changed)
  {
    _loader = loader;
    _decode = decode;
    _capacity = capacity;
    _changed = changed;
  }

  public Texture Of(string address)
  {
    if (string.IsNullOrEmpty(address))
      return null;
    if (!_pictures.TryGetValue(address, out Picture picture))
    {
      _pictures[address] = picture = new Picture();
      _loader.Load(address, data => Came(address, data));
      picture.Used = ++_turn;
      if (_pictures.Count > _capacity)
        DropOldest();
    }
    picture.Used = ++_turn;
    return picture.Texture;
  }

  public void Dispose()
  {
    foreach (Picture picture in _pictures.Values)
      if (picture.Texture != null)
        Object.Destroy(picture.Texture);
    _pictures.Clear();
  }

  // One that failed stays without a texture, so it is not asked for again and again.
  private void Came(string address, byte[] data)
  {
    if (data == null || !_pictures.TryGetValue(address, out Picture picture) || picture.Texture != null)
      return;
    picture.Texture = _decode(data);
    if (picture.Texture != null)
      _changed();
  }

  private void DropOldest()
  {
    string oldest = null;
    int used = int.MaxValue;
    foreach (var pair in _pictures)
      if (pair.Value.Used < used)
        (oldest, used) = (pair.Key, pair.Value.Used);
    if (_pictures[oldest].Texture != null)
      Object.Destroy(_pictures[oldest].Texture);
    _pictures.Remove(oldest);
    _changed();
  }

  private sealed class Picture
  {
    public Texture2D Texture;
    public int Used;
  }
}
