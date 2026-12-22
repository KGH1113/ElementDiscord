using System;

namespace ElementDiscord.Discord.Ipc;

// The local channel to the Discord app, used by one thread. Reading never blocks for longer than asked, so that
// thread can also write, and notices within moments that it should stop. Both throw IOException once it is closed.
internal interface IIpcPipe : IDisposable
{
  // How many bytes were read; 0 when none came within waitMs.
  int Read(byte[] buffer, int waitMs);

  void Write(byte[] buffer, int count);
}
