using System;
using System.Text;
using ElementDiscord.Chat;
using ElementDiscord.Overlay.Pictures;
using UnityEngine;

namespace ElementDiscord.Overlay.Look;

/// <summary>
/// A row's words with TextMeshPro's color tags. Whatever people typed is
/// written so it can't be read as a tag. Only the game thread writes rows.
/// </summary>
[ElementUI.Pure]
internal static class ChatWords
{
  private const string HexDigits = "0123456789ABCDEF";
  private static readonly StringBuilder Words = new(320);

  /// <summary>
  /// A message with its mentions in their color. <paramref name="pictures"/> is the pictures' revision as the
  /// caller read it: an emoji's picture may turn into words later. <paramref name="media"/>: its pictures show.
  /// </summary>
  public static string Message(ChatLine line, bool korean, Color time, Color mention, bool media, bool cards, int pictures)
  {
    if (line == null)
      return "";
    Words.Clear();
    Said(line, korean, time, mention, media, cards, pictures);
    return Words.ToString();
  }

  /// <summary>A part of a card, its lines kept.</summary>
  public static string Card(string text, Color mention, int pictures)
  {
    Words.Clear();
    Body(text, mention, pictures);
    return Words.ToString();
  }

  /// <summary>A card's last line: its foot, and when.</summary>
  public static string CardFoot(ChatCard card, bool korean, Color mention, int pictures)
  {
    if (card == null)
      return "";
    Words.Clear();
    Body(card.Foot, mention, pictures);
    if (card.Time == default)
      return Words.ToString();
    if (card.Foot.Length != 0)
      Words.Append(" · ");
    Words
      .Append(
        card.Time.Date == DateTime.Today ? (korean ? "오늘" : "Today")
          : card.Time.Date == DateTime.Today.AddDays(-1) ? (korean ? "어제" : "Yesterday")
          : card.Time.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
      )
      .Append(' ')
      .Append(Time(card.Time, korean));
    return Words.ToString();
  }

  /// <summary>A person's, channel's or server's name with the emoji people put in it, for rich text.</summary>
  public static string Name(string name, int pictures)
  {
    Words.Clear();
    Body(ChatEmoji.Mark(name), default, pictures);
    return Words.ToString();
  }

  /// <summary>Compact: time, name and message as one run that wraps under the time.</summary>
  public static string Run(
    ChatLine line,
    bool korean,
    bool times,
    bool names,
    Color time,
    Color name,
    Color mention,
    bool media,
    bool cards,
    int pictures
  )
  {
    if (line == null)
      return "";
    Words.Clear();
    if (times)
    {
      Words.Append("<size=75%>");
      Tint(time);
      Words.Append(Time(line.Sent, korean)).Append("</color></size>  ");
    }
    if (names)
    {
      Tint(name);
      Body(ChatEmoji.Mark(line.Name), default, pictures);
      Words.Append("</color>  ");
    }
    Said(line, korean, time, mention, media, cards, pictures);
    return Words.ToString();
  }

  /// <summary>A row's time; empty for a row whose message has just gone.</summary>
  public static string Time(ChatLine line, bool korean) => line == null ? "" : Time(line.Sent, korean);

  /// <summary>As Discord writes a time today in each language.</summary>
  public static string Time(DateTime sent, bool korean)
  {
    int hour = sent.Hour % 12 == 0 ? 12 : sent.Hour % 12;
    bool morning = sent.Hour < 12;
    return korean
      ? (morning ? "오전 " : "오후 ") + hour + ":" + sent.Minute.ToString("00")
      : hour + ":" + sent.Minute.ToString("00") + (morning ? " AM" : " PM");
  }

  // What the message says, or what kind it is when it has no words. media: whether its pictures show; cards: whether its cards do.
  private static void Said(ChatLine line, bool korean, Color time, Color mention, bool media, bool cards, int pictures)
  {
    Body(line.Text, mention, pictures);
    if (line.Text.Length == 0 && line.Cards.Length != 0 && !cards)
    {
      Body(line.Cards[0].Words, mention, pictures);
      return;
    }
    bool hidden = line.Media.Length != 0 && !media;
    if (line.Text.Length != 0 || (line.Note == ChatNote.None && !hidden))
      return;
    Tint(time);
    Words.Append(
      hidden ? (korean ? "사진" : "Picture")
        : line.Note == ChatNote.Forwarded ? (korean ? "전달된 메시지" : "Forwarded message")
        : korean ? "Discord에서만 볼 수 있는 메시지"
        : "Only Discord can show this message"
    );
    Words.Append("</color>");
  }

  private static void Body(string text, Color mention, int pictures)
  {
    for (int i = 0; i < text.Length; i++)
    {
      char letter = text[i];
      int end = letter == ChatLine.EmojiStart ? text.IndexOf(ChatLine.EmojiEnd, i) : -1;
      if (end >= 0)
      {
        string key = text.Substring(i + 1, end - i - 1);
        if (CurrentPictures.Emoji(key, pictures) is { } tag)
          Words.Append(tag);
        else
          Plain(ChatEmoji.Words(key));
        i = end;
      }
      else if (letter == ChatLine.MentionStart)
        Tint(mention);
      else if (letter == ChatLine.MentionEnd)
        Words.Append("</color>");
      else
        Plain(letter);
    }
  }

  private static void Tint(Color color)
  {
    Color32 ink = color;
    Words.Append("<color=#");
    Hex(ink.r);
    Hex(ink.g);
    Hex(ink.b);
    Hex(ink.a);
    Words.Append('>');
  }

  private static void Hex(byte value) => Words.Append(HexDigits[value >> 4]).Append(HexDigits[value & 15]);

  private static void Plain(string words)
  {
    foreach (char letter in words)
      Plain(letter);
  }

  // ChatText.Clean already wrote them this way; a run never relies on it.
  private static void Plain(char letter) =>
    Words.Append(
      letter == '<' ? '‹'
      : letter == '>' ? '›'
      : letter == '\\' ? '＼'
      // Only a card's words still have line breaks.
      : letter < ' ' && letter != '\n' ? ' '
      : letter
    );
}
