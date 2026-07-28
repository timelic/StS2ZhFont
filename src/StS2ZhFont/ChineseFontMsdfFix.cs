using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace StS2ZhFont;

/// <summary>
/// Gives Chinese fonts the same MSDF rendering path that the game's English UI
/// fonts use.  This is intentionally separate from the per-family font choice:
/// it improves rasterisation without deciding which font a control receives.
/// </summary>
internal static class ChineseFontMsdfFix
{
    private const string ChineseLanguageCode = "zhs";
    private const int TargetMsdfPixelRange = 24;
    private const int TargetMsdfSize = 48;

    private static readonly string[] NativeChineseFontPaths =
    [
        "res://themes/fonts/zhs/noto_sans_mono_cjksc_regular_shared.tres",
        "res://themes/fonts/zhs/source_han_serif_sc_bold_shared.tres",
        "res://themes/fonts/zhs/source_han_serif_sc_medium_shared.tres",
    ];

    private static readonly HashSet<string> PatchedFontKeys = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Called for every dynamically loaded replacement before it is assigned to a control.</summary>
    internal static void EnableForReplacement(FontFile fontFile)
    {
        if (EnableMsdf(fontFile))
        {
            ScheduleRefreshVisibleControls();
        }
    }

    internal static void OnSubstituteFontResolved(string language, Font? font)
    {
        if (string.Equals(language, ChineseLanguageCode, StringComparison.OrdinalIgnoreCase)
            && font is not null
            && EnableMsdf(font))
        {
            ScheduleRefreshVisibleControls();
        }
    }

    internal static void OnLanguageChanged(string language)
    {
        if (!string.Equals(language, ChineseLanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        bool changed = false;
        foreach (string path in NativeChineseFontPaths)
        {
            Font? font = ResourceLoader.Load<Font>(path);
            changed |= font is not null && EnableMsdf(font);
        }

        if (changed)
        {
            ScheduleRefreshVisibleControls();
        }
    }

    private static bool EnableMsdf(Font font) => font switch
    {
        FontVariation { BaseFont: FontFile fontFile } => EnableMsdf(fontFile),
        FontFile fontFile => EnableMsdf(fontFile),
        _ => false,
    };

    private static bool EnableMsdf(FontFile fontFile)
    {
        string key = string.IsNullOrWhiteSpace(fontFile.ResourcePath)
            ? $"instance:{fontFile.GetInstanceId()}"
            : fontFile.ResourcePath;

        bool needsChange = !fontFile.MultichannelSignedDistanceField
            || fontFile.MsdfPixelRange < TargetMsdfPixelRange
            || fontFile.MsdfSize < TargetMsdfSize;
        if (!needsChange && PatchedFontKeys.Contains(key))
        {
            return false;
        }

        fontFile.MultichannelSignedDistanceField = true;
        fontFile.MsdfPixelRange = Math.Max(fontFile.MsdfPixelRange, TargetMsdfPixelRange);
        fontFile.MsdfSize = Math.Max(fontFile.MsdfSize, TargetMsdfSize);
        fontFile.ClearCache();
        PatchedFontKeys.Add(key);
        GD.Print($"[StS2ZhFont] Enabled MSDF sharpening for {key}.");
        return true;
    }

    private static void ScheduleRefreshVisibleControls() => Callable.From(RefreshVisibleControls).CallDeferred();

    private static void RefreshVisibleControls()
    {
        if (Engine.GetMainLoop() is not SceneTree { Root: { } root })
        {
            return;
        }

        RefreshVisibleControlsRecursive(root);
    }

    private static void RefreshVisibleControlsRecursive(Node node)
    {
        if (node.HasMethod("RefreshFont"))
        {
            node.Call("RefreshFont");
        }

        if (node is Control control)
        {
            control.UpdateMinimumSize();
            control.QueueRedraw();
        }

        foreach (Node child in node.GetChildren())
        {
            RefreshVisibleControlsRecursive(child);
        }
    }
}

[HarmonyPatch(typeof(FontManager), nameof(FontManager.GetSubstituteFont))]
internal static class FontManagerGetSubstituteFontMsdfPatch
{
    private static void Postfix(string language, ref Font? __result) =>
        ChineseFontMsdfFix.OnSubstituteFontResolved(language, __result);
}

[HarmonyPatch(typeof(LocManager), nameof(LocManager.SetLanguage))]
internal static class LocManagerSetLanguageMsdfPatch
{
    private static void Postfix(string language) => ChineseFontMsdfFix.OnLanguageChanged(language);
}
