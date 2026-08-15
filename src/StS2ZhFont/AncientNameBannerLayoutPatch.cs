using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes;

namespace StS2ZhFont;

/// <summary>
/// Keeps the Ancient name banner's outline proportional to the Chinese faces.
/// The scene uses the same authored outline size for the 72px name and the
/// 22px epithet, which makes the latter especially heavy with CJK glyphs.
/// </summary>
[HarmonyPatch(typeof(NAncientNameBanner), nameof(NAncientNameBanner._Ready))]
internal static class AncientNameBannerLayoutPatch
{
    private const int TitleOutlineSize = 9;
    private const int EpithetOutlineSize = 8;
    private const string OutlineSize = "outline_size";

    private sealed class ConstantState
    {
        internal required Control Control { get; init; }
        internal required StringName Name { get; init; }
        internal required bool HadOriginalOverride { get; init; }
        internal required int OriginalValue { get; init; }
        internal required int AppliedValue { get; set; }
    }

    private sealed class BannerState
    {
        internal required ulong BannerId { get; init; }
        internal required List<ConstantState> Constants { get; init; }
    }

    private static readonly Dictionary<ulong, BannerState> ActiveBanners = new();

    private static void Postfix(NAncientNameBanner __instance)
    {
        ulong bannerId = __instance.GetInstanceId();
        if (ActiveBanners.TryGetValue(bannerId, out BannerState? existing))
        {
            Apply(existing);
            return;
        }

        Label epithet = __instance.GetNode<Label>("Epithet");
        RichTextLabel title = __instance.GetNode<RichTextLabel>("Epithet/Title");
        BannerState state = new()
        {
            BannerId = bannerId,
            Constants =
            [
                Capture(epithet, OutlineSize, EpithetOutlineSize),
                Capture(title, OutlineSize, TitleOutlineSize),
            ],
        };
        ActiveBanners[bannerId] = state;
        __instance.TreeExiting += () => ActiveBanners.Remove(bannerId);
        Apply(state);
    }

    internal static void RefreshActiveBanners()
    {
        foreach ((ulong bannerId, BannerState state) in ActiveBanners.ToArray())
        {
            if (!GodotObject.IsInstanceValid(state.Constants[0].Control))
            {
                ActiveBanners.Remove(bannerId);
                continue;
            }

            Apply(state);
        }
    }

    private static ConstantState Capture(
        Control control,
        string themeConstantName,
        int appliedValue) =>
        new()
        {
            Control = control,
            Name = themeConstantName,
            HadOriginalOverride = control.HasThemeConstantOverride(themeConstantName),
            OriginalValue = control.GetThemeConstant(themeConstantName),
            AppliedValue = appliedValue,
        };

    private static void Apply(BannerState state)
    {
        bool enabled = SharedFontThemeManager.IsSupportedChineseLanguage(
                LocManager.Instance?.Language)
            && StS2ZhFontConfig.EnableUiLayoutAdaptiveOptimization;

        foreach (ConstantState constant in state.Constants)
        {
            if (!GodotObject.IsInstanceValid(constant.Control))
            {
                continue;
            }

            if (enabled)
            {
                constant.Control.AddThemeConstantOverride(
                    constant.Name,
                    constant.AppliedValue);
                continue;
            }

            if (constant.Control.GetThemeConstant(constant.Name)
                != constant.AppliedValue)
            {
                continue;
            }

            if (constant.HadOriginalOverride)
            {
                constant.Control.AddThemeConstantOverride(
                    constant.Name,
                    constant.OriginalValue);
            }
            else
            {
                constant.Control.RemoveThemeConstantOverride(constant.Name);
            }
        }
    }
}
