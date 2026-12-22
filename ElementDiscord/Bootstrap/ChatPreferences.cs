using System;
using ElementDiscord.Session;
using UnityEngine;

namespace ElementDiscord.Bootstrap;

// The player's sign-in and channel in PlayerPrefs, which belong to this device's user and never leave with a
// profile or a copy of the Mods folder. Failing to save one only costs it on the next launch.
internal sealed class ChatPreferences : IChatPreferences
{
  private readonly Action<string> _warn;

  public ChatPreferences(Action<string> warn) => _warn = warn;

  public string ClientId
  {
    get => Read("ClientId");
    set => Write("ClientId", value);
  }

  // Written out at once: Discord takes each refresh token once, so losing the new one to a crash means signing in again.
  public string Tokens
  {
    get => Read("Tokens");
    set => Write("Tokens", value, now: true);
  }

  public string Channel
  {
    get => Read("Channel");
    set => Write("Channel", value);
  }

  public string ChannelName
  {
    get => Read("ChannelName");
    set => Write("ChannelName", value);
  }

  public bool SaveChatInReplays
  {
    get => Read("SaveChatInReplays") == "1";
    set => Write("SaveChatInReplays", value ? "1" : "");
  }

  private static string Read(string name) => PlayerPrefs.GetString("ElementDiscord." + name, "");

  private void Write(string name, string value, bool now = false)
  {
    try
    {
      if (string.IsNullOrEmpty(value))
        PlayerPrefs.DeleteKey("ElementDiscord." + name);
      else
        PlayerPrefs.SetString("ElementDiscord." + name, value);
      if (now)
        PlayerPrefs.Save();
    }
    catch (PlayerPrefsException)
    {
      _warn("Could not save the Discord " + name + " preference.");
    }
  }
}
