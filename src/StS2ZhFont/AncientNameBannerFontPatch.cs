using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace StS2ZhFont;

/// <summary>
/// Prevents the game's per-control Chinese override from hiding the installed
/// shared fonts. Also keeps the one Ancient-name layout correction that cannot
/// be expressed on the shared Spectral resource without moving every label.
/// </summary>
[HarmonyPatch(typeof(FontControlUtils), nameof(FontControlUtils.ApplyLocaleFontSubstitution))]
internal static class SharedThemeFontControlPatch
{
    private const float BaselineOffset = -0.40f;

    private static FontVariation? titleFont;
    private static readonly Dictionary<ulong, (Control Control, StringName ThemeFontName)> TitleOverrides = new();

    internal static void ResetCachedTitleFont()
    {
        foreach ((Control control, StringName themeFontName) in TitleOverrides.Values)
        {
            if (GodotObject.IsInstanceValid(control))
            {
                control.RemoveThemeFontOverride(themeFontName);
            }
        }

        TitleOverrides.Clear();
        titleFont = null;
    }

    private static bool Prefix(Control control, StringName themeFontName)
    {
        if (!SharedFontThemeManager.IsInstalled)
        {
            string? language = LocManager.Instance?.Language;
            if (string.Equals(
                language,
                SharedFontThemeManager.ChineseLanguageCode,
                StringComparison.OrdinalIgnoreCase))
            {
                SharedFontThemeManager.SynchronizeLanguage(
                    SharedFontThemeManager.ChineseLanguageCode);
            }
        }

        if (!SharedFontThemeManager.IsInstalled)
        {
            // The shared install failed, or this is not Simplified Chinese.
            // Let the game perform its normal locale substitution.
            return true;
        }

        if (!IsAncientNameTitle(control))
        {
            // Only suppress the game's per-control locale override when this
            // particular shared theme resource has a selected replacement.
            // This keeps the three font choices independent: a family set to
            // the default can still use the game's normal Chinese fallback.
            if (SharedFontThemeManager.UsesCustomReplacement(
                    control.GetThemeFont(themeFontName)))
            {
                return false;
            }

            // A previous locale refresh may have left the native substitute
            // as a control override. Remove it before inspecting the inherited
            // theme font, but preserve an override that already resolves to
            // one of our active replacements.
            control.RemoveThemeFontOverride(themeFontName);
            return !SharedFontThemeManager.UsesCustomReplacement(
                control.GetThemeFont(themeFontName));
        }

        string? replacementFilename = SharedFontThemeManager.SelectedSpectralReplacementFilename;
        if (replacementFilename is null)
        {
            return true;
        }

        FontFile? replacement = SharedFontThemeManager.GetLoadedReplacement(replacementFilename);
        if (replacement is null)
        {
            return true;
        }

        bool useFallback = CustomFontStorage.IsCustomSourceKey(replacementFilename);
        Font? baseFont = replacement;
        if (useFallback)
        {
            // Custom fonts are Chinese fallbacks elsewhere in the shared
            // theme. Keep that behavior for the title's baseline-adjusted
            // variation too, so its Latin text still comes from Spectral.
            control.RemoveThemeFontOverride(themeFontName);
            baseFont = control.GetThemeFont(themeFontName);
        }

        if (baseFont is null)
        {
            return true;
        }

        if (titleFont is null || titleFont.BaseFont != baseFont)
        {
            titleFont = new FontVariation
            {
                BaseFont = baseFont,
                BaselineOffset = BaselineOffset,
            };
        }

        Godot.Collections.Array<Font> fallbacks = new();
        if (useFallback)
        {
            fallbacks.Add(replacement);
            Font? nativeFallback = SharedFontThemeManager.GetNativeChineseFallback(FontType.Bold);
            if (nativeFallback is not null)
            {
                fallbacks.Add(nativeFallback);
            }

            if (baseFont is FontVariation baseVariation)
            {
                foreach (Font fallback in baseVariation.Fallbacks)
                {
                    if (!fallbacks.Contains(fallback))
                    {
                        fallbacks.Add(fallback);
                    }
                }
            }
        }

        if (titleFont.Fallbacks.Count != fallbacks.Count
            || (fallbacks.Count > 0 && titleFont.Fallbacks[0] != fallbacks[0]))
        {
            titleFont.Fallbacks = fallbacks;
            titleFont.EmitChanged();
        }

        control.AddThemeFontOverride(themeFontName, titleFont);
        TitleOverrides[control.GetInstanceId()] = (control, themeFontName);
        return false;
    }

    private static bool IsAncientNameTitle(Control control)
    {
        if (control.Name != "Title")
        {
            return false;
        }

        Node? epithet = control.GetParent();
        return epithet?.Name == "Epithet"
            && epithet.GetParent()?.Name == "AncientNameBanner";
    }
}
