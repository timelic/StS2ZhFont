#!/usr/bin/env python3
"""Add pair-specific CJK/Latin spacing to an existing TrueType font."""

from __future__ import annotations

import argparse
from pathlib import Path

from fontTools.ttLib import TTFont

from build_kreon_zhenkai_composite import add_cjk_latin_spacing, unicode_cmap


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--input", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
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

    font = TTFont(args.input)
    add_cjk_latin_spacing(
        font,
        unicode_cmap(font),
        args.cjk_to_latin_gap,
        args.latin_to_cjk_gap,
    )
    args.output.parent.mkdir(parents=True, exist_ok=True)
    font.save(args.output)
    print(f"Created {args.output}")


if __name__ == "__main__":
    main()
