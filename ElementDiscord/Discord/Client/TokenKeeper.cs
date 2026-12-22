using System;
using System.Threading;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Auth;

namespace ElementDiscord.Discord.Client;

// The connection's tokens, renewed before they run out. Worker thread. Discord renews without a client secret only
// for an app marked as a public client; for any other the player signs in again when the token ends.
internal sealed class TokenKeeper
{
  private static readonly TimeSpan Early = TimeSpan.FromDays(1);
  private readonly string _clientId;
  private readonly ITokenEndpoint _endpoint;
  private readonly Action<DiscordTokens> _changed;

  public DiscordTokens Tokens { get; private set; }

  public TokenKeeper(string clientId, ITokenEndpoint endpoint, DiscordTokens tokens, Action<DiscordTokens> changed)
  {
    _clientId = clientId;
    _endpoint = endpoint;
    _changed = changed;
    Tokens = tokens;
  }

  public void SignIn(Action<string> open, CancellationToken cancel) =>
    Keep(BrowserSignIn.Run(_clientId, _endpoint, open, cancel));

  // Renews a token about to end. One that still works for a while is kept when that fails.
  public void Freshen(CancellationToken cancel)
  {
    if (Tokens == null)
      throw SignInNeeded();
    if (!Tokens.ExpiresWithin(Early, DateTime.UtcNow))
      return;
    try
    {
      Renew(cancel);
    }
    catch (DiscordFailure) when (!Tokens.ExpiresWithin(TimeSpan.Zero, DateTime.UtcNow)) { }
  }

  public void Renew(CancellationToken cancel)
  {
    if (Tokens == null || Tokens.Refresh.Length == 0)
      throw SignInNeeded();
    DiscordTokens next = _endpoint.Renew(_clientId, Tokens.Refresh, cancel);
    // An answer without a new refresh token leaves the old one good.
    Keep(next.Refresh.Length != 0 ? next : new DiscordTokens(next.Access, Tokens.Refresh, next.Expires));
  }

  private void Keep(DiscordTokens tokens)
  {
    Tokens = tokens;
    _changed(tokens);
  }

  private static DiscordFailure SignInNeeded() => new(ConnectionState.NeedsSignIn, "Not signed in.");
}
