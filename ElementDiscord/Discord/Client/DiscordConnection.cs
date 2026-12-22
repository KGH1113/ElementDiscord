using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Auth;
using ElementDiscord.Discord.Ipc;
using ElementDiscord.Discord.Messages;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Client;

// Keeps one Discord app connected on a thread of its own: signs in when asked, reads the chosen channel, and starts
// over by itself when Discord closes or the connection breaks.
internal sealed class DiscordConnection : IDiscordConnection
{
  private const int ClosedDiscordMs = 3000;

  // More than a stalled game could need; past it the oldest go first.
  private const int QueueLimit = 2000;

  // Kinds of channel that hold a chat: text and announcements, and the one inside a voice channel or a stage.
  private const int TextChannel = 0,
    VoiceChannel = 2,
    NewsChannel = 5,
    StageChannel = 13;

  private readonly string _clientId;
  private readonly Func<IIpcPipe> _dial;
  private readonly Action<string> _log;
  private readonly TokenKeeper _tokens;
  private readonly ChannelReader _reader;
  private readonly RetryDelay _delay = new();
  private readonly CancellationTokenSource _cancel = new();
  private readonly AutoResetEvent _wake = new(false);
  private readonly ConcurrentQueue<MessageChange> _changes = new();

  // Asked for by the game thread.
  private volatile bool _stop;
  private volatile bool _signIn;
  private volatile string _wantedChannel;
  private volatile string _wantedServer = "";

  // Left for the game thread.
  private volatile int _state = (int)ConnectionState.Connecting;
  private volatile string _channelName = "";
  private volatile string _serverName = "";
  private volatile NamedItem[] _servers = Array.Empty<NamedItem>();
  private volatile ServerChannels _channels;
  private DiscordTokens _newTokens;
  private string _address;

  public DiscordConnection(
    string clientId,
    DiscordTokens tokens,
    string channel,
    ITokenEndpoint endpoint,
    Func<IIpcPipe> dial,
    Action<string> log
  )
  {
    _clientId = clientId;
    _wantedChannel = channel ?? "";
    _dial = dial;
    _log = log;
    _tokens = new TokenKeeper(clientId, endpoint, tokens, next => Interlocked.Exchange(ref _newTokens, next));
    _reader = new ChannelReader(Queue, log);
    _signIn = tokens == null;
    if (_signIn)
      _state = (int)ConnectionState.SigningIn;
    new Thread(Run) { IsBackground = true, Name = "ElementDiscord" }.Start();
  }

  public ConnectionState State => (ConnectionState)_state;
  public string ChannelName => _channelName;
  public string ServerName => _serverName;
  public bool UnopenedVoice => _reader.UnopenedVoice;
  public NamedItem[] Servers => _servers;
  public string Server => _wantedServer;
  public NamedItem[] Channels => _channels is { } found && found.Server == _wantedServer ? found.Items : null;

  public void SignIn()
  {
    _signIn = true;
    _state = (int)ConnectionState.SigningIn;
    _wake.Set();
  }

  public void Browse(string server)
  {
    _wantedServer = server;
    _wake.Set();
  }

  public void Choose(string channel)
  {
    _wantedChannel = channel;
    _wake.Set();
  }

  public bool TryTake(out MessageChange change) => _changes.TryDequeue(out change);

  public bool TryTakeTokens(out DiscordTokens tokens)
  {
    tokens = Interlocked.Exchange(ref _newTokens, null);
    return tokens != null;
  }

  public bool TryTakeAddress(out string address)
  {
    address = Interlocked.Exchange(ref _address, null);
    return address != null;
  }

  // The worker notices within moments and closes its own pipe, listener and request. Cancelling runs whatever
  // waits on the token, so it is not done on the game's thread either.
  public void Dispose()
  {
    if (_stop)
      return;
    _stop = true;
    _wake.Set();
    ThreadPool.QueueUserWorkItem(_ => _cancel.Cancel());
  }

  private void Run()
  {
    while (!_stop)
    {
      DiscordFailure failure;
      try
      {
        if (_signIn)
          BeginSignIn();
        _tokens.Freshen(_cancel.Token);
        Serve();
        continue;
      }
      catch (Exception error)
      {
        if (_stop)
          return;
        failure = Explain(error);
      }
      Settle(failure);
    }
  }

