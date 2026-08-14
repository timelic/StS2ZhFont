using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Localization;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;

namespace StS2ZhFont;

/// <summary>
/// GPOS cannot position a pair split across two RichTextLabel BBCode runs.
/// The game uses custom colour tags such as [green]94[/green], so add a narrow
/// non-breaking space at Han/alphanumeric style boundaries as a fallback.
/// </summary>
internal static class RichTextCjkSpacing
{
    // Use one narrow fallback for both directions. This is intentionally
    // smaller than the normal NBSP used by the first implementation.
    private const char BoundarySpace = '\u202F';
    // Keep the reverse boundary non-breaking while reducing its visible
    // advance to roughly three-fifths of the current narrow space.
    private const string ReverseBoundarySpace = "\u2060\u200A";
    private const string HanRanges = "\\u3400-\\u4DBF\\u4E00-\\u9FFF\\uF900-\\uFAFF";
    private const string ColourTagNames = "aqua|blue|gold|green|orange|pink|purple|red|color";
    private const string AsciiValueCharacters = "-A-Za-z0-9%+\\u2212";
    private static readonly string OpenColourTag =
        $@"\[(?:{ColourTagNames})(?:\s*=[^\]]+)?\]";
    private static readonly string CloseColourTag =
        $@"\[/(?:{ColourTagNames})\]";

