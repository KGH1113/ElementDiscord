using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementKit.EditorParts;
using static ElementUI.UI;

namespace ElementDiscord.Editing.Inspector;

// Who wrote a message and when. Compact has no pictures, as in Discord.
internal static class NamesTab
{
  public static View Body(EditorViewModel<ChatSettings> vm) =>
    VStack(
      spacing: 10,
      Toggle(vm.L("프로필 사진", "Avatars"), Bind(() => vm.Settings.ShowAvatars))
        .Disabled(() => vm.Settings.Density == ChatDensity.Compact),
      Toggle(vm.L("이름 보이기", "Show names"), Bind(() => vm.Settings.ShowNames)),
      Toggle(vm.L("역할 색으로 이름 표시", "Names in role colors"), Bind(() => vm.Settings.RoleColors))
        .Disabled(() => !vm.Settings.ShowNames),
      ColorPicker(vm.L("이름 색", "Name color"), Bind(() => vm.Settings.NameColor)),
      Toggle(vm.L("시간 보이기", "Show times"), Bind(() => vm.Settings.ShowTimes))
        .Disabled(() => !vm.Settings.ShowNames && vm.Settings.Density != ChatDensity.Compact),
      ColorPicker(vm.L("시간 색", "Time color"), Bind(() => vm.Settings.TimeColor))
    );
}
