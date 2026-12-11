#!/usr/bin/env python3
"""Compare report structure locally. Requires openpyxl and Pillow; PDF comparison also uses Poppler."""
import argparse
import json
from itertools import zip_longest
from pathlib import Path
import subprocess

from openpyxl import load_workbook
from PIL import Image, ImageChops


def xml_value(value):
    if value is None:
        return None
    if hasattr(value, "to_tree"):
        from openpyxl.xml.functions import tostring
        return tostring(value.to_tree()).decode()
    return str(value)


def dimension_settings(dimension):
    # Workbook-local style IDs are not comparable. Compare the dimension and its actual style.
    properties = dict(dimension)
    properties.pop("style", None)
    properties.pop("s", None)
    if dimension.has_style:
        properties["style"] = {
            "font": xml_value(dimension.font), "fill": xml_value(dimension.fill),
            "border": xml_value(dimension.border), "alignment": xml_value(dimension.alignment),
            "number_format": dimension.number_format,
        }
    return properties


def sheet_settings(sheet):
    return {
        "title": sheet.title,
        "used_range": sheet.calculate_dimension(),
        "merged_ranges": sorted(map(str, sheet.merged_cells.ranges)),
        "columns": {key: dimension_settings(item) for key, item in sheet.column_dimensions.items()},
        "rows": {str(key): dimension_settings(item) for key, item in sheet.row_dimensions.items()},
        "sheet_format": xml_value(sheet.sheet_format),
        "print_area": str(sheet.print_area),
        "print_titles_rows": sheet.print_title_rows,
        "print_titles_cols": sheet.print_title_cols,
        "print_options": xml_value(sheet.print_options),
        "page_setup": xml_value(sheet.page_setup),
        "page_setup_properties": xml_value(sheet.sheet_properties.pageSetUpPr),
        "margins": xml_value(sheet.page_margins),
        "row_breaks": xml_value(sheet.row_breaks),
        "column_breaks": xml_value(sheet.col_breaks),
        "header_footer": xml_value(sheet.HeaderFooter),
    }


def cell_settings(cell):
    return {
        "value": cell.value,
        "font": xml_value(cell.font),
        "fill": xml_value(cell.fill),
        "border": xml_value(cell.border),
        "alignment": xml_value(cell.alignment),
        "number_format": cell.number_format,
    }


def xlsx_differences(reference, candidate, include_values=False):
    left, right = load_workbook(reference), load_workbook(candidate)
    try:
        for index, (before, after) in enumerate(zip_longest(left.worksheets, right.worksheets), 1):
            if before is None or after is None:
                yield {"sheet": index, "at": "", "property": "sheet_presence",
                       "reference": before is not None, "candidate": after is not None}
                continue
            yield from different(index, "", sheet_settings(before), sheet_settings(after), include_values)
            count = max(before.max_row, after.max_row) * max(before.max_column, after.max_column)
            if count > 1_000_000:
                raise ValueError("Worksheet grid exceeds the local comparison limit")
            for row in range(1, max(before.max_row, after.max_row) + 1):
                for column in range(1, max(before.max_column, after.max_column) + 1):
                    a, b = before.cell(row, column), after.cell(row, column)
                    yield from different(index, a.coordinate, cell_settings(a), cell_settings(b), include_values)
    finally:
        left.close()
        right.close()


def different(sheet, at, reference, candidate, include_values):
    for key in reference:
        if reference[key] != candidate[key]:
            row = {"sheet": sheet, "at": at, "property": key}
            if key != "value" or include_values:
                row.update(reference=reference[key], candidate=candidate[key])
            yield row


def pdf_differences(reference, candidate, local, dpi):
    local.mkdir(parents=True)
    for document, prefix in ((reference, "reference"), (candidate, "candidate")):
        subprocess.run(["pdftoppm", "-r", str(dpi), "-png", str(document), str(local / prefix)], check=True)
    pages = lambda prefix: sorted(local.glob(f"{prefix}-*.png"), key=lambda path: int(path.stem.rsplit("-", 1)[1]))
    for index, (before, after) in enumerate(zip_longest(pages("reference"), pages("candidate")), 1):
        if before is None or after is None:
            yield {"page": index, "property": "page_presence",
                   "reference": before is not None, "candidate": after is not None}
            continue
        with Image.open(before) as before_image, Image.open(after) as after_image:
            a, b = before_image.convert("RGB"), after_image.convert("RGB")
            dimensions = max(a.width, b.width), max(a.height, b.height)
            left, right = Image.new("RGB", dimensions, "white"), Image.new("RGB", dimensions, "white")
            left.paste(a)
            right.paste(b)
            diff = ImageChops.difference(left, right)
            overlay = Image.blend(left, right, .5)
            overlay.save(local / f"overlay-{index:03}.png")
            diff.save(local / f"diff-{index:03}.png")
            if diff.getbbox() or a.size != b.size:
                yield {"page": index, "property": "render", "reference_size": a.size,
                       "candidate_size": b.size, "bounds": diff.getbbox()}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("reference", type=Path)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("--output", type=Path, required=True, help="new local JSON diff file")
    parser.add_argument("--intentional", type=Path, help="JSON list of exact sheet/at/property matches with a reason")
    parser.add_argument("--include-cell-values", action="store_true", help="include raw values in the local diff")
    parser.add_argument("--dpi", type=int, default=144)
    args = parser.parse_args()
    if args.reference.suffix.lower() != args.candidate.suffix.lower():
        parser.error("both files must have the same format")
    if args.reference.suffix.lower() == ".xlsx":
        rows = xlsx_differences(args.reference, args.candidate, args.include_cell_values)
    elif args.reference.suffix.lower() == ".pdf":
        rows = pdf_differences(args.reference, args.candidate, args.output.with_suffix(".pages"), args.dpi)
    else:
        parser.error("expected .xlsx or .pdf")
    keys = ("sheet", "page", "at", "property")
    rules = {tuple(item.get(key) for key in keys): item["reason"]
             for item in json.loads(args.intentional.read_text())} if args.intentional else {}
    differences = []
    for row in rows:
        reason = rules.get(tuple(row.get(key) for key in keys))
        row.update(classification="intentional" if reason else "review")
        if reason:
            row["reason"] = reason
        differences.append(row)
    with args.output.open("x", encoding="utf-8") as output:
        json.dump(differences, output, ensure_ascii=False, indent=2)
    count = sum(row["classification"] == "review" for row in differences)
    print(f"intentional={len(differences) - count} review={count}")
    return 1 if count else 0


if __name__ == "__main__":
    raise SystemExit(main())
