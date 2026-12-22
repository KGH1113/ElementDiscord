using System;
using ElementDiscord.Chat;
using UnityEngine;

namespace ElementDiscord.Overlay.Pictures;

// All the pictures of one session. Game thread.
internal sealed class ChatPictures : IChatPictures, IDisposable
{
  private const int Avatars = 128,
    // Discord lets one account into this many servers.
    Servers = 200;

  private readonly PictureLoader _loader;
  private readonly PictureShelf _avatars;
  private readonly PictureShelf _icons;
  private readonly MediaShelf _media;
  private readonly EmojiSheet _emoji;

  public int Revision { get; private set; }

  public ChatPictures(IPictureSource source)
  {
    _loader = new PictureLoader(source);
    _avatars = new PictureShelf(_loader, RoundPicture.Decode, Avatars, Changed);
    _icons = new PictureShelf(_loader, PictureDecoder.Whole, Servers, Changed);
    _media = new MediaShelf(_loader, Changed);
    _emoji = new EmojiSheet(_loader, Changed);
  }

  public Texture Avatar(ChatLine line) =>
    line.Avatar.Length == 0
      ? null
      : _avatars.Of("https://cdn.discordapp.com/avatars/" + line.AuthorId + "/" + line.Avatar + ".png?size=80");

  public Texture Round(string address) => _avatars.Of(address);

  public Texture Icon(string address) => _icons.Of(address);

  public Texture Media(ChatMedia media) => _media.Of(media);

  public bool Covered(ChatMedia media) => _media.Covered(media);

  public void Uncover(ChatMedia media) => _media.Uncover(media);

  public string Emoji(string key) => _emoji.Tag(key);

  // lines: the channel's newest messages.
  public void Tick(ChatLine[] lines, long nowMs)
  {
    _loader.Tick();
    _media.Tick(lines, nowMs);
    _emoji.Tick(nowMs);
    SpoilerClicks.Tick();
  }

  public void Dispose()
  {
    _loader.Dispose();
    _avatars.Dispose();
    _icons.Dispose();
    _media.Dispose();
    _emoji.Dispose();
  }

  private void Changed() => Revision++;
}
