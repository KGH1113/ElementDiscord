namespace ElementDiscord.Chat;

// A server or a channel to pick from.
internal sealed class NamedItem
{
  public readonly string Id;
  public readonly string Name;

  public NamedItem(string id, string name)
  {
    Id = id;
    Name = name;
  }
}
