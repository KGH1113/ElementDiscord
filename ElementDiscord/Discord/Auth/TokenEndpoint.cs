using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using ElementDiscord.Chat;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Auth;

// Trades a sign-in's code for tokens, and an old token for a new one, without a client secret.
internal sealed class TokenEndpoint : ITokenEndpoint, IDisposable
{
  private const string Address = "https://discord.com/api/oauth2/token";
  private const int MaxAnswerBytes = 64 * 1024;
  private readonly HttpClient _client;

  public TokenEndpoint()
    : this(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { }

  public TokenEndpoint(HttpMessageHandler handler) =>
    _client = new HttpClient(handler)
    {
      Timeout = TimeSpan.FromSeconds(20),
      MaxResponseContentBufferSize = MaxAnswerBytes,
    };

  public void Dispose() => _client.Dispose();

  public DiscordTokens Redeem(string clientId, string code, string verifier, CancellationToken cancel) =>
    Ask(
      new Dictionary<string, string>
      {
        ["client_id"] = clientId,
        ["grant_type"] = "authorization_code",
        ["code"] = code,
        ["redirect_uri"] = DiscordApp.RedirectUri,
        ["code_verifier"] = verifier,
      },
      cancel
    );

  public DiscordTokens Renew(string clientId, string refresh, CancellationToken cancel) =>
    Ask(
      new Dictionary<string, string>
      {
        ["client_id"] = clientId,
        ["grant_type"] = "refresh_token",
        ["refresh_token"] = refresh,
      },
      cancel
    );

  // Never puts what was sent or answered into an exception: it would end up in a log.
  private DiscordTokens Ask(Dictionary<string, string> form, CancellationToken cancel)
  {
    try
    {
      using var body = new FormUrlEncodedContent(form);
      using var response = _client.PostAsync(Address, body, cancel).ConfigureAwait(false).GetAwaiter().GetResult();
      int status = (int)response.StatusCode;
      if (status == 429)
        throw new DiscordFailure(ConnectionState.RateLimited, "Token requests are limited.", RetryAfterMs(response));
      if (status is >= 400 and < 500)
        throw new DiscordFailure(ConnectionState.NeedsSignIn, "Discord refused the token request (" + status + ").");
      if (status != 200)
        throw new DiscordFailure(ConnectionState.NetworkError, "Token request failed (" + status + ").");
      string json = response.Content.ReadAsStringAsync().ConfigureAwait(false).GetAwaiter().GetResult();
      var answer = JObject.Parse(json);
      string access = (string)answer["access_token"];
      if (string.IsNullOrEmpty(access))
        throw new DiscordFailure(ConnectionState.NetworkError, "The token answer has no token.");
      double seconds = (double?)answer["expires_in"] ?? 0;
      return new DiscordTokens(access, (string)answer["refresh_token"], DateTime.UtcNow.AddSeconds(seconds));
    }
    catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException)
    {
      cancel.ThrowIfCancellationRequested();
      throw new DiscordFailure(ConnectionState.NetworkError, "Token request failed: " + error.GetType().Name);
    }
  }

  private static int RetryAfterMs(HttpResponseMessage response) =>
    (int)Math.Min(600000, response.Headers.RetryAfter?.Delta?.TotalMilliseconds ?? 0);
}
