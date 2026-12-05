using BaseLib.Config;
using HarmonyLib;

namespace StS2ZhFont;

public static class BaseLibBridge
{
    public static void Initialize(string modId)
    {
        var properties = typeof(StS2ZhFontConfig).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly);
        var before = properties.Select(p => p.GetValue(null)).ToArray();
        var config = new StS2ZhFontConfig();
        FontSettingsState.Save = config.Save;
        ModConfigRegistry.Register(modId, config);
        new Harmony($"{modId}.BaseLibBridge").PatchAll(typeof(BaseLibBridge).Assembly);
        if (!properties.Select(p => p.GetValue(null)).SequenceEqual(before))
            SharedFontThemeManager.RefreshConfiguredOptions();
    }
}
