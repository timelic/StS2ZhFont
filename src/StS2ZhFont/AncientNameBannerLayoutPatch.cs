using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes;
using System.Threading.Tasks;

namespace StS2ZhFont;

/// <summary>
/// Adjusts the Ancient name title independently from its epithet. The game
/// uses one banner for both its centered entrance animation and its compact
/// lower-left dialogue layout, so each state needs its own small correction.
/// </summary>
[HarmonyPatch(typeof(NAncientNameBanner), nameof(NAncientNameBanner._Ready))]
internal static class AncientNameBannerLayoutPatch
{
    private static readonly Dictionary<ulong, AncientNameLayoutState> ActiveBanners = new();

    private sealed class AncientNameLayoutState
    {
        internal required NAncientNameBanner Banner { get; init; }
        internal required Control Title { get; init; }
        internal required Vector2 OriginalTitlePosition { get; init; }
        internal bool IsLowerLeftLayout { get; set; }
    }

    private static void Postfix(NAncientNameBanner __instance)
    {
        Control title = __instance.GetNode<Control>("%Title");
        AncientNameLayoutState state = TrackBanner(__instance, title);
        RefreshTitle(state);
    }

    internal static void RefreshActiveBanners()
    {
        foreach ((ulong bannerId, AncientNameLayoutState state) in ActiveBanners.ToArray())
        {
            if (!GodotObject.IsInstanceValid(state.Banner)
                || !GodotObject.IsInstanceValid(state.Title))
            {
                ActiveBanners.Remove(bannerId);
                continue;
            }

            RefreshTitle(state);
        }
    }

    internal static void MarkLowerLeftLayout(NAncientNameBanner banner)
    {
        if (!ActiveBanners.TryGetValue(banner.GetInstanceId(), out AncientNameLayoutState? state)
            || state.Banner != banner)
        {
            return;
        }

        state.IsLowerLeftLayout = true;
        RefreshTitle(state);
    }

    private static AncientNameLayoutState TrackBanner(
        NAncientNameBanner banner,
        Control title)
    {
        ulong bannerId = banner.GetInstanceId();
        if (ActiveBanners.TryGetValue(bannerId, out AncientNameLayoutState? existing))
        {
            if (existing.Banner == banner && existing.Title == title)
            {
                return existing;
            }

            ActiveBanners.Remove(bannerId);
        }

        AncientNameLayoutState state = new()
        {
            Banner = banner,
            Title = title,
            OriginalTitlePosition = title.Position,
        };
        ActiveBanners[bannerId] = state;
        banner.TreeExiting += () => RemoveBanner(bannerId, banner);
        return state;
    }

    private static void RemoveBanner(ulong bannerId, NAncientNameBanner expectedBanner)
    {
        if (ActiveBanners.TryGetValue(bannerId, out AncientNameLayoutState? state)
            && state.Banner != expectedBanner)
        {
            return;
        }

        ActiveBanners.Remove(bannerId);
    }

    private static void RefreshTitle(AncientNameLayoutState state)
    {
        float offset = GetTitleVerticalOffset(state.IsLowerLeftLayout);
        Vector2 desiredPosition = state.OriginalTitlePosition + Vector2.Up * offset;
        if (state.Title.Position != desiredPosition)
        {
            state.Title.Position = desiredPosition;
        }
    }

    private static float GetTitleVerticalOffset(bool isLowerLeftLayout)
    {
        if (!FontSettingsState.EnableUiLayoutAdaptiveOptimization)
        {
            return 0f;
        }

        return FontSettingsState.SpectralFont switch
        {
            SpectralFontChoice.SiYuanYingSong => isLowerLeftLayout ? -15f : 12f,
            SpectralFontChoice.NanXiChuXiaSong => isLowerLeftLayout ? -9f : 12f,
            SpectralFontChoice.ChillJinShuSong => isLowerLeftLayout ? -12f : 9f,
            _ => 0f,
        };
    }
}

/// <summary>
/// The same banner is moved to its lower-left dialogue position at the end of
/// its entrance animation. Refresh the title after that animation so the
/// larger lower-left correction survives the game's own Position assignments.
/// </summary>
[HarmonyPatch(typeof(NAncientNameBanner), "AnimateVfx")]
internal static class AncientNameBannerAnimationPatch
{
    private static void Postfix(NAncientNameBanner __instance, ref Task __result)
    {
        __result = RefreshAfterAnimation(__instance, __result);
    }

    private static async Task RefreshAfterAnimation(
        NAncientNameBanner banner,
        Task animation)
    {
        await animation;
        AncientNameBannerLayoutPatch.MarkLowerLeftLayout(banner);
    }
}
