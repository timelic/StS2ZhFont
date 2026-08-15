using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace StS2ZhFont;

/// <summary>
/// Preserves shared-font replacements and composes native Chinese fallback
/// fonts at the per-control FontType requested by the game. Also keeps the one
/// Ancient-name layout correction that cannot be expressed on the shared
/// Spectral resource without moving every label.
/// </summary>
[HarmonyPatch(typeof(FontControlUtils), nameof(FontControlUtils.ApplyLocaleFontSubstitution))]
internal static class SharedThemeFontControlPatch
{
    private const float BaselineOffset = -0.40f;

    private static FontVariation? titleFont;
    private static readonly Dictionary<ulong, (Control Control, StringName ThemeFontName)> TitleOverrides = new();
    private static readonly Dictionary<
        (ulong ControlId, string ThemeFontName),
        NativeOverrideState> NativeOverrides = new();

    private sealed class NativeOverrideState
    {
        internal required Control Control { get; init; }
        internal required StringName ThemeFontName { get; init; }
        internal required Font OriginalEnglishFont { get; init; }
        internal required bool HadOriginalOverride { get; init; }
        internal required Font HybridFont { get; init; }
    }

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

    internal static void ResetNativeChineseOverrides()
    {
        foreach (NativeOverrideState state in NativeOverrides.Values)
        {
            Control control = state.Control;
            StringName themeFontName = state.ThemeFontName;
            if (!GodotObject.IsInstanceValid(control)
                || control.GetThemeFont(themeFontName) != state.HybridFont)
            {
                continue;
            }

            // The original English face can itself be a control-level theme
            // override (MegaLabel does this in _Ready). Restore that exact
            // override instead of merely removing our wrapper and exposing a
            // lower-level Chinese theme font.
            if (state.HadOriginalOverride)
            {
                control.AddThemeFontOverride(themeFontName, state.OriginalEnglishFont);
            }
            else
            {
                control.RemoveThemeFontOverride(themeFontName);
            }
        }

        NativeOverrides.Clear();
        SharedFontThemeManager.ClearNativeChineseWithNativeEnglishCache();
    }

    private static bool Prefix(Control control, FontType fontType, StringName themeFontName)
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

        bool isAncientNameTitle = IsAncientNameTitle(control);
        Font? currentFont = control.GetThemeFont(themeFontName);
        if (!isAncientNameTitle
            && SharedFontThemeManager.UsesCustomReplacement(currentFont))
        {
            // Keep a control-level replacement that is already managed by the
            // shared-font path. This keeps the existing replacement behavior
            // independent from the native hybrid path below.
            return false;
        }

        (ulong ControlId, string ThemeFontName) key =
            (control.GetInstanceId(), themeFontName.ToString());
        NativeOverrides.TryGetValue(key, out NativeOverrideState? previousNativeOverride);

        // Capture the English source before touching the control override. In
        // particular, the first locale pass normally sees the game's own
        // control-level English variation here. Removing it first loses the
        // family selection and leaves only the game's Chinese substitute.
        Font? originalEnglishFont = previousNativeOverride?.OriginalEnglishFont;
        bool hadOriginalOverride = previousNativeOverride?.HadOriginalOverride
            ?? control.HasThemeFontOverride(themeFontName);
        if (originalEnglishFont is null
            && SharedFontThemeManager.UsesNativeChineseWithNativeEnglish(currentFont))
        {
            originalEnglishFont = currentFont;
        }

        if (originalEnglishFont is null)
        {
            // This is either a previous game locale override or an ordinary
            // control that does not use a selected native-English family.
            // Resolve the inherited theme font only after preserving the
            // useful control-level source above.
            control.RemoveThemeFontOverride(themeFontName);
            originalEnglishFont = control.GetThemeFont(themeFontName);
        }

        if (originalEnglishFont is not null
            && SharedFontThemeManager.UsesNativeChineseWithNativeEnglish(originalEnglishFont))
        {
            FontVariation? combinedFont =
                SharedFontThemeManager.GetNativeChineseWithNativeEnglishFont(
                    originalEnglishFont,
                    fontType);
            if (combinedFont is null)
            {
                // Let the game use its normal substitute if the requested
                // native font slot cannot be loaded.
                return true;
            }

            control.AddThemeFontOverride(themeFontName, combinedFont);
            NativeOverrides[key] = new NativeOverrideState
            {
                Control = control,
                ThemeFontName = themeFontName,
                OriginalEnglishFont = originalEnglishFont,
                HadOriginalOverride = hadOriginalOverride,
                HybridFont = combinedFont,
            };
            return false;
        }

        // Keep the value resolved after the possible removal above for the
        // ordinary shared-replacement and Ancient-name paths.
        Font? inheritedFont = originalEnglishFont;

        if (!isAncientNameTitle)
        {
            // A family set to the default can still use the game's normal
            // Chinese fallback. A selected replacement has already been
            // handled by the shared resource mutation.
            return !SharedFontThemeManager.UsesCustomReplacement(inheritedFont);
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
            baseFont = inheritedFont;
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

            foreach (Font fallback in SharedFontThemeManager.CopyEffectiveFallbacks(baseFont))
            {
                if (!fallbacks.Contains(fallback))
                {
                    fallbacks.Add(fallback);
                }
            }
        }

        if (!FallbacksEqual(titleFont.Fallbacks, fallbacks))
        {
            titleFont.Fallbacks = fallbacks;
            titleFont.EmitChanged();
        }

        control.AddThemeFontOverride(themeFontName, titleFont);
        TitleOverrides[control.GetInstanceId()] = (control, themeFontName);
        return false;
    }

    private static bool FallbacksEqual(
        Godot.Collections.Array<Font> left,
        Godot.Collections.Array<Font> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (int index = 0; index < left.Count; index++)
        {
            if (left[index] != right[index])
            {
                return false;
            }
        }

        return true;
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
