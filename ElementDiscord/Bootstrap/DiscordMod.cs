using System;
using ElementDiscord.Discord.Auth;
using ElementDiscord.Discord.Client;
using ElementDiscord.Discord.Ipc;
using ElementDiscord.Discord.Pictures;
using ElementDiscord.Overlay.Pictures;
using ElementDiscord.Replay;
using ElementDiscord.Session;
using UnityEngine;

namespace ElementDiscord.Bootstrap;

// The composition root: makes the parts of the mod, connects them, and starts, ticks and stops the session.
internal sealed class DiscordMod
{
  private readonly Action<string> _warn;

  // Outlives a session: a worker told to stop may still be finishing a request.
  private readonly TokenEndpoint _endpoint = new();
  private ChatSession _session;
  private ChatPictures _pictures;
  private IDisposable _placement;

  public DiscordMod(Action<string> warn) => _warn = warn;

  public void Start()
  {
    if (_session == null)
    {
      _session = new ChatSession(
        new ChatPreferences(_warn),
        new ChatReplay(_warn),
        OverlayPlacement.HasPlacedOverlay(),
        (clientId, tokens, channel) =>
          new DiscordConnection(clientId, tokens, channel, _endpoint, PipeDialer.Dial, _warn),
        Application.OpenURL
      );
      CurrentChat.Session = _session;
      _pictures = new ChatPictures(new PictureDownloads(_warn));
      CurrentPictures.Pictures = _pictures;
    }
    _placement ??= OverlayPlacement.Watch(placed => _session?.PlacementChanged(placed));
  }

  public void Tick()
  {
    if (_session == null)
      return;
    _session.Tick();
    _pictures.Tick(_session.Lines, (long)(Time.realtimeSinceStartupAsDouble * 1000));
  }

  public void Stop()
  {
    _placement?.Dispose();
    _placement = null;
    _session?.Dispose();
    _session = null;
    CurrentChat.Session = IdleChatSession.Instance;
    CurrentPictures.Pictures = null;
    _pictures?.Dispose();
    _pictures = null;
  }
}
