using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using ElementDiscord.Chat;
using Newtonsoft.Json.Linq;

namespace ElementDiscord.Discord.Messages;

// The pictures of a message: what people attached, the stickers they sent, and what Discord shows for a link.
// Addresses ask Discord's servers for no more than an overlay draws. Worker thread.
internal static class MediaReader
{
  // As large as Discord draws one itself.
  private const int MostWide = 400,
    MostTall = 300;
  private const int Most = 10,
    StickerSide = 160;

  // Bits of an attachment's flags, of which Discord documents only some.
  private const int SpoilerFlag = 8;

  private static readonly Regex PictureLink = new(
    @"^\s*https?://(([a-z0-9-]+\.)*(tenor\.com|klipy\.com|giphy\.com)/\S+|\S+\.(gif|png|jpe?g|webp|avif)(\?\S*)?)\s*$",
    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
    TimeSpan.FromMilliseconds(50)
  );

  // Null when the object says nothing about them.
  public static ChatMedia[] Read(JObject message)
  {
    if (message["attachments"] is not JArray && message["embeds"] is not JArray && message["sticker_items"] is not JArray)
      return null;
    var media = new List<ChatMedia>();
    Each(message["attachments"], item => media.Add(Attachment(item)));
    Each(message["sticker_items"], item => media.Add(Sticker(item)));
    Each(
      message["embeds"],
      item =>
      {
        if (!CardReader.IsCard(item))
          media.Add(Embed(item));
      }
    );
    media.RemoveAll(item => item == null);
    if (media.Count > Most)
      media.RemoveRange(Most, media.Count - Most);
    return media.Count == 0 ? ChatMedia.None : media.ToArray();
  }

  // Null for a file that is no picture.
  public static ChatMedia Attachment(JObject item)
  {
    string name = MessageReader.Text(item, "filename");
    string type = MessageReader.Text(item, "content_type");
    string extension = Extension(name);
    bool video = type.StartsWith("video/", StringComparison.Ordinal) || extension is "mp4" or "mov" or "webm";
    bool picture =
      type.StartsWith("image/", StringComparison.Ordinal)
      || extension is "png" or "jpg" or "jpeg" or "gif" or "webp" or "avif";
    if (!video && !picture)
      return null;
    ChatMedia media = Make(
      item,
      video ? MediaKind.Video
        : extension == "gif" ? MediaKind.Animation
        : MediaKind.Picture
    );
    if (media == null)
      return null;
    media.Name = ChatText.Clean(name, 60);
    media.Spoiler =
      name.StartsWith("SPOILER_", StringComparison.Ordinal)
      || (Number(item, "flags") & SpoilerFlag) != 0
      || item["spoiler"] is JValue { Type: JTokenType.Boolean } covered && (bool)covered;
    return media;
  }

