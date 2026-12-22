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
  private readonly IChatReplay _replay;
  private readonly MessageWindow _window = new();
  private long _liveMs;
  private IDiscordConnection _connection;
  private DiscordTokens _tokens;
  private bool _disposed;

  public string ClientId { get; private set; }
  public string ChannelId { get; private set; }
  public string ChannelName { get; private set; }
  public string ServerName => _connection?.ServerName ?? "";
  public bool UnopenedVoice => _connection?.UnopenedVoice == true;
  public string Server => _connection?.Server ?? "";
  public long NowMs => Playing ? _replay.NowMs : _liveMs;
  public bool ReplayAvailable => _replay.Available;
  public bool Playing => _replay.Playing;
  public bool LimitReached => _replay.LimitReached;
  public bool Record
  {
    get => _replay.Record;
    set
    {
      if (_replay.Record != value)
        _replay.Record = _preferences.SaveChatInReplays = value;
    }
  }

  // Without a connection a sign-in still counts: it opens once something shows the chat.
  public bool Active =>
    _connection != null
      ? !(_tokens == null && Status is not ConnectionState.SigningIn)
        && Status is not (ConnectionState.NeedsSignIn or ConnectionState.BadApp)
      : _tokens != null;

  public ConnectionState Status => _connection?.State ?? ConnectionState.Idle;
  public NamedItem[] Servers => _connection?.Servers ?? Array.Empty<NamedItem>();
  public NamedItem[] Channels => Server.Length == 0 ? Array.Empty<NamedItem>() : _connection?.Channels;

  // The channel's messages, whether or not a replay plays, without telling the session they are looked at.
  public ChatLine[] Lines => _window.Lines;

  public ChatLine[] Display
  {
    get
    {
      _attention.Viewed();
      return Playing ? _replay.Display : _window.Lines;
    }
  }

  public ChatSession(
    IChatPreferences preferences,
    IChatReplay replay,
    bool placed,
    Connect connect,
    Action<string> openAddress
  )
  {
    _preferences = preferences;
    _replay = replay;
    _replay.Record = preferences.SaveChatInReplays;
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
    if (_disposed)
      return;
    Close();
    _replay.Dispose();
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

  public void Browse(string server) => _connection?.Browse(server);

  public void Choose(NamedItem channel)
  {
    if (_connection == null || channel.Id == ChannelId)
      return;
    ChannelId = _preferences.Channel = channel.Id;
    ChannelName = _preferences.ChannelName = channel.Name;
    Clear();
    _connection.Choose(channel.Id);
  }

  public void Expire() => _replay.Expire();

  public void PlacementChanged(bool placed) => _attention.Placed = placed;

  public void Tick() => Tick((long)(Stopwatch.GetTimestamp() * (1000.0 / Stopwatch.Frequency)));

  public void Tick(long nowMs)
  {
    if (_disposed)
      return;
    _liveMs = nowMs;
    _replay.Tick(nowMs);
    _attention.Advance(nowMs);
    if (_connection == null)
    {
      if (_tokens == null || !_attention.Wanted)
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

  private void Deliver()
  {
    _window.Advance(_liveMs);
    for (int i = 0; i < ChangesPerTick && _connection.TryTake(out MessageChange change); i++)
      // Sent before the worker heard of another channel.
      if (change.Channel == ChannelId)
        _window.Apply(change);
    if (_window.Changed)
      _replay.Publish(_window.Publish(_liveMs), _liveMs);
  }

  // Publishes nothing when there is nothing to take away.
  private void Clear()
  {
    bool shown = _window.Lines.Length != 0;
    _window.Clear();
    if (shown)
      _replay.Publish(_window.Lines, _liveMs);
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
    Clear();
  }
}
