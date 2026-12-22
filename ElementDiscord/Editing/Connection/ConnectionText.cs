using System;
using ElementDiscord.Chat;
using ElementUI;

namespace ElementDiscord.Editing.Connection;

// Every word of the connection bar and the line under it, in the player's language.
internal sealed class ConnectionText
{
  private readonly Func<string, string, string> _l;

  // say: the editor's vm.L(korean, english).
  public ConnectionText(Func<string, string, string> say) => _l = say;

  public string FieldPlaceholder => _l("Discord 애플리케이션 ID", "Discord application ID");
  public string Paste => _l("붙여넣기", "Paste");
  public string SignIn => _l("로그인", "Sign in");
  public string SignOut => _l("로그아웃", "Sign out");
  public string Cancel => _l("취소", "Cancel");
  public string OpenPortal => _l("Discord 앱 만들기", "Create a Discord app");
  public string CopyRedirect => _l("리디렉션 주소 복사", "Copy redirect address");
  public string NoChannels => _l("볼 수 있는 채널이 없어요", "No channels to show");

  public string OpenPortalHint =>
    _l("Discord 개발자 페이지를 열어요", "Opens Discord's developer page");

  public string CopyRedirectHint =>
    _l("앱의 OAuth2 → Redirects에 넣어 주세요", "Add it under your app's OAuth2 → Redirects");

  public string RedirectCopied =>
    _l(
      "복사했어요. 앱의 OAuth2 → Redirects에 붙여넣고 저장해 주세요.",
      "Copied. Paste it under your app's OAuth2 → Redirects and save."
    );

  public string NothingToPaste =>
    _l("앱의 애플리케이션 ID를 복사한 뒤 다시 눌러 주세요.", "Copy your app's application ID, then press Paste again.");

  public string NoAppId =>
    _l("애플리케이션 ID는 17자리 이상의 숫자예요.", "An application ID is a number of 17 digits or more.");

  // On the button that opens the list.
  [Pure]
  public string Channel(string name) => name.Length == 0 ? _l("채널 고르기", "Pick a channel") : "# " + name;

  // Beside the channel: what it is doing, in a few words. Live says so with the lamp.
  [Pure]
  public string Doing(ConnectionState status, bool chat) =>
    status switch
    {
      ConnectionState.SigningIn => _l("브라우저에서 로그인해 주세요", "Finish signing in in your browser"),
      ConnectionState.Connecting => _l("연결 중…", "Connecting…"),
      ConnectionState.Retrying => _l("다시 연결하는 중…", "Reconnecting…"),
      ConnectionState.Live when !chat => _l("새 메시지 대기 중", "Waiting for a message"),
      _ => "",
    };

  // What went wrong and what to do about it; empty while nothing needs the player.
  [Pure]
  public string Problem(ConnectionState status) =>
    status switch
    {
      ConnectionState.DiscordClosed => _l(
        "Discord 앱을 켜 주세요. 켜지면 자동으로 연결돼요.",
        "Open the Discord app. The chat connects by itself."
      ),
      ConnectionState.NeedsSignIn => _l("로그인이 끝났어요. 다시 로그인해 주세요.", "Your sign-in has ended. Sign in again."),
      ConnectionState.SignInDenied => _l(
        "권한을 허용하지 않아 로그인하지 못했어요. 다시 로그인해 주세요.",
        "Access wasn't allowed, so you're not signed in. Sign in again."
      ),
      ConnectionState.SignInTimedOut => _l(
        "로그인 시간이 지났어요. 다시 로그인해 주세요.",
        "Signing in took too long. Sign in again."
      ),
      ConnectionState.PortBusy => _l(
        "다른 프로그램이 로그인 주소를 쓰고 있어요. 그 프로그램을 끄고 다시 로그인해 주세요.",
        "Another program is using the sign-in address. Close it, then sign in again."
      ),
      ConnectionState.BadApp => _l(
        "Discord가 이 앱을 거절했어요. 애플리케이션 ID와 리디렉션 주소를 확인해 주세요.",
        "Discord refused this app. Check its application ID and redirect address."
      ),
      ConnectionState.NoAccess => _l(
        "이 채널을 읽을 수 없어요. 다른 채널을 골라 주세요.",
        "This channel can't be read. Pick another one."
      ),
      ConnectionState.RateLimited => _l(
        "Discord가 요청을 잠시 막았어요. 잠시 뒤 자동으로 다시 연결해요.",
        "Discord is limiting requests. We'll reconnect in a moment."
      ),
      ConnectionState.NetworkError => _l(
        "인터넷 연결을 확인해 주세요. 연결되면 자동으로 이어져요.",
        "Check your internet connection. The chat resumes by itself."
      ),
      _ => "",
    };

  // The replay switch's own words: they name what is saved, since a shared replay shows it.
  [Pure]
  public string Saving(bool ready, bool full) =>
    !ready ? _l("TUFReplay가 있으면 리플레이에 저장", "Replays save chat with TUFReplay")
    : full ? _l("이번 시도의 저장 한도에 도달", "This run's recording is full")
    : _l("이름·채팅을 리플레이에 저장", "Save names and chat in replays");

  [Pure]
  public string SavingHint(bool ready, bool saves, bool full)
  {
    if (!ready)
      return _l(
        "TUFReplay 1.4.1 이상을 켜면 채팅도 리플레이에 저장할 수 있어요",
        "Turn on TUFReplay 1.4.1 or later to save chat in replays"
      );
    if (full)
      return _l(
        "이번 시도는 더 저장하지 않아요. 다음 시도부터 다시 저장해요",
        "Nothing more is saved this run. The next run records again"
      );
    if (saves)
      return _l(
        "공유한 리플레이에는 사람들의 이름과 메시지도 보여요. 모든 채팅 요소에 바로 적용돼요",
        "A shared replay shows people's names and messages. Applies to every chat element at once"
      );
    return _l("새 채팅은 리플레이에 저장하지 않아요", "New messages stay out of replays");
  }
}
