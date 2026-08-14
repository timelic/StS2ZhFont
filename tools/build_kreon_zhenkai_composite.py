#!/usr/bin/env python3
"""Build a Kreon font with CJK glyphs added for missing codepoints.

The output deliberately starts with the Kreon base font, rather than with the
Chinese font.  Consequently all glyphs already supplied by Kreon (including its
English letters, numbers, symbols, advance widths, kerning tables, and
vertical metrics) remain the Kreon version.  Only codepoints absent from
Kreon get a transformed CJK-font outline.
"""

from __future__ import annotations

import argparse
import statistics
from pathlib import Path

from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.otlLib.builder import buildLookup, buildPairPosClassesSubtable, buildValue
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables import otTables


def unicode_cmap(font: TTFont) -> dict[int, str]:
    cmap: dict[int, str] = {}
    for table in font["cmap"].tables:
        if table.isUnicode():
            cmap.update(table.cmap)
    return cmap


def bounds(font: TTFont, glyph_name: str):
    pen = BoundsPen(font.getGlyphSet())
    font.getGlyphSet()[glyph_name].draw(pen)
    return pen.bounds


def derive_vertical_offset(
    cjk_font: TTFont, reference: TTFont, scale: float
) -> tuple[int, int]:
    """Match CJK-font visual centres to the game's native Chinese font."""
    cjk_cmap = unicode_cmap(cjk_font)
    reference_cmap = unicode_cmap(reference)
    offsets: list[float] = []

    # CJK Unified Ideographs are a large, representative sample and avoid
    # punctuation whose intended vertical alignment is different.
    for codepoint in range(0x4E00, 0xA000):
        cjk_glyph = cjk_cmap.get(codepoint)
        reference_glyph = reference_cmap.get(codepoint)
        if not cjk_glyph or not reference_glyph:
            continue
        cjk_bounds = bounds(cjk_font, cjk_glyph)
        reference_bounds = bounds(reference, reference_glyph)
        if not cjk_bounds or not reference_bounds:
            continue
        cjk_center = (cjk_bounds[1] + cjk_bounds[3]) * scale / 2
        reference_center = (reference_bounds[1] + reference_bounds[3]) * scale / 2
        offsets.append(reference_center - cjk_center)

    if not offsets:
        raise RuntimeError("No shared CJK glyphs found for baseline calibration")
    return round(statistics.median(offsets)), len(offsets)


def set_family_names(font: TTFont, family: str, postscript: str) -> None:
    full_name = family
    for platform_id, encoding_id, language_id in ((3, 1, 0x0409), (1, 0, 0)):
        font["name"].setName(family, 1, platform_id, encoding_id, language_id)
        font["name"].setName("Regular", 2, platform_id, encoding_id, language_id)
        font["name"].setName(full_name, 4, platform_id, encoding_id, language_id)
        font["name"].setName(postscript, 6, platform_id, encoding_id, language_id)


def shift_base_unicode_glyphs(font: TTFont, y_offset: int) -> None:
    """Move every Unicode-mapped Kreon outline without changing advances or metrics."""
    if not y_offset:
        return
    cmap = unicode_cmap(font)
    glyph_set = font.getGlyphSet()
    for glyph_name in set(cmap.values()):
        pen = TTGlyphPen(glyph_set)
        glyph_set[glyph_name].draw(TransformPen(pen, (1, 0, 0, 1, 0, y_offset)))
        font["glyf"][glyph_name] = pen.glyph()


def shift_ascii_digits(font: TTFont, y_offset: int) -> None:
    """Optionally apply a further adjustment to 0-9 only."""
    if not y_offset:
        return
    cmap = unicode_cmap(font)
    glyph_set = font.getGlyphSet()
    for codepoint in range(ord("0"), ord("9") + 1):
        glyph_name = cmap[codepoint]
        pen = TTGlyphPen(glyph_set)
        glyph_set[glyph_name].draw(TransformPen(pen, (1, 0, 0, 1, 0, y_offset)))
        font["glyf"][glyph_name] = pen.glyph()


def cjk_codepoint(codepoint: int) -> bool:
    """Return whether a codepoint is a CJK ideograph likely used as Han text."""
    return (
        0x3400 <= codepoint <= 0x4DBF
        or 0x4E00 <= codepoint <= 0x9FFF
        or 0xF900 <= codepoint <= 0xFAFF
        or 0x20000 <= codepoint <= 0x2FA1F
    )