  private void BeginSignIn()
  {
    _state = (int)ConnectionState.SigningIn;
    _signIn = false;
    _tokens.SignIn(address => Interlocked.Exchange(ref _address, address), _cancel.Token);
    _delay.Reset();
  }

  // One session with a running Discord, until it breaks, the player signs in anew or this stops.
  private void Serve()
  {
    if (State != ConnectionState.Retrying && State != ConnectionState.DiscordClosed)
      _state = (int)ConnectionState.Connecting;
    using IIpcPipe pipe = _dial() ?? throw new DiscordFailure(ConnectionState.DiscordClosed, "Discord is not running.");
    using var rpc = new RpcClient(pipe, _reader.Handle, () => _stop);
    rpc.Handshake(_clientId);
    Authenticate(rpc);
    _servers = Items(rpc.Command("GET_GUILDS"), "guilds", ReadServer);
    _reader.Close(rpc);
    _channels = null;
    // Someone choosing for the first time sees channels at once.
    if (_wantedServer.Length == 0 && _wantedChannel.Length == 0 && _servers.Length != 0)
      _wantedServer = _servers[0].Id;
    string shown = null;
    while (!_stop && !_signIn)
    {
      string channel = _wantedChannel;
      if (channel != shown)
      {
        ShowChannel(rpc, channel);
        shown = channel;
        _delay.Reset();
      }
      string server = _wantedServer;
      if (server.Length != 0 && _channels?.Server != server)
        _channels = new ServerChannels(server, ListChannels(rpc, server));
      _reader.Refresh(rpc);
      rpc.Pump();
    }
  }

  private void Authenticate(RpcClient rpc)
  {
    JToken data;
    try
    {
      data = Authenticate(rpc, _tokens.Tokens);
    }
    catch (RpcError error) when (RefusesToken(error))
    {
      // Changing the password or taking the app's access away ends a token early. A renewed one may still work.
      _tokens.Renew(_cancel.Token);
      try
      {
        data = Authenticate(rpc, _tokens.Tokens);
      }
      catch (RpcError again) when (RefusesToken(again))
      {
        throw new DiscordFailure(ConnectionState.NeedsSignIn, again.Message);
      }
    }
    if ((data as JObject)?["scopes"] is JArray scopes && !Holds(scopes, DiscordApp.MessagesScope))
      throw new DiscordFailure(ConnectionState.NeedsSignIn, "The sign-in does not cover messages.");
    _reader.Identify(MessageReader.Text((data as JObject)?["user"], "id"));
  }

  private static JToken Authenticate(RpcClient rpc, DiscordTokens tokens) =>
    rpc.Command("AUTHENTICATE", new JObject { ["access_token"] = tokens.Access });

  private static bool RefusesToken(RpcError error) => !error.Closed && error.Code >= 4000;

  private static bool Holds(JArray scopes, string wanted)
  {
    foreach (JToken scope in scopes)
      if (scope is JValue { Type: JTokenType.String } name && (string)name == wanted)
        return true;
    return false;
  }

  private void ShowChannel(RpcClient rpc, string channel)
  {
    _reader.Close(rpc);
    _channelName = _serverName = "";
    if (channel.Length == 0)
    {
      _state = (int)ConnectionState.NeedsChannel;
      return;
    }
    if (State != ConnectionState.Retrying)
      _state = (int)ConnectionState.Connecting;
    try
    {
      _reader.Open(rpc, channel);
      _channelName = _reader.Name;
      _serverName = Array.Find(_servers, server => server.Id == _reader.Server)?.Name ?? "";
      // The list of channels opens where the player already is, unless they are looking elsewhere.
      if (_wantedServer.Length == 0)
        _wantedServer = _reader.Server;
      _state = (int)ConnectionState.Live;
    }
    catch (RpcError error) when (!error.Closed && error.Code >= 4000)
    {
      // The session itself is fine, so the player can pick another channel from its lists.
      _log("Discord refused the channel: " + error.Message);
      _reader.Close(rpc);
      _state = (int)ConnectionState.NoAccess;
    }
  }

