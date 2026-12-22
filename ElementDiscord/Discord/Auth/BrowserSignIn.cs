using System;
using System.Threading;

namespace ElementDiscord.Discord.Auth;

// One sign-in from start to end: Discord's page in the browser, its answer on this device, then the tokens.
internal static class BrowserSignIn
{
  private const int TimeoutMs = 5 * 60 * 1000;

  // open: shows an address in the player's browser.
  public static DiscordTokens Run(string clientId, ITokenEndpoint endpoint, Action<string> open, CancellationToken cancel)
  {
    using var listener = new LoopbackListener();
    string state = Pkce.Secret();
    string verifier = Pkce.Secret();
    open(DiscordApp.AuthorizeUrl(clientId, state, Pkce.Challenge(verifier)));
    string code = listener.WaitForCode(state, TimeoutMs, cancel);
    return endpoint.Redeem(clientId, code, verifier, cancel);
  }
}
