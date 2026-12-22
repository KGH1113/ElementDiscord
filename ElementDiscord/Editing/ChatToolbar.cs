using ElementDiscord.Chat;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementKit.EditorParts;
using static ElementUI.UI;

namespace ElementDiscord.Editing;

/// <summary>
/// The bar over the layout editor's toolbar while the chat is selected: what
/// players change as they place it, how dense it is and how many messages
/// show. Everything else is one press away on the editing screen.
/// </summary>
internal static class ChatToolbar
{
  public static View Body(EditorViewModel<ChatSettings> vm) =>
    Bar(
      Grip(),
      Picker("", new[] { vm.L("기본", "Cozy"), vm.L("간략히", "Compact") }, Bind(() => vm.Settings.Density))
        .Hint(vm.L("메시지 표시", "Message display")),
      Separator(),
      HStack(
          8,
          Text(vm.L("메시지", "Messages")).LineLimit(1),
          Stepper("", Bind(() => vm.Settings.Rows), 1, ChatLine.Capacity)
        )
        .Padding(new Insets(0, 6, 0, 2))
        .Hint(vm.L("한 번에 보이는 메시지 수", "Messages shown at once")),
      Separator(),
      GrowFromButton(),
      EditButton()
    );
}
