using System.Text.RegularExpressions;
using Godot;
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

    private static readonly Regex HanBeforeColourAscii = new(
        $@"(?<han>[{HanRanges}])(?<open>\[(?:{ColourTagNames})(?:\s*=[^\]]+)?\])(?<value>[{AsciiValueCharacters}]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex ColourAsciiBeforeHan = new(
        $@"(?<value>[{AsciiValueCharacters}]+)(?<close>\[/(?:{ColourTagNames})\])(?<han>[{HanRanges}])",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex ColourHanBeforeAscii = new(
        $@"(?<han>[{HanRanges}])(?<close>\[/(?:{ColourTagNames})\])(?<value>[{AsciiValueCharacters}]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex AsciiBeforeColourHan = new(
        $@"(?<value>[{AsciiValueCharacters}]+)(?<open>\[(?:{ColourTagNames})(?:\s*=[^\]]+)?\])(?<han>[{HanRanges}])",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex ColourHanBeforeColourAscii = new(
        $@"(?<han>[{HanRanges}])(?<close>\[/(?:{ColourTagNames})\])(?<open>\[(?:{ColourTagNames})(?:\s*=[^\]]+)?\])(?<value>[{AsciiValueCharacters}]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex ColourAsciiBeforeColourHan = new(
        $@"(?<value>[{AsciiValueCharacters}]+)(?<close>\[/(?:{ColourTagNames})\])(?<open>\[(?:{ColourTagNames})(?:\s*=[^\]]+)?\])(?<han>[{HanRanges}])",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal static string AddFallbackSpacing(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        string result = HanBeforeColourAscii.Replace(
            text,
            match =>
                $"{match.Groups["han"].Value}{BoundarySpace}"
                + $"{match.Groups["open"].Value}{match.Groups["value"].Value}");
        result = ColourAsciiBeforeHan.Replace(
            result,
            match =>
                $"{match.Groups["value"].Value}{match.Groups["close"].Value}{ReverseBoundarySpace}"
                + match.Groups["han"].Value);
        result = ColourHanBeforeAscii.Replace(
            result,
            match =>
                $"{match.Groups["han"].Value}{match.Groups["close"].Value}{BoundarySpace}"
                + match.Groups["value"].Value);
        result = AsciiBeforeColourHan.Replace(
            result,
            match =>
                $"{match.Groups["value"].Value}{BoundarySpace}{match.Groups["open"].Value}"
                + match.Groups["han"].Value);
        result = ColourHanBeforeColourAscii.Replace(
            result,
            match =>
                $"{match.Groups["han"].Value}{match.Groups["close"].Value}{BoundarySpace}"
                + $"{match.Groups["open"].Value}{match.Groups["value"].Value}");
        return ColourAsciiBeforeColourHan.Replace(
            result,
            match =>
                $"{match.Groups["value"].Value}{match.Groups["close"].Value}{ReverseBoundarySpace}"
                + $"{match.Groups["open"].Value}{match.Groups["han"].Value}");
    }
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
