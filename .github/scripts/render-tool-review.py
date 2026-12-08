"""Render the generated workbooks and the app's own PDF exports for design review."""
import sys
from pathlib import Path
from subprocess import run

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
    with (preview / "documents.tsv").open("w", encoding="utf-8") as index:
        for line in (files / "examples.tsv").read_text(encoding="utf-8-sig").splitlines():
            mode, example = line.split("\t", 1)
            for kind, pdf in (("report-excel", converted / f"{mode}.pdf"), ("report-pdf", files / f"{mode}.pdf")):
                if not pdf.is_file():
                    index.write(f"—\t{example}\t미실행 · {mode} {kind} PDF 없음\n")
                    continue
                prefix = f"{mode}-{kind}"
                run(["pdftoppm", "-r", "150", "-png", str(pdf), str(preview / prefix)], check=True, timeout=90)
                pages = sorted(preview.glob(prefix + "-*.png"), key=lambda path: int(path.stem.rsplit("-", 1)[-1]))
                for page, image in enumerate(pages, 1):
                    name = f"{mode}-{kind}-page{page:02}-{variant}.png"
                    image.rename(preview / name)
                    index.write(f"{name}\t{example}\t{kind} {page}/{len(pages)}쪽 · 150dpi\n")
