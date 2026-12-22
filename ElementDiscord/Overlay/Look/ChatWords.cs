using System;
using System.Text;
using ElementDiscord.Chat;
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

  /// <summary>A message with its mentions in their color.</summary>
  public static string Message(ChatLine line, Color mention)
  {
    if (line == null)
      return "";
    Words.Clear();
    Body(line.Text, mention);
    return Words.ToString();
  }

  /// <summary>Compact: time, name and message as one run that wraps under the time.</summary>
  public static string Run(ChatLine line, bool korean, bool times, bool names, Color time, Color name, Color mention)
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
      Plain(line.Name);
      Words.Append("</color>  ");
    }
    Body(line.Text, mention);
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

  private static void Body(string text, Color mention)
  {
    foreach (char letter in text)
      if (letter == ChatLine.MentionStart)
        Tint(mention);
      else if (letter == ChatLine.MentionEnd)
        Words.Append("</color>");
      else
        Plain(letter);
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
      : letter < ' ' ? ' '
      : letter
    );
}
