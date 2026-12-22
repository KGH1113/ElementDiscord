using System;
using System.Globalization;

namespace ElementDiscord.Discord.Auth;

// What a sign-in gives. Kept on this device only; never logged, exported or shown.
internal sealed class DiscordTokens
{
  public readonly string Access;

  // Empty when there is nothing to renew with.
  public readonly string Refresh;
  public readonly DateTime Expires;

  public DiscordTokens(string access, string refresh, DateTime expires)
  {
    Access = access;
    Refresh = refresh ?? "";
    Expires = expires;
  }

  public bool ExpiresWithin(TimeSpan time, DateTime nowUtc) => Expires - nowUtc < time;

  public string Save() =>
    string.Join("|", Access, Refresh, new DateTimeOffset(Expires).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));

  // Null for anything Save did not write.
  public static DiscordTokens Load(string saved)
  {
    string[] parts = (saved ?? "").Split('|');
    return
      parts.Length == 3
      && parts[0].Length != 0
      && long.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out long seconds)
      && seconds < 253402300800
      ? new DiscordTokens(parts[0], parts[1], DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime)
      : null;
  }
}
