using System;
using System.Linq;
using ElementDiscord.Chat;
using ElementDiscord.Overlay.Avatars;
using ElementDiscord.Overlay.Body;
using ElementDiscord.Overlay.Feed;
using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Settings;
using UnityEngine;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Overlay;

internal static class OverlayTests
{
  public static void Run()
  {
    Grouping();
    Words();
    Round();
    Previews();
    Looks();
    Console.WriteLine("PASS  Groups, hiding, words, pictures, previews and looks");
  }

  private static ChatLine Line(string author, int minute, long arrived = 0) =>
    new()
    {
      AuthorId = author,
      Name = author,
      Text = "t",
      Sent = new DateTime(2026, 1, 1, 12, minute, 0),
      ArrivedMs = arrived,
    };

  private static void Grouping()
  {
    var feed = new ChatFeed();
    var lines = new[] { Line("a", 0), Line("a", 1), Line("a", 9), Line("b", 9), Line("a", 9) };
    ChatShown shown = feed.Read(lines, 0, 10, 0);
    bool[] starts = shown.Rows.Skip(5).Select(row => row.Starts).ToArray();
    Check(starts.SequenceEqual(new[] { true, false, true, true, true }), "A name again after another person or seven minutes");
    Check(feed.Read(lines, 0, 10, 0).Equals(shown), "Nothing new, nothing done");
    shown = feed.Read(lines, 0, 4, 0);
    Check(shown.Rows[6].Starts && shown.Rows[6].Line == lines[1], "The top row shown has its name");

    var timed = new[] { Line("a", 0, 100), Line("b", 0, 900) };
    Check(feed.Read(timed, 1000, 10, 500).Count == 1 && feed.Read(timed, 1500, 10, 500).Count == 0, "Old ones hide");
  }

  private static void Words()
  {
    var line = Line("a", 5);
    line.Text = "hi " + ChatLine.MentionStart + "@me" + ChatLine.MentionEnd + " <b>";
    Check(ChatWords.Message(line, Color.white) == "hi <color=#FFFFFFFF>@me</color> ‹b›", "Only our tags");
    Check(ChatWords.Time(line.Sent, true) == "오후 12:05" && ChatWords.Time(line.Sent, false) == "12:05 PM", "Noon");
    Check(ChatWords.Time(line.Sent.AddHours(-12), false) == "12:05 AM", "Midnight");
    Check(ChatRowStyle.Letter("sky") == "S" && ChatRowStyle.Letter("") == "", "Letter");
  }

  private static void Round()
  {
    var pixels = Enumerable.Repeat(new Color32(9, 9, 9, 255), 64 * 64).ToArray();
    RoundPicture.Cut(pixels, 64, 64);
    Check(pixels[0].a == 0 && pixels[32 * 64 + 32].a == 255, "Corners go, the middle stays");
    Check(pixels.Any(pixel => pixel.a is > 0 and < 255), "A smooth edge");
  }

  private static void Previews()
  {
    var settings = new ChatSettings();
    var poll = new ChatPoll(new ChatStage());
    Check(poll.Read(settings, false, false).Count == 0, "The game never shows a sample");
    Check(poll.Read(settings, true, false).Count == settings.Rows, "A preview does");
    ChatPresets.Thumbnail(settings);
    Check(poll.Read(settings, true, true).Count == 2, "A look's small preview");
    Check(ChatSamples.For(true).Length == ChatLine.Capacity && ChatSamples.For(false).Length == ChatLine.Capacity, "Enough to fill it");
  }

  private static void Looks()
  {
    var settings = new ChatSettings { Width = 700, FontSize = 30 };
    ChatPresets.Apply(settings, ChatPresets.LightLook);
    Check(settings.Look == ChatPresets.LightLook && settings.Width == 700 && settings.FontSize == 30, "A look keeps sizes");
    ChatPresets.Apply(settings, ChatPresets.ClearLook);
    Check(!settings.ShowPanel && settings.Outline > 0, "Text only has an edge");
    // The defaults are the Dark look, to the rounding of a color.
    var fresh = new ChatSettings();
    ChatPresets.Apply(settings, ChatPresets.DarkLook);
    foreach (
      (Color a, Color b) in new[]
      {
        (settings.PanelColor, fresh.PanelColor),
        (settings.TextColor, fresh.TextColor),
        (settings.NameColor, fresh.NameColor),
        (settings.TimeColor, fresh.TimeColor),
        (settings.MentionColor, fresh.MentionColor),
      }
    )
      Check(Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < .01f, "Defaults are Dark");
    ChatPresets.Reset(settings);
    Check(settings.Width == fresh.Width && settings.ShowPanel, "Reset");
  }
}
