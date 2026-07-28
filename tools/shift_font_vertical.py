#!/usr/bin/env python3
"""Create a vertically shifted copy of a TrueType glyf or CFF font.

Advance widths and hhea/OS/2 line metrics are intentionally preserved.  This
changes only the position of glyph outlines within the existing font metrics,
which is appropriate for a UI baseline correction.
"""

from __future__ import annotations

import argparse
from pathlib import Path

from fontTools.pens.t2CharStringPen import T2CharStringPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont


def shifted_pen(source_glyph, pen, y_offset: int) -> None:
    source_glyph.draw(TransformPen(pen, (1, 0, 0, 1, 0, y_offset)))


def shift_glyf(font: TTFont, y_offset: int, cjk_ui_only: bool) -> int:
    glyph_set = font.getGlyphSet()
    cmap = font.getBestCmap()
    glyph_names = (
        {name for codepoint, name in cmap.items() if is_cjk_ui_codepoint(codepoint)}
        if cjk_ui_only
        else set(font.getGlyphOrder())
    )
    for glyph_name in sorted(glyph_names):
        pen = TTGlyphPen(glyph_set)
        shifted_pen(glyph_set[glyph_name], pen, y_offset)
        font["glyf"][glyph_name] = pen.glyph()
    return len(glyph_names)


def is_cjk_ui_codepoint(codepoint: int) -> bool:
    return (
        0x0020 <= codepoint <= 0x024F
        or 0x2E80 <= codepoint <= 0x2FFF
        or 0x3000 <= codepoint <= 0x303F
        or 0x31C0 <= codepoint <= 0x31EF
        or 0x3400 <= codepoint <= 0x4DBF
        or 0x4E00 <= codepoint <= 0x9FFF
        or 0xF900 <= codepoint <= 0xFAFF
        or 0xFE10 <= codepoint <= 0xFE6F
        or 0xFF00 <= codepoint <= 0xFFEF
    )


def shift_cff(font: TTFont, y_offset: int, cjk_ui_only: bool) -> int:
    """Re-encode selected CFF glyphs with a vertical outline translation."""
    cff = font["CFF "].cff
    top_dict = cff.topDictIndex[0]
    char_strings = top_dict.CharStrings
    glyph_order = font.getGlyphOrder()
    glyph_set = font.getGlyphSet()
    glyph_ids = {name: glyph_id for glyph_id, name in enumerate(glyph_order)}
    cmap = font.getBestCmap()
    selected_glyph_names = (
        {name for codepoint, name in cmap.items() if is_cjk_ui_codepoint(codepoint)}
        if cjk_ui_only
        else set(glyph_order)
    )
    fd_array = getattr(top_dict, "FDArray", None)
    fd_select = getattr(top_dict, "FDSelect", None)

    for index, glyph_name in enumerate(sorted(selected_glyph_names)):
        glyph_id = glyph_ids[glyph_name]
        width = font["hmtx"].metrics[glyph_name][0]
        private = (
            fd_array[fd_select[glyph_id]].Private
            if fd_array is not None and fd_select is not None
            else top_dict.Private
        )
        pen = T2CharStringPen(width, glyph_set)
        shifted_pen(glyph_set[glyph_name], pen, y_offset)
        char_strings.charStrings[glyph_name] = pen.getCharString(private, cff.GlobalSubrs)
        if index and index % 2000 == 0:
            print(f"  shifted {index}/{len(selected_glyph_names)} CFF glyphs", flush=True)
    return len(selected_glyph_names)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--y-offset", type=int, required=True)
    parser.add_argument(
        "--cjk-ui-only",
        action="store_true",
        help="For CFF fonts, shift only common Chinese UI characters and ASCII.",
    )
    args = parser.parse_args()

    font = TTFont(args.input)
    if "glyf" in font:
        glyph_count = shift_glyf(font, args.y_offset, args.cjk_ui_only)
        outline_type = "glyf"
    elif "CFF " in font:
        glyph_count = shift_cff(font, args.y_offset, args.cjk_ui_only)
        outline_type = "CFF"
    else:
        raise RuntimeError("Only glyf TrueType and CFF OpenType fonts are supported")

    font.recalcBBoxes = True
    font.recalcTimestamp = False
    args.output.parent.mkdir(parents=True, exist_ok=True)
    font.save(args.output)
    print(f"Created {args.output} ({outline_type}, {glyph_count} glyphs, y offset {args.y_offset})")


if __name__ == "__main__":
    main()
