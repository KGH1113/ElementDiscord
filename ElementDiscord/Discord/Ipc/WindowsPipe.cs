using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace ElementDiscord.Discord.Ipc;

// Windows: a named pipe, through kernel32. On a pipe opened for plain reads and writes, a read waiting for data
// holds up every write and cannot be cancelled. So this asks how much has come first and never waits in a read.
internal sealed class WindowsPipe : IIpcPipe
{
  private const uint ReadWrite = 0xC0000000,
    OpenExisting = 3;

  // Lets the pipe's server know who connects but never act as them.
  private const uint IdentifyOnly = 0x00110000;
  private const int StepMs = 10;

  private readonly SafeFileHandle _handle;

  private WindowsPipe(SafeFileHandle handle) => _handle = handle;

  // Null when nobody serves this name or the server has no free instance.
  public static WindowsPipe TryOpen(string name)
  {
    SafeFileHandle handle = CreateFileW(name, ReadWrite, 0, IntPtr.Zero, OpenExisting, IdentifyOnly, IntPtr.Zero);
    if (!handle.IsInvalid)
      return new WindowsPipe(handle);
    handle.Dispose();
    return null;
  }

  public int Read(byte[] buffer, int waitMs)
  {
    for (int waited = 0; ; waited += StepMs)
    {
      if (!PeekNamedPipe(_handle, IntPtr.Zero, 0, IntPtr.Zero, out uint ready, IntPtr.Zero))
        throw Closed();
      if (ready > 0)
      {
        uint want = Math.Min(ready, (uint)buffer.Length);
        return ReadFile(_handle, buffer, want, out uint read, IntPtr.Zero) ? (int)read : throw Closed();
      }
      if (waited >= waitMs)
        return 0;
      Thread.Sleep(StepMs);
    }
  }

  public void Write(byte[] buffer, int count)
  {
    if (!WriteFile(_handle, buffer, (uint)count, out uint written, IntPtr.Zero) || written != count)
      throw Closed();
  }

  public void Dispose() => _handle.Dispose();

  private static IOException Closed() => new("Discord closed the connection (" + Marshal.GetLastWin32Error() + ").");

  [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
  private static extern SafeFileHandle CreateFileW(
    string name,
    uint access,
    uint share,
    IntPtr security,
    uint disposition,
    uint flags,
    IntPtr template
  );

  [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
  [return: MarshalAs(UnmanagedType.Bool)]
  private static extern bool PeekNamedPipe(
    SafeFileHandle pipe,
    IntPtr buffer,
    uint size,
    IntPtr read,
    out uint ready,
    IntPtr left
  );

  [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
  [return: MarshalAs(UnmanagedType.Bool)]
  private static extern bool ReadFile(
    SafeFileHandle file,
    [Out] byte[] buffer,
    uint size,
    out uint read,
    IntPtr overlapped
  );

  [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
  [return: MarshalAs(UnmanagedType.Bool)]
  private static extern bool WriteFile(
    SafeFileHandle file,
    byte[] buffer,
    uint size,
    out uint written,
    IntPtr overlapped
  );
}