  // Null for the kind that is a drawing program rather than a picture; its name shows instead.
  public static ChatMedia Sticker(JObject item)
  {
    string id = MessageReader.Text(item, "id");
    int format = Number(item, "format_type");
    if (!ulong.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out _) || format is not (1 or 2 or 4))
      return null;
    return new ChatMedia
    {
      Kind = format == 4 ? MediaKind.Animation : MediaKind.Picture,
      Address = "https://media.discordapp.net/stickers/" + id + (format == 4 ? ".gif" : ".png") + "?size=160",
      Width = StickerSide,
      Height = StickerSide,
      Name = ChatText.Clean(MessageReader.Text(item, "name"), 60),
    };
  }

  public static ChatMedia Embed(JObject item)
  {
    string type = MessageReader.Text(item, "type");
    JObject picture = (item["image"] ?? new JObject()) as JObject;
    if (picture == null || MessageReader.Text(picture, "proxy_url").Length == 0)
      picture = item["thumbnail"] as JObject;
    if (picture == null && type != "gifv")
      return null;
    if (type == "gifv")
      return Moving(item, picture);
    ChatMedia media = Make(
      picture,
      type == "video" ? MediaKind.Video
        : PathExtension(MessageReader.Text(picture, "proxy_url")) == "gif" ? MediaKind.Animation
        : MediaKind.Picture
    );
    if (media == null)
      return null;
    media.Name = ChatText.Clean(MessageReader.Text(item, "title"), 60);
    return media;
  }

  // A card's own picture, and the small one beside its words. A page's or a video's picture is its own.
  public static void CardPictures(JObject embed, out ChatMedia image, out ChatMedia thumbnail)
  {
    image = Embed(embed);
    thumbnail = null;
    string type = MessageReader.Text(embed, "type");
    if (image == null || type == "video" || MessageReader.Text(embed["image"], "proxy_url").Length != 0)
    {
      if (type != "video")
        thumbnail = Make(embed["thumbnail"] as JObject, MediaKind.Picture);
      return;
    }
    (image, thumbnail) = (null, image);
  }

  // A small round one; empty for none.
  public static string Icon(string address) =>
    address.StartsWith("https://", StringComparison.Ordinal) ? Sized(address, 64, 64, MediaKind.Picture) : "";

  // A GIF from a site that keeps them. It comes as a short video and a still picture, hardly ever as a GIF.
  private static ChatMedia Moving(JObject item, JObject picture)
  {
    var video = item["video"] as JObject;
    ChatMedia media = Make(picture, MediaKind.Animation) ?? Make(video, MediaKind.Animation);
    if (media == null)
      return null;
    var addresses = new List<string>();
    void Add(string address)
    {
      if (!string.IsNullOrEmpty(address) && address.StartsWith("https://", StringComparison.Ordinal) && !addresses.Contains(address))
        addresses.Add(address);
    }
    Add(Tenor(item));
    Add(MessageReader.Text(video, "url"));
    Add(MessageReader.Text(video, "proxy_url"));
    if (Make(picture, MediaKind.Picture) is { } still)
    {
      // It may move after all.
      if (PathExtension(still.Address) == "gif")
        Add(media.Address);
      Add(still.Address);
    }
    media.Address = addresses[0];
    media.Others = addresses.GetRange(1, addresses.Count - 1).ToArray();
    media.Name = ChatText.Clean(MessageReader.Text(item, "title"), 60);
    return media;
  }

  // A message that is nothing but a link Discord will soon show as such a picture.
  public static bool PictureToCome(string content) => PictureLink.IsMatch(content);

  // A link that is nothing but its picture, which Discord shows without the link.
  public static bool IsOnlyPicture(JObject embed) => MessageReader.Text(embed, "type") is "image" or "gifv";

  private static ChatMedia Make(JObject item, MediaKind kind)
  {
    if (item == null)
      return null;
    int width = Number(item, "width"),
      height = Number(item, "height");
    string address = MessageReader.Text(item, "proxy_url");
    if (width <= 0 || height <= 0 || !address.StartsWith("https://", StringComparison.Ordinal))
      return null;
    return new ChatMedia
    {
      Kind = kind,
      Address = Sized(address, width, height, kind),
      // A GIF too large to fetch still has a picture.
      Others = kind == MediaKind.Animation ? new[] { Sized(address, width, height, MediaKind.Picture) } : Array.Empty<string>(),
      Width = width,
      Height = height,
    };
  }

  // Discord's proxy makes a picture smaller, and gives one still picture of a video or GIF. For any of these it is told
  // the format, which a name does not tell: Discord's app turns pasted PNGs into WebP and leaves them ".png".
  private static string Sized(string address, int width, int height, MediaKind kind)
  {
    double scale = Math.Min(1, Math.Min(MostWide / (double)width, MostTall / (double)height));
    int wide = Math.Max(1, (int)Math.Round(width * scale)),
      tall = Math.Max(1, (int)Math.Round(height * scale));
    string format =
      kind == MediaKind.Animation ? ""
      : PathExtension(address) is "jpg" or "jpeg" ? "format=jpeg&"
      : "format=png&";
    return address
      + (address.IndexOf('?') < 0 ? "?" : address.EndsWith("&") || address.EndsWith("?") ? "" : "&")
      + format
      + "width="
      + wide.ToString(CultureInfo.InvariantCulture)
      + "&height="
      + tall.ToString(CultureInfo.InvariantCulture);
  }

  // Tenor names every form of one GIF alike but for five letters before the last slash. AAAAM is the small GIF.
  private static string Tenor(JObject embed)
  {
    foreach (string part in new[] { "video", "thumbnail" })
    {
      string address = MessageReader.Text(embed[part], "url");
      const string host = "https://media.tenor.com/";
      int slash = address.LastIndexOf('/');
      int dot = address.LastIndexOf('.');
      if (!address.StartsWith(host, StringComparison.Ordinal) || slash < host.Length + 8 || dot < slash)
        continue;
      if (string.CompareOrdinal(address, slash - 5, "AAA", 0, 3) == 0)
        return address.Substring(0, slash - 5) + "AAAAM" + address.Substring(slash, dot - slash) + ".gif";
    }
    return null;
  }

  private static void Each(JToken list, Action<JObject> read)
  {
    if (list is JArray array)
      foreach (JToken item in array)
        if (item is JObject entry)
          read(entry);
  }

  private static string PathExtension(string address)
  {
    int query = address.IndexOf('?');
    return Extension(query < 0 ? address : address.Substring(0, query));
  }

  private static string Extension(string name)
  {
    int dot = name.LastIndexOf('.');
    return dot < 0 ? "" : name.Substring(dot + 1).ToLowerInvariant();
  }

  private static int Number(JObject item, string name) =>
    item[name] is JValue { Type: JTokenType.Integer } value && (long)value is >= 0 and <= int.MaxValue and var number
      ? (int)number
      : 0;
}
