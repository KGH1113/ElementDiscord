using System;
using System.Collections.Generic;
using System.IO;

namespace ElementDiscord.Discord.Ipc;

// Finds a running Discord app. Each one (stable, PTB, Canary) takes the first free number from 0 to 9.
internal static class PipeDialer
{
  private const int Slots = 10;
  private static readonly string[] FolderVariables = { "XDG_RUNTIME_DIR", "TMPDIR", "TMP", "TEMP" };

  // Where a sandboxed Discord on Linux puts its socket, below the runtime folder.
  private static readonly string[] SandboxFolders = { "", "app/com.discordapp.Discord", "snap.discord" };

  // Null when no Discord app is listening.
  public static IIpcPipe Dial()
  {
    bool windows = Environment.OSVersion.Platform == PlatformID.Win32NT;
    foreach (string address in windows ? PipeNames() : SocketPaths())
    {
      IIpcPipe pipe = windows ? WindowsPipe.TryOpen(address) : UnixPipe.TryOpen(address);
      if (pipe != null)
        return pipe;
    }
    return null;
  }

  private static IEnumerable<string> PipeNames()
  {
    for (int i = 0; i < Slots; i++)
      yield return @"\\.\pipe\discord-ipc-" + i;
  }

  private static IEnumerable<string> SocketPaths()
  {
    var seen = new HashSet<string>();
    foreach (string folder in Folders())
    foreach (string sandbox in SandboxFolders)
      for (int i = 0; i < Slots; i++)
      {
        string path = Path.Combine(folder, sandbox, "discord-ipc-" + i);
        if (seen.Add(path) && File.Exists(path))
          yield return path;
      }
  }

  private static IEnumerable<string> Folders()
  {
    foreach (string name in FolderVariables)
      if (Environment.GetEnvironmentVariable(name) is { Length: > 0 } folder)
        yield return folder;
    yield return "/tmp";
  }
}
