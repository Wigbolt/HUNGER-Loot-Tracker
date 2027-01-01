# SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
"""Rebuild BuddySans.dat from the official Inter-4.1.zip. The launcher build uses the checked-in result."""

import argparse
import hashlib
import io
import struct
import zipfile
from pathlib import Path

import brotli
from fontTools import subset
from fontTools.ttLib import TTFont

UPSTREAM_SHA256 = "9883fdd4a49d4fb66bd8177ba6625ef9a64aa45899767dde3d36aa425756b11e"
UNICODES = (
    "U+20-17F,U+2B0-36F,U+1E00-1EFF,U+2000-20CF,U+2190-2199,"
    "U+2212,U+2248,U+2260,U+2264-2265,U+25A0,U+25C6,U+2605,U+2713,U+27F2,U+FFFD"
)


def build_face(archive, style):
    with TTFont(io.BytesIO(archive.read(f"extras/ttf/Inter-{style}.ttf")), recalcTimestamp=False) as font:
        # Give the modified fonts a separate Windows family name under the OFL.
        names = {
            1: "Buddy Sans Semibold" if style == "SemiBold" else "Buddy Sans",
            2: "Bold" if style == "Bold" else "Regular",
            3: f"Buddy Sans {style} 4.1",
            4: "Buddy Sans" if style == "Regular" else f"Buddy Sans {style}",
            6: f"BuddySans-{style}",
        }
        for name in font["name"].names:
            if name.nameID in names:
                name.string = names[name.nameID]

        # Native GDI controls cannot request the tnum OpenType feature.
        digits = {code: font.getBestCmap()[code] + ".tf" for code in range(ord("0"), ord("9") + 1)}
        for table in font["cmap"].tables:
            if table.isUnicode() and hasattr(table, "cmap"):
                table.cmap.update({code: glyph for code, glyph in digits.items() if code in table.cmap})

        options = subset.Options()
        options.name_IDs = [0, 1, 2, 3, 4, 5, 6, 8, 9, 11, 12, 13, 14]
        options.layout_features = ["ccmp", "locl", "kern", "mark", "mkmk", "liga", "rlig"]
        subsetter = subset.Subsetter(options=options)
        subsetter.populate(unicodes=subset.parse_unicodes(UNICODES))
        subsetter.subset(font)
        output = io.BytesIO()
        font.save(output)
        return output.getvalue()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("destination", type=Path)
    args = parser.parse_args()
    if hashlib.sha256(args.archive.read_bytes()).hexdigest() != UPSTREAM_SHA256:
        parser.error("The archive does not match the official Inter 4.1 release")
    with zipfile.ZipFile(args.archive) as archive:
        faces = [build_face(archive, style) for style in ("Regular", "SemiBold", "Bold")]
    lengths = struct.pack("<III", *(len(face) for face in faces))
    args.destination.write_bytes(brotli.compress(lengths + b"".join(faces), quality=11))


if __name__ == "__main__":
    main()
