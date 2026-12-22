using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ElementDiscord.Chat;
using ElementDiscord.Discord;
using ElementDiscord.Discord.Auth;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Discord;

internal static class AuthTests
{
  private const string App = "123456789012345678";

  public static void Run()
  {
    Check(DiscordApp.ClientId(" " + App + "\n") == App, "An ID");
    Check(
      DiscordApp.ClientId("https://discord.com/developers/applications/" + App + "/oauth2") == App,
      "A link to the app's page"
    );
    Check(DiscordApp.ClientId("1234") == null && DiscordApp.ClientId("12345678901234567x") == null, "No ID");
    // The example of RFC 7636, appendix B.
    Check(
      Pkce.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk") == "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM",
      "PKCE challenge"
    );
    Check(Pkce.Secret().Length == 43 && Pkce.Secret() != Pkce.Secret(), "Secrets differ");
    string url = DiscordApp.AuthorizeUrl(App, "s", "c");
    Check(
      url.Contains("response_type=code")
        && url.Contains("scope=identify%20rpc%20messages.read")
        && url.Contains("redirect_uri=http%3A%2F%2F127.0.0.1%3A29170%2Fdiscord")
        && url.Contains("code_challenge_method=S256"),
      "Address of Discord's page"
    );

    var tokens = new DiscordTokens("a", "r", new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    DiscordTokens read = DiscordTokens.Load(tokens.Save());
    Check(read.Access == "a" && read.Refresh == "r" && read.Expires == tokens.Expires, "Tokens round-trip");
    Check(
      DiscordTokens.Load(null) == null && DiscordTokens.Load("a|b") == null && DiscordTokens.Load("|b|1") == null,
      "Broken tokens"
    );
    Loopback();
    Endpoint();
    Console.WriteLine("PASS  App IDs, PKCE, the browser's answer and token requests");
  }

  private static void Loopback()
  {
    using var listener = new LoopbackListener(0);
    string root = "http://127.0.0.1:" + listener.Port;
    using var client = new HttpClient();
    HttpStatusCode Get(string path) => client.GetAsync(root + path).GetAwaiter().GetResult().StatusCode;

    var waiting = Task.Run(() => listener.WaitForCode("right", 8000, CancellationToken.None));
    Check(Get("/favicon.ico") == HttpStatusCode.NotFound, "Other addresses");
    Check(Get("/discord?code=evil&state=wrong") == HttpStatusCode.BadRequest, "Another page's answer is refused");
    Check(!waiting.IsCompleted, "and does not end the sign-in");
    client.DefaultRequestHeaders.Add("Accept-Language", "ko-KR,ko;q=0.9");
    string page = client.GetStringAsync(root + "/discord?code=a%2Bb&state=right").GetAwaiter().GetResult();
    Check(waiting.GetAwaiter().GetResult() == "a+b", "The code");
    Check(page.Contains("로그인했어요") && !page.Contains("a+b"), "The page, in the browser's language, without the code");

    waiting = Task.Run(() => listener.WaitForCode("right", 8000, CancellationToken.None));
    Get("/discord?error=access_denied&state=right");
    Check(StateOf(waiting) == ConnectionState.SignInDenied, "The player said no");
    Check(
      StateOf(Task.Run(() => listener.WaitForCode("s", 60, CancellationToken.None))) == ConnectionState.SignInTimedOut,
      "Nobody came"
    );
    Check(
      StateOf(Task.Run(() => new LoopbackListener(listener.Port))) == ConnectionState.PortBusy,
      "Another program has the port"
    );
  }

  private static void Endpoint()
  {
    string sent = null;
    var answer = new HttpResponseMessage(HttpStatusCode.OK);
    using var endpoint = new TokenEndpoint(
      new Handler(request =>
      {
        sent = request.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        return answer;
      })
    );
    answer.Content = new StringContent("{\"access_token\":\"A\",\"refresh_token\":\"R\",\"expires_in\":604800}");
    DiscordTokens tokens = endpoint.Redeem(App, "code", "proof", CancellationToken.None);
    Check(tokens.Access == "A" && tokens.Refresh == "R" && !tokens.ExpiresWithin(TimeSpan.FromDays(6), DateTime.UtcNow), "Tokens");
    Check(
      sent.Contains("grant_type=authorization_code") && sent.Contains("code_verifier=proof") && !sent.Contains("secret"),
      "No client secret"
    );
    answer = new HttpResponseMessage(HttpStatusCode.Unauthorized);
    Check(StateOf(Task.Run(() => endpoint.Renew(App, "R", CancellationToken.None))) == ConnectionState.NeedsSignIn, "Refused");
    answer = new HttpResponseMessage(HttpStatusCode.BadGateway);
    Check(StateOf(Task.Run(() => endpoint.Renew(App, "R", CancellationToken.None))) == ConnectionState.NetworkError, "Down");
  }

  private static ConnectionState StateOf(Task task)
  {
    try
    {
      task.GetAwaiter().GetResult();
      return ConnectionState.Idle;
    }
    catch (DiscordFailure failure)
    {
      return failure.State;
    }
  }

  private sealed class Handler : HttpMessageHandler
  {
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _answer;

    public Handler(Func<HttpRequestMessage, HttpResponseMessage> answer) => _answer = answer;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) =>
      Task.FromResult(_answer(request));
  }
}
