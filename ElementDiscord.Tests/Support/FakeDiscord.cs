using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using ElementDiscord.Discord.Ipc;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Tests.Support;

// A Discord app on a real Unix socket: greets, checks tokens, lists, subscribes and sends what a test asks for.
internal sealed class FakeDiscord : IDisposable
{
  private readonly Socket _listener;
  private readonly Thread _thread;
  private Socket _client;
  private volatile bool _stop;
  private volatile bool _hangup;

  public readonly string Path;
  public readonly HashSet<string> GoodTokens = new() { "good" };
  public readonly List<string> Subscribed = new();
  public readonly HashSet<string> ForbiddenChannels = new();
  public volatile JArray History = new();
  public volatile bool Voice;
  public bool RefuseApp;
  public volatile bool Mute;
  public volatile int Sessions;
  public volatile int Pongs;

  public FakeDiscord()
  {
    Path = System.IO.Path.Combine("/tmp", "ed-" + Guid.NewGuid().ToString("N").Substring(0, 12));
    _listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    _listener.Bind(new UnixDomainSocketEndPoint(Path));
    _listener.Listen(4);
    _thread = new Thread(Accept) { IsBackground = true };
    _thread.Start();
  }

  public IIpcPipe Dial() => UnixPipe.TryOpen(Path);

  // The serving thread closes its own socket: closing one that another thread reads from spins on macOS.
  public void Hangup() => _hangup = true;

  public void Ping() => Send(IpcFrame.Ping, new JObject { ["n"] = 1 });

  public void Event(string name, string channel, JObject message) =>
    Send(
      IpcFrame.Message,
      new JObject
      {
        ["cmd"] = "DISPATCH",
        ["evt"] = name,
        ["data"] = new JObject { ["channel_id"] = channel, ["message"] = message },
      }
    );

  public static JObject Message(ulong id, string text, string author = "200000000000000001", string name = "sky") =>
    new()
    {
      ["id"] = id.ToString(),
      ["content"] = text,
      ["timestamp"] = "2026-12-22T03:24:05.000000+00:00",
      ["author_color"] = "#3498db",
      ["mentions"] = new JArray(),
      ["author"] = new JObject { ["id"] = author, ["username"] = name, ["avatar"] = "abc123" },
    };

  public void Dispose()
  {
    _stop = true;
    _thread.Join(2000);
    File.Delete(Path);
  }

  private void Accept()
  {
    using (_listener)
      while (!_stop)
      {
        if (!_listener.Poll(10000, SelectMode.SelectRead))
          continue;
        using Socket client = _listener.Accept();
        _client = client;
        _hangup = false;
        Sessions++;
        try
        {
          Serve(client);
        }
        catch (Exception error) when (error is SocketException or IOException)
        {
          // The mod hung up.
        }
      }
  }

  private void Serve(Socket client)
  {
    var codec = new FrameCodec();
    var buffer = new byte[4096];
    lock (Subscribed)
      Subscribed.Clear();
    while (!_stop && !_hangup)
    {
      if (!client.Poll(10000, SelectMode.SelectRead))
        continue;
      int count = client.Receive(buffer);
      if (count == 0)
        return;
      codec.Add(buffer, count);
      while (codec.TryTake(out IpcFrame frame))
        Answer(frame);
    }
  }

  private void Answer(IpcFrame frame)
  {
    if (frame.Kind == IpcFrame.Pong)
      Pongs++;
    if (Mute || frame.Kind == IpcFrame.Pong)
      return;
    if (frame.Kind == IpcFrame.Handshake)
    {
      if (RefuseApp)
        Send(IpcFrame.Close, new JObject { ["code"] = 4000, ["message"] = "Invalid Client ID" });
      else
        Send(IpcFrame.Message, new JObject { ["cmd"] = "DISPATCH", ["evt"] = "READY", ["data"] = new JObject { ["v"] = 1 } });
      return;
    }
    var request = JObject.Parse(frame.Json);
    string command = (string)request["cmd"];
    string channel = (string)request["args"]["channel_id"];
    switch (command)
    {
      case "AUTHENTICATE":
        if (GoodTokens.Contains((string)request["args"]["access_token"]))
          Reply(
            request,
            new JObject
            {
              ["user"] = new JObject { ["id"] = "100000000000000001" },
              ["scopes"] = new JArray("identify", "rpc", "messages.read"),
            }
          );
        else
          Refuse(request, 4009, "Invalid token");
        break;
      case "GET_GUILDS":
        JObject home = Named("300000000000000001", "Home");
        home["icon_url"] = "https://cdn.discordapp.com/icons/300000000000000001/a_0f.webp?size=128";
        Reply(request, new JObject { ["guilds"] = new JArray(home) });
        break;
      case "GET_CHANNELS":
        JObject text = Named("400000000000000001", "general"),
          voice = Named("400000000000000002", "talk"),
          category = Named("400000000000000003", "Category");
        text["type"] = 0;
        voice["type"] = 2;
        category["type"] = 4;
        Reply(request, new JObject { ["channels"] = new JArray(category, voice, text) });
        break;
      case "SUBSCRIBE" when ForbiddenChannels.Contains(channel):
        Refuse(request, 4005, "Invalid channel");
        break;
      case "SUBSCRIBE":
        lock (Subscribed)
          Subscribed.Add(channel + " " + request["evt"]);
        Reply(request, new JObject());
        break;
      case "UNSUBSCRIBE":
        lock (Subscribed)
          Subscribed.Remove(channel + " " + request["evt"]);
        Reply(request, new JObject());
        break;
      case "GET_CHANNEL":
        Reply(request, new JObject { ["id"] = channel, ["guild_id"] = "300000000000000001", ["name"] = "general", ["type"] = Voice ? 2 : 0, ["messages"] = History });
        break;
    }
  }

  private static JObject Named(string id, string name) => new() { ["id"] = id, ["name"] = name };

  private void Reply(JObject request, JObject data) =>
    Send(IpcFrame.Message, new JObject { ["cmd"] = request["cmd"], ["nonce"] = request["nonce"], ["data"] = data });

  private void Refuse(JObject request, int code, string message) =>
    Send(
      IpcFrame.Message,
      new JObject
      {
        ["cmd"] = request["cmd"],
        ["nonce"] = request["nonce"],
        ["evt"] = "ERROR",
        ["data"] = new JObject { ["code"] = code, ["message"] = message },
      }
    );

  private void Send(int kind, JObject message)
  {
    lock (_listener)
      _client.Send(FrameCodec.Encode(new IpcFrame(kind, message.ToString(Newtonsoft.Json.Formatting.None))));
  }
}
