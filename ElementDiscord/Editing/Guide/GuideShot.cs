using System.Linq;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Color = UnityEngine.Color;

namespace ElementDiscord.Editing.Guide;

// A picture of Discord's page with a numbered ring around each thing to press.
internal static class GuideShot
{
  public const float Width = 712,
    Height = Width * PageHeight / PageWidth;

  // What the pictures show of the page, in the page's own units: the marks are given in these.
  private const float PageWidth = 800,
    PageHeight = 400,
    Scale = Width / PageWidth;

  // Room between a thing and its ring.
  private const float Room = 5;

  private static readonly UiColor Ring = new Color(1f, .78f, .25f, 1f);
  private static readonly UiColor OnRing = new Color(.1f, .08f, .02f, 1f);

  public static View Body(Texture picture, params Rect[] marks) =>
    ZStack(
        Alignment.TopLeading,
        marks
          .SelectMany((mark, i) => Mark(mark, i + 1))
          .Prepend(picture == null ? Rectangle().Fill(ChatChrome.Well) : Image(picture, ContentMode.Fill))
          .ToArray()
      )
      .Frame(width: Width, height: Height)
      .ClipShape(RoundedRectangle(10))
      .Overlay(RoundedRectangle(10).Stroke(ChatChrome.Hair, 1).AllowsHitTesting(false));

  private static View[] Mark(Rect mark, int number)
  {
    float x = mark.x * Scale - Room,
      y = mark.y * Scale - Room;
    return new[]
    {
      RoundedRectangle(8)
        .Stroke(Ring, 3)
        .Frame(width: mark.width * Scale + 2 * Room, height: mark.height * Scale + 2 * Room)
        .Padding(new Insets(y, x, 0, 0)),
      Badge(number).Padding(new Insets(Mathf.Max(2, y - 11), Mathf.Max(2, x - 11), 0, 0)),
    };
  }

  // The same number stands before the words that belong to the ring.
  public static View Badge(int number) =>
    ZStack(
        Circle().Fill(Ring),
        Text(number.ToString()).Font(ElementUI.Font.Caption.Sized(13)).Foreground(OnRing).LineLimit(1)
      )
      .Frame(width: 22, height: 22);
}
