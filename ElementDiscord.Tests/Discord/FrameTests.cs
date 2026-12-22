using System;
using System.IO;
using System.Linq;
using ElementDiscord.Discord.Ipc;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Discord;

internal static class FrameTests
{
  public static void Run()
  {
    byte[] one = FrameCodec.Encode(new IpcFrame(IpcFrame.Handshake, "{\"v\":1}"));
    Check(one.Take(8).SequenceEqual(new byte[] { 0, 0, 0, 0, 7, 0, 0, 0 }), "Header is two little-endian numbers");

    // Two frames, a byte at a time, one of them longer than the first buffer and not only ASCII.
    string large = new string('가', 20000);
    byte[] both = one.Concat(FrameCodec.Encode(new IpcFrame(IpcFrame.Message, large))).ToArray();
    var codec = new FrameCodec();
    int found = 0;
    foreach (byte value in both)
    {
      codec.Add(new[] { value }, 1);
      while (codec.TryTake(out IpcFrame frame))
        Check(frame.Json == (found++ == 0 ? "{\"v\":1}" : large), "Frame " + found);
    }
    Check(found == 2, "Both frames came whole");

    foreach (byte[] bad in new[] { new byte[] { 9, 0, 0, 0, 0, 0, 0, 0 }, new byte[] { 1, 0, 0, 0, 0, 0, 0, 0x7f } })
    {
      var broken = new FrameCodec();
      broken.Add(bad, bad.Length);
      bool threw = false;
      try
      {
        broken.TryTake(out _);
      }
      catch (IOException)
      {
        threw = true;
      }
      Check(threw, "A header that is not Discord's is refused");
    }
    Console.WriteLine("PASS  Frames in any pieces, and nothing else");
  }
}
