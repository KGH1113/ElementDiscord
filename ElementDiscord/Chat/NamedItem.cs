namespace ElementDiscord.Chat;

// A server or a channel to pick from.
internal sealed class NamedItem
{
  public readonly string Id;
  public readonly string Name;

  // A server's picture; empty for one without.
  public readonly string Icon;

  // The chat inside a voice channel.
  public readonly bool Voice;

  public NamedItem(string id, string name, string icon = "", bool voice = false)
  {
    Id = id;
    Name = name;
    Icon = icon;
    Voice = voice;
  }
}
