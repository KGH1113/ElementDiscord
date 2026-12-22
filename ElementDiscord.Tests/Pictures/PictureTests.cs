using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Pictures;
using ElementDiscord.Overlay.Pictures;
using ElementDiscord.Tests.Support;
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
    Levels();
    Trouble();
    Gif();
    // Any other GIF against what ffmpeg makes of it, by hand: <gif>:<its frames as raw RGBA>.
    if (Environment.GetEnvironmentVariable("ELEMENT_DISCORD_GIF")?.Split(':') is { Length: 2 } pair)
      Same(File.ReadAllBytes(pair[0]), File.ReadAllBytes(pair[1]));
    Console.WriteLine("PASS  Plain letters, emoji, trusted hosts, smaller levels, what went wrong and GIFs");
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

  // Every level down to a single pixel, each made of the picture: what is clear gives its color to none of them.
  private static void Levels()
  {
    var orange = new Color32(240, 150, 80, 255);
    foreach (var (width, height) in new[] { (80, 80), (400, 300), (5, 3), (1, 7), (1, 1) })
    {
      Color32[][] levels = PixelScale.Smaller(Enumerable.Repeat(orange, width * height).ToArray(), width, height).ToArray();
      int side = Math.Max(width, height);
      Check(levels.Length == (int)Math.Log2(side), width + "x" + height + ": " + levels.Length + " levels");
      for (int i = 0; i < levels.Length; i++)
        Check(
          levels[i].Length == Math.Max(1, width >> (i + 1)) * Math.Max(1, height >> (i + 1)) && levels[i].All(pixel => Is(pixel, orange)),
          width + "x" + height + ", level " + (i + 1)
        );
    }
    Color32[] half = Enumerable.Range(0, 64).Select(i => i % 8 < 4 ? orange : new Color32(0, 0, 0, 0)).ToArray();
    Color32[][] small = PixelScale.Smaller(half, 8, 8).ToArray();
    Check(Is(small[0][0], orange) && small[0][3].a == 0, "Half a picture");
    Check(small[2].Length == 1 && small[2][0].a is 127 or 128 && small[2][0].r == orange.r, "And all of it in one pixel");
  }

  private static bool Is(Color32 a, Color32 b) => (a.r, a.g, a.b, a.a) == (b.r, b.g, b.b, b.a);

  // The log says why a picture stays away: once a reason, and never which one, since its address tells who writes where.
  private static void Trouble()
  {
    var log = new List<string>();
    var answers = new Answers();
    using var pictures = new PictureDownloads(answers, log.Add);
    byte[] Fetch(string name, bool trusted = true)
    {
      string address = (trusted ? "https://media.discordapp.net/" : "https://evil.example/") + name;
      pictures.Request(address);
      string came = null;
      byte[] data = null;
      Waiting.Until(() => pictures.TryTake(out came, out data), name);
      Check(came == address, "Its own answer");
      return data;
    }
    Check(Fetch("good.png")?.Length == 3 && log.Count == 0, "Nothing to say of a good one");
    Check(Fetch("gone.png") == null && log.Single().Contains("404"), "Refused: " + string.Join("|", log));
    Check(Fetch("gone.png") == null && log.Count == 1, "Once a reason");
    Check(Fetch("image.webp") != null && log.Count == 2 && log[1].Contains("image/webp"), "Nothing Unity reads: " + log[^1]);
    Check(Fetch("throws.png") == null && log.Count == 3 && log[2].Contains(nameof(IOException)), "No answer: " + log[^1]);
    Check(Fetch("x.png", trusted: false) == null && log.Count == 4 && answers.Asked == 5, "Never asked");
    Check(!log.Any(line => line.Contains("://") || line.Contains(".png")), "No address: " + string.Join("|", log));
  }

  private sealed class Answers : HttpMessageHandler
  {
    public int Asked;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
      Interlocked.Increment(ref Asked);
      string name = request.RequestUri.AbsolutePath;
      if (name.Contains("throws"))
        throw new HttpRequestException("No", new IOException("No route"));
      var answer = new HttpResponseMessage(name.Contains("gone") ? HttpStatusCode.NotFound : HttpStatusCode.OK)
      {
        Content = new ByteArrayContent(new byte[] { 1, 2, 3 }),
      };
      answer.Content.Headers.ContentType = new MediaTypeHeaderValue(name.EndsWith("webp") ? "image/webp" : "image/png");
      return Task.FromResult(answer);
    }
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
