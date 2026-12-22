using System;
using System.Diagnostics;
using System.Threading;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Support;

internal static class Waiting
{
  // For what another thread does; fails when it takes longer than anything here should.
  public static void Until(Func<bool> done, string what, int limitMs = 8000)
  {
    var clock = Stopwatch.StartNew();
    while (!done())
    {
      Check(clock.ElapsedMilliseconds < limitMs, "Timed out: " + what);
      Thread.Sleep(5);
    }
  }
}
