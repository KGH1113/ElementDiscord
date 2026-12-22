using System.Text.RegularExpressions;

namespace ElementDiscord.Discord.Client;

// Discord gives a server's picture as WebP, which Unity cannot read. The same picture is there as PNG.
internal static class ServerIcon
{
  private static readonly Regex Icon = new(@"/icons/(\d{5,20}/[a-z0-9_]{1,64})\.", RegexOptions.CultureInvariant);

  // Empty for a server without one.
  public static string Address(string given)
  {
    Match icon = Icon.Match(given);
    return icon.Success ? "https://cdn.discordapp.com/icons/" + icon.Groups[1].Value + ".png?size=64" : "";
  }
}