    private static readonly Regex ColourBoundary = new(
        $@"(?:
            (?<han_close_open_han>[{HanRanges}])(?<han_close_open_close>{CloseColourTag})(?<han_close_open_open>{OpenColourTag})(?<han_close_open_value>[{AsciiValueCharacters}]+)
            |(?<value_close_open_value>[{AsciiValueCharacters}]+)(?<value_close_open_close>{CloseColourTag})(?<value_close_open_open>{OpenColourTag})(?<value_close_open_han>[{HanRanges}])
            |(?<han_open_han>[{HanRanges}])(?<han_open_open>{OpenColourTag})(?<han_open_value>[{AsciiValueCharacters}]+)
            |(?<value_close_han_value>[{AsciiValueCharacters}]+)(?<value_close_han_close>{CloseColourTag})(?<value_close_han_han>[{HanRanges}])
            |(?<han_close_value_han>[{HanRanges}])(?<han_close_value_close>{CloseColourTag})(?<han_close_value_value>[{AsciiValueCharacters}]+)
            |(?<value_open_han_value>[{AsciiValueCharacters}]+)(?<value_open_han_open>{OpenColourTag})(?<value_open_han_han>[{HanRanges}])
        )",
        RegexOptions.Compiled
        | RegexOptions.IgnoreCase
        | RegexOptions.IgnorePatternWhitespace
        | RegexOptions.CultureInvariant);

    // GPOS cannot add space across the Kreon/CJK font boundary even when the
    // text uses one RichText span, so apply the same narrow boundary fallback
    // in DEV and Release.
    private static readonly Regex PlainBoundary = new(
        $@"(?:(?<han_to_value>[{HanRanges}])(?=[{AsciiValueCharacters}])
            |(?<value_to_han>[{AsciiValueCharacters}])(?=[{HanRanges}]))",
        RegexOptions.Compiled
        | RegexOptions.IgnoreCase
        | RegexOptions.IgnorePatternWhitespace
        | RegexOptions.CultureInvariant);

    internal static string AddFallbackSpacing(string text)
    {
        if (string.IsNullOrEmpty(text)
            || !StS2ZhFontConfig.EnableFontSpacingOptimization
            || !string.Equals(
                LocManager.Instance?.Language,
                SharedFontThemeManager.ChineseLanguageCode,
                StringComparison.OrdinalIgnoreCase)
            || !MayContainCjkBoundary(text))
        {
            return text;
        }

        string withColourBoundaries = ColourBoundary.Replace(text, ReplaceBoundary);
        return PlainBoundary.Replace(withColourBoundaries, ReplacePlainBoundary);
    }

    internal static void RefreshAllLabels()
    {
        SceneTree? tree = Engine.GetMainLoop() as SceneTree;
        if (tree?.Root is not Node root)
        {
            return;
        }

        RefreshNode(root);
    }

    private static void RefreshNode(Node node)
    {
        if (node is MegaRichTextLabel richTextLabel)
        {
            string current = richTextLabel.Get("bbcode").AsString();
            string refreshed = AddFallbackSpacing(RemoveFallbackSpacing(current));
            if (!string.Equals(current, refreshed, StringComparison.Ordinal))
            {
                richTextLabel.SetText(refreshed);
            }
        }
        else if (node is Label label)
        {
            string current = label.Text;
            string clean = RemoveFallbackSpacing(current);
            string refreshed = SharedFontThemeManager.UsesFallbackReplacement(
                label.GetThemeFont("font"))
                ? AddFallbackSpacing(clean)
                : clean;
            if (!string.Equals(current, refreshed, StringComparison.Ordinal))
            {
                label.SetText(refreshed);
            }
        }

        foreach (Node child in node.GetChildren())
        {
            RefreshNode(child);
        }
    }

    private static string RemoveFallbackSpacing(string text) =>
        text.Replace(BoundarySpace.ToString(), string.Empty, StringComparison.Ordinal)
            .Replace(ReverseBoundarySpace, string.Empty, StringComparison.Ordinal);

    private static string ReplaceBoundary(Match match)
    {
        if (match.Groups["han_close_open_han"].Success)
        {
            return $"{match.Groups["han_close_open_han"].Value}"
                + $"{match.Groups["han_close_open_close"].Value}{BoundarySpace}"
                + $"{match.Groups["han_close_open_open"].Value}{match.Groups["han_close_open_value"].Value}";
        }

        if (match.Groups["value_close_open_value"].Success)
        {
            return $"{match.Groups["value_close_open_value"].Value}"
                + $"{match.Groups["value_close_open_close"].Value}{ReverseBoundarySpace}"
                + $"{match.Groups["value_close_open_open"].Value}{match.Groups["value_close_open_han"].Value}";
        }

        if (match.Groups["han_open_han"].Success)
        {
            return $"{match.Groups["han_open_han"].Value}{BoundarySpace}"
                + $"{match.Groups["han_open_open"].Value}{match.Groups["han_open_value"].Value}";
        }

        if (match.Groups["value_close_han_value"].Success)
        {
            return $"{match.Groups["value_close_han_value"].Value}"
                + $"{match.Groups["value_close_han_close"].Value}{ReverseBoundarySpace}"
                + match.Groups["value_close_han_han"].Value;
        }

        if (match.Groups["han_close_value_han"].Success)
        {
            return $"{match.Groups["han_close_value_han"].Value}"
                + $"{match.Groups["han_close_value_close"].Value}{BoundarySpace}"
                + match.Groups["han_close_value_value"].Value;
        }

        return $"{match.Groups["value_open_han_value"].Value}{BoundarySpace}"
            + $"{match.Groups["value_open_han_open"].Value}{match.Groups["value_open_han_han"].Value}";
    }

    private static string ReplacePlainBoundary(Match match)
    {
        if (match.Groups["han_to_value"].Success)
        {
            return match.Groups["han_to_value"].Value
                + BoundarySpace;
        }

        return match.Groups["value_to_han"].Value + ReverseBoundarySpace;
    }

    private static bool MayContainCjkBoundary(string text)
    {
        bool containsHan = false;
        bool containsAsciiValue = false;
        foreach (char character in text)
        {
            if (IsHan(character))
            {
                containsHan = true;
            }
            else if (character is >= '0' and <= '9'
                or >= 'A' and <= 'Z'
                or >= 'a' and <= 'z'
                or '-' or '%' or '+' or '\u2212')
            {
                containsAsciiValue = true;
            }

            if (containsHan && containsAsciiValue)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsHan(char character) =>
        character is >= '\u3400' and <= '\u4DBF'
            or >= '\u4E00' and <= '\u9FFF'
            or >= '\uF900' and <= '\uFAFF';
}

[HarmonyPatch(typeof(RichTextLabel), nameof(RichTextLabel.SetText))]
internal static class RichTextLabelSetTextCjkSpacingPatch
{
    private static void Prefix(RichTextLabel __instance, ref string text)
    {
        if (__instance is MegaRichTextLabel)
        {
            text = RichTextCjkSpacing.AddFallbackSpacing(text);
        }
    }
}

[HarmonyPatch(typeof(Label), nameof(Label.SetText))]
internal static class LabelSetTextCjkSpacingPatch
{
    private static void Prefix(Label __instance, ref string text)
    {
        // A normal Label can use many unrelated fonts. Restrict the plain
        // spacing workaround to labels whose effective theme font actually
        // reaches one of our active fallback resources.
        if (SharedFontThemeManager.UsesFallbackReplacement(
                __instance.GetThemeFont("font")))
        {
            text = RichTextCjkSpacing.AddFallbackSpacing(text);
        }
    }
}

[HarmonyPatch(typeof(RichTextLabel), nameof(RichTextLabel.ParseBbcode))]
internal static class RichTextLabelParseBbcodeCjkSpacingPatch
{
    private static void Prefix(RichTextLabel __instance, ref string bbcode)
    {
        if (__instance is MegaRichTextLabel)
        {
            bbcode = RichTextCjkSpacing.AddFallbackSpacing(bbcode);
        }
    }
}
