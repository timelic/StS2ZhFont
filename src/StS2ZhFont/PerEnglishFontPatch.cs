using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using System.Reflection;

namespace StS2ZhFont;

/// <summary>
/// Replaces Chinese fonts by the original English font family, rather than by
/// the game's coarse Regular/Bold/Italic locale slots.
/// </summary>
[HarmonyPatch(typeof(FontControlUtils), nameof(FontControlUtils.ApplyLocaleFontSubstitution))]
public static class PerEnglishFontPatch
{
    // Godot metadata keys must be valid identifiers; periods are rejected.
    private const string MetadataPrefix = "_sts2_zh_font_original_role_";
    private const string AncientNameBannerTitlePathSuffix = "/AncientNameBanner/Epithet/Title";

    // The Ancient name banner places its display title immediately above a
    // separate Bitter subtitle. Nanxi's visual baseline sits lower than
    // Spectral's in this tight layout, so only this title gets lifted.
    private const float AncientNameBannerTitleBaselineOffset = -0.40f;

    private static readonly Dictionary<FontRole, FontFile> LoadedFonts = new();
    private static FontVariation? ancientNameBannerTitleFont;

    private enum FontRole
    {
        Unknown,
        Bitter,
        KreonRegular,
        KreonBold,
        SourceCodePro,
        Spectral,
    }

    static bool Prefix(Control control, FontType fontType, StringName themeFontName)
    {
        if (LocManager.Instance?.Language != "zhs")
        {
            return true;
        }

        try
        {
            FontRole role = GetOriginalRole(control, themeFontName);
            if (role == FontRole.Unknown)
            {
                role = InferRichTextRoleFromNormalFont(control, themeFontName);
            }

            if (role == FontRole.SourceCodePro)
            {
                // This font is deliberately kept as its original English face.
                // Returning false is essential: returning true would invoke the game's
                // generic CJK fallback and replace it with a native Chinese font.
                return false;
            }

            if (!TryGetReplacement(role, out FontFile? replacement) || replacement is null)
            {
                GD.Print($"[StS2ZhFont] No mapping for {role} ({control.GetPath()} / {themeFontName}); using game's fallback.");
                return true;
            }

            control.AddThemeFontOverride(themeFontName, GetControlReplacement(control, role, replacement));
            return false;
        }
        catch (Exception exception)
        {
            // Falling back to the game's implementation is safer than leaving a label without a font.
            GD.PrintErr($"[StS2ZhFont] Font substitution failed for {control.GetPath()}: {exception}");
            return true;
        }
    }

    private static FontRole GetOriginalRole(Control control, StringName themeFontName)
    {
        StringName metadataKey = MetadataPrefix + themeFontName;
        if (control.HasMeta(metadataKey))
        {
            return (FontRole)control.GetMeta(metadataKey).AsInt64();
        }

        Font? originalFont = control.GetThemeFont(themeFontName);
        FontRole role = Classify(originalFont);
        control.SetMeta(metadataKey, (long)role);

        GD.Print($"[StS2ZhFont] {control.GetPath()} / {themeFontName}: {DescribeFont(originalFont)} => {role}");
        return role;
    }

    private static FontRole InferRichTextRoleFromNormalFont(Control control, StringName themeFontName)
    {
        // RichTextLabel style slots (bold_font, italics_font, and so on) are
        // often deliberately empty in the scene/theme.  Returning control to
        // the game's locale fallback for those slots reintroduces its native
        // Source Han fonts inside otherwise replaced text.  Instead, inherit
        // the family chosen by this RichTextLabel's normal_font.
        string slot = themeFontName.ToString();
        if (slot is not ("bold_font" or "italics_font" or "bold_italics_font" or "mono_font"))
        {
            return FontRole.Unknown;
        }

        StringName normalFontName = "normal_font";
        FontRole normalRole;
        StringName normalMetadataKey = MetadataPrefix + normalFontName;
        if (control.HasMeta(normalMetadataKey))
        {
            normalRole = (FontRole)control.GetMeta(normalMetadataKey).AsInt64();
        }
        else
        {
            normalRole = Classify(control.GetThemeFont(normalFontName));
        }

        if (normalRole == FontRole.Unknown)
        {
            return FontRole.Unknown;
        }

        // Kreon has distinct visual weights.  The rest of the configured
        // Chinese families have a single chosen replacement for all variants.
        return slot is "bold_font" or "bold_italics_font"
            && normalRole == FontRole.KreonRegular
            ? FontRole.KreonBold
            : normalRole;
    }

