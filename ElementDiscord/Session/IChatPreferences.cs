namespace ElementDiscord.Session;

// What outlives a session, on this device only: never in a layout, a profile or an export.
internal interface IChatPreferences
{
  // The player's own Discord app; empty when there is none.
  string ClientId { get; set; }

  // DiscordTokens.Save's text; empty while signed out.
  string Tokens { get; set; }

  // The channel to read and its name; empty when none is chosen.
  string Channel { get; set; }
  string ChannelName { get; set; }

  // Off until the player turns it on: a channel may be private and a replay is shared.
  bool SaveChatInReplays { get; set; }
}
