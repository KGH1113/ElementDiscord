using System;
using System.Threading;
using ElementDiscord.Chat;
using ElementDiscord.Discord;
using ElementDiscord.Discord.Auth;

namespace ElementDiscord.Tests.Support;

internal sealed class FakeEndpoint : ITokenEndpoint
{
  // What a renewal gives; null refuses it.
  public string Renewed;
  public int Renewals;
  public string Verifier;

  public DiscordTokens Redeem(string clientId, string code, string verifier, CancellationToken cancel)
  {
    Verifier = verifier;
    return new DiscordTokens("good", "refresh", DateTime.UtcNow.AddDays(7));
  }

  public DiscordTokens Renew(string clientId, string refresh, CancellationToken cancel)
  {
    Renewals++;
    return Renewed == null
      ? throw new DiscordFailure(ConnectionState.NeedsSignIn, "refused")
      : new DiscordTokens(Renewed, "", DateTime.UtcNow.AddDays(7));
  }
}
