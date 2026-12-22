using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing;

// Discord's four themes and one without a panel in a row under the window, each drawn with the element itself.
internal static class LookStrip
{
  private const float Unbounded = float.PositiveInfinity;

  public static View Body(EditorViewModel<ChatSettings> vm) =>
    HStack(
      8,
      Look(vm, ChatPresets.DarkLook, vm.L("어둡게", "Dark")),
      Look(vm, ChatPresets.AshLook, vm.L("애쉬", "Ash")),
      Look(vm, ChatPresets.OnyxLook, vm.L("오닉스", "Onyx")),
      Look(vm, ChatPresets.LightLook, vm.L("밝게", "Light")),
      Look(vm, ChatPresets.ClearLook, vm.L("글자만", "Text only"))
    );

  // One look: its small preview over its name. A click puts it on the element, as one undo step.
  private static View Look(EditorViewModel<ChatSettings> vm, int id, string name) =>
    Button(
        VStack(
            0,
            HAlignment.Leading,
            vm.Preview(settings =>
              {
                ChatPresets.Apply(settings, id);
                ChatPresets.Thumbnail(settings);
              })
              .Frame(height: 76)
              .Padding(6)
              .Background(ChatChrome.Slate, 8),
            Text(name)
              .Font(Font.Caption.Sized(13))
              .LineLimit(1)
              .Foreground(() => vm.Settings.Look == id ? Colors.Accent : Colors.Foreground)
              .Padding(new Insets(7, 6, 4, 6))
          )
          .Frame(maxWidth: Unbounded, alignment: Alignment.TopLeading),
        () => ChatPresets.Apply(vm.Settings, id),
        ButtonStyle.Plain
      )
      .ButtonStyle(new ButtonSurfaceStyle(ChatChrome.Tile, 12, new Insets(6)))
      .Overlay(
        RoundedRectangle(12)
          .Stroke(() => vm.Settings.Look == id ? Colors.Accent : ChatChrome.None, 1.5f)
          .AllowsHitTesting(false)
      )
      .Frame(maxWidth: Unbounded);
}
