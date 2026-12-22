using System;
using System.Collections.Generic;
using ElementDiscord.Chat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ElementDiscord.Overlay.Avatars;

// Asks for the picture of each person whose message can show, and keeps the last ones used. Game thread; at most
// one picture is decoded a frame.
internal sealed class AvatarPictures : IAvatarPictures, IDisposable
{
  // More people than the message window holds, so a picture on screen is never the one let go.
  private const int Capacity = 64;

  private readonly IAvatarSource _source;
  private readonly Dictionary<(string Author, string Hash), Picture> _pictures = new();
  private ChatLine[] _lines;
  private int _turn;

  public int Revision { get; private set; }

  public AvatarPictures(IAvatarSource source) => _source = source;

  public Texture Of(ChatLine line) =>
    line.Avatar.Length != 0 && _pictures.TryGetValue((line.AuthorId, line.Avatar), out Picture picture)
      ? picture.Texture
      : null;

  public void Tick(ChatLine[] lines)
  {
    if (!ReferenceEquals(lines, _lines))
    {
      _lines = lines;
      Request(lines);
    }
    if (!_source.TryTake(out string author, out string hash, out byte[] png))
      return;
    // One that failed stays without a texture, so it is not asked for again and again.
    if (png == null || !_pictures.TryGetValue((author, hash), out Picture picture))
      return;
    picture.Texture = RoundPicture.Decode(png);
    Revision++;
  }

  public void Dispose()
  {
    _source.Dispose();
    foreach (Picture picture in _pictures.Values)
      if (picture.Texture != null)
        Object.Destroy(picture.Texture);
    _pictures.Clear();
  }

  private void Request(ChatLine[] lines)
  {
    _turn++;
    foreach (ChatLine line in lines)
    {
      if (line.Avatar.Length == 0)
        continue;
      if (!_pictures.TryGetValue((line.AuthorId, line.Avatar), out Picture picture))
      {
        _pictures[(line.AuthorId, line.Avatar)] = picture = new Picture();
        _source.Request(line.AuthorId, line.Avatar);
      }
      picture.Used = _turn;
    }
    while (_pictures.Count > Capacity)
      DropOldest();
  }

  private void DropOldest()
  {
    (string, string) oldest = default;
    int used = int.MaxValue;
    foreach (var pair in _pictures)
      if (pair.Value.Used < used)
        (oldest, used) = (pair.Key, pair.Value.Used);
    if (_pictures[oldest].Texture != null)
      Object.Destroy(_pictures[oldest].Texture);
    _pictures.Remove(oldest);
    Revision++;
  }

  private sealed class Picture
  {
    public Texture2D Texture;
    public int Used;
  }
}
