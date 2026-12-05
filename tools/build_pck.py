#!/usr/bin/env python3
"""Create a small Godot 4.5 PCK for the mod's assets.

The game loads mod localization tables and prerendered font resources from the
mod PCK. Keeping this tiny packer in the repository avoids requiring a full
Godot editor; the layout follows Godot's public version-3 PCK format.
"""

from __future__ import annotations

import argparse
import hashlib
import struct
from fnmatch import fnmatch
from pathlib import Path


PCK_MAGIC = 0x43504447  # "GDPC" when stored little-endian.
PCK_VERSION = 3
GODOT_VERSION = (4, 5, 1)
PCK_REL_FILEBASE = 1 << 1
PCK_ALIGNMENT = 16


def align(value: int, boundary: int) -> int:
    remainder = value % boundary
    return value if remainder == 0 else value + boundary - remainder


def collect_files(
    source: Path,
    prefix: str,
    excludes: tuple[str, ...] = (),
) -> list[tuple[str, bytes]]:
    files: list[tuple[str, bytes]] = []
    for path in sorted(file for file in source.rglob("*") if file.is_file()):
        relative = path.relative_to(source).as_posix()
        if any(fnmatch(relative, pattern) for pattern in excludes):
            continue
        files.append((f"{prefix}/{relative}", path.read_bytes()))

    if not files:
        raise SystemExit(f"PCK source directory is empty: {source}")
    return files


def build_pck(
    source: Path,
    output: Path,
    prefix: str,
    excludes: tuple[str, ...] = (),
    extras: tuple[str, ...] = (),
) -> None:
    files = collect_files(source, prefix, excludes)
    for extra in extras:
        path, relative = extra.rsplit(":", 1)
        files.append((f"{prefix}/{relative}", Path(path).read_bytes()))
    header_size = 4 * 6 + 8 + 8 + 16 * 4
    file_base = align(header_size, PCK_ALIGNMENT)

    data = bytearray(file_base)
    file_entries: list[tuple[str, int, int, bytes]] = []
    for virtual_path, content in files:
        aligned_offset = align(len(data), PCK_ALIGNMENT)
        data.extend(b"\0" * (aligned_offset - len(data)))
        offset = len(data)
        data.extend(content)
        file_entries.append((virtual_path, offset - file_base, len(content), hashlib.md5(content).digest()))

    directory_offset = align(len(data), PCK_ALIGNMENT)
    data.extend(b"\0" * (directory_offset - len(data)))
    directory = bytearray(struct.pack("<I", len(file_entries)))
    for virtual_path, relative_offset, size, md5 in file_entries:
        encoded_path = virtual_path.encode("utf-8")
        padded_length = align(len(encoded_path), 4)
        directory.extend(struct.pack("<I", padded_length))
        directory.extend(encoded_path)
        directory.extend(b"\0" * (padded_length - len(encoded_path)))
        directory.extend(struct.pack("<QQ", relative_offset, size))
        directory.extend(md5)
        directory.extend(struct.pack("<I", 0))  # No per-file flags.
    data.extend(directory)

    struct.pack_into(
        "<IIIIIIQQ",
        data,
        0,
        PCK_MAGIC,
        PCK_VERSION,
        *GODOT_VERSION,
        PCK_REL_FILEBASE,
        file_base,
        directory_offset,
    )

    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_bytes(data)
    print(f"Wrote {output} ({len(files)} files, {len(data)} bytes)")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--prefix", required=True)
    parser.add_argument(
        "--exclude",
        action="append",
        default=[],
        help="Relative source path or fnmatch pattern to omit from the PCK.",
    )
    parser.add_argument("--extra-file", action="append", default=[])
    args = parser.parse_args()
    build_pck(args.source, args.output, args.prefix.strip("/"), tuple(args.exclude), tuple(args.extra_file))


if __name__ == "__main__":
    main()
