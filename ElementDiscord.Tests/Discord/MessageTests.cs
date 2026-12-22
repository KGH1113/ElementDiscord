using System;
using System.Linq;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Messages;
using ElementDiscord.Tests.Support;
using Newtonsoft.Json.Linq;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Discord;

internal static class MessageTests
{
  private const string Self = "100000000000000001";

  public static void Run()
  {
    Reading();
    Window();
    Console.WriteLine("PASS  Message text, mentions, edits, deletions and pages");
  }

  private static string M(string name) => ChatLine.MentionStart + name + ChatLine.MentionEnd;

  private static void Reading()
  {
    JObject message = FakeDiscord.Message(1000000000000000001, "hi <@" + Self + "> **bold** <:wave:123456> <b>x</b>");
    message["mentions"] = new JArray(new JObject { ["id"] = Self, ["username"] = "me" });
    message["nick"] = "Sky";
    ChatLine line = MessageReader.Read(message, Self);
    Check(line.Text == "hi " + M("@me") + " bold :wave: ‹b›x‹/b›", "Text: " + line.Text);
    Check(line.Mentioned && line.Name == "Sky" && line.Color == 0x3498DB && line.Avatar == "abc123", "Author");

    string Text(string content)
    {
      message["content"] = content;
      return MessageReader.Read(message, "")?.Text;
    }
    Check(Text("a ||secret|| b") == "a ■■■■■■ b", "Spoilers stay covered");
    Check(Text("snake_case https://a.b/x__y__z 2*3") == "snake_case https://a.b/x__y__z 2*3".Replace("2*3", "23"), "Links keep their marks");
    Check(Text("\uE000fake\uE001") == "fake", "Nobody can write a mention's mark");
    Check(Text("2026-12-22T03:24:05Z") == "2026-12-22T03:24:05Z", "A date stays as written");
    Check(Text("") == null, "Nothing to show");
    message["attachments"] = new JArray(new JObject { ["filename"] = "cat.png" });
    Check(Text("") == "[cat.png]" && Text("see") == "see [cat.png]", "Attachments by name");
    Check(Text(new string('x', 590) + " <@100000000000000001> " + new string('y', 90)).Length <= 601, "Long text is cut");

    message["author"]["avatar"] = "../../evil?x";
    message["author_color"] = "red";
    line = MessageReader.Read(message, "");
    Check(line.Avatar == "" && line.Color == -1, "Odd fields are dropped");
    Check(MessageReader.Read(JToken.Parse("[1]"), "") == null, "Not a message");
    Check(MessageReader.Read(JToken.Parse("{\"id\":\"5\",\"author\":3,\"content\":{}}"), "") == null, "Wrong types");
  }

  private static ChatLine Line(ulong id, string text = "t") =>
    new() { Id = id, Text = text, Name = "n", AuthorId = "1" };

  private static void Window()
  {
    var window = new MessageWindow();
    string Shown() => string.Join(",", window.Publish(5).Select(line => line.Id + line.Text));
    window.Apply(MessageChange.Created("c", Line(3)));
    window.Apply(MessageChange.Created("c", Line(1)));
    window.Apply(MessageChange.Created("c", Line(3)));
    Check(Shown() == "1t,3t", "In order, once each");
    ChatLine first = window.Lines[0];
    Check(first.ArrivedMs == 5, "Stamped");

    window.Apply(MessageChange.Updated("c", Line(1)));
    Check(!window.Changed, "A link's preview changes nothing");
    window.Apply(MessageChange.Updated("c", new ChatLine { Id = 1, Text = "new", Name = null }));
    Check(window.Changed && Shown() == "1new,3t", "Edited");
    Check(window.Lines[0].Name == "n" && window.Lines[0].ArrivedMs == 5 && first.Text == "t", "What was shown is not changed");

    window.Apply(MessageChange.Deleted("c", 3));
    window.Apply(MessageChange.Page("c", new[] { Line(1, "new"), Line(3), Line(4) }));
    Check(Shown() == "1new,4t", "A page does not bring back what was deleted");
    window.Apply(MessageChange.Created("c", Line(9)));
    window.Apply(MessageChange.Page("c", new[] { Line(1, "new"), Line(6) }));
    Check(Shown() == "1new,6t,9t", "Deleted while away, and newer than the page");
    window.Apply(MessageChange.Page("c", Array.Empty<ChatLine>()));
    Check(!window.Changed, "An empty page says nothing");

    for (ulong id = 10; id < 200; id++)
      window.Apply(MessageChange.Created("c", Line(id)));
    ChatLine[] lines = window.Publish(6);
    Check(lines.Length == MessageWindow.Capacity && lines[^1].Id == 199, "Only the newest");
    window.Apply(MessageChange.Created("c", Line(2)));
    Check(!window.Changed, "Older than all of them");
  }
}
