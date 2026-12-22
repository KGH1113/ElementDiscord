using System;
using System.Linq;
using ElementDiscord.Chat;
using ElementDiscord.Editing.Connection;
using ElementKit;
using ElementUI;
using UnityEngine;
using static ElementUI.UI;
using Color = UnityEngine.Color;
using Font = ElementUI.Font;

namespace ElementDiscord.Editing.Guide;

/// <summary>
/// The way from nothing to a connected channel, over the dimmed editing
/// screen: one step at a time, each a picture of the page the player is on
/// with what to press ringed, and the one button here that the step needs.
/// </summary>
internal static class ConnectGuide
{
  private const float CardHeight = 572,
    CardSide = 16,
    PopoverEdge = 6;

  private static readonly UiColor Dim = new Color(0f, 0f, 0f, .62f);
  private static readonly UiColor Bad = new Color(1f, .722f, .612f, 1f);
  private static readonly UiColor DotOff = new Color(1f, 1f, 1f, .16f);

  // Over the whole screen while open. The card is a popover hung from a line above the middle, so Element's
  // Escape closes it like any other.
  public static View Over(ConnectionParts parts)
  {
    State<bool> open = parts.Guide.Open;
    return ZStack(
      If(() => open.Value, () => Rectangle().Fill(Dim).AllowsHitTesting(false)),
      Rectangle()
        .Fill(ChatChrome.None)
        .AllowsHitTesting(false)
        .Frame(width: GuideShot.Width, height: 1)
        .Popover(open.ToBinding(), () => Card(parts))
        // A popover starts at its anchor and adds its own edge around the card, so the anchor stands that much before.
        .Padding(new Insets(0, 0, CardHeight, 2 * (CardSide + PopoverEdge)))
    );
  }

  private static View Card(ConnectionParts parts)
  {
    var pictures = new GuidePictures();
    State<bool> open = parts.Guide.Open;
    State<GuideStep> at = parts.Guide.Step;
    GuideText words = parts.GuideText;
    Polled<bool> active = parts.Session.Active;
    Polled<ConnectionState> status = parts.Session.State;
    return VStack(
        14,
        HAlignment.Leading,
        HStack(
          10,
          Text(() => words.Title(GuideState.Shown(at.Value, active.Value, status.Value)))
            .Font(Font.Heading)
            .LineLimit(1)
            .Frame(maxWidth: float.PositiveInfinity, alignment: Alignment.Leading),
          Dots(at, active, status),
          Button(Image(Icon.Close, 14).Frame(width: 30, height: 30), () => open.Value = false, ButtonStyle.Plain)
            .ButtonStyle(new ButtonSurfaceStyle(ChatChrome.Raised, 9))
        ),
        Switch(
          () => GuideState.Shown(at.Value, active.Value, status.Value),
          step => step == GuideStep.Channel ? Channels(parts) : Step(parts, pictures, step)
        )
      )
      .Frame(width: GuideShot.Width, height: CardHeight, alignment: Alignment.TopLeading)
      .Padding(new Insets(14, CardSide))
      .ControlStyle(null)
      .OnDispose(pictures.Dispose);
  }

  private static View Dots(State<GuideStep> at, Polled<bool> active, Polled<ConnectionState> status) =>
    HStack(
      6,
      Enumerable
        .Range(0, (int)GuideStep.Channel + 1)
        .Select(i =>
          (View)
            Circle()
              .Fill(() =>
                (int)GuideState.Shown(at.Value, active.Value, status.Value) >= i ? Colors.Accent : DotOff
              )
              .Frame(width: 7, height: 7)
        )
        .ToArray()
    );

  private static View Step(ConnectionParts parts, GuidePictures pictures, GuideStep step) =>
    VStack(
        12,
        HAlignment.Leading,
        Picture(pictures, step),
        VStack(
          7,
          HAlignment.Leading,
          parts
            .GuideText.Lines(step)
            .Select((line, i) =>
              (View)HStack(9, GuideShot.Badge(i + 1), Text(line).Font(Font.Caption.Sized(14)).LineLimit(1))
            )
            .ToArray()
        ),
        step == GuideStep.CopyId ? AppField.Body(parts.Form, parts.Shake, parts.Commands, parts.Text) : ZStack(),
        step == GuideStep.SignIn ? Progress(parts) : ZStack(),
        Spacer(),
        Foot(parts, step)
      )
      .Frame(maxWidth: float.PositiveInfinity, maxHeight: float.PositiveInfinity, alignment: Alignment.TopLeading);

