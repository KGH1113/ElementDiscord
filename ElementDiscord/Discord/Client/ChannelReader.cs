using System;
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

  private readonly Action<MessageChange> _changed;
  private readonly Stopwatch _sinceOpened = new();
  private int _asked;
  private string _selfId = "";

  // Empty while nothing is read.
  public string Channel { get; private set; } = "";
  public string Name { get; private set; } = "";

  // The server the channel is in; empty when Discord did not say.
  public string Server { get; private set; } = "";

  public ChannelReader(Action<MessageChange> changed) => _changed = changed;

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
    Page(data);
    _asked = 0;
    _sinceOpened.Restart();
  }

  // Discord answers at once with the messages it happens to hold, however old, and only then fetches the newest
  // for itself. So the page is asked for again once they should have come.
  public void Refresh(RpcClient rpc)
  {
    if (Channel.Length == 0 || _asked == AgainMs.Length || _sinceOpened.ElapsedMilliseconds < AgainMs[_asked])
      return;
    _asked++;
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
    if (MessageReader.ReadPage((data as JObject)?["messages"], _selfId) is { } page)
      _changed(MessageChange.Page(Channel, page));
  }

  public void Close(RpcClient rpc)
  {
    string channel = Channel;
    Channel = Name = Server = "";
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
    if (name == Created && MessageReader.Read(message, _selfId) is { } line)
      _changed(MessageChange.Created(Channel, line));
    else if (name == Updated && MessageReader.ReadUpdate(message, _selfId) is { } update)
      _changed(MessageChange.Updated(Channel, update));
    else if (name == Deleted && MessageReader.TryId(message, out ulong id))
      _changed(MessageChange.Deleted(Channel, id));
  }

  private static JObject Of(string channel) => new() { ["channel_id"] = channel };
}
