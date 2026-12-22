using System;
using System.Collections.Generic;
using System.Diagnostics;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Ipc;
using ElementDiscord.Discord.Messages;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Client;

// The channel one RPC session reads: subscribes to its messages, fetches what it already holds, and turns
// Discord's events into changes. Worker thread.
internal sealed class ChannelReader
{
  private const string Created = "MESSAGE_CREATE",
    Updated = "MESSAGE_UPDATE",
    Deleted = "MESSAGE_DELETE";
  private static readonly string[] Events = { Created, Updated, Deleted };

  private static readonly int[] AgainMs = { 1500, 6000 };

  // Discord never fetches a voice channel's chat for an app; it has it once the player opens that chat there.
  // Asking costs Discord nothing then, so it goes on until there is something.
  private const int VoiceAgainMs = 3000;

  private readonly Action<MessageChange> _changed;
  private readonly Action<string> _log;
  private bool _voice;

  // The game thread reads it.
  private volatile bool _unopenedVoice;
  private readonly Stopwatch _sinceOpened = new();
  private int _asked;
  private bool _told;
  private string _selfId = "";
  private Dictionary<string, string> _names;

  // Empty while nothing is read.
  public string Channel { get; private set; } = "";
  public string Name { get; private set; } = "";

  // The server the channel is in; empty when Discord did not say.
  public string Server { get; private set; } = "";

  // A voice channel whose past messages come only when the player opens its chat in Discord.
  public bool UnopenedVoice
  {
    get => _unopenedVoice;
    private set => _unopenedVoice = value;
  }

  public ChannelReader(Action<MessageChange> changed, Action<string> log)
  {
    _changed = changed;
    _log = log;
  }

  public void Identify(string selfId) => _selfId = selfId;

  // Listening starts before the page is asked for, so no message falls between the two.
  public void Open(RpcClient rpc, string channel)
  {
    Channel = channel;
    foreach (string name in Events)
      rpc.Command("SUBSCRIBE", Of(channel), name);
    JToken data = rpc.Command("GET_CHANNEL", Of(channel));
    Name = ChatText.Clean(MessageReader.Text(data, "name"), 100);
    Server = MessageReader.Text(data, "guild_id");
    _voice = DiscordConnection.IsVoice((data as JObject)?["type"]);
    _names = Names(rpc, Server);
    Page(data);
    _asked = 0;
    _told = false;
    _sinceOpened.Restart();
  }

  // The names of the server's channels, for messages that mention one. Discord knows them without asking anyone.
  private static Dictionary<string, string> Names(RpcClient rpc, string server)
  {
    var names = new Dictionary<string, string>();
    if (server.Length == 0)
      return names;
    try
    {
      JToken data = rpc.Command("GET_CHANNELS", new JObject { ["guild_id"] = server });
      if ((data as JObject)?["channels"] is JArray channels)
        foreach (JToken channel in channels)
          if (ChatText.Clean(MessageReader.Text(channel, "name"), 100) is { Length: > 0 } name)
            names[MessageReader.Text(channel, "id")] = name;
    }
    catch (RpcError error) when (!error.Closed)
    {
      // A mention then says only that it is a channel.
    }
    return names;
  }

  // Discord answers at once with the messages it happens to hold, however old, and only then fetches the newest
  // for itself. So the page is asked for again once they should have come.
  public void Refresh(RpcClient rpc)
  {
    if (Channel.Length == 0)
      return;
    if (_asked < AgainMs.Length)
    {
      if (_sinceOpened.ElapsedMilliseconds < AgainMs[_asked])
        return;
      if (++_asked == AgainMs.Length)
        _sinceOpened.Restart();
    }
    else if (UnopenedVoice && _sinceOpened.ElapsedMilliseconds >= VoiceAgainMs)
      _sinceOpened.Restart();
    else
      return;
    try
    {
      Page(rpc.Command("GET_CHANNEL", Of(Channel)));
    }
    catch (RpcError error) when (!error.Closed)
    {
      // What has come so far stays, and new messages still come by themselves.
    }
  }

  private void Page(JToken data)
  {
    var given = (data as JObject)?["messages"] as JArray;
    UnopenedVoice = _voice && given is not { Count: > 0 };
    ChatLine[] page = MessageReader.ReadPage(given, _selfId, _names);
    if (page != null)
      _changed(MessageChange.Page(Channel, page));
    // Never what they say or where.
    if (_asked == AgainMs.Length && page is not { Length: > 0 } && !_told)
    {
      _told = true;
      _log("No past messages: Discord gave " + (given?.Count.ToString() ?? "none") + (_voice ? " for a voice channel." : " for a text channel."));
    }
  }

  public void Close(RpcClient rpc)
  {
    string channel = Channel;
    Channel = Name = Server = "";
    UnopenedVoice = false;
    if (channel.Length == 0)
      return;
    foreach (string name in Events)
      try
      {
        rpc.Command("UNSUBSCRIBE", Of(channel), name);
      }
      catch (RpcError error) when (!error.Closed)
      {
        // Opening it may have failed half way. What it still sends is not read.
      }
  }

  public void Handle(string name, JToken data)
  {
    if (Channel.Length == 0 || MessageReader.Text(data, "channel_id") != Channel)
      return;
    JToken message = (data as JObject)?["message"];
    if (name == Created && MessageReader.Read(message, _selfId, _names) is { } line)
      _changed(MessageChange.Created(Channel, line));
    else if (name == Updated && MessageReader.ReadUpdate(message, _selfId, _names) is { } update)
      _changed(MessageChange.Updated(Channel, update));
    else if (name == Deleted && MessageReader.TryId(message, out ulong id))
      _changed(MessageChange.Deleted(Channel, id));
  }

  private static JObject Of(string channel) => new() { ["channel_id"] = channel };
}
