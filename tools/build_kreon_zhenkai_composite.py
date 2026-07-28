#!/usr/bin/env python3
"""Build a Kreon Bold font with ZhenKai glyphs added for missing codepoints.

The output deliberately starts with Kreon Bold, rather than with the Chinese
font.  Consequently all glyphs already supplied by Kreon (including advance
widths, kerning tables, and the font's vertical metrics) remain byte-for-byte
the Kreon version.  Only codepoints absent from Kreon get a transformed
ZhenKai outline.
"""

from __future__ import annotations

import argparse
import statistics
from pathlib import Path

from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont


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
    zhenkai: TTFont, reference: TTFont, scale: float
) -> tuple[int, int]:
    """Match ZhenKai CJK visual centres to the game's native bold Chinese font."""
    zhenkai_cmap = unicode_cmap(zhenkai)
    reference_cmap = unicode_cmap(reference)
    offsets: list[float] = []

    # CJK Unified Ideographs are a large, representative sample and avoid
    # punctuation whose intended vertical alignment is different.
    for codepoint in range(0x4E00, 0xA000):
        zhenkai_glyph = zhenkai_cmap.get(codepoint)
        reference_glyph = reference_cmap.get(codepoint)
        if not zhenkai_glyph or not reference_glyph:
            continue
        zhenkai_bounds = bounds(zhenkai, zhenkai_glyph)
        reference_bounds = bounds(reference, reference_glyph)
        if not zhenkai_bounds or not reference_bounds:
            continue
        zhenkai_center = (zhenkai_bounds[1] + zhenkai_bounds[3]) * scale / 2
        reference_center = (reference_bounds[1] + reference_bounds[3]) * scale / 2
        offsets.append(reference_center - zhenkai_center)

    if not offsets:
        raise RuntimeError("No shared CJK glyphs found for baseline calibration")
    return round(statistics.median(offsets)), len(offsets)


def set_family_names(font: TTFont) -> None:
    family = "Kreon Bold ZhenKai GB Composite"
    full_name = "Kreon Bold ZhenKai GB Composite"
    postscript = "KreonBold-ZhenKaiGB-Composite"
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


def build(
    kreon_path: Path,
    zhenkai_path: Path,
    reference_path: Path,
    output_path: Path,
    vertical_offset_override: int | None,
    kreon_glyph_y_offset: int,
    digit_y_offset: int,
) -> None:
    kreon = TTFont(kreon_path)
    zhenkai = TTFont(zhenkai_path)
    reference = TTFont(reference_path)

    if "glyf" not in kreon or "glyf" not in zhenkai:
        raise RuntimeError("Both the Kreon base and ZhenKai source must be TrueType glyf fonts")

    scale = kreon["head"].unitsPerEm / zhenkai["head"].unitsPerEm
    native_offset, calibrated_glyphs = derive_vertical_offset(zhenkai, reference, scale)
    vertical_offset = (
        vertical_offset_override
        if vertical_offset_override is not None
        else native_offset
    )
    kreon_cmap = unicode_cmap(kreon)
    zhenkai_cmap = unicode_cmap(zhenkai)

    # Keep CJK glyphs independent: the offsets below only affect the original
    # Kreon coverage, and do not alter its advance widths or line metrics.
    shift_base_unicode_glyphs(kreon, kreon_glyph_y_offset)
    shift_ascii_digits(kreon, digit_y_offset)

    glyph_order = kreon.getGlyphOrder()
    new_glyphs: dict[str, object] = {}
    new_metrics: dict[str, tuple[int, int]] = {}
    new_cmap: dict[int, str] = {}
    zhenkai_to_composite: dict[str, str] = {}
    zhenkai_glyph_set = zhenkai.getGlyphSet()

    for codepoint, zhenkai_glyph_name in sorted(zhenkai_cmap.items()):
        # Kreon owns all shared codepoints.  This is the invariant that keeps
        # the original interface's Latin characters and metrics unchanged.
        if codepoint in kreon_cmap:
            continue

        composite_glyph_name = zhenkai_to_composite.get(zhenkai_glyph_name)
        if composite_glyph_name is None:
            composite_glyph_name = f"zk{len(zhenkai_to_composite):05d}"
            pen = TTGlyphPen(None)
            transformed_pen = TransformPen(
                pen, (scale, 0, 0, scale, 0, vertical_offset)
            )
            zhenkai_glyph_set[zhenkai_glyph_name].draw(transformed_pen)
            new_glyphs[composite_glyph_name] = pen.glyph()
            advance_width, left_side_bearing = zhenkai["hmtx"].metrics[zhenkai_glyph_name]
            new_metrics[composite_glyph_name] = (
                round(advance_width * scale),
                round(left_side_bearing * scale),
            )
            zhenkai_to_composite[zhenkai_glyph_name] = composite_glyph_name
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

    set_family_names(kreon)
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
        f"  native-font calibration offset: {native_offset} Kreon units\n"
        f"  calibration sample: {calibrated_glyphs} native Chinese glyphs"
    )


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--kreon", type=Path, required=True)
    parser.add_argument("--zhenkai", type=Path, required=True)
    parser.add_argument("--reference", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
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
    args = parser.parse_args()
    build(
        args.kreon,
        args.zhenkai,
        args.reference,
        args.output,
        args.vertical_offset,
        args.kreon_glyph_y_offset,
        args.digit_y_offset,
    )


if __name__ == "__main__":
    main()
