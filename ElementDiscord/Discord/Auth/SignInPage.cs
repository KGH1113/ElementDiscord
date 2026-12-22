namespace ElementDiscord.Discord.Auth;

// What the browser shows once it is back from Discord. The address bar's code is dropped from the history.
internal static class SignInPage
{
  public static string Done(bool korean) =>
    korean ? Page("ko", "로그인했어요", "게임으로 돌아가 주세요.") : Page("en", "You're signed in", "Go back to the game.");

  public static string Denied(bool korean) =>
    korean
      ? Page("ko", "로그인하지 않았어요", "게임에서 다시 로그인할 수 있어요.")
      : Page("en", "Not signed in", "You can sign in again from the game.");

  public static string Stale(bool korean) =>
    korean
      ? Page("ko", "지난 로그인 화면이에요", "게임에서 다시 로그인을 눌러 주세요.")
      : Page("en", "This sign-in has expired", "Press Sign in again in the game.");

  private static string Page(string language, string title, string next) =>
    "<!doctype html><html lang=\"" + language + "\"><meta charset=\"utf-8\"><title>ElementDiscord</title><style>"
    + "body{margin:0;height:100vh;display:grid;place-content:center;text-align:center;background:#1a1a1e;color:#fbfbfb;"
    + "font:16px/1.5 system-ui,sans-serif}h1{font-size:28px;margin:0 0 8px}p{margin:0;color:#94959c}</style><h1>"
    + title + "</h1><p>" + next + "</p><script>history.replaceState(null,'','/')</script></html>";
}
