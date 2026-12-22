using System;

namespace ElementDiscord.Discord.Pictures;

// Where pictures may come from. Anyone in a channel can post an address, and fetching it would show its owner the
// player's own; Discord's servers fetch those pictures instead, and only they and a few well-known sets are asked.
internal static class PictureHosts
{
  private static readonly string[] Names =
  {
    "cdn.discordapp.com",
    "media.discordapp.net",
    // GIFs from Discord's picker and its older ones, which its own app also plays from there.
    "static.klipy.com",
    "static1.klipy.com",
    "static2.klipy.com",
    "media.tenor.com",
    "media.giphy.com",
    "i.giphy.com",
    // Unicode's emoji.
    "cdn.jsdelivr.net",
  };

  public static bool Trusted(string address) =>
    Uri.TryCreate(address, UriKind.Absolute, out Uri uri)
    && uri.Scheme == Uri.UriSchemeHttps
    && uri.IsDefaultPort
    && uri.UserInfo.Length == 0
    && (Array.IndexOf(Names, uri.Host) >= 0 || IsProxy(uri.Host));

  // images-ext-1.discordapp.net and its siblings: Discord's copies of pictures from elsewhere.
  private static bool IsProxy(string host) =>
    host.StartsWith("images-ext-", StringComparison.Ordinal)
    && host.EndsWith(".discordapp.net", StringComparison.Ordinal)
    && host.IndexOf('.') == host.Length - ".discordapp.net".Length;
}