def ink_side_bearings(font: TTFont, glyph_name: str) -> tuple[int, int]:
    """Return the left and right ink side bearings for a glyph."""
    advance_width, left_side_bearing = font["hmtx"].metrics[glyph_name]
    glyph_bounds = bounds(font, glyph_name)
    if not glyph_bounds:
        return left_side_bearing, advance_width - left_side_bearing
    return left_side_bearing, round(advance_width - glyph_bounds[2])


def grouped_glyphs(values: dict[str, int]) -> dict[int, tuple[str, ...]]:
    """Group glyphs by an exact side-bearing value for compact GPOS classes."""
    groups: dict[int, set[str]] = {}
    for glyph_name, value in values.items():
        groups.setdefault(value, set()).add(glyph_name)
    return {
        value: tuple(sorted(glyph_names))
        for value, glyph_names in sorted(groups.items())
    }


def build_spacing_subtable(
    font: TTFont,
    first_glyphs: dict[str, int],
    second_glyphs: dict[str, int],
    minimum_gap: int,
) -> tuple[object | None, int, int, int]:
    """Build a compact class-based GPOS lookup for a minimum ink gap.

    ``first_glyphs`` contains right side bearings and ``second_glyphs``
    contains left side bearings.  The adjustment is applied to the first
    glyph's x advance, so only the requested adjacent pair gets extra space;
    ordinary Han-to-Han spacing remains unchanged.
    """
    first_classes = grouped_glyphs(first_glyphs)
    second_classes = grouped_glyphs(second_glyphs)
    pairs: dict[tuple[tuple[str, ...], tuple[str, ...]], tuple[object, None]] = {}
    nonzero_pairs = 0

    for first_bearing, first_class in first_classes.items():
        for second_bearing, second_class in second_classes.items():
            adjustment = max(0, minimum_gap - first_bearing - second_bearing)
            if adjustment:
                pairs[(first_class, second_class)] = (
                    buildValue({"XAdvance": adjustment}),
                    None,
                )
                nonzero_pairs += 1

    if not pairs:
        return None, 0, len(first_classes), len(second_classes)

    subtable = buildPairPosClassesSubtable(
        pairs,
        font.getReverseGlyphMap(),
    )
    return subtable, nonzero_pairs, len(first_classes), len(second_classes)


def add_cjk_latin_spacing(
    font: TTFont,
    cmap: dict[int, str],
    cjk_to_latin_gap: int,
    latin_to_cjk_gap: int,
) -> tuple[int, int]:
    """Add pair-specific spacing between Han ideographs and ASCII alphanumerics."""
    if "GPOS" not in font:
        raise RuntimeError("The Kreon base font must contain a GPOS table for pair spacing")

    cjk_left: dict[str, int] = {}
    cjk_right: dict[str, int] = {}
    latin_left: dict[str, int] = {}
    latin_right: dict[str, int] = {}
    for codepoint, glyph_name in cmap.items():
        if cjk_codepoint(codepoint):
            left_side_bearing, right_side_bearing = ink_side_bearings(font, glyph_name)
            cjk_left[glyph_name] = left_side_bearing
            cjk_right[glyph_name] = right_side_bearing
        elif (
            0x30 <= codepoint <= 0x39
            or 0x41 <= codepoint <= 0x5A
            or 0x61 <= codepoint <= 0x7A
        ):
            left_side_bearing, right_side_bearing = ink_side_bearings(font, glyph_name)
            latin_left[glyph_name] = left_side_bearing
            latin_right[glyph_name] = right_side_bearing

    gpos = font["GPOS"].table
    lookup_list = gpos.LookupList
    kern_feature_record = next(
        (
            feature
            for feature in gpos.FeatureList.FeatureRecord
            if feature.FeatureTag == "kern"
        ),
        None,
    )
    if kern_feature_record is None:
        kern_feature_record = otTables.FeatureRecord()
        kern_feature_record.FeatureTag = "kern"
        kern_feature_record.Feature = otTables.Feature()
        kern_feature_record.Feature.LookupListIndex = []
        gpos.FeatureList.FeatureRecord.append(kern_feature_record)
        gpos.FeatureList.FeatureCount = len(gpos.FeatureList.FeatureRecord)
        new_feature_index = gpos.FeatureList.FeatureCount - 1
        for script_record in gpos.ScriptList.ScriptRecord:
            lang_systems = [script_record.Script.DefaultLangSys] + [
                record.LangSys for record in script_record.Script.LangSysRecord
            ]
            for lang_system in lang_systems:
                if lang_system is not None and new_feature_index not in lang_system.FeatureIndex:
                    lang_system.FeatureIndex.append(new_feature_index)
                    lang_system.FeatureCount = len(lang_system.FeatureIndex)
    kern_feature = kern_feature_record.Feature
    new_lookup_indices: list[int] = []
    spacing_pairs = []

    for first_glyphs, second_glyphs, minimum_gap in (
        (cjk_right, latin_left, cjk_to_latin_gap),
        (latin_right, cjk_left, latin_to_cjk_gap),
    ):
        subtable, nonzero_pairs, first_class_count, second_class_count = build_spacing_subtable(
            font,
            first_glyphs,
            second_glyphs,
            minimum_gap,
        )
        if subtable is None:
            continue
        lookup = buildLookup([subtable], table="GPOS")
        lookup_index = len(lookup_list.Lookup)
        lookup_list.Lookup.append(lookup)
        new_lookup_indices.append(lookup_index)
        spacing_pairs.append((nonzero_pairs, first_class_count, second_class_count))

    lookup_list.LookupCount = len(lookup_list.Lookup)
    kern_feature.LookupListIndex.extend(new_lookup_indices)
    print(
        "  CJK/Latin spacing lookups: "
        + ", ".join(
            f"{pairs} adjustments ({classes1}x{classes2} classes)"
            for pairs, classes1, classes2 in spacing_pairs
        )
    )
    return len(new_lookup_indices), sum(item[0] for item in spacing_pairs)


