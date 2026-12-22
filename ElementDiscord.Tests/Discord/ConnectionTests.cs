using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Auth;
using ElementDiscord.Discord.Client;
using ElementDiscord.Discord.Ipc;
using ElementDiscord.Discord.Messages;
using ElementDiscord.Tests.Support;
using Newtonsoft.Json.Linq;
using static ElementDiscord.Tests.Support.Asserts;
using static ElementDiscord.Tests.Support.Waiting;

namespace ElementDiscord.Tests.Discord;

// The connection's worker against a Discord on a real socket.
internal static class ConnectionTests
{
  private const string App = "123456789012345678";
  private const string General = "400000000000000001",
    Other = "400000000000000009";

  public static void Run()
  {
    if (OperatingSystem.IsWindows())
      return;
    ReadsAndReconnects();
    ChecksErrors();
    WaitsForVoice();
    RenewsTokens();
    StopsAtOnce();
    Console.WriteLine("PASS  Subscribe, page, events, ping, reconnect, refusals, renewal and an immediate stop");
  }

  private static DiscordTokens Token(string access, string refresh = "r", int days = 7) =>
    new(access, refresh, DateTime.UtcNow.AddDays(days));

  private static DiscordConnection Connect(
    FakeDiscord discord,
    DiscordTokens tokens,
    string channel,
    ITokenEndpoint endpoint = null
  ) => new(App, tokens, channel, endpoint ?? new FakeEndpoint(), discord.Dial, _ => { });

  private static MessageChange Next(DiscordConnection connection)
  {
    MessageChange change = default;
    Until(() => connection.TryTake(out change), "a message");
    return change;
  }

  private static void ReadsAndReconnects()
  {
    using var discord = new FakeDiscord();
    discord.History = new JArray(FakeDiscord.Message(12, "second"), FakeDiscord.Message(11, "first"));
    using var connection = Connect(discord, Token("good"), General);
    Until(() => connection.State == ConnectionState.Live, "live");
    Check(connection.ChannelName == "general" && connection.Servers.Single().Name == "Home" && connection.ServerName == "Home", "Names");
    lock (discord.Subscribed)
      Check(
        discord.Subscribed.SequenceEqual(
          new[] { "MESSAGE_CREATE", "MESSAGE_UPDATE", "MESSAGE_DELETE" }.Select(name => General + " " + name)
        ),
        "All three events of the channel"
      );
    MessageChange page = Next(connection);
    Check(page.What == MessageChange.Change.Page && page.Lines.Select(l => l.Text).SequenceEqual(new[] { "first", "second" }), "Page");

    discord.Event("MESSAGE_CREATE", Other, FakeDiscord.Message(20, "elsewhere"));
    discord.Event("MESSAGE_CREATE", General, FakeDiscord.Message(21, "hello"));
    discord.Event("MESSAGE_UPDATE", General, FakeDiscord.Message(21, "hello!"));
    discord.Event("MESSAGE_DELETE", General, new JObject { ["id"] = "21" });
    Check(Next(connection) is { What: MessageChange.Change.Created, Line.Text: "hello" }, "Created, of this channel only");
    Check(Next(connection) is { What: MessageChange.Change.Updated, Line.Text: "hello!" }, "Updated");
    Check(Next(connection) is { What: MessageChange.Change.Deleted, Id: 21 }, "Deleted");
    discord.Ping();
    Until(() => discord.Pongs == 1, "a pong");
    // Discord first gave what it held; by now it has fetched what came since.
    discord.History = new JArray(FakeDiscord.Message(13, "third"), FakeDiscord.Message(12, "second"));
    page = Next(connection);
    Check(page.What == MessageChange.Change.Page && page.Lines[^1].Text == "third", "The page is asked for again");

    Until(() => connection.Channels != null, "the channels beside the one being read, without asking");
    Check(connection.Server == "300000000000000001", "Its server");
    Check(
      connection.Channels.Select(c => c.Name + c.Voice).SequenceEqual(new[] { "generalFalse", "talkTrue" }),
      "Channels with a chat, those inside voice channels last"
    );
    Check(
      connection.Servers.Single().Icon == "https://cdn.discordapp.com/icons/300000000000000001/a_0f.png?size=64",
      "A server's picture as PNG"
    );

    discord.Hangup();
    Until(() => connection.State == ConnectionState.Retrying, "noticing the break");
    Until(() => discord.Sessions == 2 && connection.State == ConnectionState.Live, "reconnecting by itself");
    Check(Next(connection).What == MessageChange.Change.Page, "What was missed comes with a new page");
    discord.Event("MESSAGE_CREATE", General, FakeDiscord.Message(30, "back"));
    Check(Next(connection).Line.Text == "back", "Events again");

    connection.Choose(Other);
    Until(() => Next(connection).Channel == Other, "another channel");
    lock (discord.Subscribed)
      Check(discord.Subscribed.Count == 3 && discord.Subscribed.All(name => name.StartsWith(Other)), "The old one is let go");
  }

