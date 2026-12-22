using ElementDiscord.Chat;

namespace ElementDiscord.Discord.Messages;

// One thing that happened in the channel, on its way from the worker to the game thread.
internal readonly struct MessageChange
{
  public enum Change
  {
    Created,
    Updated,
    Deleted,

    // What the channel held when it was opened, or opened again after a break.
    Page,
  }

  public readonly Change What;
  public readonly string Channel;

  // Created and Updated. An update holds null where Discord said nothing.
  public readonly ChatLine Line;
  public readonly ulong Id;
  public readonly ChatLine[] Lines;

  private MessageChange(Change what, string channel, ulong id, ChatLine line, ChatLine[] lines)
  {
    What = what;
    Channel = channel;
    Id = id;
    Line = line;
    Lines = lines;
  }

  public static MessageChange Created(string channel, ChatLine line) => new(Change.Created, channel, line.Id, line, null);

  public static MessageChange Updated(string channel, ChatLine line) => new(Change.Updated, channel, line.Id, line, null);

  public static MessageChange Deleted(string channel, ulong id) => new(Change.Deleted, channel, id, null, null);

  public static MessageChange Page(string channel, ChatLine[] lines) => new(Change.Page, channel, 0, null, lines);
}
