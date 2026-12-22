using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace ElementDiscord.Discord.Ipc;

// Discord's framing: a kind and a length, four bytes each and little-endian, then that much JSON.
// Bytes come in whatever pieces the pipe hands over.
internal sealed class FrameCodec
{
  public const int HeaderSize = 8;

  // A page of a channel's messages with embeds can be large; anything past this is not Discord.
  public const int MaxBody = 16 * 1024 * 1024;

  private byte[] _held = new byte[16 * 1024];
  private int _count;

  public static byte[] Encode(IpcFrame frame)
  {
    int length = Encoding.UTF8.GetByteCount(frame.Json);
    var data = new byte[HeaderSize + length];
    BinaryPrimitives.WriteInt32LittleEndian(data, frame.Kind);
    BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4), length);
    Encoding.UTF8.GetBytes(frame.Json, 0, frame.Json.Length, data, HeaderSize);
    return data;
  }

  public void Add(byte[] data, int count)
  {
    if (_held.Length - _count < count)
      Array.Resize(ref _held, Math.Max(_held.Length * 2, _count + count));
    Buffer.BlockCopy(data, 0, _held, _count, count);
    _count += count;
  }

  // The next whole frame, if all of it has come.
  public bool TryTake(out IpcFrame frame)
  {
    frame = default;
    if (_count < HeaderSize)
      return false;
    int kind = BinaryPrimitives.ReadInt32LittleEndian(_held);
    int length = BinaryPrimitives.ReadInt32LittleEndian(_held.AsSpan(4));
    if (kind < IpcFrame.Handshake || kind > IpcFrame.Pong || length < 0 || length > MaxBody)
      throw new IOException("Not a Discord IPC frame.");
    int size = HeaderSize + length;
    if (_count < size)
      return false;
    frame = new IpcFrame(kind, Encoding.UTF8.GetString(_held, HeaderSize, length));
    _count -= size;
    Buffer.BlockCopy(_held, size, _held, 0, _count);
    return true;
  }
}
