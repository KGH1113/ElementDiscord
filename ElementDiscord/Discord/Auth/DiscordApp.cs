using System;
using System.Text;

namespace ElementDiscord.Discord.Auth;

// The player's own Discord app: what it must be set up with and the page that asks for access.
internal static class DiscordApp
{
  public const int Port = 29170;

  // The player registers exactly this on the app's OAuth2 page.
  public const string RedirectUri = "http://127.0.0.1:29170/discord";
  public const string RedirectPath = "/discord";
  public const string PortalUrl = "https://discord.com/developers/applications";
  public const string MessagesScope = "messages.read";

  private const string Scopes = "identify rpc " + MessagesScope;

  // An app's ID in what was typed or copied, a link to the app's page included; null when there is none.
  public static string ClientId(string text)
  {
    text = (text ?? "").Trim();
    int at = text.IndexOf("/applications/", StringComparison.Ordinal);
    if (at >= 0)
    {
      text = text.Substring(at + "/applications/".Length);
      int end = text.IndexOfAny(new[] { '/', '?', '#' });
      if (end >= 0)
        text = text.Substring(0, end);
    }
    return IsId(text) ? text : null;
  }

  // Discord's IDs are 64-bit numbers of 17 digits or more.
  public static bool IsId(string text)
  {
    if (text == null || text.Length < 17 || text.Length > 20)
      return false;
    foreach (char c in text)
      if (c < '0' || c > '9')
        return false;
    return ulong.TryParse(text, out _);
  }

  public static string AuthorizeUrl(string clientId, string state, string challenge) =>
    new StringBuilder("https://discord.com/oauth2/authorize?response_type=code&client_id=")
      .Append(clientId)
      .Append("&scope=")
      .Append(Uri.EscapeDataString(Scopes))
      .Append("&redirect_uri=")
      .Append(Uri.EscapeDataString(RedirectUri))
      .Append("&state=")
      .Append(state)
      .Append("&code_challenge_method=S256&code_challenge=")
      .Append(challenge)
      .ToString();
}
