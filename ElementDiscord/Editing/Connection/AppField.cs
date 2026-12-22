using ElementUI;
using static ElementUI.UI;
using Color = UnityEngine.Color;
using GUIUtility = UnityEngine.GUIUtility;

namespace ElementDiscord.Editing.Connection;

// The bar while signed out: the app's ID, Paste and Sign in.
internal static class AppField
{
  private static readonly UiColor Refused = new Color(1f, .659f, .529f, 1f);
  private static readonly UiColor EdgeAtRest = ChatChrome.Hair;

  public static View Body(ConnectionForm form, FieldShake shake, ConnectionCommands commands, ConnectionText text)
  {
    State<bool> holds = form.Holds;
    State<float> nudge = shake.Offset;
    return HStack(
      8,
      TextField(form.Input.ToBinding(), text.FieldPlaceholder)
        .TextFieldStyle(TextFieldStyle.Plain)
        .CharacterLimit(256)
        .OnTextChanged(form.Type)
        .OnSubmit(_ => commands.SignIn())
        .Font(Font.Caption.Sized(13))
        .Frame(maxWidth: float.PositiveInfinity)
        .Padding(new Insets(0, 12, 0, 6))
        .Frame(maxWidth: float.PositiveInfinity, height: 34)
        .Background(RoundedRectangle(8).Fill(ChatChrome.Well))
        .Overlay(RoundedRectangle(8).Stroke(() => nudge.Value != 0 ? Refused : EdgeAtRest, 1).AllowsHitTesting(false))
        .Offset(x: () => nudge.Value)
        .Animation(Motion.EaseOut(.06f), value: () => nudge.Value),
      ChatChrome.BarButton(text.Paste, () => commands.Paste(GUIUtility.systemCopyBuffer)),
      ChatChrome.BarButton(text.SignIn, commands.SignIn, ButtonStyle.Prominent).Disabled(() => !holds.Value)
    );
  }
}
