#!/usr/bin/env python3
"""Build the Steam Workshop-ready StS2ZhFont package.

The Bitter font and all Spectral title-font choices are subset to the GB2312
repertoire before being converted to WOFF. The Kreon composite fonts remain
unchanged for now because they are still used by the current Release fallback
implementation. The .NET build also embeds startup MSDF glyph caches into the
mod PCK. The small PCK carries the BaseLib settings tables and these caches.
"""

from __future__ import annotations

import hashlib
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "src" / "StS2ZhFont" / "StS2ZhFont.csproj"
SPACING_SCRIPT = ROOT / "tools" / "add_font_spacing.py"
FONT_OUTPUT = ROOT / "fonts" / "release"
RELEASE_DIRECTORY = ROOT / "release" / "StS2ZhFont"
WORKSHOP_DIRECTORY = ROOT / "workshop" / "StS2ZhFont"
WORKSHOP_CONTENT_DIRECTORY = WORKSHOP_DIRECTORY / "content"
WORKSHOP_ASSET_DIRECTORY = ROOT / "assets" / "workshop"
WORKSHOP_MAIN_IMAGE = WORKSHOP_ASSET_DIRECTORY / "main.jpg"
WORKSHOP_PREVIEW_SOURCES = (
    (WORKSHOP_ASSET_DIRECTORY / "preview-character-select.jpg", "character-select.png"),
    (WORKSHOP_ASSET_DIRECTORY / "preview-combat.jpg", "combat.png"),
    (WORKSHOP_ASSET_DIRECTORY / "preview-card-library.jpg", "card-library.png"),
    (WORKSHOP_ASSET_DIRECTORY / "preview-unlock.jpg", "unlock.png"),
    (WORKSHOP_ASSET_DIRECTORY / "preview-battle.png", "battle.png"),
)
BUILD_OUTPUT = ROOT / "src" / "StS2ZhFont" / "bin" / "Release" / "net9.0"

FONTS = {
    ROOT / "fonts" / "generated" / "SweiSpringCJKsc-SemiBold-GB2312.ttf": "SweiSpringCJKsc-SemiBold-GB2312.woff",
    ROOT / "fonts" / "generated" / "KreonRegular-ZhenKaiGB-Composite.ttf": "KreonRegular-ZhenKaiGB-Composite.woff",
    ROOT / "fonts" / "generated" / "KreonBold-TsangerJinKai02W05-Composite.ttf": "KreonBold-TsangerJinKai02W05-Composite.woff",
    ROOT / "fonts" / "generated" / "NanXiChuXiaSong-Shifted-GB2312.ttf": "NanXiChuXiaSong-Shifted.woff",
    ROOT / "fonts" / "generated" / "CorpSrcWinSong-0.400-GB2312.ttf": "CorpSrcWinSong-0.400.woff",
    ROOT / "fonts" / "generated" / "ChillJinshuSong_CompactRegular-GB2312.otf": "ChillJinshuSong-CompactRegular.woff",
}

PACKAGE_FILES = (
    "StS2ZhFont.dll",
    "metadata.json",
    "StS2ZhFont.pck",
    "SweiSpringCJKsc-SemiBold-GB2312.woff",
    "KreonRegular-ZhenKaiGB-Composite.woff",
    "KreonBold-TsangerJinKai02W05-Composite.woff",
    "NanXiChuXiaSong-Shifted.woff",
    "CorpSrcWinSong-0.400.woff",
    "ChillJinshuSong-CompactRegular.woff",
    "THIRD_PARTY_NOTICES.md",
    "OFL-1.1.txt",
)


def run(command: list[str]) -> None:
    print("+", " ".join(command), flush=True)
    subprocess.run(command, check=True, cwd=ROOT)


def require_fonttools() -> None:
    try:
        import fontTools  # noqa: F401
    except ModuleNotFoundError as exception:
        raise SystemExit(
            "FontTools is required. Run this script with the FontTools environment "
            "described in README.md."
        ) from exception


def build_woff_fonts() -> None:
    FONT_OUTPUT.mkdir(parents=True, exist_ok=True)
    for source, destination_name in FONTS.items():
        if not source.is_file():
            raise SystemExit(f"Required font is missing: {source}")
        destination = FONT_OUTPUT / destination_name
        run(
            [
                sys.executable,
                "-m",
                "fontTools.subset",
                "--flavor=woff",
                f"--output-file={destination}",
                str(source),
                "*",
                "--layout-features=*",
                "--name-IDs=*",
                "--name-legacy",
                "--glyph-names",
                "--symbol-cmap",
                "--notdef-glyph",
                "--notdef-outline",
                "--recommended-glyphs",
            ]
        )


def build_spaced_swei_font() -> None:
    run(
        [
            sys.executable,
            str(SPACING_SCRIPT),
            "--input",
            str(ROOT / "fonts" / "SweiSpringCJKsc-SemiBold.ttf"),
            "--output",
            str(ROOT / "fonts" / "generated" / "SweiSpringCJKsc-SemiBold-Spaced.ttf"),
            "--cjk-to-latin-gap",
            "200",
            "--latin-to-cjk-gap",
            "100",
        ]
    )


