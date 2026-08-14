#!/usr/bin/env python3
"""Subset a font to the GB2312 character repertoire.

GB2312 consists of ASCII plus the characters represented by the two-byte
0xA1..0xF7 / 0xA1..0xFE ranges. Building the set through Python's codec keeps
the mapping limited to characters that are actually defined by GB2312 instead
of accidentally including the larger GBK repertoire.
"""

from __future__ import annotations

import argparse
from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont


def gb2312_codepoints() -> set[int]:
    codepoints = set(range(0x20, 0x7F))
    for lead in range(0xA1, 0xF8):
        for trail in range(0xA1, 0xFF):
            try:
                character = bytes((lead, trail)).decode("gb2312")
            except UnicodeDecodeError:
                continue
            codepoints.update(ord(value) for value in character)
    return codepoints


def subset_font(input_path: Path, output_path: Path) -> None:
    options = subset.Options()
    options.layout_features = ["*"]
    options.name_IDs = ["*"]
    options.name_legacy = True
    options.glyph_names = True
    options.symbol_cmap = True
    options.notdef_glyph = True
    options.notdef_outline = True
    options.recommended_glyphs = True

    font = subset.load_font(str(input_path), options)
    subsetter = subset.Subsetter(options=options)
    codepoints = gb2312_codepoints()
    subsetter.populate(unicodes=codepoints)
    subsetter.subset(font)

    # A glyph can have multiple Unicode aliases in the source cmap. FontTools
    # may retain such aliases when the glyph itself is needed by the subset;
    # remove them explicitly so the output's cmap is GB2312-only.
    for table in font["cmap"].tables:
        if table.isUnicode():
            table.cmap = {
                codepoint: glyph_name
                for codepoint, glyph_name in table.cmap.items()
                if codepoint in codepoints
            }

    output_path.parent.mkdir(parents=True, exist_ok=True)
    subset.save_font(font, str(output_path), options)

    # Re-open the result so the build log records the actual Unicode coverage.
    with TTFont(output_path, lazy=True) as result:
        cmap: set[int] = set()
        for table in result["cmap"].tables:
            if table.isUnicode():
                cmap.update(table.cmap)
        print(
            f"Created {output_path} ({len(cmap)} Unicode codepoints; "
            f"requested {len(codepoints)})",
            flush=True,
        )


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    subset_font(args.input, args.output)


if __name__ == "__main__":
    main()
