using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Element.Application.Mods;
using Element.Application.Settings;
using Element.Configuration;
using Element.Infrastructure.Storage;
using Element.Presentation.Overlay.Canvas;
using Element.Presentation.Overlay.Fonts;
using Element.Presentation.Overlay.Mods;
using Element.Presentation.OverlayEditor;
using Element.Presentation.OverlayEditor.Kinds;
using Element.Presentation.OverlayEditor.ModEditor;
using Element.Presentation.OverlayEditor.Parts.EditorFrame;
using Element.Presentation.Ui.Popovers;
using Element.Presentation.Ui.Theme;
using ElementDiscord.Chat;
using ElementDiscord.Discord.Auth;
using ElementDiscord.Discord.Client;
using ElementDiscord.Discord.Ipc;
using ElementDiscord.Discord.Messages;
using ElementDiscord.Editing.Guide;
using ElementDiscord.Overlay.Pictures;
using ElementDiscord.Overlay.Feed;
using ElementDiscord.Overlay.Settings;
using ElementDiscord.Session;
using ElementUI.Ugui;
using TMPro;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using Color = UnityEngine.Color;

namespace Element.Editor
{
  // Draws the mod's screens and element with Element's own editor in a disposable project, and saves each as a picture.
  public static partial class SettingsPreview
  {
    private const string App = "123456789012345678";
    private static ChatSession _session;
    private static PreviewConnection _connection;

    public static void RenderChat()
    {
      _output = Environment.GetEnvironmentVariable("ELEMENT_DISCORD_PREVIEW");
      _fonts = Path.Combine(_output, "Fonts");
      Directory.CreateDirectory(_fonts);
      PrepareImages();
      ElementUI.Runtime.CheckPlacement = true;
      ElementUI.Runtime.ErrorReported += RecordUiError;
      SpoilerClicks.Pressed = () => null;
      InstalledDiscord();
      PictureLevels();
      GuidePictures.Source = name =>
        File.OpenRead(
          Path.Combine(Environment.GetEnvironmentVariable("ELEMENT_DISCORD_PICTURES"), name + ".jpg")
        );
      try
      {
        ChatScreen(SystemLanguage.Korean, "ko");
        ChatScreen(SystemLanguage.English, "en");
        Assert(_uiErrors.Count == 0, "ElementUI: " + string.Join(" | ", _uiErrors.Select(error => error.ToString())));
        Debug.Log("ELEMENT_DISCORD_PREVIEW_OK " + _checks + " checks");
      }
      finally
      {
        CurrentChat.Session = IdleChatSession.Instance;
        CurrentPictures.Pictures = null;
        UiFonts.ReleaseMaterials();
        ElementUI.Runtime.ErrorReported -= RecordUiError;
        ElementUI.Runtime.CheckPlacement = false;
      }
    }

    // The game runs on this runtime, not on the tests'. An app nobody has must be refused; signs in to nothing.
    private static void InstalledDiscord()
    {
      if (Environment.GetEnvironmentVariable("ELEMENT_DISCORD_INSTALLED") != "1")
        return;
      using var pipe = PipeDialer.Dial();
      Assert(pipe != null, "Discord is running");
      using var rpc = new RpcClient(pipe, (_, _) => { }, () => false);
      try
      {
        rpc.Handshake("100000000000000000");
      }
      catch (RpcError error)
      {
        Assert(error.Closed && error.Code == RpcError.CloseInvalidClientId, error.Message);
        Debug.Log("ELEMENT_DISCORD_INSTALLED on Mono: " + error.Message);
        return;
      }
      Assert(false, "Discord greeted an app that does not exist");
    }

