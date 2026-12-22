using System;
using ElementDiscord.Chat;

namespace ElementDiscord.Overlay.Feed;

/// <summary>Read-only examples for the editor. None of these enter a session.</summary>
internal static class ChatSamples
{
  // Role colors as servers commonly set them.
  private const int Green = 0x2ECC71,
    Blue = 0x3498DB,
    Orange = 0xE67E22;

  private static readonly ChatLine[] Korean =
  {
    Line(1, "하늘", 0, "예시 메시지입니다."),
    Line(2, "모래", 1, "여러 줄로 표시되는 예시 메시지입니다. 너비에 따라 줄바꿈이 달라집니다.", Green),
    Line(1, "하늘", 2, "예시 메시지입니다."),
    Line(3, "관리자", 3, "관리자 메시지입니다.", Orange),
    Line(3, "관리자", 3, "이어서 쓴 메시지입니다.", Orange),
    Line(4, "알림 봇", 4, "앱이 보낸 메시지입니다.", app: true),
    Line(2, "모래", 5, Mention("@나") + " 나를 부른 메시지입니다.", Green, mentioned: true),
    Line(5, "바람", 6, "예시 메시지입니다.", Blue),
    Line(5, "바람", 6, "이어서 쓴 메시지입니다.", Blue),
    Line(1, "하늘", 7, "마지막 예시 메시지입니다."),
  };

  private static readonly ChatLine[] English =
  {
    Line(1, "Sky", 0, "Sample message."),
    Line(2, "Sand", 1, "This sample message wraps as the width of the chat changes, as long ones do.", Green),
    Line(1, "Sky", 2, "Sample message."),
    Line(3, "Moderator", 3, "Sample moderator message.", Orange),
    Line(3, "Moderator", 3, "Another one right after it.", Orange),
    Line(4, "Notice bot", 4, "Sample message from an app.", app: true),
    Line(2, "Sand", 5, Mention("@me") + " this one mentions you.", Green, mentioned: true),
    Line(5, "Wind", 6, "Sample message.", Blue),
    Line(5, "Wind", 6, "Another one right after it.", Blue),
    Line(1, "Sky", 7, "The last sample message."),
  };

  // Short enough for one line in every look's small preview.
  private static readonly ChatLine[] KoreanSpecimen =
  {
    Line(2, "모래", 1, "예시 메시지", Green),
    Line(5, "바람", 2, Mention("@나") + " 예시", Blue, mentioned: true),
  };

  private static readonly ChatLine[] EnglishSpecimen =
  {
    Line(2, "Sand", 1, "Sample", Green),
    Line(5, "Wind", 2, Mention("@me") + " Sample", Blue, mentioned: true),
  };

  /// <summary>Sample messages in arrival order, shared between both preview scenes.</summary>
  public static ChatLine[] For(bool korean) => korean ? Korean : English;

  /// <summary>Compact examples for the looks' small previews.</summary>
  public static ChatLine[] Specimen(bool korean) => korean ? KoreanSpecimen : EnglishSpecimen;

  /// <summary>The channel's name while the sample shows.</summary>
  public static string Channel(bool korean) => korean ? "일반" : "general";

  /// <summary>And its server's.</summary>
  public static string Server(bool korean) => korean ? "예시 서버" : "Sample server";

  private static string Mention(string name) => ChatLine.MentionStart + name + ChatLine.MentionEnd;

  private static ChatLine Line(
    int author,
    string name,
    int minute,
    string text,
    int color = -1,
    bool app = false,
    bool mentioned = false
  ) =>
    new()
    {
      AuthorId = author.ToString(),
      Name = name,
      Text = text,
      Color = color,
      App = app,
      Mentioned = mentioned,
      Sent = new DateTime(2026, 1, 1, 20, 24 + minute, 0),
    };
}
