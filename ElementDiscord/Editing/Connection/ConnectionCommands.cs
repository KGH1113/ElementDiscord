using System;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Auth;
using ElementDiscord.Session;
using UnityEngine;

namespace ElementDiscord.Editing.Connection;

// What the panel's buttons do: ask the session, and tell the player what came of it.
internal sealed class ConnectionCommands
{
  private readonly ConnectionForm _form;
  private readonly ConnectionText _text;
  private readonly Action<string, bool> _notice;
  private readonly Action _shake;

  public ConnectionCommands(ConnectionForm form, ConnectionText text, Action<string, bool> notice, Action shake)
  {
    _form = form;
    _text = text;
    _notice = notice;
    _shake = shake;
  }

  public void Paste(string copied)
  {
    if (!_form.Paste(copied))
      Refuse(_text.NothingToPaste);
  }

  public void SignIn()
  {
    if (!_form.SignIn(CurrentChat.Session))
      Refuse(_text.NoAppId);
  }

  public void SignOut() => CurrentChat.Session.SignOut();

  public void Browse(NamedItem server) => CurrentChat.Session.Browse(server.Id);

  public void Choose(NamedItem channel) => CurrentChat.Session.Choose(channel);

  public void OpenPortal() => Application.OpenURL(DiscordApp.PortalUrl);

  public void CopyRedirect()
  {
    GUIUtility.systemCopyBuffer = DiscordApp.RedirectUri;
    _notice(_text.RedirectCopied, false);
  }

  // Says no the way a person does: the field shakes its head, and the notice says what would work.
  private void Refuse(string notice)
  {
    _notice(notice, true);
    _shake();
  }
}
