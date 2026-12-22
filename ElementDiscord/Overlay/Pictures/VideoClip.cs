using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace ElementDiscord.Overlay.Pictures;

// A GIF that sites hand out as a short silent video (Klipy, Giphy), played by the system's own decoder. Unity reads
// it from a file, which lives as long as the clip. Game thread.
internal sealed class VideoClip : IClip
{
  private const int LargestSide = 480;

  private readonly string _path;
  private readonly Action _ready;
  private readonly Action _failed;
  private GameObject _owner;
  private VideoPlayer _player;
  private RenderTexture _texture;

  public Texture Texture => _texture;

  public static bool Is(byte[] data) =>
    data is { Length: > 12 }
    && (
      (data[4] == 'f' && data[5] == 't' && data[6] == 'y' && data[7] == 'p')
      || (data[0] == 0x1A && data[1] == 0x45 && data[2] == 0xDF && data[3] == 0xA3)
    );

  // ready: its first picture is there. failed: it cannot be played; the caller disposes of it.
  public VideoClip(byte[] data, Action ready, Action failed)
  {
    _ready = ready;
    _failed = failed;
    // Players tell the kinds apart by the name.
    _path = Path.Combine(
      Application.temporaryCachePath,
      "ElementDiscord-" + Guid.NewGuid().ToString("N") + (data[0] == 0x1A ? ".webm" : ".mp4")
    );
    File.WriteAllBytes(_path, data);
    _owner = new GameObject("ElementDiscord clip") { hideFlags = HideFlags.HideAndDontSave };
    _player = _owner.AddComponent<VideoPlayer>();
    _player.playOnAwake = false;
    _player.source = VideoSource.Url;
    _player.url = "file://" + _path;
    _player.isLooping = true;
    _player.skipOnDrop = true;
    _player.audioOutputMode = VideoAudioOutputMode.None;
    // A level played slower or paused leaves the chat as it is.
    _player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
    _player.renderMode = VideoRenderMode.RenderTexture;
    _player.prepareCompleted += Prepared;
    _player.errorReceived += Broke;
    _player.Prepare();
  }

  public void Tick(long nowMs) { }

  public void Freeze()
  {
    if (_player != null)
    {
      _player.prepareCompleted -= Prepared;
      _player.errorReceived -= Broke;
      _player.Stop();
      _player.targetTexture = null;
    }
    if (_owner != null)
      Object.Destroy(_owner);
    _owner = null;
    _player = null;
    try
    {
      File.Delete(_path);
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
    {
      // Still held by the system's player; the system empties its folder of temporary files by itself.
    }
  }

  public void Dispose()
  {
    Freeze();
    if (_texture == null)
      return;
    _texture.Release();
    Object.Destroy(_texture);
  }

  private void Prepared(VideoPlayer player)
  {
    int width = (int)player.width,
      height = (int)player.height;
    if (width <= 0 || height <= 0)
    {
      _failed();
      return;
    }
    float scale = Mathf.Min(1, LargestSide / (float)Mathf.Max(width, height));
    _texture = new RenderTexture(
      Mathf.Max(1, Mathf.RoundToInt(width * scale)),
      Mathf.Max(1, Mathf.RoundToInt(height * scale)),
      0
    )
    {
      hideFlags = HideFlags.HideAndDontSave,
    };
    // Nothing from another use of the memory shows before the first picture.
    RenderTexture active = RenderTexture.active;
    RenderTexture.active = _texture;
    GL.Clear(false, true, Color.clear);
    RenderTexture.active = active;
    player.targetTexture = _texture;
    player.Play();
    _ready();
  }

  private void Broke(VideoPlayer player, string message) => _failed();
}