    // What the graphics card holds, level by level: one nobody filled is gray. Then what a large picture costs a frame.
    private static void PictureLevels()
    {
      const int width = 400,
        height = 300;
      var orange = new Color32(240, 150, 80, 255);
      Color32[] pixels = Enumerable.Repeat(orange, width * height).ToArray();
      Texture2D texture = PictureDecoder.From(pixels, width, height);
      Assert(texture.mipmapCount == 9, "Every level: " + texture.mipmapCount);
      for (int level = 0; level < texture.mipmapCount; level++)
      {
        AsyncGPUReadbackRequest held = AsyncGPUReadback.Request(texture, level);
        held.WaitForCompletion();
        Assert(!held.hasError && held.GetData<Color32>().All(pixel => pixel.Equals(orange)), "Level " + level);
      }
      UnityEngine.Object.DestroyImmediate(texture);
      var times = new double[41];
      for (int i = 0; i < times.Length; i++)
      {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        texture = PictureDecoder.From(pixels, width, height);
        times[i] = clock.Elapsed.TotalMilliseconds;
        UnityEngine.Object.DestroyImmediate(texture);
      }
      Array.Sort(times);
      Debug.Log("ELEMENT_DISCORD_PICTURE " + times[20].ToString("0.00") + " ms to upload " + width + "x" + height);
    }

