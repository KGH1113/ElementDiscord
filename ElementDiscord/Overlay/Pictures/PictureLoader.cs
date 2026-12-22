using System;
using System.Collections.Generic;
using ElementDiscord.Chat;

namespace ElementDiscord.Overlay.Pictures;

// Hands each picture that comes to whoever asked for it. Game thread; one a frame, since each is decoded there.
internal sealed class PictureLoader : IDisposable
{
  private readonly IPictureSource _source;
  private readonly Dictionary<string, Action<byte[]>> _waiting = new();

  public PictureLoader(IPictureSource source) => _source = source;

  // came: gets null when the picture could not be had.
  public void Load(string address, Action<byte[]> came)
  {
    if (_waiting.TryGetValue(address, out Action<byte[]> others))
    {
      _waiting[address] = others + came;
      return;
    }
    _waiting[address] = came;
    _source.Request(address);
  }

  public void Tick()
  {
    if (_source.TryTake(out string address, out byte[] data) && _waiting.Remove(address, out Action<byte[]> came))
      came(data);
  }

  public void Dispose()
  {
    _waiting.Clear();
    _source.Dispose();
  }
}
