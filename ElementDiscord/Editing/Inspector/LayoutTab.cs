using ElementDiscord.Chat;
using ElementDiscord.Overlay.Look;
using ElementDiscord.Overlay.Settings;
using ElementKit;
using ElementUI;
using static ElementUI.UI;

namespace ElementDiscord.Editing.Inspector;

// Where the messages go and how many: what decides the element's size, and how long a message stays.
internal static class LayoutTab
{
  public static View Body(EditorViewModel<ChatSettings> vm) =>
    VStack(
      spacing: 10,
      Picker(
        vm.L("메시지 표시", "Message display"),
        new[] { vm.L("기본", "Cozy"), vm.L("간략히", "Compact") },
        Bind(() => vm.Settings.Density)
      ),
      Slider(vm.L("너비", "Width"), Bind(() => vm.Settings.Width), 240, 900, step: 10),
      Stepper(vm.L("메시지 수", "Messages shown"), Bind(() => vm.Settings.Rows), 1, ChatLine.Capacity),
      Stepper(vm.L("메시지당 최대 줄 수", "Lines per message"), Bind(() => vm.Settings.Lines), 1, ChatMeasures.MostLines),
      Slider(vm.L("사람 사이 간격", "Gap between people"), Bind(() => vm.Settings.Spacing), 0, 32, step: 1)
        .Disabled(() => vm.Settings.Density == ChatDensity.Compact),
      Toggle(vm.L("사진과 GIF", "Pictures and GIFs"), Bind(() => vm.Settings.ShowPictures)),
      Slider(vm.L("사진 최대 높이", "Tallest picture"), Bind(() => vm.Settings.PictureHeight), 60, 400, step: 10)
        .Disabled(() => !vm.Settings.ShowPictures),
      Toggle(vm.L("윗줄 흐리게", "Fade the top"), Bind(() => vm.Settings.FadeTop)),
      Toggle(vm.L("오래된 메시지 숨기기", "Hide old messages"), Bind(() => vm.Settings.HideOld)),
      Slider(vm.L("보이는 시간(초)", "Seconds shown"), Bind(() => vm.Settings.HideAfterSeconds), 5, 120, step: 5)
        .Disabled(() => !vm.Settings.HideOld)
    );
}
