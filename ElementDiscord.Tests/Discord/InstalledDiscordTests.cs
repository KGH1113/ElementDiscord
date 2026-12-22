using System;
using System.Diagnostics;
using System.IO;
using ElementDiscord.Discord.Ipc;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Discord;

// The Discord app running on this computer, only when asked for: an app ID nobody has must be refused, which shows
// that finding it, the framing and the errors are as this mod reads them. Signs in to nothing.
internal static class InstalledDiscordTests
{
  public static void Run()
  {
    if (Environment.GetEnvironmentVariable("ELEMENT_DISCORD_INSTALLED") != "1")
      return;
    var clock = Stopwatch.StartNew();
    using IIpcPipe pipe = PipeDialer.Dial();
    Check(pipe != null, "Discord is not running");
    using var rpc = new RpcClient(pipe, (_, _) => { }, () => false);
    try
    {
      rpc.Handshake("100000000000000000");
      Check(false, "Discord greeted an app that does not exist");
    }
    catch (RpcError error)
    {
      Console.WriteLine("PASS  Installed Discord refused an unknown app: " + error.Message + ", closed=" + error.Closed + ", " + clock.ElapsedMilliseconds + " ms");
    }
  }
}
