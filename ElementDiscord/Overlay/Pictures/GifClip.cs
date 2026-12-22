using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ElementDiscord.Overlay.Pictures;

// A GIF playing. Its frames wait on the graphics card and one texture shows them in turn, so a frame changes
// without the element noticing or anything being uploaded. Game thread.
internal sealed class GifClip : IClip
{
  private Texture2D[] _frames;
  private readonly int[] _ends;
  private GifFile _file;
  private int _ready;
  private int _shown = -1;

  private readonly Texture2D _texture;

  public Texture Texture => _texture;

  public GifClip(GifFile file)
  {
    _file = file;
    _frames = new Texture2D[file.Frames.Count];
    _ends = file.Ends.ToArray();
    _texture = PictureDecoder.From(file.Frames[0], file.Width, file.Height, mips: false);
  }

  // One frame is uploaded a call; it plays once all are there.
  public void Tick(long nowMs)
  {
    if (_frames.Length < 2)
      return;
    if (_ready < _frames.Length)
    {
      _frames[_ready] = PictureDecoder.From(_file.Frames[_ready], _file.Width, _file.Height, mips: false);
      _file.Frames[_ready] = null;
      if (++_ready == _frames.Length)
        _file = null;
      return;
    }
    int time = (int)(nowMs % Math.Max(1, _ends[^1]));
    int frame = 0;
    while (frame < _ends.Length - 1 && time >= _ends[frame])
      frame++;
    if (frame == _shown)
      return;
    _shown = frame;
    Graphics.CopyTexture(_frames[frame], _texture);
  }

  public void Freeze()
  {
    foreach (Texture2D frame in _frames)
      if (frame != null)
        Object.Destroy(frame);
    _frames = Array.Empty<Texture2D>();
    _file = null;
  }

  public void Dispose()
  {
    Freeze();
    Object.Destroy(_texture);
  }
}
