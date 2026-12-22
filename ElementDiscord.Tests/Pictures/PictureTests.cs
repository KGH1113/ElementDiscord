using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Pictures;
using ElementDiscord.Overlay.Pictures;
using UnityEngine;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Pictures;

internal static class PictureTests
{
  public static void Run()
  {
    Letters();
    Emoji();
    Hosts();
    Gif();
    // Any other GIF against what ffmpeg makes of it, by hand: <gif>:<its frames as raw RGBA>.
    if (Environment.GetEnvironmentVariable("ELEMENT_DISCORD_GIF")?.Split(':') is { Length: 2 } pair)
      Same(File.ReadAllBytes(pair[0]), File.ReadAllBytes(pair[1]));
    Console.WriteLine("PASS  Plain letters, emoji, trusted hosts and GIFs");
  }

  private static void Letters()
  {
    Check(ChatText.Clean("𝐒𝐤𝐲𝐋𝐢𝐧𝐞", 40) == "SkyLine", "Bold letters: " + ChatText.Clean("𝐒𝐤𝐲𝐋𝐢𝐧𝐞", 40));
    Check(ChatText.Clean("𝓐𝔟ℂ𝟙𝟡 ⓙⓊ 🅹🄰 ꜱᴋʏ", 40) == "AbC19 jU JA sky", "Script, circles, boxes: " + ChatText.Clean("𝓐𝔟ℂ𝟙𝟡 ⓙⓊ 🅹🄰 ꜱᴋʏ", 40));
    Check(ChatText.Clean("가힣 日本 été ①♡", 40) == "가힣 日本 été ①♡", "Real letters stay");
    Check(ChatText.Clean("🅰️ 😀", 40) == "🅰️ 😀", "Emoji stay");
  }

  private static string Keys(string text) =>
    string.Join(
      " ",
      ChatEmoji
        .Mark(text)
        .Split(ChatLine.EmojiStart)
        .Skip(1)
        .Select(part => part.Substring(0, part.IndexOf(ChatLine.EmojiEnd)))
    );

  private static void Emoji()
  {
    foreach (
      var (text, keys) in new[]
      {
        ("plain 가나다 123 #1 *a* ©", ""),
        ("😀a🌸", "u1f600 u1f338"),
        ("❤️ ❤", "u2764"),
        ("👨‍💻❤️‍🔥", "u1f468-200d-1f4bb u2764-fe0f-200d-1f525"),
        ("👍🏽🇰🇷🇯🇵", "u1f44d-1f3fd u1f1f0-1f1f7 u1f1ef-1f1f5"),
        ("1️⃣⭐♡★", "u31-20e3 u2b50"),
        ("🏴󠁧󠁢󠁥󠁮󠁧󠁿🏃‍♀️", "u1f3f4-e0067-e0062-e0065-e006e-e0067-e007f u1f3c3-200d-2640-fe0f"),
        ("\uD83D", ""),
      }
    )
      Check(Keys(text) == keys, text + ": " + Keys(text));
    string mixed = "a😀b" + ChatEmoji.Server("123456", "wave") + "👨‍💻";
    Check(ChatEmoji.Unmark(ChatEmoji.Mark(mixed)) == "a😀b:wave:👨‍💻", "And back to words");
    Check(ChatEmoji.Address("c123456:wave") == "https://cdn.discordapp.com/emojis/123456.png?size=64", "A server's own");
    Check(ChatEmoji.Address("x") == null && ChatEmoji.Words("uzz") == "", "No key");
  }

  private static void Hosts()
  {
    foreach (
      string good in new[]
      {
        "https://cdn.discordapp.com/a.png",
        "https://media.discordapp.net/a.png",
        "https://images-ext-2.discordapp.net/a.png",
        "https://media.tenor.com/a.gif",
        ChatEmoji.Address("u1f600"),
      }
    )
      Check(PictureHosts.Trusted(good), good);
    foreach (
      string bad in new[]
      {
        "http://cdn.discordapp.com/a.png",
        "https://evil.example/a.png",
        "https://cdn.discordapp.com.evil.example/a.png",
        "https://images-ext-1.evil.discordapp.net/a.png",
        "https://cdn.discordapp.com@evil.example/a.png",
        "https://cdn.discordapp.com:8443/a.png",
        "file:///etc/passwd",
        "",
      }
    )
      Check(!PictureHosts.Trusted(bad), bad);
  }

  private static byte[] Resource(string name)
  {
    using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    using var copy = new MemoryStream();
    stream.CopyTo(copy);
    return copy.ToArray();
  }

  private static void Gif()
  {
    byte[] data = Resource("test.gif");
    GifFile gif = Same(data, Resource("test.rgba"));
    Check(gif.Ends.SequenceEqual(new[] { 200, 400, 600, 800, 1000 }), "Pace: " + string.Join(",", gif.Ends));
    Check(GifFile.Read(new byte[] { 1, 2 }) == null && GifFile.Read(null) == null, "No GIF");
    // A stranger's file may be cut or broken anywhere: it must end, and never throw.
    var random = new System.Random(5);
    for (int i = 0; i < 400; i++)
    {
      byte[] broken = data.Take(random.Next(14, data.Length)).ToArray();
      for (int j = 0; j < i % 6; j++)
        broken[random.Next(6, broken.Length)] = (byte)random.Next(256);
      GifFile.Read(broken);
    }
  }

  // Frames as ffmpeg gives them, from the top row down. What is clear may have any color.
  private static GifFile Same(byte[] data, byte[] frames)
  {
    GifFile gif = GifFile.Read(data);
    int size = gif.Width * gif.Height;
    Check(frames.Length == size * 4 * gif.Frames.Count, gif.Frames.Count + " frames of " + gif.Width + "x" + gif.Height);
    int wrong = 0;
    for (int frame = 0; frame < gif.Frames.Count; frame++)
    for (int y = 0; y < gif.Height; y++)
    for (int x = 0; x < gif.Width; x++)
    {
      Color32 pixel = gif.Frames[frame][(gif.Height - 1 - y) * gif.Width + x];
      int at = (frame * size + y * gif.Width + x) * 4;
      if (pixel.a != frames[at + 3] || (pixel.a != 0 && (pixel.r, pixel.g, pixel.b) != (frames[at], frames[at + 1], frames[at + 2])))
        wrong++;
    }
    Check(wrong == 0, wrong + " wrong pixels");
    return gif;
  }
}
