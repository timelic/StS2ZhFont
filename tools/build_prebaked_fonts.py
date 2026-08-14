#!/usr/bin/env python3
"""Build Godot FontFile resources with the startup glyph cache embedded.

The generated resources are placed under the mod PCK source tree. Godot's
FontFile importer uses the same cache representation for MSDF prerendering,
so the runtime can load these resources without rebuilding the selected glyphs
on the first screen.
"""

from __future__ import annotations

import argparse
import os
import shutil
import subprocess
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
PRERENDER_PROJECT = ROOT / "tools" / "font_prerender"
PRERENDER_SCRIPT = PRERENDER_PROJECT / "prerender.gd"
STARTUP_CHARS = PRERENDER_PROJECT / "startup_chars.txt"
FONT_INPUT = ROOT / "fonts"
FONT_OUTPUT = ROOT / "src" / "StS2ZhFont" / "StS2ZhFont" / "fonts" / "prebaked"

RELEASE_FONT_SPECS = (
    ("release/SweiSpringCJKsc-SemiBold-GB2312.woff", "SweiSpringCJKsc-SemiBold-GB2312.fontdata"),
    ("release/ZhenKai_GBK-Regular.woff", "ZhenKai_GBK-Regular.fontdata"),
    ("release/TsangerJinKai02-W05.woff", "TsangerJinKai02-W05.fontdata"),
    ("release/CorpSrcWinSong-0.400.woff", "CorpSrcWinSong-0.400.fontdata"),
    ("release/NanXiChuXiaSong-Shifted.woff", "NanXiChuXiaSong-Shifted.fontdata"),
    ("release/ChillJinshuSong-CompactRegular.woff", "ChillJinshuSong-CompactRegular.fontdata"),
)

DEBUG_FONT_SPECS = (
    ("ZhenKai_GBK-Regular.ttf", "ZhenKai_GBK-Regular.fontdata"),
    ("TsangerJinKai02-W05.ttf", "TsangerJinKai02-W05.fontdata"),
)


def resolve_godot() -> str:
    configured = os.environ.get("GODOT")
    executable = configured or shutil.which("godot")
    if not executable:
        raise SystemExit(
            "Godot 4.5.1 is required to build prerendered fonts. "
            "Set GODOT to the Godot executable path."
        )

    path = Path(executable)
    if path.suffix == ".app":
        path /= "Contents" / "MacOS" / "Godot"
    if not path.is_file():
        raise SystemExit(f"Godot executable does not exist: {path}")
    return str(path)


def run(command: list[str]) -> None:
    print("+", " ".join(command), flush=True)
    subprocess.run(command, check=True, cwd=ROOT)


def build(configuration: str) -> None:
    godot = resolve_godot()
    FONT_OUTPUT.mkdir(parents=True, exist_ok=True)
    font_specs = list(RELEASE_FONT_SPECS)
    if configuration.lower() == "debug":
        font_specs.extend(DEBUG_FONT_SPECS)

    for source_name, destination_name in font_specs:
        source = FONT_INPUT / source_name
        destination = FONT_OUTPUT / destination_name
        if not source.is_file():
            raise SystemExit(f"Required font is missing: {source}")
        run(
            [
                godot,
                "--headless",
                "--path",
                str(PRERENDER_PROJECT),
                "--script",
                str(PRERENDER_SCRIPT),
                "--",
                str(source),
                str(destination),
                str(STARTUP_CHARS),
            ]
        )


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--configuration",
        default=os.environ.get("CONFIGURATION", "Release"),
        choices=("Debug", "Release"),
        help="Build configuration; Debug additionally pre-bakes the DEV fallback TTFs.",
    )
    build(parser.parse_args().configuration)
