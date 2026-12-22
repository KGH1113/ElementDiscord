using System;
using ElementUI;

namespace ElementDiscord.Editing.Guide;

// The guide's words. What stands on Discord's pages is written as it stands there.
internal sealed class GuideText
{
  private readonly Func<string, string, string> _l;

  public GuideText(Func<string, string, string> say) => _l = say;

  public string Connect => _l("Discord 연결", "Connect Discord");
  public string Back => _l("이전", "Back");
  public string Next => _l("다음", "Next");
  public string OpenPortal => _l("개발자 페이지 열기", "Open the developer page");

  [Pure]
  public string CopyAddress(bool copied) =>
    copied ? _l("복사했어요", "Copied") : _l("주소 복사", "Copy address");

  [Pure]
  public string Title(GuideStep step) =>
    step switch
    {
      GuideStep.Create => _l("내 Discord 앱을 만들어요", "Make your own Discord app"),
      GuideStep.Name => _l("앱 이름을 정해요", "Name the app"),
      GuideStep.Address => _l("돌아올 주소를 넣어요", "Add the return address"),
      GuideStep.Save => _l("Public Client를 켜고 저장해요", "Turn on Public Client and save"),
      GuideStep.CopyId => _l("Client ID를 가져와요", "Bring the Client ID here"),
      GuideStep.SignIn => _l("Discord에 로그인해요", "Sign in to Discord"),
      _ => _l("채널을 골라요", "Pick a channel"),
    };

  // One line for each mark on the step's picture, in the marks' order.
  public string[] Lines(GuideStep step) =>
    step switch
    {
      GuideStep.Create => new[]
      {
        _l("개발자 페이지에서 New Application을 눌러 주세요.", "On the developer page, press New Application."),
      },
      GuideStep.Name => new[]
      {
        _l("이름을 적어 주세요. discord라는 말은 넣을 수 없어요.", "Type a name. It can't contain the word discord."),
        _l("약관을 읽고 체크해 주세요.", "Read the terms and tick the box."),
        _l("Create를 눌러 주세요.", "Press Create."),
      },
      GuideStep.Address => new[]
      {
        _l("왼쪽에서 OAuth2를 눌러 주세요.", "Press OAuth2 on the left."),
        _l("아래에서 주소를 복사하고, Add Redirect를 눌러 붙여넣어 주세요.", "Copy the address below, press Add Redirect and paste it."),
      },
      GuideStep.Save => new[]
      {
        _l("Public Client를 켜 주세요.", "Turn on Public Client."),
        _l("Save Changes를 눌러 주세요.", "Press Save Changes."),
      },
      GuideStep.CopyId => new[]
      {
        _l("Client ID 옆의 복사 버튼을 누르고, 아래에 붙여넣어 주세요.", "Press the copy button by Client ID, then paste it below."),
      },
      GuideStep.SignIn => new[]
      {
        _l("로그인을 누르면 열리는 브라우저에서 승인해 주세요.", "Press Sign in, then Authorize in the browser that opens."),
      },
      _ => Array.Empty<string>(),
    };
}