    private static void ChatScreen(SystemLanguage language, string name)
    {
      RDString.language = language;
      bool ko = language == SystemLanguage.Korean;
      string L(string korean, string english) => ko ? korean : english;
      _connection = new PreviewConnection();
      _session = new ChatSession(new PreviewPreferences(), new PreviewReplay(), true, (_, _, _) => _connection, _ => { });
      CurrentChat.Session = _session;
      var pictures = new ChatPictures(new PreviewPictures());
      CurrentPictures.Pictures = pictures;

      TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Font/MAPLESTORY_OTF_BOLD SDF.asset");
      var settings = new ElementSettings();
      SettingsMigrator.Migrate(settings);
      UiTheme.SetHighlight(settings.HighlightColor);
      var host = new OverlayCanvasHost();
      var catalog = new OverlayFontCatalog(
        _fonts,
        new PreviewFontPicker(VerdanaFile),
        Debug.LogWarning,
        (action, exception) => Debug.LogException(exception)
      );
      host.SetFonts(new OverlayFonts(font, font.material, catalog, catalog));
      UseImages(host);
      host.ConfigureLayouts(settings.OverlayLayouts, settings.OverlayStorages);
      var editor = new OverlayEditorScreen(host, font, _ => { }, settings);
      var eventsRoot = new GameObject("Fixture events", typeof(EventSystem));
      Call(eventsRoot.GetComponent<EventSystem>(), "OnEnable");
      editor.Open();
      GameObject root = Session(editor).Root;
      root.SetActive(true);
      var cameraRoot = new GameObject("Chat preview camera", typeof(Camera));
      Camera camera = cameraRoot.GetComponent<Camera>();
      camera.orthographic = true;
      camera.clearFlags = CameraClearFlags.SolidColor;
      camera.backgroundColor = new Color(.25f, .32f, .45f);
      var texture = new RenderTexture(1920, 1080, 24);
      ChatViewport.Size = new Vector2Int(1920, 1080);
      camera.targetTexture = texture;
      var canvases = new[] { host.Root.GetComponent<Canvas>(), root.GetComponent<Canvas>() };
      foreach (Canvas canvas in canvases)
      {
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1;
      }
      canvases[0].planeDistance = 2;
      _refresh = () =>
      {
        Call(editor, "UpdateFrames");
        Settle();
      };
      editor.Resize(1920, 1080);
      Canvas.ForceUpdateCanvases();
      var mods = new PreviewModAssemblies();
      var warnings = new List<string>();
      mods.Add(new ModAssembly("ElementDiscord", typeof(ChatSession).Assembly, () => true));
      host.ModElements = new ModElements(mods, warnings.Add);
      void Save(string file) => SaveFrame(camera, texture, 1920, 1080, name + "-" + file);
      try
      {
        Call(editor, "ToggleAddMenu");
        Settle();
        Press(Rows(AddMenu(editor))[3]);
        Press(
          Rows(Field<ListMenu>(Kind<ModKind>(editor), "_menu").Root)
            .Single(row => row.name == "Add ElementDiscord/discord-chat")
        );
        var element = host.LayoutTargets.OfType<ModOverlayElement>().Last();
        var screen = (ModEditorScreen)Kind<ModKind>(editor).Editor;
        Settle();
        Assert(screen.IsOpen && element.Drawn, "Editor: " + string.Join(" | ", warnings) + string.Join(" | ", _uiErrors));
        var workspace = Field<EditorFramePanel>(screen, "_frame").Root;
        Pressable ButtonWith(string label) =>
          workspace
            .GetComponentsInChildren<Pressable>(false)
            .First(button => button.GetComponentsInChildren<TextMeshProUGUI>(false).Any(t => t.text == label));
        string Working() => Field<string>(screen, "_working");
        long clock = 1000;
        void Apply()
        {
          for (int pass = 0; pass < 2; pass++)
          {
            _session.Tick(clock += 16);
            pictures.Tick(_session.Lines, clock);
            Call(screen, "ApplyPending");
            Field<ElementKit.IEditorPolls>(screen, "_screenPolls").RunPolls();
            float scale = Field<EditorFramePanel>(screen, "_frame").Scale;
            Field<ModPreview>(screen, "_preview").Tick(scale);
            foreach (var variant in Field<System.Collections.IList>(screen, "_variants"))
              ((ModPreview)variant.GetType().GetField("Preview").GetValue(variant))?.Tick(scale);
            Call(screen, "FitVariants");
            Settle();
            SettlePreview(screen);
          }
        }
        void Shows(string text) =>
          Assert(Words((RectTransform)workspace.transform).Any(word => word.Contains(text)), "Shown: " + text + " in " + string.Join(" / ", Words((RectTransform)workspace.transform)));

        Assert(
          Field<ElementKit.IEditorPolls>(screen, "_screenPolls") != null,
          "The screen was built: " + string.Join(" | ", warnings) + string.Join(" | ", _uiErrors)
        );
        Apply();
        Shows(L("Discord 연결", "Connect Discord"));
        Assert(Words(PreviewBody(screen)).Any(word => word.Contains(ChatSamples.For(ko)[^1].Text)), "The sample");
        Save("setup");
        string saving = L("이름·채팅을 리플레이에 저장", "Save names and chat in replays");
        Assert(!_session.Record, "Replays keep nothing until asked");
        Press(ButtonWith(saving));
        Apply();
        Assert(_session.Record, "The replay switch");
        Save("recording");
        Press(ButtonWith(saving));
        Apply();
        foreach (var (tab, file) in new[] { ("글자", "text"), ("이름", "names"), ("배경", "panel") })
        {
          string label = ko ? tab : file == "text" ? "Text" : file == "names" ? "Names" : "Panel";
          Press(ByName<Pressable>(screen.Column.Root, "Option " + label));
          Apply();
          Save(file);
        }
        Press(ByName<Pressable>(screen.Column.Root, "Option " + L("배치", "Layout")));
        Apply();
        foreach (var (look, file) in new[] { (L("밝게", "Light"), "light"), (L("글자만", "Text only"), "clear"), (L("애쉬", "Ash"), "ash") })
        {
          Press(ButtonWith(look));
          Apply();
          Save(file);
          Call(screen, "Undo");
          Apply();
        }
        ByName<SliderDrag>(screen.Column.Root, "Slider " + L("너비", "Width")).Moved(0, true);
        Apply();
        Save("narrow");
        // English words need the row that opens a list, so only Korean has the two choices side by side.
        if (ko)
        {
          Press(ByName<Pressable>(screen.Column.Root, "Option 간략히"));
          Apply();
          Save("compact");
        }
        Press(ButtonWith(L("기본값으로 되돌리기", "Reset to defaults")));
        Apply();
        Assert(Working() == JsonUtility.ToJson(new ChatSettings()), "Reset to defaults");
        Assert(Field<System.Collections.IList>(screen, "_variants").Count == 6, "The second scene and five looks");

        Press(ButtonWith(L("Discord 연결", "Connect Discord")));
        Apply();
        foreach (string step in new[] { "create", "name", "address", "save", "id" })
        {
          Save("guide-" + step);
          if (step == "id")
          {
            string copied = GUIUtility.systemCopyBuffer;
            GUIUtility.systemCopyBuffer = "https://discord.com/developers/applications/" + App + "/oauth2";
            Press(ButtonWith(L("붙여넣기", "Paste")));
            GUIUtility.systemCopyBuffer = copied;
            Apply();
          }
          Press(ButtonWith(L("다음", "Next")));
          Apply();
        }
        Save("guide-sign-in");
        Press(ButtonWith(L("로그인", "Sign in")));
        _connection.State = ConnectionState.SigningIn;
        Apply();
        Shows(L("브라우저에서", "in your browser"));
        Save("signing-in");
        _connection.State = ConnectionState.SignInDenied;
        Apply();
        Save("denied");
        _connection.State = ConnectionState.NeedsChannel;
        _connection.Tokens = new DiscordTokens("a", "r", DateTime.UtcNow.AddDays(7));
        Apply();
        _session.Browse(PreviewConnection.Home);
        Apply();
        Shows(L("채널을 골라요", "Pick a channel"));
        for (int i = 0; i < 4; i++)
          Apply();
        Save("channels");
        Press(ButtonWith("stream-chat"));
        Apply();
        Assert(_session.ChannelId.EndsWith("3"), "Picking a channel ends the guide");
        NamedItem channel = _connection.Channels[0];
        _session.Choose(channel);
        _connection.State = ConnectionState.Live;
        ChatLine[] live = ChatSamples.For(ko)
          .Select((line, i) =>
          {
            ChatLine copy = line.Clone();
            copy.Id = (ulong)i + 1;
            copy.Avatar = line.App ? "" : "a" + line.AuthorId;
            return copy;
          })
          .ToArray();
        _connection.Changes.Enqueue(MessageChange.Page(channel.Id, live));
        for (int i = 0; i < 6; i++)
          Apply();
        Save("live");
        ChatLine[] rich = Rich(ko);
        _connection.Changes.Enqueue(MessageChange.Page(channel.Id, rich));
        Apply();
        for (int i = 0; i < 60; i++)
        {
          pictures.Tick(_session.Lines, clock += 16);
          // GIFs are unpacked beside the game.
          System.Threading.Thread.Sleep(5);
        }
        Apply();
        Save("pictures");
        Press(ByName<Pressable>(screen.Column.Root, "Option " + L("오른쪽", "Right")));
        Apply();
        Save("right");
        Press(ByName<Pressable>(screen.Column.Root, "Option " + L("배경", "Panel")));
        Apply();
        Press(ButtonWith(L("서버 이름", "Server name")));
        Apply();
        Shows("Element");
        Save("server");
        Call(screen, "Undo");
        Press(ByName<Pressable>(screen.Column.Root, "Option " + L("배치", "Layout")));
        Apply();
        Call(screen, "Undo");
        Apply();
        TMP_SubMeshUI[] emoji = PreviewBody(screen).GetComponentsInChildren<TMP_SubMeshUI>(false);
        Assert(emoji.Any(mesh => mesh.spriteAsset != null), "Emoji are drawn as pictures");
        var covered = Covers(PreviewBody(screen));
        Assert(covered.Length == 1, "One covered picture: " + covered.Length);
        Rect at = OnScreen(covered[0], camera);
        SpoilerClicks.Click(at.center - new Vector2(at.width * 6, 0));
        Apply();
        Assert(Covers(PreviewBody(screen)).Length == 1, "A click beside it does nothing");
        SpoilerClicks.Click(at.center);
        for (int i = 0; i < 4; i++)
          Apply();
        Assert(Covers(PreviewBody(screen)).Length == 0, "A click uncovers it");
        Save("uncovered");
        _connection.Changes.Enqueue(MessageChange.Page(channel.Id, WithCards(ko)));
        for (int i = 0; i < 30; i++)
          Apply();
        Shows(L("유저 퇴장", "Member left"));
        Save("cards");
        ChatLine first = WithCards(ko)[0].Clone();
        first.Id++;
        first.Name = "ADOFAI bot";
        first.AuthorId = "8";
        first.Cards = new[] { first.Cards[0] };
        _connection.Changes.Enqueue(MessageChange.Deleted(channel.Id, 900));
        _connection.Changes.Enqueue(MessageChange.Created(channel.Id, first));
        Apply();
        Save("card");
        foreach (var (look, file) in new[] { (L("글자만", "Text only"), "card-clear"), (L("밝게", "Light"), "card-light") })
        {
          Press(ButtonWith(look));
          Apply();
          Save(file);
          Call(screen, "Undo");
          Apply();
        }
        NamedItem decorated = _connection.Channels[4];
        _session.Choose(decorated);
        _connection.UnopenedVoice = true;
        Apply();
        Shows(L("Discord에서 이 채팅을 열면", "Open this chat in Discord"));
        Save("unopened");
        _connection.UnopenedVoice = false;
        _connection.Changes.Enqueue(MessageChange.Page(decorated.Id, rich));
        for (int i = 0; i < 12; i++)
          Apply();
        string[] words = Words((RectTransform)workspace.transform);
        Assert(
          words.Count(word => word.Contains("gif-방") && word.Contains("<sprite")) >= 3 && !words.Any(word => word.Contains("🔒")),
          "Emoji in a channel's name are pictures: " + string.Join(" / ", words)
        );
        Save("emoji-name");
        _session.Choose(channel);
        _connection.Changes.Enqueue(MessageChange.Page(channel.Id, rich));
        for (int i = 0; i < 6; i++)
          Apply();
        Press(ButtonWith("# " + channel.Name));
        Apply();
        Save("switch");
        Press(ButtonWith("off-topic"));
        Apply();
        Assert(_session.ChannelId.EndsWith("4") && _session.Lines.Length == 0, "The channel can be changed at any time");
        _session.Choose(channel);
        _connection.Changes.Enqueue(MessageChange.Page(channel.Id, live));
        Apply();
        foreach (var (state, file) in new[] { (ConnectionState.DiscordClosed, "closed"), (ConnectionState.BadApp, "bad-app") })
        {
          _connection.State = state;
          Apply();
          Save(file);
        }
        _connection.State = ConnectionState.Live;
        Apply();
        Assert(!Working().Contains(App) && !Working().Contains(channel.Id), "Nothing of the account in the settings");
        screen.Close(true, true);
        Settle();
        Select(editor, IndexOf(editor, element));
        Assert(ElementBar(editor).Visible && ElementBar(editor).Model.Target == element, "Toolbar");
        Save("placed");
        _refresh = null;
        root.SetActive(false);
        element.SetPreview(false);
        InGame(element, pictures, ref clock, () => Save("game"));
        root.SetActive(true);
        Assert(warnings.Count == 0, "Host: " + string.Join(" | ", warnings));
      }
      finally
      {
        ChatViewport.Size = null;
        _refresh = null;
        pictures.Dispose();
        _session.Dispose();
        Cleanup(editor, root, eventsRoot, cameraRoot, texture, host);
      }
    }

