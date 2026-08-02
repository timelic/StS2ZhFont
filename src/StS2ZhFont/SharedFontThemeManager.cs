using System.Reflection;
using Godot;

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
            "NanXiChuXiaSong-Shifted.woff"),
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
            Optional: true),
    ];

    private static readonly Dictionary<string, FontFile> LoadedFonts =
        new(StringComparer.OrdinalIgnoreCase);
    private static readonly List<FontMutation> Mutations = new();
    private static bool installAttempted;
    private static bool installed;

    internal static bool IsInstalled => installed;

    internal static FontFile? GetLoadedReplacement(string filename) =>
        LoadedFonts.TryGetValue(filename, out FontFile? replacement) ? replacement : null;

    internal static void SynchronizeLanguage(string language)
    {
        if (string.Equals(language, ChineseLanguageCode, StringComparison.OrdinalIgnoreCase))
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

                FontFile replacement = LoadReplacement(spec.ReplacementFilename);
                prepared.Add(new FontMutation(variation, variation.BaseFont, replacement));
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

    private static void ConfigureMsdf(FontFile fontFile)
    {
        // The FontFile is still unused at this point, so no ClearCache or
        // scene-tree refresh is needed after configuring the import settings.
        fontFile.MultichannelSignedDistanceField = true;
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
        bool Optional = false);

    private sealed record FontMutation(FontVariation Target, Font Original, FontFile Replacement);
}

[HarmonyLib.HarmonyPatch(typeof(MegaCrit.Sts2.Core.Localization.LocManager), "TriggerLocaleChange")]
internal static class LocManagerTriggerLocaleChangeFontPatch
{
    private static void Prefix(MegaCrit.Sts2.Core.Localization.LocManager __instance) =>
        SharedFontThemeManager.SynchronizeLanguage(__instance.Language);
}

[HarmonyLib.HarmonyPatch(typeof(MegaCrit.Sts2.Core.Localization.Fonts.FontManager), nameof(MegaCrit.Sts2.Core.Localization.Fonts.FontManager.NeedsFontSubstitution))]
internal static class FontManagerNeedsSubstitutionPatch
{
    private static void Postfix(string language, ref bool __result)
    {
        if (!string.Equals(language, SharedFontThemeManager.ChineseLanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // Normally TriggerLocaleChange installs the resources before any UI
        // callback.  This fallback also covers a late-loaded mod or a scene
        // that is created before the first locale notification.
        if (!SharedFontThemeManager.IsInstalled)
        {
            SharedFontThemeManager.SynchronizeLanguage(language);
        }

        if (SharedFontThemeManager.IsInstalled)
        {
            __result = false;
        }
    }
}
