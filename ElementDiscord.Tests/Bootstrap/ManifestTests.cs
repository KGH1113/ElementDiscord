using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Element.Updates;
using ElementDiscord.Bootstrap;
using ElementDiscord.Overlay;
using ElementDiscord.Overlay.Settings;
using ElementDiscord.Session;
using static ElementDiscord.Tests.Support.Asserts;

namespace ElementDiscord.Tests.Bootstrap;

internal static class ManifestTests
{
  public static void Run()
  {
    using var info = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Info.json")));
    string Read(string property) => info.RootElement.GetProperty(property).GetString();
    var assembly = typeof(ChatSession).Assembly;
    Check(
      assembly.GetName().Name + ".dll" == Read("AssemblyName")
        && assembly.GetName().Version.ToString(3) == Read("Version"),
      "assembly name/version mismatch"
    );
    Check(
      Read("EntryMethod") == typeof(ElementDiscord.Main).FullName + "." + nameof(ElementDiscord.Main.Load)
        && typeof(ElementDiscord.Main).GetMethod("Load")?.ReturnType == typeof(bool),
      "UMM entry"
    );
    Check(
      Read("Id") == ModIdentity.Id && Read("EntryMethod") == ModIdentity.EntryMethod,
      "the launcher and the updater serve this mod"
    );
    var element = typeof(ChatElement).GetCustomAttribute<ElementKit.ElementAttribute>();
    Check(
      element != null
        && Read("Id") + "/" + element.Key == "ElementDiscord/discord-chat"
        && element.BuiltWith == ElementKit.Kit.ApiVersion
        && element.Scales
        && !element.ScreenSurface,
      "ElementKit registration"
    );
    Check(
      info.RootElement.GetProperty("ElementKit").GetInt32() == element.BuiltWith,
      "Info.json names another ElementKit than the build needs, and beside an older Element an update must wait"
    );
    Check(Read("Id") + "/" + element.Key == OverlayPlacement.TemplateId, "placements are looked up under the element");
    Check(
      Array.TrueForAll(
        typeof(ChatSettings).GetFields(),
        // A switch names no one.
        f =>
          f.FieldType == typeof(bool)
          || (!f.Name.Contains("Client") && !f.Name.Contains("Token") && !f.Name.Contains("Id") && !f.Name.Contains("Server"))
      ),
      "session leaks into settings"
    );
  }
}
