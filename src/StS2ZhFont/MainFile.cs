using Godot;
using System.Reflection;
using BaseLib.Config;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Modding;

namespace StS2ZhFont;

[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public static string ModId { get; } =
        Assembly.GetExecutingAssembly().GetName().Name ?? "StS2ZhFont";

    public static void Initialize()
    {
        ModConfigRegistry.Register(ModId, new StS2ZhFontConfig());

        Harmony harmony = new(ModId);
        harmony.PatchAll();

        // Normally TriggerLocaleChange will run after initialization. This
        // also covers a saved Simplified Chinese session that is already at
        // the locale hook by the time this initializer executes.
        SharedFontThemeManager.SynchronizeLanguage(LocManager.Instance?.Language ?? string.Empty);
    }
}
