using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace StS2ZhFont;

/// <summary>
/// Installs the Chinese faces at the shared theme-resource level.
///
/// The game normally applies a locale font override to every text control when
/// it enters the scene tree.  Replacing the shared FontVariation resources once
/// per locale change lets those controls keep using their normal theme path.
/// </summary>
internal static class SharedFontThemeManager
{
    internal const string SimplifiedChineseLanguageCode = "zhs";
    internal const string TraditionalChineseLanguageCode = "zht";
    // Compatibility alias for code that refers to the default Chinese locale.
    internal const string ChineseLanguageCode = SimplifiedChineseLanguageCode;

    private const int TargetMsdfPixelRange = 20;
    private const int TargetMsdfSize = 48;
#if DEBUG
    private const string ModResourcePrefix = "StS2ZhFontDev";
#else
    private const string ModResourcePrefix = "StS2ZhFont";
#endif

    // Keep the tested DEV fallback metrics in Release as well. Godot applies
    // FontVariation spacing in pixels, so these values remain subtle enough
    // for small UI labels while correcting the large title metrics.
    private const int FallbackSpacingTop = 2;
    private const int FallbackSpacingBottom = 3;
    private const float ZhenKaiBaselineOffset = -0.025f;
    private const float TsangerBaselineOffset = 0.025f;
    // Godot expresses this as a fraction of the font height.  Apply it to the
    // native control-level wrapper's primary RID. The CJK fallback gets its
    // own variation so the two scripts can be aligned independently.
    private const float NativeEnglishBaselineOffset = -0.03f;
    private const float NativeChineseBaselineOffset = 0f;

    private static readonly ReplacementSpec[] ReplacementSpecs =
    [
        new(
            "res://themes/kreon_regular_shared.tres",
            FontChoiceGroup.KreonRegular,
            FontType.Regular),
        new(
            "res://themes/kreon_bold_shared.tres",
            FontChoiceGroup.KreonBold,
            FontType.Bold),
        new(
            "res://themes/bitter_medium_italic_glyph_space_one.tres",
            FontChoiceGroup.Bitter,
            FontType.Italic),
        new(
            "res://themes/spectral_bold_shared.tres",
            FontChoiceGroup.Spectral,
            FontType.Bold),
        // Loadout ships a namespaced copy of the same theme resources. These
        // entries are optional so the base game remains fully independent of
        // that mod.
        new(
            "res://Loadout/themes/default/kreon_regular_shared.tres",
            FontChoiceGroup.KreonRegular,
            FontType.Regular,
            Optional: true),
        new(
            "res://Loadout/themes/default/kreon_bold_shared.tres",
            FontChoiceGroup.KreonBold,
            FontType.Bold,
            Optional: true),
        new(
            "res://Loadout/themes/default/bitter_medium_italic_glyph_space_one.tres",
            FontChoiceGroup.Bitter,
            FontType.Italic,
            Optional: true),
        new(
            "res://Loadout/themes/default/spectral_bold_shared.tres",
            FontChoiceGroup.Spectral,
            FontType.Bold,
            Optional: true),
    ];

