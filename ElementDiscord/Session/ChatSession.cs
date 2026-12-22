using System;
using System.Diagnostics;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Auth;
using ElementDiscord.Discord.Client;
using ElementDiscord.Discord.Messages;

namespace ElementDiscord.Session;

// Game thread. One session serves every profile, copy of the element and preview. The connection's worker leaves
// messages in a queue; each tick takes them out, so nothing here waits for Discord.
internal sealed class ChatSession : IChatSession, IDisposable
{
  // makes a connection: app ID, tokens or null to sign in, channel.
  internal delegate IDiscordConnection Connect(string clientId, DiscordTokens tokens, string channel);

  // Spreads a flood over frames.
  private const int ChangesPerTick = 200;

  private readonly IChatPreferences _preferences;
  private readonly Connect _connect;
  private readonly Action<string> _openAddress;
  private readonly Attention _attention;
  private readonly MessageWindow _window = new();
  private IDiscordConnection _connection;
  private DiscordTokens _tokens;
  private bool _disposed;

  public string ClientId { get; private set; }
  public string ChannelId { get; private set; }
  public string ChannelName { get; private set; }
  public string Server { get; private set; } = "";
  public long NowMs { get; private set; }

  // Without a connection a sign-in still counts: it opens once something shows the chat.
  public bool Active =>
    _connection != null
      ? !(_tokens == null && Status is not ConnectionState.SigningIn)
        && Status is not (ConnectionState.NeedsSignIn or ConnectionState.BadApp)
      : _tokens != null;

  public ConnectionState Status => _connection?.State ?? ConnectionState.Idle;
  public NamedItem[] Servers => _connection?.Servers ?? Array.Empty<NamedItem>();
  public NamedItem[] Channels => Server.Length == 0 ? Array.Empty<NamedItem>() : _connection?.Channels;

  // The messages without telling the session they are looked at.
  public ChatLine[] Lines => _window.Lines;

  public ChatLine[] Display
  {
    get
    {
      _attention.Viewed();
      return _window.Lines;
    }
  }

  public ChatSession(IChatPreferences preferences, bool placed, Connect connect, Action<string> openAddress)
  {
    _preferences = preferences;
    _connect = connect;
    _openAddress = openAddress;
    _attention = new Attention(placed);
    ClientId = DiscordApp.ClientId(preferences.ClientId) ?? "";
    _tokens = ClientId.Length == 0 ? null : DiscordTokens.Load(preferences.Tokens);
    ChannelId = DiscordApp.IsId(preferences.Channel) ? preferences.Channel : "";
    ChannelName = ChannelId.Length == 0 ? "" : ChatText.Clean(preferences.ChannelName, 100);
  }

  // Everything remembered stays for the next session.
  public void Dispose()
  {
    Close();
    _disposed = true;
  }

  public bool SignIn(string text)
  {
    string clientId = DiscordApp.ClientId(text);
    if (_disposed || clientId == null)
      return false;
    _attention.Viewed();
    if (_connection != null && clientId == ClientId)
    {
      _connection.SignIn();
      return true;
    }
    Close();
    ClientId = _preferences.ClientId = clientId;
    Forget();
    _connection = _connect(clientId, null, ChannelId);
    return true;
  }

  public void SignOut()
  {
    Close();
    Forget();
    ChannelId = ChannelName = _preferences.Channel = _preferences.ChannelName = "";
  }

  public void Browse(string server)
  {
    Server = server;
    _connection?.Browse(server);
  }

  public void Choose(NamedItem channel)
  {
    if (_connection == null || channel.Id == ChannelId)
      return;
    ChannelId = _preferences.Channel = channel.Id;
    ChannelName = _preferences.ChannelName = channel.Name;
    _window.Clear();
    _connection.Choose(channel.Id);
  }

  public void PlacementChanged(bool placed) => _attention.Placed = placed;

  public void Tick() => Tick((long)(Stopwatch.GetTimestamp() * (1000.0 / Stopwatch.Frequency)));

  public void Tick(long nowMs)
  {
    NowMs = nowMs;
    _attention.Advance(nowMs);
    if (_connection == null)
    {
      if (_disposed || _tokens == null || !_attention.Wanted)
        return;
      _connection = _connect(ClientId, _tokens, ChannelId);
    }
    if (!_attention.Wanted)
    {
      Close();
      return;
    }
    if (_connection.TryTakeAddress(out string address))
      _openAddress(address);
    if (_connection.TryTakeTokens(out DiscordTokens tokens))
    {
      _tokens = tokens;
      _preferences.Tokens = tokens.Save();
    }
    Rename(_connection.ChannelName);
    Deliver();
  }

  // Shows messages as if a connection had delivered them.
  internal void Publish(params MessageChange[] changes)
  {
    foreach (MessageChange change in changes)
      _window.Apply(change);
    if (_window.Changed)
      _window.Publish(NowMs);
  }

  private void Deliver()
  {
    for (int i = 0; i < ChangesPerTick && _connection.TryTake(out MessageChange change); i++)
      // Sent before the worker heard of another channel.
      if (change.Channel == ChannelId)
        _window.Apply(change);
    if (_window.Changed)
      _window.Publish(NowMs);
  }

  private void Rename(string name)
  {
    if (name.Length == 0 || name == ChannelName)
      return;
    ChannelName = _preferences.ChannelName = name;
  }

  private void Forget()
  {
    _tokens = null;
    _preferences.Tokens = "";
  }

  private void Close()
  {
    _connection?.Dispose();
    _connection = null;
    Server = "";
    _window.Clear();
  }
}
