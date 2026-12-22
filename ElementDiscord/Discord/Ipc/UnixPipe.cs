using System;
using System.IO;
using System.Net.Sockets;

namespace ElementDiscord.Discord.Ipc;

// macOS and Linux: a Unix domain socket.
internal sealed class UnixPipe : IIpcPipe
{
  private const int WriteTimeoutMs = 3000;
  private readonly Socket _socket;

  private UnixPipe(Socket socket) => _socket = socket;

  // Null when nothing listens there: a Discord that crashed leaves its socket file behind.
  public static UnixPipe TryOpen(string path)
  {
    Socket socket = null;
    try
    {
      socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified)
      {
        SendTimeout = WriteTimeoutMs,
      };
      socket.Connect(new UnixDomainSocketEndPoint(path));
      return new UnixPipe(socket);
    }
    catch (Exception error) when (error is SocketException or ArgumentException or IOException)
    {
      socket?.Dispose();
      return null;
    }
  }

  public int Read(byte[] buffer, int waitMs)
  {
    try
    {
      if (!_socket.Poll(waitMs * 1000, SelectMode.SelectRead))
        return 0;
      int count = _socket.Receive(buffer);
      // Readable with nothing to read: the other end hung up.
      return count > 0 ? count : throw new EndOfStreamException("Discord closed the connection.");
    }
    catch (SocketException error)
    {
      throw new IOException("Reading from Discord failed.", error);
    }
  }

  public void Write(byte[] buffer, int count)
  {
    try
    {
      for (int sent = 0; sent < count; )
        sent += _socket.Send(buffer, sent, count - sent, SocketFlags.None);
    }
    catch (SocketException error)
    {
      throw new IOException("Writing to Discord failed.", error);
    }
  }

  public void Dispose() => _socket.Dispose();
}