    private static readonly Dictionary<string, FontFile> LoadedFonts =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string> PrebakedFontResourcePaths =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["SweiSpringCJKsc-SemiBold-GB2312.woff"] =
                $"res://{ModResourcePrefix}/fonts/prebaked/SweiSpringCJKsc-SemiBold-GB2312.fontdata",
            ["CorpSrcWinSong-0.400.woff"] =
                $"res://{ModResourcePrefix}/fonts/prebaked/CorpSrcWinSong-0.400.fontdata",
            ["NanXiChuXiaSong-Shifted.woff"] =
                $"res://{ModResourcePrefix}/fonts/prebaked/NanXiChuXiaSong-Shifted.fontdata",
            ["ChillJinshuSong-CompactRegular.woff"] =
                $"res://{ModResourcePrefix}/fonts/prebaked/ChillJinshuSong-CompactRegular.fontdata",
            ["ZhenKai_GBK-Regular.ttf"] =
                $"res://{ModResourcePrefix}/fonts/prebaked/ZhenKai_GBK-Regular.fontdata",
            ["TsangerJinKai02-W05.ttf"] =
                $"res://{ModResourcePrefix}/fonts/prebaked/TsangerJinKai02-W05.fontdata",
        };
    private static readonly List<FontMutation> Mutations = new();
    private static readonly HashSet<ulong> ActiveCustomFontIds = new();
    private static readonly HashSet<ulong> ActiveFallbackFontIds = new();
    private static readonly HashSet<ulong> ActiveNativeEnglishFontIds = new();
    private static readonly Dictionary<FontChoiceGroup, FontSelection> AppliedSelections = new();
    private static readonly Dictionary<(ulong BaseFontId, FontType FontType), FontVariation>
        NativeEnglishFonts = new();
    private static readonly Dictionary<(ulong BaseFontId, FontType FontType), int>
        NativeEnglishFontReferenceCounts = new();
    private static bool hasAppliedFontSpacingOptimization;
    private static bool appliedFontSpacingOptimization;
    private static bool hasAppliedUiLayoutAdaptiveOptimization;
    private static bool appliedUiLayoutAdaptiveOptimization;
    private static bool installAttempted;
    private static bool installed;
    private static string? activeChineseLanguageCode;

    internal static bool IsInstalled => installed;

    internal static string ActiveChineseLanguageCode =>
        activeChineseLanguageCode ?? SimplifiedChineseLanguageCode;

    internal static bool IsSupportedChineseLanguage(string? language) =>
        string.Equals(language, SimplifiedChineseLanguageCode, StringComparison.OrdinalIgnoreCase)
        || string.Equals(language, TraditionalChineseLanguageCode, StringComparison.OrdinalIgnoreCase);

    internal static bool IsTraditionalChineseLanguage(string? language) =>
        string.Equals(language, TraditionalChineseLanguageCode, StringComparison.OrdinalIgnoreCase);

    internal static FontFile? GetLoadedReplacement(string filename) =>
        LoadedFonts.TryGetValue(filename, out FontFile? replacement) ? replacement : null;

    internal static Font? GetNativeChineseFallback(FontType fontType) =>
        FontManager.GetSubstituteFont(ActiveChineseLanguageCode, fontType);

    internal static bool UsesCustomReplacement(Font? font)
    {
        return UsesActiveFont(font, ActiveCustomFontIds);
    }

    internal static bool UsesFallbackReplacement(Font? font)
    {
        return UsesActiveFont(font, ActiveFallbackFontIds)
            || UsesActiveFont(font, ActiveNativeEnglishFontIds);
    }

    internal static bool UsesNativeChineseWithNativeEnglish(Font? font)
    {
        return UsesActiveFont(font, ActiveNativeEnglishFontIds);
    }

    internal static FontVariation? GetNativeChineseWithNativeEnglishFont(
        Font originalEnglishFont,
        FontType fontType)
    {
        Font? nativeFallback = GetNativeChineseFallback(fontType);
        if (nativeFallback is null)
        {
            return null;
        }

        ulong baseFontId = originalEnglishFont.GetInstanceId();
        (ulong BaseFontId, FontType FontType) key = (baseFontId, fontType);
        if (NativeEnglishFonts.TryGetValue(key, out FontVariation? cached))
        {
            if (GodotObject.IsInstanceValid(cached)
                && cached.BaseFont == originalEnglishFont)
            {
                return cached;
            }

            NativeEnglishFonts.Remove(key);
            NativeEnglishFontReferenceCounts.Remove(key);
        }

        float originalBaselineOffset = originalEnglishFont is FontVariation variation
            ? variation.BaselineOffset
            : 0f;
        FontVariation combined = new()
        {
            BaseFont = originalEnglishFont,
            // The wrapper is the outer variation that Godot uses to build the
            // primary English RID. Explicit native fallbacks get independent
            // RIDs and are shifted separately below.
            BaselineOffset = originalBaselineOffset + NativeEnglishBaselineOffset,
        };

        Godot.Collections.Array<Font> fallbacks = new();
        FontVariation shiftedNativeFallback = new()
        {
            BaseFont = nativeFallback,
            BaselineOffset = NativeChineseBaselineOffset,
        };
        fallbacks.Add(shiftedNativeFallback);
        foreach (Font fallback in CopyEffectiveFallbacks(originalEnglishFont))
        {
            if (fallback != nativeFallback && !fallbacks.Contains(fallback))
            {
                fallbacks.Add(fallback);
            }
        }

        combined.Fallbacks = fallbacks;
        NativeEnglishFonts[key] = combined;
        return combined;
    }

    internal static void RetainNativeChineseWithNativeEnglishFont(
        Font originalEnglishFont,
        FontType fontType,
        FontVariation hybridFont)
    {
        (ulong BaseFontId, FontType FontType) key =
            (originalEnglishFont.GetInstanceId(), fontType);
        if (!NativeEnglishFonts.TryGetValue(key, out FontVariation? cached)
            || cached != hybridFont)
        {
            return;
        }

        NativeEnglishFontReferenceCounts[key] =
            NativeEnglishFontReferenceCounts.GetValueOrDefault(key) + 1;
    }

    internal static void ReleaseNativeChineseWithNativeEnglishFont(
        Font originalEnglishFont,
        FontType fontType,
        FontVariation hybridFont)
    {
        (ulong BaseFontId, FontType FontType) key =
            (originalEnglishFont.GetInstanceId(), fontType);
        if (!NativeEnglishFonts.TryGetValue(key, out FontVariation? cached)
            || cached != hybridFont)
        {
            return;
        }

        if (!NativeEnglishFontReferenceCounts.TryGetValue(key, out int referenceCount)
            || referenceCount <= 1)
        {
            NativeEnglishFontReferenceCounts.Remove(key);
            NativeEnglishFonts.Remove(key);
            return;
        }

        NativeEnglishFontReferenceCounts[key] = referenceCount - 1;
    }

    internal static void ClearNativeChineseWithNativeEnglishCache()
    {
        NativeEnglishFonts.Clear();
        NativeEnglishFontReferenceCounts.Clear();
    }

    private static bool UsesActiveFont(Font? font, HashSet<ulong> activeFontIds)
    {
        // Theme resources frequently wrap the shared family font in another
        // FontVariation to adjust spacing or vertical alignment.  Controls see
        // that outer variation, not necessarily the exact resource mutated by
        // InstallForChinese, so compare the full BaseFont chain.
        const int MaxVariationDepth = 32;
        for (int depth = 0; font is not null && depth < MaxVariationDepth; depth++)
        {
            ulong fontInstanceId = font.GetInstanceId();
            if (activeFontIds.Contains(fontInstanceId))
            {
                return true;
            }

            if (font is not FontVariation variation)
            {
                return false;
            }

            Font? baseFont = variation.BaseFont;
            if (baseFont is null || baseFont.GetInstanceId() == fontInstanceId)
            {
                return false;
            }

            font = baseFont;
        }

        return false;
    }

    internal static string? SelectedSpectralReplacementFilename => FontSettingsState.SpectralFont switch
    {
        SpectralFontChoice.GameDefault => null,
        SpectralFontChoice.SiYuanYingSong => "CorpSrcWinSong-0.400.woff",
        SpectralFontChoice.NanXiChuXiaSong => "NanXiChuXiaSong-Shifted.woff",
        SpectralFontChoice.ChillJinShuSong => "ChillJinshuSong-CompactRegular.woff",
        SpectralFontChoice.Custom => CustomFontStorage.GetSourceKeyOrNull(
            FontSettingsState.SpectralCustomFont),
        SpectralFontChoice.NativeChineseWithNativeEnglish => null,
        _ => "CorpSrcWinSong-0.400.woff",
    };

    internal static bool SelectedSpectralUsesNativeChineseFallback =>
        FontSettingsState.UseNativeEnglishCharacters
        || FontSettingsState.SpectralFont
            == SpectralFontChoice.NativeChineseWithNativeEnglish;

    private static string? SelectedKreonRegularReplacementFilename => FontSettingsState.KreonRegularFont switch
    {
        KreonRegularFontChoice.GameDefault => null,
        KreonRegularFontChoice.ZhenKai => "ZhenKai_GBK-Regular.ttf",
        KreonRegularFontChoice.TsangerJinKai => "TsangerJinKai02-W05.ttf",
        KreonRegularFontChoice.Custom => CustomFontStorage.GetSourceKeyOrNull(
            FontSettingsState.KreonRegularCustomFont),
        KreonRegularFontChoice.NativeChineseWithNativeEnglish => null,
        _ => "ZhenKai_GBK-Regular.ttf",
    };

    private static bool SelectedKreonRegularUsesNativeChineseFallback =>
        FontSettingsState.UseNativeEnglishCharacters
        || FontSettingsState.KreonRegularFont
            == KreonRegularFontChoice.NativeChineseWithNativeEnglish;

    private static string? SelectedKreonBoldReplacementFilename => FontSettingsState.KreonBoldFont switch
    {
        KreonBoldFontChoice.GameDefault => null,
        KreonBoldFontChoice.TsangerJinKai => "TsangerJinKai02-W05.ttf",
        KreonBoldFontChoice.Custom => CustomFontStorage.GetSourceKeyOrNull(
            FontSettingsState.KreonBoldCustomFont),
        KreonBoldFontChoice.NativeChineseWithNativeEnglish => null,
        _ => "TsangerJinKai02-W05.ttf",
    };

    private static bool SelectedKreonBoldUsesNativeChineseFallback =>
        FontSettingsState.UseNativeEnglishCharacters
        || FontSettingsState.KreonBoldFont
            == KreonBoldFontChoice.NativeChineseWithNativeEnglish;

    private static string? SelectedBitterReplacementFilename => FontSettingsState.BitterFont switch
    {
        BitterFontChoice.GameDefault => null,
        BitterFontChoice.SweiSpringSugar => "SweiSpringCJKsc-SemiBold-GB2312.woff",
        BitterFontChoice.Custom => CustomFontStorage.GetSourceKeyOrNull(
            FontSettingsState.BitterCustomFont),
        BitterFontChoice.NativeChineseWithNativeEnglish => null,
        _ => "SweiSpringCJKsc-SemiBold-GB2312.woff",
    };

    private static bool SelectedBitterUsesNativeChineseFallback =>
        FontSettingsState.UseNativeEnglishCharacters
        || FontSettingsState.BitterFont
            == BitterFontChoice.NativeChineseWithNativeEnglish;

    internal static void SynchronizeLanguage(string language)
    {
        // Theme resources can be unloaded and recreated while the game moves
        // between screens. Do not keep mutating a managed wrapper whose native
        // FontVariation has already been disposed by Godot.
        ResetInstalledStateIfResourcesAreInvalid();

        UpdateUiLayoutAdaptiveOptimizationState();

        if (!hasAppliedFontSpacingOptimization)
        {
            appliedFontSpacingOptimization = FontSettingsState.EnableFontSpacingOptimization;
            hasAppliedFontSpacingOptimization = true;
        }

        if (IsSupportedChineseLanguage(language))
        {
            if (IsTraditionalChineseLanguage(language))
            {
                FontSettingsState.NormalizeTraditionalChineseOptions();
            }

            string normalizedLanguage = IsTraditionalChineseLanguage(language)
                ? TraditionalChineseLanguageCode
                : SimplifiedChineseLanguageCode;
            if (!string.Equals(
                    activeChineseLanguageCode,
                    normalizedLanguage,
                    StringComparison.OrdinalIgnoreCase)
                && (installed || installAttempted))
            {
                // Native fallback resources and hybrid-font caches are locale
                // specific, so rebuild them for an in-process zhs/zht switch.
                RestoreOriginals();
            }

            activeChineseLanguageCode = normalizedLanguage;
            InstallForChinese();
        }
        else
        {
            activeChineseLanguageCode = null;
            RestoreOriginals();
        }

        ActBannerLayoutPatch.RefreshActiveBanners();
        AncientNameBannerLayoutPatch.RefreshActiveBanners();
    }

    private static void InstallForChinese()
    {
        if (installed || installAttempted)
        {
            return;
        }

        installAttempted = true;
        List<FontMutation> prepared = new();
        try
        {
            foreach (ReplacementSpec spec in ReplacementSpecs)
            {
                if (spec.Optional && !ResourceLoader.Exists(spec.ThemeResourcePath))
                {
                    continue;
                }

                Font? target = ResourceLoader.Load<Font>(spec.ThemeResourcePath);
                if (target is not FontVariation variation)
                {
                    if (spec.Optional)
                    {
                        continue;
                    }

                    throw new InvalidOperationException(
                        $"{spec.ThemeResourcePath} did not load as FontVariation.");
                }

                FontSelection selection = ResolveSelection(spec);
                if (selection.Mode == FontSelectionMode.None)
                {
                    continue;
                }

                FontMutation? mutation = PrepareMutation(spec, variation, selection);
                if (mutation is not null)
                {
                    prepared.Add(mutation);
                }
            }

            foreach (FontMutation mutation in prepared)
            {
                ApplyMutation(mutation);
            }

            Mutations.AddRange(prepared);
            RebuildActiveFontIds();
            CaptureAppliedSelections();

            installed = prepared.Count > 0;
            // A successful no-op install is still an attempted install. This
            // prevents the locale hook from retrying on every control when all
            // font families are set to GameDefault.
            installAttempted = true;
#if DEBUG
            if (installed)
            {
                GD.Print("[StS2ZhFont] Installed Chinese theme fonts and native hybrid selectors (DEV fallback metrics).");
            }
#else
            if (installed)
            {
                GD.Print("[StS2ZhFont] Installed Chinese theme fonts and native hybrid selectors.");
            }
#endif
        }
        catch (Exception exception)
        {
            foreach (FontMutation mutation in prepared)
            {
                RestoreMutation(mutation);
            }

            // Prepare all targets before changing any of them.  If one resource
            // is renamed by a game update, the game can safely keep its native
            // locale substitution instead of receiving a partial installation.
            installAttempted = true;
            AppliedSelections.Clear();
            GD.PrintErr($"[StS2ZhFont] Shared Chinese font install skipped: {exception.Message}");
        }
    }

    internal static void RefreshConfiguredOptions()
    {
        try
        {
            RefreshConfiguredOptionsCore();
        }
        catch (Exception exception)
        {
            // ConfigChanged and OnConfigReloaded are also used by BaseLib to
            // update conditional option visibility. Never let a runtime font
            // refresh exception abort the rest of that event multicast.
            GD.PrintErr(
                $"[StS2ZhFont] Could not refresh configured font options: {exception.Message}");
        }
    }

    private static void RefreshConfiguredOptionsCore()
    {
        ResetInstalledStateIfResourcesAreInvalid();
        bool spacingChanged = UpdateFontSpacingOptimizationState();
        bool uiLayoutAdaptiveOptimizationChanged =
            UpdateUiLayoutAdaptiveOptimizationState();
        if (uiLayoutAdaptiveOptimizationChanged)
        {
            // The Ancient title uses a control-level FontVariation whose
            // baseline depends on this option. Rebuild those overrides on the
            // next locale traversal instead of leaving stale values in place.
            SharedThemeFontControlPatch.ResetCachedTitleFont();
        }

        RefreshLoadedFontRendering();
        string language = LocManager.Instance?.Language ?? string.Empty;
        if (IsTraditionalChineseLanguage(language))
        {
            // Config reloads (including BaseLib's Restore Defaults action) can
            // restore the Simplified-only enum value without a locale change.
            // Normalize it before capturing selections or refreshing fonts.
            FontSettingsState.NormalizeTraditionalChineseOptions();
        }

        if (!IsSupportedChineseLanguage(language))
        {
            activeChineseLanguageCode = null;
            RestoreOriginals();
            RefreshLiveLayout(spacingChanged);
            return;
        }

        string normalizedLanguage = IsTraditionalChineseLanguage(language)
            ? TraditionalChineseLanguageCode
            : SimplifiedChineseLanguageCode;
        if (!string.Equals(
                activeChineseLanguageCode,
                normalizedLanguage,
                StringComparison.OrdinalIgnoreCase))
        {
            SynchronizeLanguage(language);
            RefreshLocaleFontOverrides();
            RefreshLiveLayout(true);
            return;
        }

        Dictionary<FontChoiceGroup, FontSelection> selections = CaptureSelectedSelections();
        bool selectionsChanged = !SelectionsEqual(selections, AppliedSelections);
        if (!installed)
        {
            if (selectionsChanged)
            {
                installAttempted = false;
            }

            SynchronizeLanguage(language);
            RefreshLocaleFontOverrides();
            RefreshLiveLayout(spacingChanged || selectionsChanged);
            return;
        }

        if (SelectionsEqual(selections, AppliedSelections))
        {
            // The only remaining setting is MSDF. FontFile setters already
            // invalidate their RIDs, so do not tear down the shared theme.
            if (uiLayoutAdaptiveOptimizationChanged)
            {
                RefreshLocaleFontOverrides();
            }

            RefreshLiveLayout(spacingChanged);
            return;
        }

        Dictionary<FontChoiceGroup, FontSelection> previousAppliedSelections =
            new(AppliedSelections);
        RefreshInstalledFonts(selections);

        // RefreshInstalledFonts keeps the previous working mutation when a
        // requested font cannot be loaded. Decide whether a locale traversal
        // is needed from the selections that were actually applied, rather
        // than from the failed request.
        bool refreshLocale = uiLayoutAdaptiveOptimizationChanged
            || RequiresLocaleFontRefresh(
                previousAppliedSelections,
                AppliedSelections);

        // Shared theme setters update inherited controls themselves. A full
        // locale traversal is only needed when a family enters/leaves a
        // replacement, or when the Spectral title override changes.
        if (refreshLocale)
        {
            SharedThemeFontControlPatch.ResetNativeChineseOverrides();
            RefreshLocaleFontOverrides();
        }

        RefreshLiveLayout(spacingChanged || selectionsChanged);
    }

    private static bool UpdateFontSpacingOptimizationState()
    {
        bool current = FontSettingsState.EnableFontSpacingOptimization;
        bool changed = hasAppliedFontSpacingOptimization
            && appliedFontSpacingOptimization != current;
        appliedFontSpacingOptimization = current;
        hasAppliedFontSpacingOptimization = true;
        return changed;
    }

    private static bool UpdateUiLayoutAdaptiveOptimizationState()
    {
        bool current = FontSettingsState.EnableUiLayoutAdaptiveOptimization;
        bool changed = hasAppliedUiLayoutAdaptiveOptimization
            && appliedUiLayoutAdaptiveOptimization != current;
        appliedUiLayoutAdaptiveOptimization = current;
        hasAppliedUiLayoutAdaptiveOptimization = true;
        return changed;
    }

    private static void RefreshLiveLayout(bool refreshSpacing)
    {
        if (refreshSpacing)
        {
            RichTextCjkSpacing.RefreshAllLabels();
        }

        ActBannerLayoutPatch.RefreshActiveBanners();
        AncientNameBannerLayoutPatch.RefreshActiveBanners();
    }

    private static Dictionary<FontChoiceGroup, FontSelection> CaptureSelectedSelections() =>
        new()
        {
            [FontChoiceGroup.KreonRegular] = ResolveSelection(
                SelectedKreonRegularReplacementFilename,
                SelectedKreonRegularUsesNativeChineseFallback),
            [FontChoiceGroup.KreonBold] = ResolveSelection(
                SelectedKreonBoldReplacementFilename,
                SelectedKreonBoldUsesNativeChineseFallback),
            [FontChoiceGroup.Bitter] = ResolveSelection(
                SelectedBitterReplacementFilename,
                SelectedBitterUsesNativeChineseFallback),
            [FontChoiceGroup.Spectral] = ResolveSelection(
                SelectedSpectralReplacementFilename,
                SelectedSpectralUsesNativeChineseFallback),
        };

    private static Dictionary<FontChoiceGroup, string?> CaptureSelectedFilenames() =>
        CaptureSelectedSelections().ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Filename);

    private static bool SelectionsEqual(
        Dictionary<FontChoiceGroup, FontSelection> left,
        Dictionary<FontChoiceGroup, FontSelection> right)
    {
        foreach (FontChoiceGroup group in Enum.GetValues<FontChoiceGroup>())
        {
            if (!SelectionsEqual(
                    left.GetValueOrDefault(group),
                    right.GetValueOrDefault(group)))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SelectionsEqual(FontSelection? left, FontSelection? right)
    {
        left ??= FontSelection.None;
        right ??= FontSelection.None;
        return left.Mode == right.Mode
            && string.Equals(left.Filename, right.Filename, StringComparison.OrdinalIgnoreCase);
    }

    private static bool RequiresLocaleFontRefresh(
        Dictionary<FontChoiceGroup, FontSelection> previousSelections,
        Dictionary<FontChoiceGroup, FontSelection> currentSelections)
    {
        foreach (FontChoiceGroup group in Enum.GetValues<FontChoiceGroup>())
        {
            FontSelection previous = previousSelections.GetValueOrDefault(group)
                ?? FontSelection.None;
            FontSelection current = currentSelections.GetValueOrDefault(group)
                ?? FontSelection.None;
            if (SelectionsEqual(previous, current))
            {
                continue;
            }

            if (group == FontChoiceGroup.Spectral)
            {
                return true;
            }

            if (previous.Mode != current.Mode)
            {
                return true;
            }
        }

        return false;
    }

    private static void RefreshInstalledFonts(
        Dictionary<FontChoiceGroup, FontSelection> selections)
    {
        FontSelection previousSpectralSelection = AppliedSelections.GetValueOrDefault(
            FontChoiceGroup.Spectral)
            ?? FontSelection.None;
        Dictionary<string, FontMutation> existing = Mutations.ToDictionary(
            mutation => mutation.Spec.ThemeResourcePath,
            StringComparer.OrdinalIgnoreCase);

        foreach (ReplacementSpec spec in ReplacementSpecs)
        {
            if (spec.Optional && !ResourceLoader.Exists(spec.ThemeResourcePath))
            {
                continue;
            }

            FontSelection desiredSelection = selections[spec.ChoiceGroup];
            existing.TryGetValue(spec.ThemeResourcePath, out FontMutation? current);
            if (current is not null
                && SelectionsEqual(current.Selection, desiredSelection))
            {
                continue;
            }

            if (current is not null)
            {
                RestoreMutation(current);
            }

            if (desiredSelection.Mode == FontSelectionMode.None)
            {
                if (current is not null)
                {
                    Mutations.Remove(current);
                }

                continue;
            }

            Font? target = current?.Target ?? ResourceLoader.Load<Font>(spec.ThemeResourcePath);
            if (target is not FontVariation variation)
            {
                if (!spec.Optional)
                {
                    GD.PrintErr(
                        $"[StS2ZhFont] {spec.ThemeResourcePath} did not load as FontVariation.");
                }

                if (current is not null)
                {
                    ApplyMutation(current);
                }

                continue;
            }

            try
            {
                FontMutation? next = PrepareMutation(spec, variation, desiredSelection);
                if (next is not null)
                {
                    ApplyMutation(next);
                    if (current is not null)
                    {
                        Mutations.Remove(current);
                    }

                    Mutations.Add(next);
                }
                else if (current is not null)
                {
                    // A failed requested-font load must leave the previous
                    // working mutation active so the next config refresh can
                    // retry without showing a partially reverted family.
                    ApplyMutation(current);
                }
            }
            catch (Exception exception)
            {
                if (current is not null)
                {
                    ApplyMutation(current);
                }

                GD.PrintErr(
                    $"[StS2ZhFont] Could not refresh {spec.ChoiceGroup}: "
                    + exception.Message);
            }
        }

        RebuildActiveFontIds();
        installed = Mutations.Count > 0;
        installAttempted = installed;
        foreach (FontChoiceGroup group in Enum.GetValues<FontChoiceGroup>())
        {
            FontSelection desired = selections[group];
            if (desired.Mode == FontSelectionMode.None
                || Mutations.Any(
                    mutation => mutation.Spec.ChoiceGroup == group
                        && !mutation.Spec.Optional
                        && SelectionsEqual(mutation.Selection, desired)))
            {
                AppliedSelections[group] = desired;
            }
        }

        FontSelection appliedSpectralSelection = AppliedSelections.GetValueOrDefault(
            FontChoiceGroup.Spectral)
            ?? FontSelection.None;
        if (!SelectionsEqual(previousSpectralSelection, appliedSpectralSelection))
        {
            SharedThemeFontControlPatch.ResetCachedTitleFont();
        }

        ReleaseUnusedCustomFontCache();
    }

    private static FontMutation? PrepareMutation(
        ReplacementSpec spec,
        FontVariation variation,
        FontSelection selection)
    {
        Font? nativeFallback = null;
        FontFile? replacement = null;
        Font fallback;
        if (selection.Mode == FontSelectionMode.NativeChineseFallback)
        {
            // Native Chinese + native English is composed per control, using
            // the FontType supplied by the game's locale hook. Do not mutate
            // this shared resource with one fixed fallback type.
            return new FontMutation(
                spec,
                variation,
                variation.BaseFont,
                Replacement: null,
                Fallback: null,
                selection,
                variation.BaselineOffset,
                UseFallback: false,
                OriginalFallbacks: null,
                EffectiveOriginalFallbacks: null,
                NativeFallback: null);
        }

        string replacementFilename = selection.Filename
            ?? throw new InvalidOperationException(
                $"Missing replacement filename for {spec.ChoiceGroup}.");
        try
        {
            replacement = LoadReplacement(replacementFilename);
        }
        catch (Exception exception) when (
            CustomFontStorage.IsCustomSourceKey(replacementFilename))
        {
            // A user file can disappear or become unreadable between import
            // and the next locale refresh. Do not let one bad slot prevent
            // the other selected fonts from installing.
            GD.PrintErr(
                $"[StS2ZhFont] Could not load custom font for {spec.ChoiceGroup}: "
                + exception.Message);
            return null;
        }

        bool useFallback = selection.Mode
            == FontSelectionMode.ReplacementWithNativeEnglish;
        fallback = CreateFallbackFont(
            spec.ChoiceGroup,
            replacementFilename,
            replacement
                ?? throw new InvalidOperationException(
                    $"Could not load replacement for {spec.ChoiceGroup}."),
            useFallback);
        nativeFallback = GetNativeChineseFallback(spec.NativeFontType);
        if (nativeFallback is null)
        {
            GD.PrintErr(
                $"[StS2ZhFont] Native Chinese fallback for {spec.ChoiceGroup} "
                + "could not be loaded.");
        }

        return new FontMutation(
            spec,
            variation,
            variation.BaseFont,
            replacement,
            fallback,
            selection,
            variation.BaselineOffset,
            useFallback,
            CopyFallbacks(variation.Fallbacks),
            CopyEffectiveFallbacks(variation),
            nativeFallback);
    }

    private static void ApplyMutation(FontMutation mutation)
    {
        if (mutation.Selection.Mode == FontSelectionMode.NativeChineseFallback)
        {
            // The native selection is applied by the control-level locale
            // patch, which knows whether the current slot is Regular, Bold or
            // Italic. The shared resource must remain untouched.
            return;
        }

        mutation.Target.BaselineOffset = mutation.OriginalBaselineOffset;

        if (mutation.UseFallback)
        {
            mutation.Target.Fallbacks = AddReplacementFallback(
                mutation.EffectiveOriginalFallbacks,
                mutation.Fallback
                    ?? throw new InvalidOperationException(
                        $"Missing fallback for {mutation.Spec.ChoiceGroup}."),
                mutation.NativeFallback);
        }
        else
        {
            mutation.Target.BaseFont = mutation.Replacement
                ?? throw new InvalidOperationException(
                    $"Missing replacement for {mutation.Spec.ChoiceGroup}.");

            // Direct replacement families should still fall back to the
            // current game's native Chinese face for future or third-party
            // characters outside the bundled subset.
            mutation.Target.Fallbacks = AddNativeFallback(
                mutation.EffectiveOriginalFallbacks,
                mutation.NativeFallback);
        }

        mutation.Target.EmitChanged();
    }

    private static void RebuildActiveFontIds()
    {
        ActiveCustomFontIds.Clear();
        ActiveFallbackFontIds.Clear();
        ActiveNativeEnglishFontIds.Clear();
        foreach (FontMutation mutation in Mutations)
        {
            if (!GodotObject.IsInstanceValid(mutation.Target))
            {
                continue;
            }

            if (mutation.Selection.Mode == FontSelectionMode.NativeChineseFallback)
            {
                ActiveNativeEnglishFontIds.Add(mutation.Target.GetInstanceId());
                continue;
            }

            ActiveCustomFontIds.Add(mutation.Target.GetInstanceId());
            if (mutation.Replacement is not null
                && GodotObject.IsInstanceValid(mutation.Replacement))
            {
                ActiveCustomFontIds.Add(mutation.Replacement.GetInstanceId());
            }

            if (mutation.Fallback is not null
                && GodotObject.IsInstanceValid(mutation.Fallback))
            {
                ActiveCustomFontIds.Add(mutation.Fallback.GetInstanceId());
            }

            if (mutation.UseFallback)
            {
                ActiveFallbackFontIds.Add(mutation.Target.GetInstanceId());
                if (mutation.Replacement is not null
                    && GodotObject.IsInstanceValid(mutation.Replacement))
                {
                    ActiveFallbackFontIds.Add(mutation.Replacement.GetInstanceId());
                }

                if (mutation.Fallback is not null
                    && GodotObject.IsInstanceValid(mutation.Fallback))
                {
                    ActiveFallbackFontIds.Add(mutation.Fallback.GetInstanceId());
                }
            }
        }
    }

    private static void CaptureAppliedSelections()
    {
        AppliedSelections.Clear();
        foreach ((FontChoiceGroup group, FontSelection selection)
            in CaptureSelectedSelections())
        {
            if (selection.Mode == FontSelectionMode.None
                || Mutations.Any(
                    mutation => mutation.Spec.ChoiceGroup == group
                        && !mutation.Spec.Optional
                        && SelectionsEqual(mutation.Selection, selection)))
            {
                AppliedSelections[group] = selection;
            }
        }
    }

    private static void RefreshLocaleFontOverrides()
    {
        LocManager? locManager = LocManager.Instance;
        if (locManager is null)
        {
            return;
        }

        MethodInfo? triggerLocaleChange = typeof(LocManager).GetMethod(
            "TriggerLocaleChange",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            types: Type.EmptyTypes,
            modifiers: null);

        try
        {
            triggerLocaleChange?.Invoke(locManager, null);
        }
        catch (Exception exception)
        {
            GD.PrintErr($"[StS2ZhFont] Could not refresh locale font overrides: {exception.Message}");
        }
    }

    private static FontFile LoadReplacement(string filename)
    {
        if (LoadedFonts.TryGetValue(filename, out FontFile? cached))
        {
            if (GodotObject.IsInstanceValid(cached))
            {
                return cached;
            }

            // A cached FontFile can outlive the scene resource that referenced
            // it. Drop the dead wrapper so the next selection gets a fresh RID.
            LoadedFonts.Remove(filename);
        }

        string? modDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        if (string.IsNullOrEmpty(modDirectory))
        {
            throw new InvalidOperationException("Could not locate the mod directory.");
        }

        string fontPath = CustomFontStorage.IsCustomSourceKey(filename)
            ? CustomFontStorage.ResolveSourcePath(filename)
            : Path.Combine(modDirectory, filename);

        FontFile? prebaked = TryLoadPrebakedFont(filename);
        FontFile loaded;
        if (prebaked is not null)
        {
            loaded = prebaked;
        }
        else
        {
            loaded = new();
            Error error = loaded.LoadDynamicFont(fontPath);
            if (error != Error.Ok)
            {
                throw new InvalidOperationException($"Could not load {fontPath}: {error}");
            }
        }

        ConfigureMsdf(loaded);
        LoadedFonts.Add(filename, loaded);
        return loaded;
    }

    private static FontFile? TryLoadPrebakedFont(string filename)
    {
        if (!PrebakedFontResourcePaths.TryGetValue(filename, out string? resourcePath))
        {
            return null;
        }

        try
        {
            FontFile? loaded = ResourceLoader.Load<FontFile>(resourcePath);
            if (loaded is null)
            {
                GD.PrintErr($"[StS2ZhFont] Prebaked font resource is unavailable: {resourcePath}");
            }
            else
            {
                GD.Print($"[StS2ZhFont] Loaded prebaked font resource: {resourcePath}");
            }
            return loaded;
        }
        catch (Exception exception)
        {
            GD.PrintErr(
                $"[StS2ZhFont] Could not load prebaked font resource {resourcePath}: "
                + exception.Message);
            return null;
        }
    }

    private static void RefreshLoadedFontRendering()
    {
        List<string> invalidKeys = new();
        foreach ((string key, FontFile fontFile) in LoadedFonts)
        {
            if (!GodotObject.IsInstanceValid(fontFile))
            {
                invalidKeys.Add(key);
                continue;
            }

            ConfigureMsdf(fontFile);
        }

        foreach (string key in invalidKeys)
        {
            LoadedFonts.Remove(key);
        }
    }

    private static string? ResolveReplacementFilename(ReplacementSpec spec) => spec.ChoiceGroup switch
    {
        FontChoiceGroup.KreonRegular => SelectedKreonRegularReplacementFilename,
        FontChoiceGroup.KreonBold => SelectedKreonBoldReplacementFilename,
        FontChoiceGroup.Bitter => SelectedBitterReplacementFilename,
        FontChoiceGroup.Spectral => SelectedSpectralReplacementFilename,
        _ => null,
    };

    private static FontSelection ResolveSelection(ReplacementSpec spec) =>
        ResolveSelection(
            ResolveReplacementFilename(spec),
            IsNativeChineseFallbackSelected(spec.ChoiceGroup));

    private static FontSelection ResolveSelection(
        string? replacementFilename,
        bool useNativeEnglishCharacters)
    {
        if (replacementFilename is not null)
        {
            return new FontSelection(
                useNativeEnglishCharacters
                    ? FontSelectionMode.ReplacementWithNativeEnglish
                    : FontSelectionMode.Replacement,
                replacementFilename);
        }

        return useNativeEnglishCharacters
            ? new FontSelection(FontSelectionMode.NativeChineseFallback, null)
            : FontSelection.None;
    }

    private static bool IsNativeChineseFallbackSelected(FontChoiceGroup choiceGroup) =>
        choiceGroup switch
        {
            FontChoiceGroup.KreonRegular => SelectedKreonRegularUsesNativeChineseFallback,
            FontChoiceGroup.KreonBold => SelectedKreonBoldUsesNativeChineseFallback,
            FontChoiceGroup.Bitter => SelectedBitterUsesNativeChineseFallback,
            FontChoiceGroup.Spectral => SelectedSpectralUsesNativeChineseFallback,
            _ => false,
        };

    private static Font CreateFallbackFont(
        FontChoiceGroup choiceGroup,
        string replacementFilename,
        FontFile replacement,
        bool useFallback)
    {
        if (useFallback
            && !CustomFontStorage.IsCustomSourceKey(replacementFilename)
            && choiceGroup is FontChoiceGroup.KreonRegular or FontChoiceGroup.KreonBold)
        {
            float baselineOffset = string.Equals(
                replacementFilename,
                "ZhenKai_GBK-Regular.ttf",
                StringComparison.OrdinalIgnoreCase)
                ? ZhenKaiBaselineOffset
                : TsangerBaselineOffset;
            return new FontVariation
            {
                BaseFont = replacement,
                BaselineOffset = baselineOffset,
                SpacingTop = FallbackSpacingTop,
                SpacingBottom = FallbackSpacingBottom,
            };
        }

        return replacement;
    }

    private static void ConfigureMsdf(FontFile fontFile)
    {
        // FontFile setters invalidate their own RIDs. The FontFile is still
        // unused when first loaded, so no separate cache clear is needed.
        fontFile.MultichannelSignedDistanceField = FontSettingsState.EnableMsdfOptimization;
        fontFile.MsdfPixelRange = Math.Max(fontFile.MsdfPixelRange, TargetMsdfPixelRange);
        fontFile.MsdfSize = Math.Max(fontFile.MsdfSize, TargetMsdfSize);
    }

    private static void ResetInstalledStateIfResourcesAreInvalid()
    {
        if (Mutations.Count == 0
            || Mutations.All(mutation => GodotObject.IsInstanceValid(mutation.Target)))
        {
            return;
        }

        // Once one shared theme resource has been unloaded, the other cached
        // mutations are not safe to reuse either. Restore what is still live
        // when possible, then force a complete install against fresh resources.
        for (int index = Mutations.Count - 1; index >= 0; index--)
        {
            FontMutation mutation = Mutations[index];
            if (!GodotObject.IsInstanceValid(mutation.Target))
            {
                continue;
            }

            try
            {
                RestoreMutation(mutation);
            }
            catch (Exception exception)
            {
                GD.PrintErr(
                    $"[StS2ZhFont] Could not discard stale {mutation.Spec.ChoiceGroup} mutation: "
                    + exception.Message);
            }
        }

        Mutations.Clear();
        ActiveCustomFontIds.Clear();
        ActiveFallbackFontIds.Clear();
        ActiveNativeEnglishFontIds.Clear();
        AppliedSelections.Clear();
        SharedThemeFontControlPatch.ResetCachedTitleFont();
        SharedThemeFontControlPatch.ResetNativeChineseOverrides();
        ClearNativeChineseWithNativeEnglishCache();
        installed = false;
        installAttempted = false;
    }

    private static void RestoreOriginals()
    {
        if (installed)
        {
            for (int index = Mutations.Count - 1; index >= 0; index--)
            {
                FontMutation mutation = Mutations[index];
                if (!GodotObject.IsInstanceValid(mutation.Target))
                {
                    continue;
                }

                try
                {
                    RestoreMutation(mutation);
                }
                catch (Exception exception)
                {
                    GD.PrintErr(
                        $"[StS2ZhFont] Could not restore {mutation.Spec.ChoiceGroup}: "
                        + exception.Message);
                }
            }

            Mutations.Clear();
            ActiveCustomFontIds.Clear();
            ActiveFallbackFontIds.Clear();
            ActiveNativeEnglishFontIds.Clear();
            installed = false;
            GD.Print("[StS2ZhFont] Restored original theme fonts.");
        }

        AppliedSelections.Clear();
        SharedThemeFontControlPatch.ResetCachedTitleFont();
        SharedThemeFontControlPatch.ResetNativeChineseOverrides();
        ClearNativeChineseWithNativeEnglishCache();
        ReleaseUnusedCustomFontCache();
        installAttempted = false;
    }

    private static void ReleaseUnusedCustomFontCache()
    {
        HashSet<string> selectedCustomKeys = new(StringComparer.OrdinalIgnoreCase);
        foreach (string? filename in CaptureSelectedFilenames().Values)
        {
            if (filename is not null && CustomFontStorage.IsCustomSourceKey(filename))
            {
                selectedCustomKeys.Add(filename);
            }
        }

        // A failed refresh can intentionally keep the previous mutation
        // active. Never evict a custom font that is still referenced by one.
        foreach (FontMutation mutation in Mutations)
        {
            string? filename = mutation.Selection.Filename;
            if (filename is not null && CustomFontStorage.IsCustomSourceKey(filename))
            {
                selectedCustomKeys.Add(filename);
            }
        }

        List<string> customKeys = new();
        foreach (string key in LoadedFonts.Keys)
        {
            if (CustomFontStorage.IsCustomSourceKey(key)
                && !selectedCustomKeys.Contains(key))
            {
                customKeys.Add(key);
            }
        }

        foreach (string key in customKeys)
        {
            LoadedFonts.Remove(key);
        }
    }

    private enum FontChoiceGroup
    {
        KreonRegular,
        KreonBold,
        Bitter,
        Spectral,
    }

    private sealed record ReplacementSpec(
        string ThemeResourcePath,
        FontChoiceGroup ChoiceGroup,
        FontType NativeFontType,
        bool Optional = false);

    private enum FontSelectionMode
    {
        None,
        Replacement,
        ReplacementWithNativeEnglish,
        NativeChineseFallback,
    }

    private sealed record FontSelection(
        FontSelectionMode Mode,
        string? Filename)
    {
        internal static FontSelection None { get; } = new(FontSelectionMode.None, null);
    }

    private sealed record FontMutation(
        ReplacementSpec Spec,
        FontVariation Target,
        Font Original,
        FontFile? Replacement,
        Font? Fallback,
        FontSelection Selection,
        float OriginalBaselineOffset,
        bool UseFallback,
        Godot.Collections.Array<Font>? OriginalFallbacks,
        Godot.Collections.Array<Font>? EffectiveOriginalFallbacks,
        Font? NativeFallback);

    internal static Godot.Collections.Array<Font> CopyEffectiveFallbacks(Font font)
    {
        // Godot uses a FontVariation's own list when it is non-empty. When it
        // is empty, the effective list comes from its BaseFont. Walk that
        // chain so installing our fallback does not hide a list declared on
        // the original base resource.
        const int MaxVariationDepth = 32;
        Font? current = font;
        HashSet<ulong> visited = new();
        for (int depth = 0; current is not null && depth < MaxVariationDepth; depth++)
        {
            if (!visited.Add(current.GetInstanceId()))
            {
                break;
            }

            if (current.Fallbacks.Count > 0)
            {
                return CopyFallbacks(current.Fallbacks);
            }

            if (current is not FontVariation variation)
            {
                break;
            }

            current = variation.BaseFont;
        }

        return new Godot.Collections.Array<Font>();
    }

    private static Godot.Collections.Array<Font> CopyFallbacks(
        Godot.Collections.Array<Font> fallbacks)
    {
        Godot.Collections.Array<Font> copy = new();
        foreach (Font fallback in fallbacks)
        {
            copy.Add(fallback);
        }

        return copy;
    }

    private static Godot.Collections.Array<Font> AddReplacementFallback(
        Godot.Collections.Array<Font>? originalFallbacks,
        Font replacement,
        Font? nativeFallback)
    {
        Godot.Collections.Array<Font> fallbacks = new();
        fallbacks.Add(replacement);
        if (nativeFallback is not null)
        {
            fallbacks.Add(nativeFallback);
        }

        if (originalFallbacks is not null)
        {
            foreach (Font fallback in originalFallbacks)
            {
                if (!fallbacks.Contains(fallback))
                {
                    fallbacks.Add(fallback);
                }
            }
        }

        return fallbacks;
    }

    private static Godot.Collections.Array<Font> AddNativeFallback(
        Godot.Collections.Array<Font>? originalFallbacks,
        Font? nativeFallback)
    {
        Godot.Collections.Array<Font> fallbacks = new();
        if (nativeFallback is not null)
        {
            fallbacks.Add(nativeFallback);
        }

        if (originalFallbacks is not null)
        {
            foreach (Font fallback in originalFallbacks)
            {
                if (!fallbacks.Contains(fallback))
                {
                    fallbacks.Add(fallback);
                }
            }
        }

        return fallbacks;
    }

    private static void RestoreMutation(FontMutation mutation)
    {
        if (mutation.Selection.Mode == FontSelectionMode.NativeChineseFallback)
        {
            return;
        }

        if (!GodotObject.IsInstanceValid(mutation.Target))
        {
            return;
        }

        mutation.Target.BaselineOffset = mutation.OriginalBaselineOffset;
        if (mutation.UseFallback)
        {
            mutation.Target.BaseFont = mutation.Original;
            mutation.Target.Fallbacks = mutation.OriginalFallbacks ?? new Godot.Collections.Array<Font>();
        }
        else
        {
            mutation.Target.BaseFont = mutation.Original;
            mutation.Target.Fallbacks = mutation.OriginalFallbacks
                ?? new Godot.Collections.Array<Font>();
        }

        mutation.Target.EmitChanged();
    }
}

[HarmonyLib.HarmonyPatch(typeof(MegaCrit.Sts2.Core.Localization.LocManager), "TriggerLocaleChange")]
internal static class LocManagerTriggerLocaleChangeFontPatch
{
    private static void Prefix(MegaCrit.Sts2.Core.Localization.LocManager __instance) =>
        SharedFontThemeManager.SynchronizeLanguage(__instance.Language);
}
