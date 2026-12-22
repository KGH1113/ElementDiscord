using System.Threading;

namespace ElementDiscord.Discord.Auth;

// Discord's side of a sign-in. Both block the worker and throw a DiscordFailure: NeedsSignIn when Discord refuses.
internal interface ITokenEndpoint
{
  DiscordTokens Redeem(string clientId, string code, string verifier, CancellationToken cancel);
  DiscordTokens Renew(string clientId, string refresh, CancellationToken cancel);
}