  // Voice channels last, as Discord has them.
  private NamedItem[] ListChannels(RpcClient rpc, string server)
  {
    try
    {
      JToken data = rpc.Command("GET_CHANNELS", new JObject { ["guild_id"] = server });
      return Items(data, "channels", ReadChannel).OrderBy(channel => channel.Voice).ToArray();
    }
    catch (RpcError error) when (!error.Closed)
    {
      _log("Discord refused the channel list: " + error.Message);
      return Array.Empty<NamedItem>();
    }
  }

  internal static bool IsVoice(JToken type) =>
    type is JValue { Type: JTokenType.Integer } kind && (long)kind is VoiceChannel or StageChannel;

  // Null for a channel without a chat.
  private static NamedItem ReadChannel(JObject item, string id, string name)
  {
    if (item["type"] is not JValue { Type: JTokenType.Integer } type)
      return null;
    return (long)type switch
    {
      TextChannel or NewsChannel => new NamedItem(id, name),
      VoiceChannel or StageChannel => new NamedItem(id, name, voice: true),
      _ => null,
    };
  }

  private static NamedItem ReadServer(JObject item, string id, string name) =>
    new(id, name, ServerIcon.Address(MessageReader.Text(item, "icon_url")));

  private static NamedItem[] Items(JToken data, string list, Func<JObject, string, string, NamedItem> read)
  {
    var found = new List<NamedItem>();
    if ((data as JObject)?[list] is JArray items)
      foreach (JToken item in items)
        if (
          item is JObject entry
          && MessageReader.Text(entry, "id") is var id
          && DiscordApp.IsId(id)
          && read(entry, id, ChatText.Clean(MessageReader.Text(entry, "name"), 100)) is { } made
        )
          found.Add(made);
    return found.ToArray();
  }

  private void Queue(MessageChange change)
  {
    while (_changes.Count >= QueueLimit && _changes.TryDequeue(out _)) { }
    _changes.Enqueue(change);
  }

  private DiscordFailure Explain(Exception error)
  {
    switch (error)
    {
      case DiscordFailure failure:
        return failure;
      case RpcError { Closed: true, Code: RpcError.CloseRateLimited }:
        return new DiscordFailure(ConnectionState.RateLimited, error.Message, 30000);
      case RpcError { Closed: true, Code: RpcError.CloseTokenRevoked }:
        return new DiscordFailure(ConnectionState.NeedsSignIn, error.Message);
      case RpcError { Closed: true, Code: RpcError.CloseInvalidClientId or RpcError.CloseInvalidOrigin }:
      case RpcError { Closed: false, Code: RpcError.InvalidClientId or RpcError.InvalidOrigin }:
        return new DiscordFailure(ConnectionState.BadApp, error.Message);
      case RpcError or IOException:
        return new DiscordFailure(ConnectionState.Retrying, error.Message);
      default:
        // A mistake here must not end the thread and leave a chat that never comes back.
        return new DiscordFailure(ConnectionState.Retrying, error.ToString());
    }
  }

  // Shows what happened, then waits: for the player when only they can help, else a while.
  private void Settle(DiscordFailure failure)
  {
    if (failure.State != State)
      _log(failure.State + ": " + failure.Message);
    // Signing in may have been asked for while this failed.
    if (!_signIn)
      _state = (int)failure.State;
    if (failure.NeedsPlayer)
    {
      while (!_stop && !_signIn)
        _wake.WaitOne();
      return;
    }
    int wait =
      failure.State == ConnectionState.DiscordClosed ? ClosedDiscordMs : Math.Max(failure.RetryAfterMs, _delay.Next());
    // Asking for something new is no reason to hurry a service that asked for time.
    var clock = Stopwatch.StartNew();
    while (!_stop && !_signIn && wait - clock.ElapsedMilliseconds is > 0 and var left)
      _wake.WaitOne((int)left);
  }

  private sealed class ServerChannels
  {
    public readonly string Server;
    public readonly NamedItem[] Items;

    public ServerChannels(string server, NamedItem[] items)
    {
      Server = server;
      Items = items;
    }
  }
}
