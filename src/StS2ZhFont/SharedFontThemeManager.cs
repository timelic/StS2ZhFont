using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.Localization;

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
    internal const string ChineseLanguageCode = "zhs";

    private const int TargetMsdfPixelRange = 24;
    private const int TargetMsdfSize = 48;

    private static readonly ReplacementSpec[] ReplacementSpecs =
    [
        new(
            "res://themes/kreon_regular_shared.tres",
            "KreonBold-ZhenKaiGB-Composite.woff"),
        new(
            "res://themes/kreon_bold_shared.tres",
            "KreonBold-ZhenKaiGB-Composite.woff"),
        new(
            "res://themes/bitter_medium_italic_glyph_space_one.tres",
            "SweiSpringSugarCJKsc-SemiBold.woff"),
        new(
            "res://themes/spectral_bold_shared.tres",
            "NanXiChuXiaSong-Shifted.woff",
            UsesConfiguredFont: true),
        // Loadout ships a namespaced copy of the same theme resources. These
        // entries are optional so the base game remains fully independent of
        // that mod.
        new(
            "res://Loadout/themes/default/kreon_regular_shared.tres",
            "KreonBold-ZhenKaiGB-Composite.woff",
            Optional: true),
        new(
            "res://Loadout/themes/default/kreon_bold_shared.tres",
            "KreonBold-ZhenKaiGB-Composite.woff",
            Optional: true),
        new(
            "res://Loadout/themes/default/bitter_medium_italic_glyph_space_one.tres",
            "SweiSpringSugarCJKsc-SemiBold.woff",
            Optional: true),
        new(
            "res://Loadout/themes/default/spectral_bold_shared.tres",
            "NanXiChuXiaSong-Shifted.woff",
            Optional: true,
            UsesConfiguredFont: true),
    ];

    private static readonly Dictionary<string, FontFile> LoadedFonts =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<FontMutation> Mutations = new();
    private static bool installAttempted;
    private static bool installed;

    internal static bool IsInstalled => installed;

    internal static FontFile? GetLoadedReplacement(string filename) =>
        LoadedFonts.TryGetValue(filename, out FontFile? replacement) ? replacement : null;

    internal static string SelectedSpectralReplacementFilename => StS2ZhFontConfig.SpectralFont switch
    {
        SpectralFontChoice.SiYuanYingSong => "CorpSrcWinSong-0.400.woff",
        SpectralFontChoice.NanXiChuXiaSong => "NanXiChuXiaSong-Shifted.woff",
        SpectralFontChoice.ChillJinShuSong => "ChillJinshuSong-CompactRegular.woff",
        _ => "CorpSrcWinSong-0.400.woff",
    };

    internal static void SynchronizeLanguage(string language)
    {
        if (StS2ZhFontConfig.UseEmbeddedEnglishDefaultFont)
        {
            RestoreOriginals();
        }
        else if (string.Equals(language, ChineseLanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            InstallForChinese();
        }
        else
        {
            RestoreOriginals();
        }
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

                FontFile replacement = LoadReplacement(ResolveReplacementFilename(spec));
                prepared.Add(new FontMutation(
                    variation,
                    variation.BaseFont,
                    replacement,
                    spec.UsesConfiguredFont));
            }

            foreach (FontMutation mutation in prepared)
            {
                mutation.Target.BaseFont = mutation.Replacement;
                mutation.Target.EmitChanged();
            }

            Mutations.AddRange(prepared);
            installed = true;
            GD.Print("[StS2ZhFont] Installed shared Chinese theme fonts.");
        }
        catch (Exception exception)
        {
            foreach (FontMutation mutation in prepared)
            {
                mutation.Target.BaseFont = mutation.Original;
                mutation.Target.EmitChanged();
            }

            // Prepare all targets before changing any of them.  If one resource
            // is renamed by a game update, the game can safely keep its native
            // locale substitution instead of receiving a partial installation.
            GD.PrintErr($"[StS2ZhFont] Shared Chinese font install skipped: {exception.Message}");
        }
    }

    internal static void RefreshConfiguredOptions()
    {
        RefreshLoadedFontRendering();
        SynchronizeLanguage(LocManager.Instance?.Language ?? string.Empty);
        RefreshConfiguredSpectralFont();
    }

    internal static void RefreshConfiguredSpectralFont()
    {
        if (!installed || StS2ZhFontConfig.UseEmbeddedEnglishDefaultFont)
        {
            return;
        }

        try
        {
            FontFile replacement = LoadReplacement(SelectedSpectralReplacementFilename);
            foreach (FontMutation mutation in Mutations)
            {
                if (!mutation.UsesConfiguredFont || mutation.Target.BaseFont == replacement)
                {
                    continue;
                }

                mutation.Target.BaseFont = replacement;
                mutation.Target.EmitChanged();
            }

            GD.Print($"[StS2ZhFont] Switched Spectral replacement to {SelectedSpectralReplacementFilename}.");
        }
        catch (Exception exception)
        {
            GD.PrintErr($"[StS2ZhFont] Could not switch Spectral replacement: {exception.Message}");
        }
    }

    private static FontFile LoadReplacement(string filename)
    {
        if (LoadedFonts.TryGetValue(filename, out FontFile? cached))
        {
            return cached;
        }

        string? modDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        if (string.IsNullOrEmpty(modDirectory))
        {
            throw new InvalidOperationException("Could not locate the mod directory.");
        }

        string fontPath = Path.Combine(modDirectory, filename);
        FontFile loaded = new();
        Error error = loaded.LoadDynamicFont(fontPath);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"Could not load {fontPath}: {error}");
        }

        ConfigureMsdf(loaded);
        LoadedFonts.Add(filename, loaded);
        return loaded;
    }

    private static void RefreshLoadedFontRendering()
    {
        foreach (FontFile fontFile in LoadedFonts.Values)
        {
            bool wasMsdfEnabled = fontFile.MultichannelSignedDistanceField;
            ConfigureMsdf(fontFile);
            if (wasMsdfEnabled != fontFile.MultichannelSignedDistanceField)
            {
                fontFile.EmitChanged();
            }
        }
    }

    private static string ResolveReplacementFilename(ReplacementSpec spec) =>
        spec.UsesConfiguredFont ? SelectedSpectralReplacementFilename : spec.ReplacementFilename;

    private static void ConfigureMsdf(FontFile fontFile)
    {
        // The FontFile is still unused when first loaded, so no cache clear is
        // needed. If the setting changes later, EmitChanged is issued by
        // RefreshLoadedFontRendering.
        fontFile.MultichannelSignedDistanceField = StS2ZhFontConfig.EnableMsdfOptimization;
        fontFile.MsdfPixelRange = Math.Max(fontFile.MsdfPixelRange, TargetMsdfPixelRange);
        fontFile.MsdfSize = Math.Max(fontFile.MsdfSize, TargetMsdfSize);
    }

    private static void RestoreOriginals()
    {
        if (!installed)
        {
            return;
        }

        for (int index = Mutations.Count - 1; index >= 0; index--)
        {
            FontMutation mutation = Mutations[index];
            mutation.Target.BaseFont = mutation.Original;
            mutation.Target.EmitChanged();
        }

        Mutations.Clear();
        installed = false;
        installAttempted = false;
        GD.Print("[StS2ZhFont] Restored original theme fonts.");
    }

    private sealed record ReplacementSpec(
        string ThemeResourcePath,
        string ReplacementFilename,
        bool Optional = false,
        bool UsesConfiguredFont = false);

    private sealed record FontMutation(
        FontVariation Target,
        Font Original,
        FontFile Replacement,
        bool UsesConfiguredFont);
}

[HarmonyLib.HarmonyPatch(typeof(MegaCrit.Sts2.Core.Localization.LocManager), "TriggerLocaleChange")]
internal static class LocManagerTriggerLocaleChangeFontPatch
{
    private static void Prefix(MegaCrit.Sts2.Core.Localization.LocManager __instance) =>
        SharedFontThemeManager.SynchronizeLanguage(__instance.Language);
}
