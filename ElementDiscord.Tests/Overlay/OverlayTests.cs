using System;
using System.Linq;
using ElementDiscord.Chat;
using ElementDiscord.Overlay.Pictures;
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
    Tiles();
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
    bool[] starts = shown.Rows.TakeLast(5).Select(row => row.Starts).ToArray();
    Check(starts.SequenceEqual(new[] { true, false, true, true, true }), "A name again after another person or seven minutes");
    Check(feed.Read(lines, 0, 10, 0).Equals(shown), "Nothing new, nothing done");
    shown = feed.Read(lines, 0, 4, 0);
    Check(shown.Rows[^4].Starts && shown.Rows[^4].Line == lines[1], "The top row shown has its name");

    var timed = new[] { Line("a", 0, 100), Line("b", 0, 900) };
    Check(feed.Read(timed, 1000, 10, 500).Count == 1 && feed.Read(timed, 1500, 10, 500).Count == 0, "Old ones hide");
  }

  private static void Words()
  {
    var line = Line("a", 5);
    line.Text = "hi " + ChatLine.MentionStart + "@me" + ChatLine.MentionEnd + " <b>";
    Check(ChatWords.Message(line, true, Color.white, Color.white, true, true, 0) == "hi <color=#FFFFFFFF>@me</color> ‹b›", "Only our tags");
    Check(ChatWords.Time(line.Sent, true) == "오후 12:05" && ChatWords.Time(line.Sent, false) == "12:05 PM", "Noon");
    Check(ChatWords.Time(line.Sent.AddHours(-12), false) == "12:05 AM", "Midnight");
    string Said(string text, ChatNote note = ChatNote.None, ChatMedia[] media = null, bool shown = true) =>
      ChatWords.Message(
        new ChatLine { Text = text, Note = note, Media = media ?? ChatMedia.None },
        false,
        Color.white,
        Color.white,
        shown,
        true,
        0
      );
    Check(Said("", ChatNote.Forwarded) == "<color=#FFFFFFFF>Forwarded message</color>", "A forward says so");
    var one = new[] { new ChatMedia { Width = 10, Height = 10 } };
    Check(Said("", media: one) == "" && Said("", media: one, shown: false).Contains("Picture"), "A picture that is not shown is named");
    Check(Said("a" + ChatEmoji.Server("5", "ok") + ChatEmoji.Mark("😀")) == "a:ok:😀", "Emoji without a picture are words");
    var card = new ChatCard { Title = "T", Text = "a\nb", Foot = "f", Time = new DateTime(2020, 1, 2, 20, 35, 0) };
    Check(ChatWords.Card(card.Text, Color.white, 0) == "a\nb", "A card keeps its lines");
    Check(ChatWords.CardFoot(card, true, Color.white, 0) == "f · 2020-01-02 오후 8:35", "Its foot and time");
    line = new ChatLine { Cards = new[] { card } };
    Check(ChatWords.Message(line, true, Color.white, Color.white, true, false, 0) == "T a b", "In one line where cards do not show");
    Check(ChatRowStyle.Letter("🌸 sky") == "S" && ChatRowStyle.Letter("sky") == "S" && ChatRowStyle.Letter("") == "", "Letter");
  }

  private static void Tiles()
  {
    var line = Line("a", 0);
    line.Media = Enumerable.Range(0, 6).Select(_ => new ChatMedia { Width = 800, Height = 400 }).ToArray();
    MediaTile[] tiles = MediaTile.Of(line);
    Check(tiles.Length == 4 && tiles[3].More == 2 && tiles[0].More == 0, "Four at most, and how many more");
    Vector2 side = ChatMeasures.Tile(tiles[0], 300, 160, 18);
    Check(side.x == side.y && side.x * 4 <= 300, "Several are squares that fit");
    line.Media = new[] { line.Media[0] };
    Vector2 one = ChatMeasures.Tile(MediaTile.Of(line)[0], 300, 160, 18);
    Check(one == new Vector2(300, 150), "One keeps its shape: " + one);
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
    Check(poll.Read(settings, true, false).Count == ChatSamples.For(false).Length, "A preview does");
    ChatPresets.Thumbnail(settings);
    Check(poll.Read(settings, true, true).Count == 2, "A look's small preview");
    Check(ChatSamples.For(true).Length == 10 && ChatSamples.For(false).Length == 10, "Enough to fill it");
  }

  private static void Looks()
  {
    var settings = new ChatSettings { Width = 700, FontSize = 30 };
    ChatPresets.Apply(settings, ChatPresets.LightLook);
    Check(settings.Look == ChatPresets.LightLook && settings.Width == 700 && settings.FontSize == 30, "A look keeps sizes");
    Check(ChatRowStyle.CardFill(settings) is { a: 1, r: > .8f }, "A light card on a light panel");
    ChatPresets.Apply(settings, ChatPresets.ClearLook);
    Check(ChatRowStyle.CardFill(settings) is { a: 1, r: < .3f }, "Without a panel a card still hides the game");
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