    private static RectTransform[] Covers(RectTransform body) =>
      body.GetComponentsInChildren<TextMeshProUGUI>(false)
        .Where(text => text.text is "스포일러" or "SPOILER")
        .Select(text => text.rectTransform)
        .ToArray();

    private static Rect OnScreen(RectTransform place, Camera camera)
    {
      var corners = new Vector3[4];
      place.GetWorldCorners(corners);
      Vector2 a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]),
        b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
      return new Rect(a, b - a);
    }

    // What the reader makes of names in fancy letters, emoji, pictures and a forwarded message.
    private static ChatLine[] Rich(bool ko)
    {
      ulong id = 100;
      ChatLine Line(string name, string text, params ChatMedia[] media) =>
        new()
        {
          Id = ++id,
          AuthorId = name.Length.ToString(),
          Name = ChatText.Clean(name, 40),
          Text = ChatEmoji.Mark(text),
          Media = media,
          Color = 0x2ECC71,
          Sent = new DateTime(2026, 1, 1, 20, 30, 0),
        };
      ChatMedia Media(MediaKind kind, int width, int height, string file, bool spoiler = false) =>
        new()
        {
          Kind = kind,
          Address = "https://media.discordapp.net/" + file + "?" + width + "x" + height,
          Width = width,
          Height = height,
          Spoiler = spoiler,
        };
      ChatLine forwarded = Line("Forward", "");
      forwarded.Note = ChatNote.Forwarded;
      return new[]
      {
        Line("𝐒𝐤𝐲𝐋𝐢𝐧𝐞", (ko ? "안녕 😀 " : "hello 😀 ") + ChatEmoji.Server("123456789", "wave") + "👨‍💻 ❤️"),
        forwarded,
        Line("모래🌸", ko ? "사진 한 장" : "one picture", Media(MediaKind.Picture, 400, 225, "one.png")),
        Line(
          "하늘하늘",
          "",
          Media(MediaKind.Picture, 300, 300, "a.png"),
          Media(MediaKind.Video, 400, 225, "b.png"),
          Media(MediaKind.Picture, 200, 300, "c.png", true)
        ),
        Line("GIF", "", Media(MediaKind.Animation, 48, 32, "clip.gif"), Media(MediaKind.Picture, 100, 100, "gone.png")),
      };
    }

    private static ChatLine[] WithCards(bool ko)
    {
      ChatMedia Media(int width, int height) =>
        new() { Address = "https://media.discordapp.net/card.png?" + width + "x" + height, Width = width, Height = height };
      string channel = ChatLine.MentionStart + (ko ? "#자유 통화방" : "#dorm") + ChatLine.MentionEnd;
      const string icon = "https://images-ext-1.discordapp.net/icon.png";
      return new[]
      {
        new ChatLine
        {
          Id = 900,
          AuthorId = "7",
          Name = "Log bot",
          App = true,
          Sent = new DateTime(2026, 1, 1, 20, 35, 0),
          Cards = new[]
          {
            new ChatCard
            {
              Color = 0xDD5F53,
              Author = "sky_11",
              AuthorIcon = icon,
              Title = ko ? "유저 퇴장" : "Member left voice channel",
              Text = "sky_11 left " + channel,
              Foot = "ID: 1234",
              Time = DateTime.Today.AddHours(20.5),
            },
            new ChatCard
            {
              Color = 0x43E08C,
              Title = ko ? "여러 줄과 필드" : "Lines and fields",
              Text = "one\ntwo\nthree",
              Fields = new[] { new ChatCardField { Name = "Level", Value = "20.5" } },
              Thumbnail = Media(80, 80),
              Image = Media(400, 120),
              Foot = "sand",
              FootIcon = icon,
            },
          },
        },
      };
    }

    private static void InGame(ModOverlayElement element, ChatPictures pictures, ref long clock, Action save)
    {
      long now = clock;
      void Frame()
      {
        _session.Tick(now += 4);
        pictures.Tick(_session.Lines, now);
        element.Refresh(default, false);
      }
      for (int i = 0; i < 6; i++)
      {
        Frame();
        Settle();
      }
      save();
      Assert(Words(Body(element)).Length > 6, "Live rows in the game");
      for (int i = 0; i < 200; i++)
        Frame();
      using (
        var recorder = ProfilerRecorder.StartNew(
          ProfilerCategory.Memory,
          "GC.Alloc",
          4096,
          ProfilerRecorderOptions.CollectOnlyOnCurrentThread
        )
      )
      {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int i = 0; i < 2000; i++)
          Frame();
        double micros =
          (System.Diagnostics.Stopwatch.GetTimestamp() - started)
          * (1e6 / System.Diagnostics.Stopwatch.Frequency / 2000);
        recorder.Stop();
        Debug.Log($"ELEMENT_DISCORD_FRAME {recorder.Count} allocations in 2000 quiet frames, {micros:F2} us each");
        Assert(recorder.Count == 0, "A quiet frame allocates nothing");
      }
      foreach (ChatLine line in _session.Lines.ToArray())
        _connection.Changes.Enqueue(MessageChange.Deleted(_session.ChannelId, line.Id));
      for (int i = 0; i < 4; i++)
      {
        Frame();
        Settle();
      }
      Assert(Words(Body(element)).Length == 0, "Without messages nothing shows");
      Assert(Mathf.Abs(Body(element).sizeDelta.y - 400) < 1, "But its place is kept: " + Body(element).sizeDelta);
      clock = now;
    }

    private sealed class PreviewReplay : IChatReplay
    {
      public bool Available => true;
      public bool Playing => false;
      public bool LimitReached => false;
      public bool Record { get; set; }
      public ChatLine[] Display => Array.Empty<ChatLine>();
      public long NowMs => 0;

      public void Tick(long liveMs) { }

      public void Publish(ChatLine[] lines, long liveMs) { }

      public void Expire() { }

      public void Dispose() { }
    }

    private sealed class PreviewPreferences : IChatPreferences
    {
      public string ClientId { get; set; } = "";
      public string Tokens { get; set; } = "";
      public string Channel { get; set; } = "";
      public string ChannelName { get; set; } = "";
      public bool SaveChatInReplays { get; set; }
    }

    private sealed class PreviewConnection : IDiscordConnection
    {
      public const string Home = "300000000000000001";
      public readonly Queue<MessageChange> Changes = new();
      public DiscordTokens Tokens;

      public ConnectionState State { get; set; }
      public string ChannelName => "";
      public string ServerName => "Element";
      public bool UnopenedVoice { get; set; }
      public NamedItem[] Servers { get; } =
      {
        new(Home, "Element", "https://cdn.discordapp.com/icons/1/a.png"),
        new("300000000000000002", "📢 얼불춤 커뮤니티"),
        new("300000000000000003", "A server with quite a long name to cut"),
      };
      public NamedItem[] Channels { get; } =
        new[] { "일반", "공지사항", "stream-chat", "off-topic", "🔒┃gif-방" }
          .Select((name, i) => new NamedItem("40000000000000000" + (i + 1), name, voice: i == 4))
          .ToArray();

      public void SignIn() { }

      public string Server { get; private set; } = "";

      public void Browse(string server) => Server = server;

      public void Choose(string channel) { }

      public bool TryTake(out MessageChange change) => Changes.TryDequeue(out change);

      public bool TryTakeTokens(out DiscordTokens tokens)
      {
        tokens = Tokens;
        Tokens = null;
        return tokens != null;
      }

      public bool TryTakeAddress(out string address)
      {
        address = null;
        return false;
      }

      public void Dispose() { }
    }

    // Pictures made here, in two colors, so a cut or a stretch shows. The GIF is the tests' own.
    private sealed class PreviewPictures : IPictureSource
    {
      private readonly Queue<(string, byte[])> _made = new();

      public void Request(string address) => _made.Enqueue((address, Make(address)));

      private static byte[] Make(string address)
      {
        if (address.Contains("gone"))
          return null;
        if (address.Contains("clip.gif"))
          return File.ReadAllBytes(Environment.GetEnvironmentVariable("ELEMENT_DISCORD_TEST_GIF"));
        int query = address.IndexOf("?");
        string[] size = query < 0 ? new string[0] : address.Substring(query + 1).Split('x');
        int width = size.Length == 2 ? int.Parse(size[0]) : 80,
          height = size.Length == 2 ? int.Parse(size[1]) : 80;
        bool emoji = address.Contains("emoji");
        var picture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
          picture.SetPixel(
            x,
            y,
            emoji && new Vector2(x - width / 2, y - height / 2).magnitude > width / 2 ? Color.clear
              : emoji ? new Color(1, .8f, .3f)
              : (x / 20 + y / 20) % 2 == 0 ? new Color(.95f, .6f, .3f)
              : new Color(.3f, .5f, .9f)
          );
        byte[] png = picture.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(picture);
        return png;
      }

      public bool TryTake(out string address, out byte[] data)
      {
        bool took = _made.TryDequeue(out var next);
        (address, data) = next;
        return took;
      }

      public void Dispose() { }
    }
  }
}
