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
      Picker(vm.L("정렬", "Side"), new[] { vm.L("왼쪽", "Left"), vm.L("오른쪽", "Right") }, Bind(() => vm.Settings.Align)),
      Slider(vm.L("너비", "Width"), Bind(() => vm.Settings.Width), 240, 900, step: 10),
      Slider(vm.L("높이", "Height"), Bind(() => vm.Settings.Height), 80, 1000, step: 10),
      Toggle(vm.L("높이 고정", "Fixed height"), Bind(() => vm.Settings.FixedHeight)),
      Slider(vm.L("사람 사이 간격", "Gap between people"), Bind(() => vm.Settings.Spacing), 0, 32, step: 1)
        .Disabled(() => vm.Settings.Density == ChatDensity.Compact),
      Toggle(vm.L("사진과 GIF", "Pictures and GIFs"), Bind(() => vm.Settings.ShowPictures)),
      Slider(vm.L("사진 최대 높이", "Tallest picture"), Bind(() => vm.Settings.PictureHeight), 60, 400, step: 10)
        .Disabled(() => !vm.Settings.ShowPictures),
      Toggle(vm.L("봇과 링크 카드", "App and link cards"), Bind(() => vm.Settings.ShowCards)),
      Toggle(vm.L("윗줄 흐리게", "Fade the top"), Bind(() => vm.Settings.FadeTop)),
      Toggle(vm.L("오래된 메시지 숨기기", "Hide old messages"), Bind(() => vm.Settings.HideOld)),
      Slider(vm.L("보이는 시간(초)", "Seconds shown"), Bind(() => vm.Settings.HideAfterSeconds), 5, 120, step: 5)
        .Disabled(() => !vm.Settings.HideOld)
    );
}
