using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;

namespace StS2ZhFont;

/// <summary>
/// Keeps the localized act name visually separated from its act-number label.
/// The Chinese replacement face has a taller visual body than the game's
/// original face, so the name needs a small layout correction in this banner.
/// </summary>
[HarmonyPatch(typeof(NActBanner), nameof(NActBanner._Ready))]
internal static class ActBannerLayoutPatch
{
    private const float ActNameVerticalOffset = 12f;

    private static void Postfix(NActBanner __instance)
    {
        if (!SharedFontThemeManager.IsSupportedChineseLanguage(
                LocManager.Instance?.Language))
        {
            return;
        }

        Control actName = __instance.GetNode<Control>("ActName");
        actName.Position += Vector2.Down * ActNameVerticalOffset;
    }
}