    private static FontRole Classify(Font? font)
    {
        // Most controls point directly at a named theme resource. Main-menu labels
        // instead use an in-scene FontVariation, so walk through BaseFont as well.
        for (int depth = 0; font != null && depth < 8; depth++)
        {
            FontRole role = ClassifyPath(font.ResourcePath);
            if (role != FontRole.Unknown)
            {
                return role;
            }

            if (font is FontVariation variation && variation.BaseFont != font)
            {
                font = variation.BaseFont;
                continue;
            }

            break;
        }

        return FontRole.Unknown;
    }

    private static FontRole ClassifyPath(string resourcePath)
    {
        string path = resourcePath.ToLowerInvariant();
        if (path.Contains("bitter_medium_italic"))
        {
            return FontRole.Bitter;
        }
        if (path.Contains("kreon_regular"))
        {
            return FontRole.KreonRegular;
        }
        if (path.Contains("kreon_bold"))
        {
            return FontRole.KreonBold;
        }
        if (path.Contains("source_code_pro"))
        {
            return FontRole.SourceCodePro;
        }
        if (path.Contains("spectral"))
        {
            return FontRole.Spectral;
        }
        return FontRole.Unknown;
    }

    private static string DescribeFont(Font? font)
    {
        if (font is not FontVariation variation || variation.BaseFont == null)
        {
            return font?.ResourcePath ?? string.Empty;
        }

        return $"{font.ResourcePath} -> {variation.BaseFont.ResourcePath}";
    }

    private static Font GetControlReplacement(Control control, FontRole role, FontFile replacement)
    {
        if (role != FontRole.Spectral
            || !control.GetPath().ToString().EndsWith(AncientNameBannerTitlePathSuffix, StringComparison.Ordinal))
        {
            return replacement;
        }

        ancientNameBannerTitleFont ??= new FontVariation
        {
            BaseFont = replacement,
            BaselineOffset = AncientNameBannerTitleBaselineOffset,
        };
        return ancientNameBannerTitleFont;
    }

    private static bool TryGetReplacement(FontRole role, out FontFile? font)
    {
        string? filename = role switch
        {
            FontRole.Bitter => "SweiSpringSugarCJKsc-SemiBold.woff",
            FontRole.KreonRegular => "KreonBold-ZhenKaiGB-Composite.woff",
            FontRole.KreonBold => "KreonBold-ZhenKaiGB-Composite.woff",
            FontRole.Spectral => "NanXiChuXiaSong-Shifted.woff",
            _ => null,
        };

        if (filename == null)
        {
            font = null;
            return false;
        }

        if (LoadedFonts.TryGetValue(role, out FontFile? cached))
        {
            font = cached;
            return true;
        }

        string? modDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        if (string.IsNullOrEmpty(modDirectory))
        {
            font = null;
            return false;
        }

        string fontPath = Path.Combine(modDirectory, filename);
        FontFile loaded = new FontFile();
        Error error = loaded.LoadDynamicFont(fontPath);
        if (error != Error.Ok)
        {
            GD.PrintErr($"[StS2ZhFont] Could not load {fontPath}: {error}");
            font = null;
            return false;
        }

        ChineseFontMsdfFix.EnableForReplacement(loaded);
        LoadedFonts.Add(role, loaded);
        GD.Print($"[StS2ZhFont] Loaded {role} replacement: {fontPath}");
        font = loaded;
        return true;
    }
}
