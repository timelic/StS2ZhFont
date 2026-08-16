using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.addons.mega_text;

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
    private const int DefaultAutoSizeMaxFont = 100;

    private static FontVariation? titleFont;
    private static readonly Dictionary<ulong, (Control Control, StringName ThemeFontName)> TitleOverrides = new();
    private static readonly Dictionary<ulong, AutoSizeOverrideState> AutoSizeOverrides = new();
    private static readonly Dictionary<
        (ulong ControlId, string ThemeFontName),
        NativeOverrideState> NativeOverrides = new();
    private static readonly Dictionary<ulong, Control> TrackedControls = new();

    private sealed class NativeOverrideState
    {
        internal required Control Control { get; init; }
        internal required StringName ThemeFontName { get; init; }
        internal required Font OriginalEnglishFont { get; init; }
        internal required FontType FontType { get; init; }
        internal required bool HadOriginalOverride { get; init; }
        internal required FontVariation HybridFont { get; init; }
    }

    private sealed class AutoSizeOverrideState
    {
        internal required Control Control { get; init; }
        internal required int OriginalMaxFontSize { get; init; }
        internal required int AppliedMaxFontSize { get; init; }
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
            if (GodotObject.IsInstanceValid(control)
                && control.GetThemeFont(themeFontName) == state.HybridFont)
            {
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

            ReleaseNativeOverride(state);
        }

        NativeOverrides.Clear();
        SharedFontThemeManager.ClearNativeChineseWithNativeEnglishCache();
        ResetAutoSizeOverrides();
    }

    private static bool Prefix(Control control, FontType fontType, StringName themeFontName)
    {
        if (!SharedFontThemeManager.IsInstalled)
        {
            string? language = LocManager.Instance?.Language;
            if (SharedFontThemeManager.IsSupportedChineseLanguage(language))
            {
                SharedFontThemeManager.SynchronizeLanguage(language!);
            }
        }

        if (!SharedFontThemeManager.IsInstalled)
        {
            // The shared install failed, or this is not a supported Chinese
            // locale.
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
            StabilizeAutoSize(control, themeFontName);
            return false;
        }

        (ulong ControlId, string ThemeFontName) key =
            (control.GetInstanceId(), themeFontName.ToString());
        NativeOverrides.TryGetValue(key, out NativeOverrideState? previousNativeOverride);
        if (previousNativeOverride is not null
            && (!GodotObject.IsInstanceValid(previousNativeOverride.Control)
                || previousNativeOverride.Control != control))
        {
            // Instance IDs are normally unique for the lifetime of a session,
            // but a recycled ID must never inherit another control's font
            // state if the old TreeExiting signal was missed.
            RemoveStaleNativeOverride(key, previousNativeOverride);
            previousNativeOverride = null;
        }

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
            StabilizeAutoSize(control, themeFontName);
            TrackControlLifecycle(control);
            bool reusesPreviousNativeOverride = previousNativeOverride is not null
                && previousNativeOverride.OriginalEnglishFont == originalEnglishFont
                && previousNativeOverride.FontType == fontType
                && previousNativeOverride.HybridFont == combinedFont;
            if (!reusesPreviousNativeOverride)
            {
                if (previousNativeOverride is not null)
                {
                    ReleaseNativeOverride(previousNativeOverride);
                }

                SharedFontThemeManager.RetainNativeChineseWithNativeEnglishFont(
                    originalEnglishFont,
                    fontType,
                    combinedFont);
            }

            NativeOverrides[key] = new NativeOverrideState
            {
                Control = control,
                ThemeFontName = themeFontName,
                OriginalEnglishFont = originalEnglishFont,
                FontType = fontType,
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

        bool useFallback = SharedFontThemeManager.SelectedSpectralUsesNativeChineseFallback;
        Font? baseFont = replacement;
        if (useFallback)
        {
            // Keep the selected Chinese face as a fallback so Latin text and
            // digits continue to come from the game's original English face.
            baseFont = inheritedFont;
        }

        if (baseFont is null)
        {
            return true;
        }

        // Ancient-name layout corrections are applied to Title.Position by
        // AncientNameBannerLayoutPatch, per banner animation state. Do not
        // shift the font baseline here; that would affect both states.
        const float baselineOffset = 0f;
        if (titleFont is null
            || titleFont.BaseFont != baseFont
            || titleFont.BaselineOffset != baselineOffset)
        {
            titleFont = new FontVariation
            {
                BaseFont = baseFont,
                BaselineOffset = baselineOffset,
            };
        }

        Godot.Collections.Array<Font> fallbacks = new();
        if (useFallback)
        {
            fallbacks.Add(replacement);
        }

        // Always keep the current locale's native face available for
        // characters outside the bundled subset. When native English is
        // enabled, the selected replacement is the first fallback so the
        // original Latin face remains primary.
        Font? nativeFallback = SharedFontThemeManager.GetNativeChineseFallback(FontType.Bold);
        if (nativeFallback is not null && !fallbacks.Contains(nativeFallback))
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

        if (!FallbacksEqual(titleFont.Fallbacks, fallbacks))
        {
            titleFont.Fallbacks = fallbacks;
            titleFont.EmitChanged();
        }

        control.AddThemeFontOverride(themeFontName, titleFont);
        StabilizeAutoSize(control, themeFontName);
        TrackControlLifecycle(control);
        TitleOverrides[control.GetInstanceId()] = (control, themeFontName);
        return false;
    }

    // Game scenes commonly leave this at MegaLabel's default (100).  Once a
    // managed font invalidates layout, an unbounded auto-size pass can grow a
    // compact numeric label all the way to that default.  Keep the upper bound
    // at the scene's authored size while this mod owns the font replacement.
    private static void StabilizeAutoSize(Control control, StringName themeFontName)
    {
        if (control is MegaLabel megaLabel
            && megaLabel.AutoSizeEnabled
            && megaLabel.MaxFontSize == DefaultAutoSizeMaxFont
            && themeFontName == ThemeConstants.Label.Font
            && control.HasThemeFontSizeOverride(ThemeConstants.Label.FontSize))
        {
            int authoredSize = control.GetThemeFontSize(ThemeConstants.Label.FontSize);
            if (authoredSize < DefaultAutoSizeMaxFont)
            {
                int cappedSize = Math.Max(megaLabel.MinFontSize, authoredSize);
                RememberAndApplyAutoSizeCap(control, megaLabel.MaxFontSize, cappedSize);
            }

            return;
        }

        if (control is not MegaRichTextLabel richTextLabel
            || !richTextLabel.AutoSizeEnabled
            || richTextLabel.MaxFontSize != DefaultAutoSizeMaxFont
            || themeFontName != ThemeConstants.RichTextLabel.NormalFont
            || !control.HasThemeFontSizeOverride(ThemeConstants.RichTextLabel.NormalFontSize))
        {
            return;
        }

        int richAuthoredSize = control.GetThemeFontSize(
            ThemeConstants.RichTextLabel.NormalFontSize);
        if (richAuthoredSize < DefaultAutoSizeMaxFont)
        {
            int cappedSize = Math.Max(
                richTextLabel.MinFontSize,
                richAuthoredSize);
            RememberAndApplyAutoSizeCap(control, richTextLabel.MaxFontSize, cappedSize);
        }
    }

    private static void RememberAndApplyAutoSizeCap(
        Control control,
        int originalMaxFontSize,
        int cappedMaxFontSize)
    {
        if (cappedMaxFontSize >= originalMaxFontSize)
        {
            return;
        }

        ulong controlId = control.GetInstanceId();
        TrackControlLifecycle(control);
        if (!AutoSizeOverrides.ContainsKey(controlId))
        {
            AutoSizeOverrides[controlId] = new AutoSizeOverrideState
            {
                Control = control,
                OriginalMaxFontSize = originalMaxFontSize,
                AppliedMaxFontSize = cappedMaxFontSize,
            };
        }

        switch (control)
        {
            case MegaLabel megaLabel:
                megaLabel.MaxFontSize = cappedMaxFontSize;
                break;
            case MegaRichTextLabel richTextLabel:
                richTextLabel.MaxFontSize = cappedMaxFontSize;
                break;
        }
    }

    private static void ResetAutoSizeOverrides()
    {
        foreach (AutoSizeOverrideState state in AutoSizeOverrides.Values)
        {
            if (!GodotObject.IsInstanceValid(state.Control))
            {
                continue;
            }

            switch (state.Control)
            {
                case MegaLabel megaLabel when megaLabel.MaxFontSize == state.AppliedMaxFontSize:
                    megaLabel.MaxFontSize = state.OriginalMaxFontSize;
                    break;
                case MegaRichTextLabel richTextLabel
                    when richTextLabel.MaxFontSize == state.AppliedMaxFontSize:
                    richTextLabel.MaxFontSize = state.OriginalMaxFontSize;
                    break;
            }
        }

        AutoSizeOverrides.Clear();
    }

    private static void TrackControlLifecycle(Control control)
    {
        ulong controlId = control.GetInstanceId();
        if (TrackedControls.TryGetValue(controlId, out Control? tracked))
        {
            if (tracked == control)
            {
                return;
            }

            // Defensive cleanup for an ID that was recycled before the old
            // control's TreeExiting callback reached us.
            RemoveControlState(controlId, tracked);
        }

        TrackedControls[controlId] = control;
        control.TreeExiting += () => RemoveControlState(controlId, control);
    }

    private static void RemoveControlState(ulong controlId, Control expectedControl)
    {
        if (TrackedControls.TryGetValue(controlId, out Control? tracked)
            && tracked != expectedControl)
        {
            return;
        }

        TitleOverrides.Remove(controlId);
        AutoSizeOverrides.Remove(controlId);

        List<(ulong ControlId, string ThemeFontName)> nativeKeys =
            NativeOverrides.Keys
                .Where(key => key.ControlId == controlId)
                .ToList();
        foreach ((ulong ControlId, string ThemeFontName) key in nativeKeys)
        {
            if (NativeOverrides.TryGetValue(key, out NativeOverrideState? state))
            {
                NativeOverrides.Remove(key);
                ReleaseNativeOverride(state);
            }
        }

        TrackedControls.Remove(controlId);
    }

    private static void RemoveStaleNativeOverride(
        (ulong ControlId, string ThemeFontName) key,
        NativeOverrideState staleState)
    {
        if (TrackedControls.TryGetValue(key.ControlId, out Control? tracked)
            && tracked == staleState.Control)
        {
            RemoveControlState(key.ControlId, staleState.Control);
            return;
        }

        if (NativeOverrides.TryGetValue(key, out NativeOverrideState? current)
            && ReferenceEquals(current, staleState))
        {
            NativeOverrides.Remove(key);
            ReleaseNativeOverride(staleState);
        }
    }

    private static void ReleaseNativeOverride(NativeOverrideState state) =>
        SharedFontThemeManager.ReleaseNativeChineseWithNativeEnglishFont(
            state.OriginalEnglishFont,
            state.FontType,
            state.HybridFont);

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
