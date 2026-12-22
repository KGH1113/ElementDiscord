using System;
using System.Linq;
using ElementDiscord.Chat;
using ElementDiscord.Replay;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Replay;

internal static class ReplayTests
{
  // Plays each event back as it is recorded.
  private sealed class Recorded : IReplayRun
  {
    public readonly ReplayPlayer Player = new();
    public int Events;
    public bool IsRecording => true;

    public bool AddEvent(object value)
    {
      Events++;
      if (value is ReplayDelta delta)
        Player.Apply(delta, 0);
      return true;
    }
  }

  private static ChatLine Line(ulong id, string text = null) =>
    new() { Id = id, Text = text ?? "m" + id, Name = "n", AuthorId = "200000000000000001" };

  private static string Texts(ChatLine[] lines) => string.Join(",", lines.Select(line => line.Text));

  public static void Run()
  {
    var run = new Recorded();
    var recorder = new ReplayRecorder(run, () => false, new ReplayWarning(_ => { }));
    ChatLine[] old = Enumerable.Range(1, 14).Select(i => Line((ulong)i)).ToArray();
    recorder.Publish(old, 0);
    Check(!recorder.Enabled && run.Events == 0 && recorder.StartRun() == null, "Off, nothing is kept");

    recorder.Enabled = true;
    ChatLine[] next = old.Append(Line(20)).ToArray();
    recorder.Publish(next, 0);
    Check(Texts(run.Player.Display) == "m20", "Only what came after turning it on");
    // Deleting a message lets older ones back into the ten an element shows, and an edit makes a new line.
    next = next.Where(line => line.Id is not (12 or 13)).ToArray();
    next[^2] = Line(14, "edited");
    recorder.Publish(next, 0);
    Check(Texts(run.Player.Display) == "m20" && Texts(new ReplayPlayer().Display) == "", "An older one never slips in");

    next = next.Concat(new[] { Line(21), Line(22) }).ToArray();
    recorder.Publish(next, 0);
    next[^2] = Line(21, "edited");
    recorder.Publish(next, 0);
    Check(Texts(run.Player.Display) == "m20,edited,m22", "An edit keeps its place");
    recorder.Publish(next = next.Concat(Enumerable.Range(30, 40).Select(i => Line((ulong)i))).ToArray(), 0);
    Check(Texts(run.Player.Display) == Texts(next.TakeLast(ChatLine.Capacity).ToArray()), "As many as an element shows");

    ChatLine sent = Line(160, "a" + ChatEmoji.Server("123456789", "wave") + ChatEmoji.Mark("😀"));
    sent.Media = new[] { new ChatMedia { Address = "https://media.discordapp.net/attachments/1/2/cat.png", Name = "cat.png" } };
    ChatLine passed = Line(161, "");
    passed.Note = ChatNote.Forwarded;
    recorder.Publish(next = next.Concat(new[] { sent, passed }).ToArray(), 0);
    ChatLine[] kept = run.Player.Display;
    Check(kept[^2].Text == "a:wave:" + ChatEmoji.Mark("😀") + " [cat.png]" && kept[^2].Media.Length == 0, "Pictures by name");
    Check(kept[^1].Note == ChatNote.Forwarded, "A forwarded message is still one");

    recorder.Enabled = false;
    Check(run.Player.Display.Length == 0, "Turning it off ends the recorded chat");
    Untrusted();
    Console.WriteLine("PASS  Opting in, edits, deletions and what a stranger's replay may hold");
  }

  private static void Untrusted()
  {
    var player = new ReplayPlayer();
    string mention = ChatLine.MentionStart + "@me" + ChatLine.MentionEnd;
    player.Show(
      new ReplayPage
      {
        Lines = new[]
        {
          new ReplayLine { Name = "<b>", Text = "hi " + mention, Tint = 99, Color = -7, SentMs = long.MaxValue },
          null,
          new ReplayLine { Text = "a" + ChatLine.MentionStart + "<size=900>", Tint = -3, SentMs = long.MinValue, AgeMs = -5 },
        },
      },
      100
    );
    ChatLine[] lines = player.Display;
    Check(lines.Length == 2 && lines[0].Name == "‹b›" && lines[0].Text == "hi " + mention, "Mentions stay, tags do not");
    Check(lines[0].Tint == 5 && lines[0].Color == -1 && lines[1].Tint == 0 && lines[1].ArrivedMs == 100, "Numbers in range");
    Check(lines[1].Text == "a" + ChatLine.MentionStart + "‹size=900›" + ChatLine.MentionEnd, "No mention left open");
  }
}
