using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Session;

// The session while the mod is off: nothing is connected and nothing can be.
internal sealed class IdleChatSession : IChatSession
{
  public static readonly IdleChatSession Instance = new();

  private IdleChatSession() { }

  public string ClientId => "";
  public bool Active => false;
  public bool ReplayAvailable => false;
  public bool Playing => false;
  public bool LimitReached => false;
  public bool Record
  {
    get => false;
    set { }
  }
  public ConnectionState Status => ConnectionState.Idle;
  public string ChannelId => "";
  public string ChannelName => "";
  public string ServerName => "";
  public bool UnopenedVoice => false;
  public NamedItem[] Servers => Array.Empty<NamedItem>();
  public NamedItem[] Channels => Array.Empty<NamedItem>();
  public string Server => "";
  public ChatLine[] Display => Array.Empty<ChatLine>();
  public long NowMs => 0;

  public bool SignIn(string clientId) => false;

  public void SignOut() { }

  public void Browse(string server) { }

  public void Choose(NamedItem channel) { }

  public void Expire() { }
}
