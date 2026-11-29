#!/usr/bin/env python3
"""Update just the app DLL and PDB in an existing Windows x64 KHCA beta ZIP."""

import argparse
from pathlib import Path
from zipfile import ZipFile


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("base_zip", type=Path)
    parser.add_argument("output_zip", type=Path)
    parser.add_argument("--build-dir", type=Path, default=Path(
        "dotnet/Desktop2026/bin/Release/net8.0-windows/win-x64"))
    args = parser.parse_args()

    replacements = {
        name: (args.build_dir / name).read_bytes()
        for name in ("KHCA-2026.dll", "KHCA-2026.pdb")
    }
    with ZipFile(args.base_zip) as source:
        for name in replacements:
            source.getinfo(name)
        if source.read("Edition2026.dll") != (args.build_dir / "Edition2026.dll").read_bytes():
            parser.error("The calculation engine differs from the base ZIP. Publish the full build.")
        with ZipFile(args.output_zip, "x") as destination:
            for entry in source.infolist():
                data = replacements[entry.filename] if entry.filename in replacements else source.read(entry)
                destination.writestr(entry, data)
    with ZipFile(args.output_zip) as archive:
        if damaged_entry := archive.testzip():
            raise SystemExit(f"ZIP integrity check failed: {damaged_entry}")
    print(args.output_zip)


if __name__ == "__main__":
    main()
