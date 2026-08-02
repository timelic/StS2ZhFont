using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace StS2ZhFont;

/// <summary>
/// Keeps the one tight Ancient-name layout correction that cannot be expressed
/// on the shared Spectral resource without moving every Spectral label.
/// </summary>
[HarmonyPatch(typeof(FontControlUtils), nameof(FontControlUtils.ApplyLocaleFontSubstitution))]
internal static class AncientNameBannerFontPatch
{
    private const float BaselineOffset = -0.40f;
    private const string SpectralReplacement = "NanXiChuXiaSong-Shifted.woff";

    private static FontVariation? titleFont;

    private static bool Prefix(Control control, StringName themeFontName)
    {
        if (!SharedFontThemeManager.IsInstalled
            || !IsAncientNameTitle(control))
        {
            return true;
        }

        FontFile? replacement = SharedFontThemeManager.GetLoadedReplacement(SpectralReplacement);
        if (replacement is null)
        {
            return true;
        }

        titleFont ??= new FontVariation
        {
            BaseFont = replacement,
            BaselineOffset = BaselineOffset,
        };
        control.AddThemeFontOverride(themeFontName, titleFont);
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
