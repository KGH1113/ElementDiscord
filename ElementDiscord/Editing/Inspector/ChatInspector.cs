using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing.Inspector;

// Element's property column: four tabs, one per part of the chat, then the way back to the defaults.
internal static class ChatInspector
{
  public static View Body(EditorViewModel<ChatSettings> vm) =>
    // Qualified: this folder's name hides the part's.
    EditorParts.Inspector(
      Tabs(
        Tab("layout", vm.L("배치", "Layout"), () => LayoutTab.Body(vm)),
        Tab("text", vm.L("글자", "Text"), () => TextTab.Body(vm)),
        Tab("names", vm.L("이름", "Names"), () => NamesTab.Body(vm)),
        Tab("background", vm.L("배경", "Panel"), () => BackgroundTab.Body(vm))
      ),
      ResetButton.Body(vm)
    );
}