  // Where things stand on the pictures, in the page's units.
  private static View Picture(GuidePictures pictures, GuideStep step) =>
    step switch
    {
      GuideStep.Create => GuideShot.Body(pictures.Of("create"), new Rect(608, 65, 124, 34)),
      GuideStep.Name => GuideShot.Body(
        pictures.Of("name"),
        new Rect(217, 163, 366, 34),
        new Rect(216, 214, 17, 17),
        new Rect(403, 268, 179, 34)
      ),
      GuideStep.Address => GuideShot.Body(
        pictures.Of("address"),
        new Rect(27, 19, 171, 31),
        new Rect(306, 298, 480, 34)
      ),
      GuideStep.Save => GuideShot.Body(
        pictures.Of("save"),
        new Rect(669, 19, 41, 20),
        new Rect(433, 341, 108, 34)
      ),
      GuideStep.CopyId => GuideShot.Body(pictures.Of("copy-id"), new Rect(367, 83, 28, 28)),
      _ => GuideShot.Body(pictures.Of("allow"), new Rect(403, 345, 181, 34)),
    };

  // What signing in is doing, or why it stopped.
  private static View Progress(ConnectionParts parts)
  {
    Polled<ConnectionState> status = parts.Session.State;
    ConnectionText text = parts.Text;
    return Text(() => Said(text, status.Value))
      .Font(Font.Caption.Sized(14))
      .Foreground(() => ConnectionRules.Busy(status.Value) ? Colors.Muted : Bad)
      .LineLimit(2);
  }

  [Pure]
  private static string Said(ConnectionText text, ConnectionState status) =>
    text.Problem(status) is { Length: > 0 } problem ? problem : text.Doing(status, true, false);

  private static View Foot(ConnectionParts parts, GuideStep step)
  {
    GuideState guide = parts.Guide;
    State<bool> holds = parts.Form.Holds;
    Polled<ConnectionState> status = parts.Session.State;
    return HStack(
      8,
      step == GuideStep.Create ? ZStack() : ChatChrome.BarButton(parts.GuideText.Back, guide.Back),
      Spacer(),
      step switch
      {
        GuideStep.Create => ChatChrome.BarButton(parts.GuideText.OpenPortal, parts.Commands.OpenPortal),
        GuideStep.Address => CopyButton(parts),
        _ => ZStack(),
      },
      step == GuideStep.SignIn
        ? If(
          () => status.Value == ConnectionState.SigningIn,
          () => ChatChrome.BarButton(parts.Text.Cancel, parts.Commands.SignOut),
          () =>
            Main(parts.Text.SignIn, parts.Commands.SignIn)
              .Disabled(() => !holds.Value)
        )
        : Main(parts.GuideText.Next, guide.Next)
          .Disabled(() => step == GuideStep.CopyId && !holds.Value)
    );
  }

  // The step's way on, filled: Element's own main button fades into a raised card.
  private static View Main(string label, Action action) =>
    Button(
        Text(label).Font(Font.Caption.Sized(14)).Foreground(Colors.OnAccent).LineLimit(1).Frame(height: 34),
        action,
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(() => Colors.Accent, 9, new Insets(0, 18)));

  // Says on itself that it worked, since the player looks here and then at the browser.
  private static View CopyButton(ConnectionParts parts)
  {
    GuideText words = parts.GuideText;
    State<bool> copied = new(false);
    return Button(
        Text(() => words.CopyAddress(copied.Value)).Font(Font.Caption.Sized(13)).LineLimit(1),
        () =>
        {
          parts.Commands.CopyRedirect();
          copied.Value = true;
          Runtime.Delay(2f, () => copied.Value = false);
        }
      )
      .Frame(height: 34);
  }

  private static View Channels(ConnectionParts parts)
  {
    Polled<ConnectionState> status = parts.Session.State;
    return If(
      () => ConnectionRules.CanChoose(status.Value),
      () => 
        ChannelList.Body(
          parts.Session,
          parts.Commands,
          parts.Text,
          () => parts.Guide.Open.Value = false,
          GuideShot.Width,
          CardHeight - 44
        ),
      () => Progress(parts)
    );
  }
}
