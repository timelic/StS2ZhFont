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
    private static readonly Dictionary<ulong, ActNameLayoutState> ActiveActNames = new();

    private sealed class ActNameLayoutState
    {
        internal required Control ActName { get; init; }
        internal required Vector2 OriginalPosition { get; init; }
    }

    private static void Postfix(NActBanner __instance)
    {
        Control actName = __instance.GetNode<Control>("ActName");
        RefreshActName(TrackActName(actName));
    }

    internal static void RefreshActiveBanners()
    {
        foreach ((ulong controlId, ActNameLayoutState state)
            in ActiveActNames.ToArray())
        {
            if (!GodotObject.IsInstanceValid(state.ActName))
            {
                ActiveActNames.Remove(controlId);
                continue;
            }

            RefreshActName(state);
        }
    }

    private static ActNameLayoutState TrackActName(Control actName)
    {
        ulong controlId = actName.GetInstanceId();
        if (ActiveActNames.TryGetValue(controlId, out ActNameLayoutState? existing))
        {
            if (existing.ActName == actName)
            {
                return existing;
            }

            RemoveActName(controlId, existing.ActName);
        }

        ActNameLayoutState state = new()
        {
            ActName = actName,
            OriginalPosition = actName.Position,
        };
        ActiveActNames[controlId] = state;
        actName.TreeExiting += () => RemoveActName(controlId, actName);
        return state;
    }

    private static void RefreshActName(ActNameLayoutState state)
    {
        bool hasActiveTitleReplacement =
            SharedFontThemeManager.IsSupportedChineseLanguage(
                LocManager.Instance?.Language)
            && FontSettingsState.EnableUiLayoutAdaptiveOptimization
            && SharedFontThemeManager.SelectedSpectralReplacementFilename is not null
            && SharedFontThemeManager.UsesCustomReplacement(
                state.ActName.GetThemeFont("font"));
        Vector2 desiredPosition = state.OriginalPosition
            + (hasActiveTitleReplacement
                ? Vector2.Down * ActNameVerticalOffset
                : Vector2.Zero);
        if (state.ActName.Position != desiredPosition)
        {
            state.ActName.Position = desiredPosition;
        }
    }

    private static void RemoveActName(ulong controlId, Control expectedActName)
    {
        if (ActiveActNames.TryGetValue(controlId, out ActNameLayoutState? state)
            && state.ActName != expectedActName)
        {
            return;
        }

        ActiveActNames.Remove(controlId);
    }
}
