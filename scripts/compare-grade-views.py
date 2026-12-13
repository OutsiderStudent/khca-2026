"""Review artifact only. Left is K-GSS dcaa0be, right is KHCA Windows."""
import json
from pathlib import Path
from types import SimpleNamespace as Record

from PySide6.QtGui import QImage, QPainter
from PySide6.QtWidgets import QApplication
from interchange_review.app import IntersectionPreview
from interchange_review.chart import render_pair_chart


def pair(row):
    def arm(i):
        return Record(direction=Record(
            name=("SB", "WB")[i], hourly_design_traffic_q=row["q"][i],
            segment_capacity_c=1800 * row["lanes"],
            with_turn_lane_capacity_p_prime_raw=row["PPrime"],
            no_turn_lane_capacity_p_raw=row["P"][i],
            no_turn_lane_capacity_p_display=round(row["P"][i]),
            with_turn_lane_capacity_p_prime_display=round(row["PPrime"])))
    return Record(first=arm(0), second=arm(1), name="SB–WB",
                  classification=Record(area=Record(value=row["grade"])))


def compare(name, reference):
    path = next(Path("artifacts/snapshots").rglob(f"grade-{name}.png"))
    candidate = QImage(str(path))
    if reference.isNull() or candidate.size() != reference.size():
        raise ValueError(name)
    width = reference.width()
    output = QImage(2*width, reference.height()+36, QImage.Format.Format_RGB32)
    output.fill(0xffffffff)
    with QPainter(output) as painter:
        for i, (title, image) in enumerate([("K-GSS dcaa0be", reference), ("KHCA Windows", candidate)]):
            painter.drawText(i*width+12, 24, title + "   " + name)
            painter.drawImage(i*width, 36, image)
    if not output.save(str(folder / f"{name}.png")):
        raise OSError(name)


app = QApplication([])
folder = Path("artifacts/grade-comparison")
folder.mkdir(exist_ok=True)
fixture = Path("dotnet/Verification2026/Checks/GradeSeparation/Fixtures/review.json")
for chart in json.loads(fixture.read_text(encoding="utf-8"))["charts"]:
    compare(chart["id"], render_pair_chart(pair(chart)))

preview = IntersectionPreview()
preview.resize(600, 300)
preview.set_selectable(True)
for count, codes in enumerate(["NB WB EB", "SB NB WB EB", "SB NB WB EB SEB", "SB NB WB EB SEB NWB"], 3):
    preview.set_data(codes.split(), {code: count for code in codes.split()})
    compare(f"{count}-legs", preview.grab().toImage())