  private static void WaitsForVoice()
  {
    using var discord = new FakeDiscord { Voice = true };
    using var connection = Connect(discord, Token("good"), General);
    Until(() => connection.State == ConnectionState.Live && connection.UnopenedVoice, "a voice chat nobody opened");
    // Past every timed question, the player opens the chat in Discord.
    System.Threading.Thread.Sleep(6500);
    discord.History = new JArray(FakeDiscord.Message(11, "earlier"));
    Until(() => connection.TryTake(out MessageChange page) && page.Lines is { Length: 1 }, "its past messages", 5000);
    Check(!connection.UnopenedVoice, "Nothing more to open");
  }

  private static void ChecksErrors()
  {
    using var discord = new FakeDiscord();
    discord.ForbiddenChannels.Add(Other);
    using (var connection = Connect(discord, Token("good"), Other))
    {
      Until(() => connection.State == ConnectionState.NoAccess, "a refused channel");
      connection.Choose(General);
      Until(() => connection.State == ConnectionState.Live, "another channel in the same session");
      Check(discord.Sessions == 1, "No reconnect for it");
    }
    discord.RefuseApp = true;
    using (var connection = Connect(discord, Token("good"), General))
    {
      Until(() => connection.State == ConnectionState.BadApp, "a refused app");
      int sessions = discord.Sessions;
      System.Threading.Thread.Sleep(1500);
      Check(discord.Sessions == sessions, "Not asked again and again");
    }
    using (var connection = new DiscordConnection(App, Token("good"), General, new FakeEndpoint(), () => null, _ => { }))
      Until(() => connection.State == ConnectionState.DiscordClosed, "no Discord");
  }

  private static void RenewsTokens()
  {
    using var discord = new FakeDiscord();
    var endpoint = new FakeEndpoint { Renewed = "good" };
    using (var connection = Connect(discord, Token("stale"), General, endpoint))
    {
      Until(() => connection.State == ConnectionState.Live, "a token Discord refused is renewed");
      Check(
        connection.TryTakeTokens(out DiscordTokens tokens) && tokens.Access == "good" && tokens.Refresh == "r",
        "The new one is handed over, with the old refresh token when none came"
      );
    }
    endpoint = new FakeEndpoint();
    using (var connection = Connect(discord, Token("stale"), General, endpoint))
      Until(() => connection.State == ConnectionState.NeedsSignIn, "a renewal refused");
    using (var connection = Connect(discord, Token("good", days: 0), General, endpoint))
      Until(() => connection.State == ConnectionState.NeedsSignIn, "a token that ran out");
  }

  private static void StopsAtOnce()
  {
    using var discord = new FakeDiscord { Mute = true };
    var pipes = new List<Watched>();
    var connection = new DiscordConnection(
      App,
      Token("good"),
      General,
      new FakeEndpoint(),
      () =>
      {
        var pipe = new Watched(discord.Dial());
        pipes.Add(pipe);
        return pipe;
      },
      _ => { }
    );
    Until(() => discord.Sessions == 1, "connected to a Discord that says nothing");
    var clock = Stopwatch.StartNew();
    connection.Dispose();
    Check(clock.ElapsedMilliseconds < 50, "Stopping does not wait: " + clock.ElapsedMilliseconds + " ms");
    Until(() => pipes[0].Closed, "the worker closing its pipe", 500);
  }

  private sealed class Watched : IIpcPipe
  {
    private readonly IIpcPipe _pipe;
    public volatile bool Closed;

    public Watched(IIpcPipe pipe) => _pipe = pipe;

    public int Read(byte[] buffer, int waitMs) => _pipe.Read(buffer, waitMs);

    public void Write(byte[] buffer, int count) => _pipe.Write(buffer, count);

    public void Dispose()
    {
      _pipe.Dispose();
      Closed = true;
    }
  }
}
