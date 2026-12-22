using System;
using System.Collections.Generic;
using System.Linq;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Auth;
using ElementDiscord.Discord.Client;
using ElementDiscord.Discord.Messages;
using ElementDiscord.Session;
using ElementDiscord.Tests.Support;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Session;

internal static class ChatSessionTests
{
  private const string App = "123456789012345678",
    General = "400000000000000001",
    Other = "400000000000000009";

  private sealed class Connection : IDiscordConnection
  {
    public readonly Queue<MessageChange> Changes = new();
    public DiscordTokens Tokens;
    public string Address;
    public string Chosen;
    public int SignIns;
    public bool Disposed;

    public ConnectionState State { get; set; } = ConnectionState.Live;
    public string ChannelName { get; set; } = "";
    public string ServerName => "";
    public bool UnopenedVoice => false;
    public string Server => "";
    public NamedItem[] Servers => Array.Empty<NamedItem>();
    public NamedItem[] Channels => Array.Empty<NamedItem>();

    public void SignIn() => SignIns++;

    public void Browse(string server) { }

    public void Choose(string channel) => Chosen = channel;

    public bool TryTake(out MessageChange change) => Changes.TryDequeue(out change);

    public bool TryTakeTokens(out DiscordTokens tokens)
    {
      (tokens, Tokens) = (Tokens, null);
      return tokens != null;
    }

    public bool TryTakeAddress(out string address)
    {
      (address, Address) = (Address, null);
      return address != null;
    }

    public void Dispose() => Disposed = true;
  }

  private sealed class Replay : IChatReplay
  {
    public ChatLine[] Published = Array.Empty<ChatLine>();
    public bool Available => true;
    public bool Playing { get; set; }
    public bool LimitReached => false;
    public bool Record { get; set; } = true;
    public ChatLine[] Display { get; } = { new ChatLine { Text = "replayed" } };
    public long NowMs => 42;
    public bool Disposed;

    public void Tick(long liveMs) { }

    public void Publish(ChatLine[] lines, long liveMs) => Published = lines;

    public void Expire() { }

    public void Dispose() => Disposed = true;
  }

  public static void Run()
  {
    var preferences = new MemoryPreferences();
    var made = new List<Connection>();
    var opened = new List<string>();
    var replays = new List<Replay>();
    ChatSession Make(bool placed)
    {
      replays.Add(new Replay());
      return new(
        preferences,
        replays[^1],
        placed,
        (_, _, _) =>
        {
          made.Add(new Connection());
          return made[^1];
        },
        opened.Add
      );
    }

    var session = Make(false);
    session.Tick(1000);
    Check(made.Count == 0 && !session.Active, "Signed out: no browser opens by itself");
    Check(!session.SignIn("hello") && session.SignIn(App) && preferences.ClientId == App, "Only an app's ID");
    Connection first = made.Single();
    first.State = ConnectionState.SigningIn;
    first.Address = "https://discord.com/x";
    session.Tick(1016);
    Check(opened.Single() == "https://discord.com/x" && session.Active, "Discord's page opens from the game's thread");
    // The game stands still while the player is in the browser.
    session.Tick(60000);
    Check(!first.Disposed, "Coming back a minute later finds the sign-in going on");
    first.Tokens = new DiscordTokens("a", "r", DateTime.UtcNow.AddDays(7));
    first.State = ConnectionState.NeedsChannel;
    session.Tick(60016);
    Check(DiscordTokens.Load(preferences.Tokens)?.Access == "a" && session.Active, "The sign-in is remembered");

    session.Choose(new NamedItem(General, "general"));
    Check(first.Chosen == General && preferences.Channel == General && preferences.ChannelName == "general", "Channel");
    first.Changes.Enqueue(MessageChange.Created(Other, new ChatLine { Id = 1, Text = "old channel" }));
    first.Changes.Enqueue(MessageChange.Created(General, new ChatLine { Id = 2, Text = "hi" }));
    session.Tick(60032);
    Check(session.Display.Single().Text == "hi" && session.Display[0].ArrivedMs == 60032, "Queued messages, on the tick");

    Check(!session.Record && !preferences.SaveChatInReplays, "Replays keep nothing until asked");
    session.Record = true;
    Check(replays[0].Record && preferences.SaveChatInReplays, "The choice is remembered");
    Check(replays[0].Published == session.Lines, "The replay sees what shows");
    replays[0].Playing = true;
    Check(session.Display[0].Text == "replayed" && session.NowMs == 42 && session.Lines[0].Text == "hi", "A replay takes over");
    replays[0].Playing = false;

    ChatLine[] lines = session.Lines;
    long before = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < 1000; i++)
      session.Tick(60032);
    Check(GC.GetAllocatedBytesForCurrentThread() == before && session.Lines == lines, "A quiet tick allocates nothing");

    for (long now = 60100; now < 67000; now += 100)
      session.Tick(now);
    Check(first.Disposed && session.Lines.Length == 0 && session.Active, "Nothing shows it: closed, still signed in");
    session.PlacementChanged(true);
    session.Tick(67100);
    Check(made.Count == 2, "Placed again: connected again");

    session.Dispose();
    Check(made[1].Disposed && replays[0].Disposed && replays[0].Published.Length == 0 && preferences.Tokens.Length != 0, "The end of a session forgets nothing");
    session.Tick(67200);
    Check(made.Count == 2, "An ended session stays ended");

    session = Make(true);
    session.Tick(100);
    Check(made.Count == 3 && session.ChannelName == "general", "The next launch connects by itself");
    made[2].State = ConnectionState.NeedsSignIn;
    Check(!session.Active && session.SignIn(App) && made[2].SignIns == 1, "Signing in again keeps the connection");
    session.SignOut();
    Check(
      made[2].Disposed && preferences.Tokens == "" && preferences.Channel == "" && preferences.ClientId == App,
      "Signing out keeps only the app"
    );
    Console.WriteLine("PASS  Sign-in, channel, delivery, pausing and what is remembered");
  }
}
