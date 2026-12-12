"""Add the report notation that is missing from the two bundled KHCA Square faces."""

import argparse
from pathlib import Path

from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont


GLYPHS = {
    0x011D: "gcircumflex",
    0x016A: "Umacron",
    0x2085: "fiveinferior",
    0x2092: "oinferior",
    0x2266: "lessoverequal",
    0x2267: "greateroverequal",
    0x2308: "ceilingleft",
    0x2309: "ceilingright",
    0x25AA: "smallfilledbox",
    0x2612: "ballotboxwithx",
}


def polygon(pen, points):
    pen.moveTo(points[0])
    for point in points[1:]:
        pen.lineTo(point)
    pen.closePath()


def glyph_outline(font, code, bold):
    glyf = font["glyf"]
    cmap = font.getBestCmap()
    pen = TTGlyphPen(glyf)
    weight = 66 if bold else 47
    if code == 0x011D:
        base = cmap[ord("g")]
        glyf[base].draw(pen, glyf)
        advance, left = font["hmtx"][base]
        centre = (glyf[base].xMin + glyf[base].xMax) // 2
        polygon(pen, [(centre - 123, 627), (centre, 747), (centre + 123, 627),
                      (centre + 85, 595), (centre, 679), (centre - 85, 595)])
        return pen.glyph(), advance, left, 747
    if code == 0x016A:
        base = cmap[ord("U")]
        glyf[base].draw(pen, glyf)
        advance, left = font["hmtx"][base]
        centre = advance // 2
        top = 758 + weight
        polygon(pen, [(centre - 118, 758), (centre - 118, top),
                      (centre + 118, top), (centre + 118, 758)])
        return pen.glyph(), advance, left, top
    if code in (0x2085, 0x2092):
        base = cmap[ord("5" if code == 0x2085 else "o")]
        scale_x, scale_y, baseline = 0.65, 0.635, -95
        glyf[base].draw(TransformPen(pen, (scale_x, 0, 0, scale_y, 0, baseline)), glyf)
        advance, left = font["hmtx"][base]
        top = round(glyf[base].yMax * scale_y + baseline)
        return pen.glyph(), round(advance * scale_x), round(left * scale_x), top
    if code == 0x25AA:
        polygon(pen, [(135, 175), (135, 405), (365, 405), (365, 175)])
        return pen.glyph(), 500, 135, 405

    if code == 0x2612:
        base = cmap[ord("□")]
        square = glyf[base]
        square.draw(pen, glyf)
        inset = weight * 3
        left, right = square.xMin + inset, square.xMax - inset
        bottom, top = square.yMin + inset, square.yMax - inset
        half = weight // 2
        polygon(pen, [(left - half, bottom + half), (left + half, bottom - half),
                      (right + half, top - half), (right - half, top + half)])
        polygon(pen, [(left + half, top + half), (left - half, top - half),
                      (right - half, bottom - half), (right + half, bottom + half)])
        advance, bearing = font["hmtx"][base]
        return pen.glyph(), advance, bearing, square.yMax

    if code in (0x2266, 0x2267):
        outline = [(475, 672), (110, 550), (110, 550 - weight), (475, 428 - weight),
                   (475, 428), (110 + weight, 550 - weight // 2), (475, 672 - weight)]
        if code == 0x2267:
            outline = [(585 - x, y) for x, y in reversed(outline)]
        polygon(pen, outline)
        for baseline in (230, 340):
            polygon(pen, [(110, baseline), (110, baseline + weight),
                          (475, baseline + weight), (475, baseline)])
        return pen.glyph(), 585, 110, 672

    outline = [(90, -95), (90, 766), (330, 766), (330, 766 - weight),
               (90 + weight, 766 - weight), (90 + weight, -95)]
    if code == 0x2309:
        outline = [(420 - x, y) for x, y in reversed(outline)]
    polygon(pen, outline)
    return pen.glyph(), 420, 90, 766


def add_glyphs(path):
    with TTFont(path, recalcTimestamp=False) as font:
        cmap = font.getBestCmap()
        order = font.getGlyphOrder()
        bold = font["OS/2"].usWeightClass >= 700
        changed = False
        for code, name in GLYPHS.items():
            if code in cmap:
                continue
            glyph, advance, left, top = glyph_outline(font, code, bold)
            font["glyf"][name] = glyph
            if name not in order:
                order.append(name)
            font["hmtx"][name] = (advance, left)
            font["vmtx"][name] = (font["vhea"].advanceHeightMax, 800 - top)
            for table in font["cmap"].tables:
                if table.isUnicode():
                    table.cmap[code] = name
            changed = True
        if changed:
            font.setGlyphOrder(order)
            font.save(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("fonts", type=Path, nargs="+")
    for path in parser.parse_args().fonts:
        add_glyphs(path)


if __name__ == "__main__":
    main()
