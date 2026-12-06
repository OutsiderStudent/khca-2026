"""Draws the lane marking images of KHCA 2026 (dotnet/Desktop2026/Tools/Signal/RoadMarkings/arrowN.png).

The shapes follow the 진행방향 marking (537) of 도로교통법 시행규칙 별표 6: 직진, 좌회전, 우회전, 직진 및 좌회전,
직진 및 우회전, 좌회전 및 우회전, 유턴, 좌회전 및 유턴 (plus 좌·직·우 and 직·유턴 composed of the same parts).
They are drawn here from simple geometry (no image taken from another program). Codes are the lane marking codes
of SignalDrawingMap: 3 좌·유턴, 4 직·유턴, 5 좌, 6 직, 7 우, 8 좌·직, 9 좌·직·우, 10 직·우, 11 좌·우, 12 유턴.

    python3 tools/road-markings/draw_markings.py <output folder>
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

W, H, S = 70, 61, 8          # image size in pixels and supersampling factor
STROKE = 7.0                 # shaft width
HEAD = 8.0                   # half width of an arrowhead
HEAD_LENGTH = 12.0
BOTTOM = 54.0


def P(x, y):
    return (x * S, y * S)


class Mark:
    def __init__(self):
        self.image = Image.new("L", (W * S, H * S), 0)
        self.draw = ImageDraw.Draw(self.image)

    def path(self, points):
        r = STROKE * S / 2
        for (x1, y1), (x2, y2) in zip(points, points[1:]):
            self.draw.line([P(x1, y1), P(x2, y2)], fill=255, width=int(STROKE * S))
        for x, y in points[1:-1]:
            self.draw.ellipse([x * S - r, y * S - r, x * S + r, y * S + r], fill=255)

    def head(self, tip, direction):
        dx, dy = direction
        tx, ty = tip
        bx, by = tx - dx * HEAD_LENGTH, ty - dy * HEAD_LENGTH
        px, py = -dy, dx
        self.draw.polygon([P(tx, ty), P(bx + px * HEAD, by + py * HEAD), P(bx - px * HEAD, by - py * HEAD)], fill=255)

    def save(self, path):
        alpha = self.image.resize((W, H), Image.LANCZOS)
        out = Image.new("RGBA", (W, H), (255, 255, 255, 0))
        out.putalpha(alpha)
        white = Image.new("RGBA", (W, H), (255, 255, 255, 255))
        white.putalpha(alpha)
        white.save(path)


def arc(cx, cy, r, start, end, steps=24):
    return [(cx + r * math.cos(math.radians(start + (end - start) * i / steps)),
             cy + r * math.sin(math.radians(start + (end - start) * i / steps))) for i in range(steps + 1)]


def through(m, x, top=6.0):
    m.path([(x, BOTTOM), (x, top + HEAD_LENGTH - 1)])
    m.head((x, top), (0, -1))


def turn(m, x, side, corner=19.0, reach=15.0, r=8.0, start=BOTTOM):
    # side -1: left, +1: right. Up the shaft, a quarter bend, then across to the arrowhead.
    cx = x + side * r
    bend = arc(cx, corner + r, r, 180 if side > 0 else 0, 270 if side > 0 else -90)
    end = x + side * reach
    m.path([(x, start)] + bend + [(end - side * 1, corner)])
    m.head((end + side * HEAD_LENGTH, corner), (side, 0))


def u_hook(m, x, branch=38.0, r=7.5, depth=46.0):
    # From the shaft, over to the left and back down, arrowhead pointing down.
    hook = arc(x - r, branch, r, 0, -180)
    m.path([(x, branch + 2)] + hook + [(x - 2 * r, depth - HEAD_LENGTH + 1)])
    m.head((x - 2 * r, depth), (0, 1))


def u_turn(m, x=47.0, r=11.0, top=10.0):
    cx = x - r
    m.path([(x, BOTTOM)] + arc(cx, top + r, r, 0, -180) + [(cx - r, BOTTOM - HEAD_LENGTH - 2)])
    m.head((cx - r, BOTTOM - 1), (0, 1))


DRAWINGS = {
    3: lambda m: (turn(m, 46, -1, corner=12), u_hook(m, 46, branch=34, depth=52)),
    4: lambda m: (through(m, 46), u_hook(m, 46, branch=34, depth=52)),
    5: lambda m: turn(m, 44, -1),
    6: lambda m: through(m, 35),
    7: lambda m: turn(m, 26, +1),
    8: lambda m: (through(m, 41), turn(m, 41, -1, corner=27, reach=12, start=40)),
    9: lambda m: (through(m, 35), turn(m, 35, -1, corner=27, reach=12, start=40), turn(m, 35, +1, corner=27, reach=12, start=40)),
    10: lambda m: (through(m, 29), turn(m, 29, +1, corner=27, reach=12, start=40)),
    11: lambda m: (turn(m, 35, -1, corner=18, reach=12), turn(m, 35, +1, corner=18, reach=12)),
    12: lambda m: u_turn(m),
}


def main(folder):
    out = Path(folder)
    out.mkdir(parents=True, exist_ok=True)
    for code, drawing in DRAWINGS.items():
        mark = Mark()
        drawing(mark)
        mark.save(out / f"arrow{code}.png")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else ".")
