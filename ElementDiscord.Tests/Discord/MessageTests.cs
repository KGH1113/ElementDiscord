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
    Media();
    Cards();
    Window();
    Console.WriteLine("PASS  Message text, mentions, edits, deletions and pages");
  }

  private static string E(string key) => ChatLine.EmojiStart + key + ChatLine.EmojiEnd;

  private static string M(string name) => ChatLine.MentionStart + name + ChatLine.MentionEnd;

  private static void Reading()
  {
    JObject message = FakeDiscord.Message(1000000000000000001, "hi <@" + Self + "> **bold** <:wave:123456> <b>x</b>");
    message["mentions"] = new JArray(new JObject { ["id"] = Self, ["username"] = "me" });
    message["nick"] = "Sky";
    ChatLine line = MessageReader.Read(message, Self);
    Check(line.Text == "hi " + M("@me") + " bold " + E("c123456:wave") + " ‹b›x‹/b›", "Text: " + line.Text);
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
    message["content"] = "";
    Check(MessageReader.Read(message, "").Note == ChatNote.Unreadable, "What a person sent never goes missing");
    message["type"] = 7;
    Check(MessageReader.Read(message, "") == null, "Someone joined");
    message["type"] = 0;
    message["attachments"] = new JArray(new JObject { ["filename"] = "notes.txt" });
    Check(Text("") == "[notes.txt]" && Text("see") == "see [notes.txt]", "Files by name");
    message["attachments"] = new JArray();
    message["message_reference"] = new JObject { ["type"] = 1, ["message_id"] = "5" };
    message["content"] = "";
    line = MessageReader.Read(message, "");
    Check(line.Note == ChatNote.Forwarded && line.Text == "", "A forwarded message is one, though its words do not come");
    message["message_reference"] = new JObject { ["type"] = 0, ["message_id"] = "5" };
    Check(Text("sure") == "sure" && MessageReader.Read(message, "").Note == ChatNote.None, "A reply is no forward");
    message["poll"] = new JObject { ["question"] = new JObject { ["text"] = "Which?" } };
    Check(Text("") == "Which?", "A poll");
    message.Remove("poll");
    message["embeds"] = new JArray(new JObject { ["type"] = "rich", ["title"] = "Build", ["description"] = "done" });
    line = MessageReader.Read(message, "");
    Check(line.Text == "" && line.Cards.Single().Words == "Build done", "An app's card");
    message.Remove("embeds");
    Check(Text(new string('x', 1990) + " <@100000000000000001> " + new string('y', 90)).Length <= 2001, "Long text is cut");

    message["author"]["avatar"] = "../../evil?x";
    message["author_color"] = "red";
    line = MessageReader.Read(message, "");
    Check(line.Avatar == "" && line.Color == -1, "Odd fields are dropped");
    Check(MessageReader.Read(JToken.Parse("[1]"), "") == null, "Not a message");
    Check(MessageReader.Read(JToken.Parse("{\"id\":\"5\",\"author\":3,\"content\":{}}"), "") == null, "Wrong types");
  }

  private static void Media()
  {
    JObject message = FakeDiscord.Message(5, "look");
    JObject File(string name, string type, int width, int height, int flags = 0) =>
      new()
      {
        ["id"] = "1",
        ["filename"] = name,
        ["content_type"] = type,
        ["url"] = "https://cdn.discordapp.com/attachments/1/2/" + name + "?ex=a&is=b&hm=c&",
        ["proxy_url"] = "https://media.discordapp.net/attachments/1/2/" + name + "?ex=a&is=b&hm=c&",
        ["width"] = width,
        ["height"] = height,
        ["flags"] = flags,
      };
    ChatMedia[] Read(params JObject[] files)
    {
      message["attachments"] = new JArray(files.Cast<object>().ToArray());
      return MessageReader.Read(message, "").Media;
    }
    ChatMedia[] media = Read(
      File("a.png", "image/png", 1600, 1200),
      File("b.webp", "image/webp", 100, 50, 8),
      File("c.mp4", "video/mp4", 1920, 1080),
      File("SPOILER_d.gif", "image/gif", 200, 200),
      File("e.txt", "text/plain", 0, 0)
    );
    Check(media.Length == 4 && MessageReader.Read(message, "").Text == "look [e.txt]", "Pictures beside files");
    Check(
      media[0].Address == "https://media.discordapp.net/attachments/1/2/a.png?ex=a&is=b&hm=c&format=png&width=400&height=300",
      "As large as it is drawn: " + media[0].Address
    );
    Check(media[1].Spoiler && media[1].Address.EndsWith("hm=c&format=png&width=100&height=50"), "WebP as PNG, a flagged spoiler");
    Check(media[2].Kind == MediaKind.Video && media[2].Address.Contains("format=png"), "A video's still picture");
    Check(media[3].Kind == MediaKind.Animation && media[3].Spoiler && !media[0].Spoiler, "A GIF, a spoiler by its name");
    Check(
      !media[3].Address.Contains("format=") && media[3].Others.Single().Contains("_d.gif?ex=a&is=b&hm=c&format=png"),
      "A GIF as it is, and a still picture of it when it cannot be had"
    );
    media = Read(File("image.png", "image/webp", 800, 600), File("photo.jpg", "image/jpeg", 800, 600));
    Check(media[0].Address.Contains("image.png?ex=a&is=b&hm=c&format=png"), "A pasted picture: WebP inside, whatever its name");
    Check(media[1].Address.Contains("photo.jpg?ex=a&is=b&hm=c&format=jpeg"), "A photo stays small");

    message["attachments"] = new JArray();
    message["content"] = "https://tenor.com/view/cat-gif-1";
    message["embeds"] = new JArray(
      new JObject
      {
        ["type"] = "gifv",
        ["url"] = "https://tenor.com/view/cat-gif-1",
        ["video"] = new JObject { ["url"] = "https://media.tenor.com/1S3s5iesWX0AAAPo/cat.mp4" },
        ["thumbnail"] = new JObject
        {
          ["url"] = "https://media.tenor.com/1S3s5iesWX0AAAAe/cat.png",
          ["proxy_url"] = "https://images-ext-1.discordapp.net/external/x/https/media.tenor.com/1S3s5iesWX0AAAAe/cat.png",
          ["width"] = 498,
          ["height"] = 496,
        },
      }
    );
    ChatLine gif = MessageReader.Read(message, "");
    Check(gif.Text == "" && gif.Media.Single().Address == "https://media.tenor.com/1S3s5iesWX0AAAAM/cat.gif", "A picked GIF moves, without its link");
    Check(gif.Media[0].Others[^1].StartsWith("https://images-ext-1.discordapp.net/"), "And has a still one to fall back on");
    message["content"] = "https://klipy.com/gifs/cat-1";
    message["embeds"] = new JArray(
      new JObject
      {
        ["type"] = "gifv",
        ["video"] = new JObject
        {
          ["url"] = "https://static.klipy.com/ii/a/b/c/x.mp4",
          ["proxy_url"] = "https://images-ext-1.discordapp.net/external/x/https/static.klipy.com/ii/a/b/c/x.mp4",
        },
        ["thumbnail"] = new JObject
        {
          ["url"] = "https://static.klipy.com/ii/a/b/c/y.webp",
          ["proxy_url"] = "https://images-ext-1.discordapp.net/external/y/https/static.klipy.com/ii/a/b/c/y.webp",
          ["width"] = 498,
          ["height"] = 280,
        },
      }
    );
    ChatMedia klipy = MessageReader.Read(message, "").Media.Single();
    Check(
      klipy.Address.EndsWith("/x.mp4") && klipy.Others.Length == 2 && klipy.Others[1].Contains("y.webp?format=png"),
      "Klipy has no GIF: its video, Discord's copy of it, then the still picture"
    );
    message.Remove("embeds");
    foreach (string link in new[] { "https://klipy.com/gifs/cat-1", "https://tenor.com/view/cat-gif-1 ", "https://a.b/c.gif?x=1" })
    {
      message["content"] = link;
      Check(MessageReader.Read(message, "").PictureToCome, link);
    }
    foreach (string other in new[] { "https://youtu.be/x", "see https://a.b/c.gif", "tenor.com", "https://nottenor.com/x" })
    {
      message["content"] = other;
      Check(!MessageReader.Read(message, "").PictureToCome, other);
    }
    message["content"] = "https://tenor.com/view/cat-gif-1";
    message["embeds"] = new JArray(new JObject { ["type"] = "image", ["thumbnail"] = new JObject { ["proxy_url"] = "http://evil/x.png", ["width"] = 5, ["height"] = 5 } });
    gif = MessageReader.Read(message, "");
    Check(gif.Media.Length == 0 && gif.Text.StartsWith("https"), "Only Discord's copies");
    message["embeds"] = new JArray();
    message["content"] = "";
    message["sticker_items"] = new JArray(
      new JObject { ["id"] = "749054660769218631", ["name"] = "Wave", ["format_type"] = 3 },
      new JObject { ["id"] = "749054660769218632", ["name"] = "Hi", ["format_type"] = 1 }
    );
    gif = MessageReader.Read(message, "");
    Check(gif.Text == "[Wave]" && gif.Media.Single().Name == "Hi", "Stickers");
  }

  private static void Cards()
  {
    JObject message = FakeDiscord.Message(6, "");
    JObject Picture(string name) =>
      new() { ["proxy_url"] = "https://images-ext-1.discordapp.net/external/x/https/a.b/" + name, ["width"] = 100, ["height"] = 50 };
    message["embeds"] = new JArray(
      new JObject
      {
        ["type"] = "rich",
        ["color"] = 0xDD5F53,
        ["title"] = "Member **left**",
        ["description"] = "## Log\n\n\n**sky** left <#400000000000000002>\n[page](https://a.b/c) <#5000000000>",
        ["author"] = new JObject { ["name"] = "sky", ["proxy_icon_url"] = "https://images-ext-1.discordapp.net/external/x/i.webp" },
        ["footer"] = new JObject { ["text"] = "ID: 1" },
        ["timestamp"] = "2026-12-22T11:35:00.000Z",
        ["fields"] = new JArray(new JObject { ["name"] = "When", ["value"] = "now", ["inline"] = true }, 5),
        ["thumbnail"] = Picture("t.png"),
        ["image"] = Picture("i.png"),
      },
      new JObject { ["type"] = "rich", ["description"] = "second", ["color"] = 0xFFFFFF, ["thumbnail"] = Picture("t.png") },
      new JObject { ["type"] = "video", ["title"] = "Clip", ["provider"] = new JObject { ["name"] = "YouTube" }, ["thumbnail"] = Picture("v.jpg") },
      new JObject { ["type"] = "image", ["thumbnail"] = Picture("bare.png") }
    );
    var channels = new System.Collections.Generic.Dictionary<string, string> { ["400000000000000002"] = "dorm" };
    ChatLine line = MessageReader.Read(message, "", channels);
    Check(line.Cards.Length == 3 && line.Media.Length == 1 && line.Text == "", "Cards, and a bare picture beside them");
    ChatCard card = line.Cards[0];
    Check(card.Color == 0xDD5F53 && card.Title == "Member left" && card.Author == "sky" && card.Foot == "ID: 1", "Its parts");
    Check(card.Text == "Log\n\nsky left " + M("#dorm") + "\npage " + M("#channel"), "Lines, a channel by name, a link by its label: " + card.Text);
    Check(card.AuthorIcon.Contains("format=png") && card.FootIcon == "" && card.Time.ToUniversalTime().Hour == 11, "Icon and time");
    Check(card.Fields.Single().Value == "now" && card.Image != null && card.Thumbnail != null, "Fields and pictures");
    Check(line.Cards[1].Color == -1 && line.Cards[1].Image == null && line.Cards[1].Thumbnail != null, "A small picture stays small");
    Check(line.Cards[2].Author == "YouTube" && line.Cards[2].Image.Kind == MediaKind.Video && line.Cards[2].Thumbnail == null, "A video's card");
    Check(ChatCard.Same(line.Cards, MessageReader.Read(message, "", channels).Cards), "Read again, the same");
    message["embeds"][0]["title"] = "Other";
    Check(!ChatCard.Same(line.Cards, MessageReader.Read(message, "", channels).Cards), "Changed");
    message["embeds"][0]["footer"] = 7;
    message["embeds"][0]["author"] = new JArray();
    message["embeds"][0]["fields"] = "x";
    message["embeds"][0]["color"] = "red";
    Check(MessageReader.Read(message, "").Cards.Length == 3, "Odd parts are dropped");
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
    window.Apply(MessageChange.Updated("c", new ChatLine { Id = 1, Text = "new", Name = null, Media = null }));
    Check(window.Changed && Shown() == "1new,3t", "Edited");
    Check(window.Lines[0].Name == "n" && window.Lines[0].ArrivedMs == 5 && first.Text == "t", "What was shown is not changed");

    var picture = new ChatMedia { Address = "https://media.discordapp.net/a.png?ex=1", Width = 5, Height = 5 };
    window.Apply(MessageChange.Updated("c", new ChatLine { Id = 1, Text = null, Name = null, Media = new[] { picture } }));
    Check(window.Changed && window.Publish(5)[0].Media.Single() == picture, "A link's picture comes later");
    var again = new ChatMedia { Address = "https://media.discordapp.net/a.png?ex=2", Width = 5, Height = 5 };
    window.Apply(MessageChange.Updated("c", new ChatLine { Id = 1, Text = "new", Name = null, Media = new[] { again } }));
    Check(!window.Changed, "Signed anew, it is the same picture");
    window.Apply(MessageChange.Updated("c", new ChatLine { Id = 1, Text = "new", Name = null, Media = ChatMedia.None }));
    Check(window.Changed && Shown() == "1new,3t", "Taken away");

    window.Apply(MessageChange.Deleted("c", 3));
    window.Apply(MessageChange.Page("c", new[] { Line(1, "new"), Line(3), Line(4) }));
    Check(Shown() == "1new,4t", "A page does not bring back what was deleted");
    window.Apply(MessageChange.Created("c", Line(9)));
    window.Apply(MessageChange.Page("c", new[] { Line(1, "new"), Line(6) }));
    Check(Shown() == "1new,6t,9t", "Deleted while away, and newer than the page");
    window.Apply(MessageChange.Page("c", Array.Empty<ChatLine>()));
    Check(!window.Changed, "An empty page says nothing");

    var link = Line(9000, "https://klipy.com/gifs/cat-1");
    link.PictureToCome = true;
    window.Advance(1000);
    window.Apply(MessageChange.Created("c", link));
    Check(!Shown().Contains("klipy"), "A link waits for its picture");
    window.Apply(MessageChange.Updated("c", new ChatLine { Id = 9000, Text = "", Media = new[] { picture } }));
    Check(window.Changed && window.Publish(5)[^1].Media.Length == 1 && !Shown().Contains("klipy"), "And shows with it");
    link = Line(9001, "https://klipy.com/gifs/cat-2");
    link.PictureToCome = true;
    window.Apply(MessageChange.Created("c", link));
    window.Advance(1000 + MessageWindow.PictureWaitMs - 1);
    Check(!Shown().Contains("cat-2"), "Not yet");
    window.Advance(1000 + MessageWindow.PictureWaitMs);
    Check(window.Changed && Shown().Contains("cat-2"), "Without a picture it is a link after all");
    window.Apply(MessageChange.Deleted("c", 9000));
    window.Apply(MessageChange.Deleted("c", 9001));

    for (ulong id = 10; id < 200; id++)
      window.Apply(MessageChange.Created("c", Line(id)));
    ChatLine[] lines = window.Publish(6);
    Check(lines.Length == MessageWindow.Capacity && lines[^1].Id == 199, "Only the newest");
    window.Apply(MessageChange.Created("c", Line(2)));
    Check(!window.Changed, "Older than all of them");
  }
}
