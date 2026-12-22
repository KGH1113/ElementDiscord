using ElementDiscord.Session;

namespace ElementDiscord.Tests.Support;

// What a session remembers during one test, in place of PlayerPrefs.
internal sealed class MemoryPreferences : IChatPreferences
{
  public string ClientId { get; set; } = "";
  public string Tokens { get; set; } = "";
  public string Channel { get; set; } = "";
  public string ChannelName { get; set; } = "";
  public bool SaveChatInReplays { get; set; }
}
