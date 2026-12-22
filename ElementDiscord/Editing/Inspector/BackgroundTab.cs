using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementKit.EditorParts;
using static ElementUI.UI;

namespace ElementDiscord.Editing.Inspector;

// What the messages stand on: the panel, the channel's name on it, and the tint of a mention.
internal static class BackgroundTab
{
  public static View Body(EditorViewModel<ChatSettings> vm) =>
    VStack(
      spacing: 10,
      Toggle(vm.L("배경 보이기", "Show the panel"), Bind(() => vm.Settings.ShowPanel)),
      ColorPicker(vm.L("배경 색", "Panel color"), Bind(() => vm.Settings.PanelColor))
        .Disabled(() => !vm.Settings.ShowPanel),
      Slider(vm.L("둥글기", "Rounding"), Bind(() => vm.Settings.Rounding), 0, 24, step: 2)
        .Disabled(() => !vm.Settings.ShowPanel),
      Toggle(vm.L("채널 이름", "Channel name"), Bind(() => vm.Settings.ShowChannel)),
      Toggle(vm.L("서버 이름", "Server name"), Bind(() => vm.Settings.ShowServer))
        .Disabled(() => !vm.Settings.ShowChannel),
      Toggle(vm.L("나를 멘션한 메시지 강조", "Highlight mentions of me"), Bind(() => vm.Settings.MarkMentions))
    );
}