def build(
    kreon_path: Path,
    cjk_font_path: Path,
    reference_path: Path,
    output_path: Path,
    family_name: str,
    postscript_name: str,
    vertical_offset_override: int | None,
    kreon_glyph_y_offset: int,
    digit_y_offset: int,
    cjk_to_latin_gap: int,
    latin_to_cjk_gap: int,
) -> None:
    kreon = TTFont(kreon_path)
    cjk_font = TTFont(cjk_font_path)
    reference = TTFont(reference_path)

    if "glyf" not in kreon or "glyf" not in cjk_font:
        raise RuntimeError("Both the Kreon base and CJK source must be TrueType glyf fonts")

    scale = kreon["head"].unitsPerEm / cjk_font["head"].unitsPerEm
    native_offset, calibrated_glyphs = derive_vertical_offset(cjk_font, reference, scale)
    vertical_offset = (
        vertical_offset_override
        if vertical_offset_override is not None
        else native_offset
    )
    kreon_cmap = unicode_cmap(kreon)
    cjk_cmap = unicode_cmap(cjk_font)

    # Keep CJK glyphs independent: the offsets below only affect the original
    # Kreon coverage, and do not alter its advance widths or line metrics.
    shift_base_unicode_glyphs(kreon, kreon_glyph_y_offset)
    shift_ascii_digits(kreon, digit_y_offset)

    glyph_order = kreon.getGlyphOrder()
    new_glyphs: dict[str, object] = {}
    new_metrics: dict[str, tuple[int, int]] = {}
    new_cmap: dict[int, str] = {}
    cjk_to_composite: dict[str, str] = {}
    cjk_glyph_set = cjk_font.getGlyphSet()

    for codepoint, cjk_glyph_name in sorted(cjk_cmap.items()):
        # Kreon owns all shared codepoints.  This is the invariant that keeps
        # the original interface's Latin characters and metrics unchanged.
        if codepoint in kreon_cmap:
            continue

        composite_glyph_name = cjk_to_composite.get(cjk_glyph_name)
        if composite_glyph_name is None:
            composite_glyph_name = f"cjk{len(cjk_to_composite):05d}"
            pen = TTGlyphPen(None)
            transformed_pen = TransformPen(
                pen, (scale, 0, 0, scale, 0, vertical_offset)
            )
            cjk_glyph_set[cjk_glyph_name].draw(transformed_pen)
            new_glyphs[composite_glyph_name] = pen.glyph()
            advance_width, left_side_bearing = cjk_font["hmtx"].metrics[cjk_glyph_name]
            new_metrics[composite_glyph_name] = (
                round(advance_width * scale),
                round(left_side_bearing * scale),
            )
            cjk_to_composite[cjk_glyph_name] = composite_glyph_name
            glyph_order.append(composite_glyph_name)
        new_cmap[codepoint] = composite_glyph_name

    kreon["glyf"].glyphs.update(new_glyphs)
    kreon["hmtx"].metrics.update(new_metrics)
    kreon.setGlyphOrder(glyph_order)
    kreon["maxp"].numGlyphs = len(glyph_order)
    for table in kreon["cmap"].tables:
        if table.isUnicode():
            # format 4 is limited to the Basic Multilingual Plane.  Keep the
            # supplementary-plane characters in format 12/13 subtables only.
            if table.format == 4:
                table.cmap.update(
                    {codepoint: glyph for codepoint, glyph in new_cmap.items() if codepoint <= 0xFFFF}
                )
            else:
                table.cmap.update(new_cmap)

    spacing_lookups, spacing_pairs = add_cjk_latin_spacing(
        kreon,
        unicode_cmap(kreon),
        cjk_to_latin_gap,
        latin_to_cjk_gap,
    )
    set_family_names(kreon, family_name, postscript_name)
    output_path.parent.mkdir(parents=True, exist_ok=True)
    kreon.save(output_path)
    print(
        f"Created {output_path}\n"
        f"  added codepoints: {len(new_cmap)}\n"
        f"  added glyphs: {len(new_glyphs)}\n"
        f"  scale: {scale:.6f}\n"
        f"  vertical offset: {vertical_offset} Kreon units\n"
        f"  original Kreon glyph offset: {kreon_glyph_y_offset} Kreon units\n"
        f"  ASCII digit offset: {digit_y_offset} Kreon units\n"
        f"  CJK -> Latin minimum ink gap: {cjk_to_latin_gap} Kreon units\n"
        f"  Latin -> CJK minimum ink gap: {latin_to_cjk_gap} Kreon units\n"
        f"  spacing lookups: {spacing_lookups}; adjusted class pairs: {spacing_pairs}\n"
        f"  native-font calibration offset: {native_offset} Kreon units\n"
        f"  calibration sample: {calibrated_glyphs} native Chinese glyphs"
    )


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--kreon", type=Path, required=True)
    parser.add_argument(
        "--cjk-font",
        "--zhenkai",
        dest="cjk_font",
        type=Path,
        required=True,
        help="TrueType CJK source font; --zhenkai is retained as a compatibility alias.",
    )
    parser.add_argument("--reference", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument(
        "--family-name",
        default="Kreon Bold ZhenKai GB Composite",
        help="Output family name; defaults to the legacy Bold/ZhenKai name.",
    )
    parser.add_argument(
        "--postscript-name",
        default="KreonBold-ZhenKaiGB-Composite",
        help="Output PostScript name; defaults to the legacy Bold/ZhenKai name.",
    )
    parser.add_argument(
        "--vertical-offset",
        type=int,
        help="Override the native-font-derived vertical offset, in Kreon units.",
    )
    parser.add_argument(
        "--kreon-glyph-y-offset",
        type=int,
        default=0,
        help="Move all Unicode-mapped original Kreon outlines vertically.",
    )
    parser.add_argument(
        "--digit-y-offset",
        type=int,
        default=0,
        help="Move ASCII 0-9 outlines vertically, without changing advance widths.",
    )
    parser.add_argument(
        "--cjk-to-latin-gap",
        type=int,
        default=200,
        help="Minimum visual gap between a CJK ideograph and a following ASCII letter/digit.",
    )
    parser.add_argument(
        "--latin-to-cjk-gap",
        type=int,
        default=100,
        help="Minimum visual gap between an ASCII letter/digit and a following CJK ideograph.",
    )
    args = parser.parse_args()
    build(
        args.kreon,
        args.cjk_font,
        args.reference,
        args.output,
        args.family_name,
        args.postscript_name,
        args.vertical_offset,
        args.kreon_glyph_y_offset,
        args.digit_y_offset,
        args.cjk_to_latin_gap,
        args.latin_to_cjk_gap,
    )


if __name__ == "__main__":
    main()
