using System;
using System.Linq;
using ElementDiscord.Tests.Bootstrap;
using ElementDiscord.Tests.Discord;
using ElementDiscord.Tests.Overlay;
using ElementDiscord.Tests.Pictures;
using ElementDiscord.Tests.Replay;
using ElementDiscord.Tests.Session;
using ElementDiscord.Tests.Updates;

namespace ElementDiscord.Tests;

// The suites. They share nothing, so run.sh runs them side by side, each by its name.
internal static class Program
{
  private static readonly (string Name, Action Run)[] Suites =
  {
    ("manifest", ManifestTests.Run),
    ("architecture", ArchitectureTests.Run),
    ("updates", UpdateTests.Run),
    ("frames", FrameTests.Run),
    ("auth", AuthTests.Run),
    ("messages", MessageTests.Run),
    ("connection", ConnectionTests.Run),
    ("session", ChatSessionTests.Run),
    ("overlay", OverlayTests.Run),
    ("pictures", PictureTests.Run),
    ("recording", ReplayTests.Run),
    ("replay", InstalledReplayTests.Run),
    ("installed", InstalledDiscordTests.Run),
  };

  // Without a name, prints them.
  public static int Main(string[] args)
  {
    if (args.Length == 0)
    {
      Console.WriteLine(string.Join("\n", Suites.Select(suite => suite.Name)));
      return 0;
    }
    try
    {
      Suites.Single(suite => suite.Name == args[0]).Run();
      return 0;
    }
    catch (Exception error)
    {
      Console.WriteLine("FAIL  " + args[0] + ": " + error);
      return 1;
    }
  }
}
