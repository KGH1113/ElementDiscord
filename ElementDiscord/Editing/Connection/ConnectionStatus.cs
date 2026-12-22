using ElementDiscord.Chat;
using ElementDiscord.Overlay.Pictures;
using ElementDiscord.Session;
using ElementKit;

namespace ElementDiscord.Editing.Connection;

// What the session says, read once a frame while the panel shows.
internal sealed class ConnectionStatus
{
  private ConnectionStatus() { }

  public Polled<bool> Active { get; private set; }
  public Polled<ConnectionState> State { get; private set; }
  public Polled<string> ChannelId { get; private set; }
  public Polled<string> Channel { get; private set; }
  public Polled<string> Server { get; private set; }
  public Polled<NamedItem[]> Servers { get; private set; }

  // Null while they are on their way.
  public Polled<NamedItem[]> Channels { get; private set; }
  public Polled<bool> HasChat { get; private set; }
  public Polled<bool> UnopenedVoice { get; private set; }
  public Polled<int> Pictures { get; private set; }

  public static ConnectionStatus Poll<T>(EditorViewModel<T> vm)
    where T : class, new() =>
    new()
    {
      Active = vm.Poll(() => CurrentChat.Session.Active),
      State = vm.Poll(() => CurrentChat.Session.Status),
      ChannelId = vm.Poll(() => CurrentChat.Session.ChannelId),
      Channel = vm.Poll(() => CurrentChat.Session.ChannelName),
      Server = vm.Poll(() => CurrentChat.Session.Server),
      Servers = vm.Poll(() => CurrentChat.Session.Servers),
      Channels = vm.Poll(() => CurrentChat.Session.Channels),
      HasChat = vm.Poll(() => CurrentChat.Session.Display.Length != 0),
      UnopenedVoice = vm.Poll(() => CurrentChat.Session.UnopenedVoice),
      Pictures = vm.Poll(() => CurrentPictures.Revision),
    };
}