def build_gb2312_fonts() -> None:
    """Create the cropped runtime sources used by the Workshop package."""
    from subset_gb2312 import subset_font

    for source, destination in (
        (
            ROOT / "fonts" / "generated" / "SweiSpringCJKsc-SemiBold-Spaced.ttf",
            ROOT / "fonts" / "generated" / "SweiSpringCJKsc-SemiBold-GB2312.ttf",
        ),
        (
            ROOT / "fonts" / "CorpSrcWinSong-0.400.ttf",
            ROOT / "fonts" / "generated" / "CorpSrcWinSong-0.400-GB2312.ttf",
        ),
        (
            ROOT / "fonts" / "generated" / "NanXiChuXiaSong-Shifted.ttf",
            ROOT / "fonts" / "generated" / "NanXiChuXiaSong-Shifted-GB2312.ttf",
        ),
        (
            ROOT / "fonts" / "ChillJinshuSong_CompactRegular.otf",
            ROOT / "fonts" / "generated" / "ChillJinshuSong_CompactRegular-GB2312.otf",
        ),
    ):
        if not source.is_file():
            raise SystemExit(f"Required font is missing: {source}")
        subset_font(source, destination)


def build_mod() -> None:
    dotnet = os.environ.get("DOTNET", "dotnet")
    run([dotnet, "build", str(PROJECT), "--configuration", "Release", "--nologo", "--verbosity", "minimal"])


def stage_release_package() -> None:
    if RELEASE_DIRECTORY.exists():
        shutil.rmtree(RELEASE_DIRECTORY)
    RELEASE_DIRECTORY.mkdir(parents=True)

    sources = {
        "StS2ZhFont.dll": BUILD_OUTPUT / "StS2ZhFont.dll",
        "metadata.json": BUILD_OUTPUT / "metadata.json",
        "StS2ZhFont.pck": BUILD_OUTPUT / "StS2ZhFont.pck",
        "SweiSpringCJKsc-SemiBold-GB2312.woff": BUILD_OUTPUT / "SweiSpringCJKsc-SemiBold-GB2312.woff",
        "KreonRegular-ZhenKaiGB-Composite.woff": BUILD_OUTPUT / "KreonRegular-ZhenKaiGB-Composite.woff",
        "KreonBold-TsangerJinKai02W05-Composite.woff": BUILD_OUTPUT / "KreonBold-TsangerJinKai02W05-Composite.woff",
        "NanXiChuXiaSong-Shifted.woff": BUILD_OUTPUT / "NanXiChuXiaSong-Shifted.woff",
        "CorpSrcWinSong-0.400.woff": BUILD_OUTPUT / "CorpSrcWinSong-0.400.woff",
        "ChillJinshuSong-CompactRegular.woff": BUILD_OUTPUT / "ChillJinshuSong-CompactRegular.woff",
        "THIRD_PARTY_NOTICES.md": ROOT / "THIRD_PARTY_NOTICES.md",
        "OFL-1.1.txt": ROOT / "OFL-1.1.txt",
    }
    for destination_name, source in sources.items():
        if not source.is_file():
            raise SystemExit(f"Expected build output is missing: {source}")
        shutil.copy2(source, RELEASE_DIRECTORY / destination_name)

    manifest_lines = []
    for filename in PACKAGE_FILES:
        data = (RELEASE_DIRECTORY / filename).read_bytes()
        manifest_lines.append(f"{hashlib.sha256(data).hexdigest()}  {filename}")
    (RELEASE_DIRECTORY / "SHA256SUMS.txt").write_text("\n".join(manifest_lines) + "\n", encoding="utf-8")


def prepare_workshop_image(source: Path, destination: Path, max_width: int) -> None:
    """Create a Steam-compliant, indexed PNG under the 1 MiB backend limit."""
    if not source.is_file():
        raise SystemExit(f"Workshop source image is missing: {source}")

    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as temporary_directory:
        intermediate = Path(temporary_directory) / "image.png"
        run(
            [
                "magick",
                str(source),
                "-resize",
                f"{max_width}x>",
                "-strip",
                "-define",
                "png:compression-level=9",
                str(intermediate),
            ]
        )
        run(
            [
                "pngquant",
                "--force",
                "--quality=65-90",
                "--speed=1",
                "--output",
                str(destination),
                str(intermediate),
            ]
        )

    if destination.stat().st_size >= 1024 * 1024:
        raise SystemExit(f"Workshop image exceeds 1 MiB: {destination}")


def stage_workshop_workspace() -> None:
    if not WORKSHOP_DIRECTORY.is_dir():
        raise SystemExit(f"Workshop configuration is missing: {WORKSHOP_DIRECTORY}")

    if WORKSHOP_CONTENT_DIRECTORY.exists():
        shutil.rmtree(WORKSHOP_CONTENT_DIRECTORY)
    shutil.copytree(RELEASE_DIRECTORY, WORKSHOP_CONTENT_DIRECTORY)

    prepare_workshop_image(WORKSHOP_MAIN_IMAGE, WORKSHOP_DIRECTORY / "image.png", max_width=768)
    previews_directory = WORKSHOP_DIRECTORY / "previews"
    if previews_directory.exists():
        shutil.rmtree(previews_directory)
    for source, destination_name in WORKSHOP_PREVIEW_SOURCES:
        prepare_workshop_image(source, previews_directory / destination_name, max_width=1600)


def print_summary() -> None:
    print("\nRelease package:")
    total = 0
    for path in sorted(RELEASE_DIRECTORY.iterdir()):
        size = path.stat().st_size
        total += size
        print(f"  {size / 1024 / 1024:6.2f} MiB  {path.name}")
    print(f"  {total / 1024 / 1024:6.2f} MiB  total")


def main() -> None:
    require_fonttools()
    build_spaced_swei_font()
    build_gb2312_fonts()
    build_woff_fonts()
    build_mod()
    stage_release_package()
    stage_workshop_workspace()
    print_summary()


if __name__ == "__main__":
    main()
