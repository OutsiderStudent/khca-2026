"""Render the generated workbooks and the app's own PDF exports for design review."""
import re
import sys
import zlib
from pathlib import Path
from subprocess import check_output, run

from openpyxl import load_workbook

def marking_squares(workbook):
    report = load_workbook(workbook, read_only=True, data_only=True)
    try:
        return sum(value == "□" for sheet in report.worksheets
                   for row in sheet.iter_rows(values_only=True) for value in row)
    finally:
        report.close()


def check_pdf(pdf, native, expected_squares):
    text = check_output(["pdftotext", str(pdf), "-"], timeout=30).decode("utf-8")
    if "�" in text or text.count("□") != expected_squares:
        raise ValueError(f"{pdf}: replacement glyph or incorrect number of lane-marking squares")
    if not native:
        return
    # Check glyph IDs as well as extracted text. ToUnicode still yields the original
    # character when the embedded face has painted its .notdef square.
    data = pdf.read_bytes()
    compressed = {}
    for match in re.finditer(rb"(\d+) 0 obj\n<< /Length (\d+) /Filter /FlateDecode [^\n]*>>\nstream\n", data):
        start = match.end()
        compressed[int(match[1])] = zlib.decompress(data[start:start + int(match[2])])
    for font in re.finditer(rb"/CIDToGIDMap (\d+) 0 R", data):
        index = int(font[1])
        glyphs = compressed[index]
        cmap = compressed[index + 1]
        missing = []
        for block in re.findall(rb"beginbfchar\n(.*?)endbfchar", cmap, flags=re.S):
            for cid, value in re.findall(rb"<([0-9A-F]+)> <([0-9A-F]+)>", block):
                offset = 2 * int(cid, 16)
                char = bytes.fromhex(value.decode()).decode("utf-16-be")
                if glyphs[offset:offset + 2] == b"\0\0" and not char.isspace():
                    missing.append(f"U+{ord(char):04X}")
        if missing:
            raise ValueError(f"{pdf}: missing embedded glyphs {', '.join(missing)}")


source, output = map(Path, sys.argv[1:])
source, output = source.resolve(), output.resolve()
output.mkdir(parents=True, exist_ok=True)
for variant in ("wide", "narrow"):
    files = source / variant
    if not (files / "examples.tsv").is_file():
        continue
    preview = output / variant
    preview.mkdir(exist_ok=True)
    converted = preview / "excel-pdf"
    converted.mkdir(exist_ok=True)
    workbooks = list(files.glob("*.xlsx"))
    if workbooks:
        run(["libreoffice", "-env:UserInstallation=" + (output / "lo").as_uri(),
             "--headless", "--convert-to", "pdf:calc_pdf_Export", "--outdir", str(converted),
             *map(str, workbooks)], check=True, timeout=180)
    with (preview / "documents.tsv").open("w", encoding="utf-8") as index, \
            (preview / "report-page-counts.tsv").open("w", encoding="utf-8") as counts:
        counts.write("case\texcel_print_pages\tnative_pdf_pages\n")
        for line in (files / "examples.tsv").read_text(encoding="utf-8-sig").splitlines():
            mode, example = line.split("\t", 1)
            page_counts = []
            expected_squares = marking_squares(files / f"{mode}.xlsx") if (files / f"{mode}.xlsx").is_file() else 0
            for kind, pdf in (("report-excel", converted / f"{mode}.pdf"), ("report-pdf", files / f"{mode}.pdf")):
                if not pdf.is_file():
                    index.write(f"—\t{example}\t미실행 · {mode} {kind} PDF 없음\n")
                    page_counts.append("")
                    continue
                check_pdf(pdf, native=kind == "report-pdf", expected_squares=expected_squares)
                prefix = f"{mode}-{kind}"
                run(["pdftoppm", "-r", "150", "-png", str(pdf), str(preview / prefix)], check=True, timeout=90)
                pages = sorted(preview.glob(prefix + "-*.png"), key=lambda path: int(path.stem.rsplit("-", 1)[-1]))
                page_counts.append(str(len(pages)))
                for page, image in enumerate(pages, 1):
                    name = f"{mode}-{kind}-page{page:02}-{variant}.png"
                    image.rename(preview / name)
                    index.write(f"{name}\t{example}\t{kind} {page}/{len(pages)}쪽 · 150dpi\n")
            counts.write("\t".join([mode, *page_counts]) + "\n")
