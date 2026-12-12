#!/usr/bin/env python3
"""Compare report structure locally. Requires openpyxl and Pillow; PDF comparison also uses Poppler."""
import argparse
from collections import Counter, defaultdict
import csv
from datetime import datetime
from decimal import Decimal, ROUND_HALF_UP
from hashlib import sha256
import json
from itertools import zip_longest
from pathlib import Path
import os
import re
import subprocess
from tempfile import TemporaryDirectory
from xml.etree import ElementTree
from zipfile import ZipFile

from openpyxl import load_workbook
from openpyxl.cell.rich_text import CellRichText, TextBlock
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


def column_settings(sheet):
    columns = []
    for dimension in sorted(sheet.column_dimensions.values(), key=lambda item: item.min):
        properties = dimension_settings(dimension)
        first, last = int(properties.pop("min")), int(properties.pop("max"))
        if columns and columns[-1][1] + 1 == first and columns[-1][2] == properties:
            columns[-1][1] = last
        else:
            columns.append([first, last, properties])
    return columns


def sheet_settings(sheet):
    return {
        "title": sheet.title,
        "used_range": sheet.calculate_dimension(),
        "merged_ranges": sorted(map(str, sheet.merged_cells.ranges)),
        "columns": column_settings(sheet),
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
        "drawing_anchors": [xml_value(item.anchor) for item in (*sheet._images, *sheet._charts)],
    }


def cell_settings(cell):
    value = cell.value
    return {
        "value": str(value) if isinstance(value, CellRichText) else value,
        "cell_type": cell.data_type if value not in (None, "") else None,
        "font": xml_value(cell.font),
        "fill": xml_value(cell.fill),
        "border": xml_value(cell.border),
        "alignment": xml_value(cell.alignment),
        "number_format": cell.number_format,
        "comment_present": cell.comment is not None,
        "inline_font_runs": inline_font_runs(cell, value),
    }


def inline_font_runs(cell, value):
    if not isinstance(value, CellRichText):
        return []
    runs = []
    start = 0
    settings = (
        ("rFont", "name"), ("charset", "charset"), ("family", "family"),
        ("b", "b"), ("i", "i"), ("strike", "strike"), ("outline", "outline"),
        ("shadow", "shadow"), ("condense", "condense"), ("extend", "extend"),
        ("color", "color"), ("sz", "sz"), ("u", "u"), ("vertAlign", "vertAlign"), ("scheme", "scheme"),
    )
    for item in value:
        end = start + len(str(item))
        if isinstance(item, TextBlock) and end > start:
            extras = {}
            for attribute, base in settings:
                actual, inherited = getattr(item.font, attribute), getattr(cell.font, base)
                if actual is None or actual == inherited:
                    continue
                if actual == "baseline" and inherited is None or actual is False and inherited is None:
                    continue
                extras[base] = xml_value(actual)
            if extras:
                if runs and runs[-1][1] == start and runs[-1][2] == extras:
                    runs[-1][1] = end
                else:
                    runs.append([start, end, extras])
        start = end
    return runs


def number_token_font_runs(value, runs):
    """Compare the style of a confirmed display-only substitution as one token."""
    pattern = r"(?<![\w.])\d+(?:[.,]\d+)*(?![\w.])"
    numbers = list(re.finditer(pattern, value))
    normalized = []
    for start, end, style in runs:
        if any(match.start() < start < match.end() or match.start() < end < match.end() for match in numbers):
            return None
        start_offset = sum(len(match[0]) - 1 for match in numbers if match.end() <= start)
        end_offset = sum(len(match[0]) - 1 for match in numbers if match.end() <= end)
        normalized.append([start - start_offset, end - end_offset, style])
    return re.sub(pattern, "\ufffc", value), normalized


def drawing_profile(workbook):
    """Count raw DrawingML/VML shapes, including shapes openpyxl cannot load."""
    drawings = Counter()
    brands = 0
    with ZipFile(workbook) as package:
        for name in package.namelist():
            if not name.startswith("xl/drawings/") or not name.endswith((".xml", ".vml")):
                continue
            nodes = ElementTree.fromstring(package.read(name))
            for node in nodes.iter():
                tag = node.tag.rsplit("}", 1)[-1]
                if tag in ("sp", "grpSp", "pic", "graphicFrame", "cxnSp"):
                    drawings[tag] += 1
                elif tag == "shape":
                    is_comment = any(child.attrib.get("ObjectType") == "Note" for child in node)
                    if not is_comment:
                        drawings["vml_shape"] += 1
                elif tag in ("t", "textbox") and _PROGRAM_BRAND.search("".join(node.itertext())):
                    brands += 1
    return {"drawing_objects": dict(drawings), "drawing_program_marks": brands}


def xlsx_differences(reference, candidate, include_values=False):
    left, right = load_workbook(reference, rich_text=True), load_workbook(candidate, rich_text=True)
    try:
        yield from different(0, "", drawing_profile(reference), drawing_profile(candidate), include_values)
        for index, (before, after) in enumerate(zip_longest(left.worksheets, right.worksheets), 1):
            if before is None or after is None:
                yield {"sheet": index, "at": "", "property": "sheet_presence",
                       "reference": before is not None, "candidate": after is not None}
                continue
            yield from different(index, "", sheet_settings(before), sheet_settings(after), include_values)
            count = max(before.max_row, after.max_row) * max(before.max_column, after.max_column)
            if count > 1_000_000:
                raise ValueError("Worksheet grid exceeds the local comparison limit")
            unused_routes = unused_diamond_route_rows(before, after)
            for row in range(1, max(before.max_row, after.max_row) + 1):
                for column in range(1, max(before.max_column, after.max_column) + 1):
                    a, b = before.cell(row, column), after.cell(row, column)
                    before_cell, after_cell = cell_settings(a), cell_settings(b)
                    # A formatted numeric slot may be empty when no movement is
                    # modeled. Excel still stores it as a numeric cell.
                    if before_cell["cell_type"] == "n" and b.value is None and b.data_type == "n" and b.number_format not in ("", "General"):
                        after_cell["cell_type"] = "n"
                    for item in different(index, a.coordinate, before_cell, after_cell, include_values):
                        if item["property"] == "inline_font_runs" and include_values:
                            original, output = before_cell["value"], after_cell["value"]
                            if isinstance(original, str) and isinstance(output, str) and original != output:
                                original_fonts = number_token_font_runs(original, before_cell["inline_font_runs"])
                                output_fonts = number_token_font_runs(output, after_cell["inline_font_runs"])
                                if original_fonts is not None and original_fonts == output_fonts:
                                    item["same_number_token_fonts"] = property_fingerprint(
                                        {"reference": original, "candidate": output})
                        if item["property"] == "value":
                            if generated_timestamp(after, b):
                                item["candidate_generation_time"] = True
                                if generated_timestamp(before, a):
                                    item["generated_timestamp"] = True
                            original, output = before_cell["value"], after_cell["value"]
                            if a.coordinate == "A2" and reference_branding(original, output, after):
                                item["reference_branding"] = True
                            if original in (None, "") and output not in (None, ""):
                                item["candidate_only_content"] = True
                                item["reference_has_style"] = a.has_style
                            if isinstance(output, str) and _PROGRAM_BRAND.search(output):
                                item["candidate_program_brand"] = True
                        if (item["property"] in ("value", "cell_type", "inline_font_runs") and
                                isinstance(a.value, (str, CellRichText)) and _PROGRAM_BRAND.search(str(a.value))
                                and b.value in (None, "")):
                            item["blank_program_position"] = True
                        if row in unused_routes and column in (2, 3, 4) and item["property"] in ("value", "cell_type"):
                            item["unused_diamond_route"] = True
                        yield item
    finally:
        left.close()
        right.close()


def unused_diamond_route_rows(before, after):
    delay_and_los = ("평균제어지체 (초/대)", "서비스수준")
    reference_header = ("기종점 이동류", "교통량 (대/시)", *delay_and_los)
    candidate_header = ("기종점 이동류", "보정교통량 (대/시)", *delay_and_los)
    reference_rows = before.iter_rows(max_col=4, values_only=True)
    candidate_rows = after.iter_rows(max_col=4, values_only=True)
    unused = set()
    expected = iter(())
    for index, (reference, candidate) in enumerate(zip(reference_rows, candidate_rows), 1):
        if reference == reference_header and candidate == candidate_header:
            expected = iter("ABCDEFGHIJKLMN")
            continue
        route = next(expected, None)
        if route is None:
            continue
        if not all(isinstance(label, str) and label.startswith(f"{route} ") for label in (reference[0], candidate[0])):
            expected = iter(())
            continue
        if type(reference[1]) in (int, float) and reference[1:] == (0, "-", "-") and candidate[1:] == ("—", "—", "—"):
            unused.add(index)
    return unused


_SMALL_CELL_DELTA = Decimal(".001")
_TENTH_CELL_DELTA = Decimal(".1")
_RULE_CELL_KEYS = ("sheet", "page", "at", "property")
_REFERENCE_PROGRAM_BRAND = re.compile(r"(?:2026\s*)?KHCS(?:\s*v[\d.]+)?", re.IGNORECASE)
_PROGRAM_BRAND = re.compile(_REFERENCE_PROGRAM_BRAND.pattern + r"|KHCA\s*2026", re.IGNORECASE)
_KHCS_SUBTITLE = re.compile(
    r"한국도로용량편람 2026 · 2026KHCS v1\.1\s+·\s+(?P<name>.+?)\s+·\s+"
    r"분석 일시 (?P<stamp>\d{4}-\d\d-\d\d \d\d:\d\d)"
)


def reference_branding(reference, candidate, sheet):
    if not isinstance(reference, str) or not isinstance(candidate, str):
        return False
    match = _KHCS_SUBTITLE.fullmatch(reference)
    if match is None:
        return False
    try:
        datetime.strptime(match["stamp"], "%Y-%m-%d %H:%M")
    except ValueError:
        return False
    name = " ".join(match["name"].split())
    prefix = "2026 도로용량편람 · "
    if candidate.startswith(prefix):
        return " ".join(candidate[len(prefix):].split()) == name
    if not re.fullmatch(r"2026 도로용량편람 제\d+장", candidate):
        return False
    return any(isinstance(value, str) and " ".join(value.split()) == name
               for row in sheet.iter_rows(min_row=3, max_row=10, values_only=True) for value in row)


def generated_timestamp(sheet, cell):
    if not isinstance(cell.value, str):
        return False
    # A survey date or time belongs to the input. Only recognize time stamps
    # from an explicitly labeled analysis field on the same row.
    neighbors = (sheet.cell(cell.row, column).value
                 for column in range(cell.column - 1, max(0, cell.column - 3), -1))
    label = next((value for value in neighbors if value not in (None, "")), None)
    masks = {"분석일시": "%Y-%m-%d %H:%M", "분석일자": "%Y-%m-%d", "분석시간": "%H:%M"}
    if not isinstance(label, str) or (mask := masks.get("".join(label.split()))) is None:
        return False
    try:
        stamp = datetime.strptime(cell.value, mask)
    except ValueError:
        return False
    return stamp.strftime(mask) == cell.value


def different(sheet, at, reference, candidate, include_values):
    for key in reference:
        if reference[key] != candidate[key]:
            row = {"sheet": sheet, "at": at, "property": key}
            if key != "value" or include_values:
                row.update(reference=reference[key], candidate=candidate[key])
            if key == "value":
                a, b = reference[key], candidate[key]
                if a in (None, "") and b in (None, ""):
                    row["value_comparison"] = "equivalent_blank"
                elif type(a) in (int, float) and type(b) in (int, float):
                    difference = abs(Decimal(str(a)) - Decimal(str(b)))
                    row["value_comparison"] = ("numeric_0.001" if difference <= _SMALL_CELL_DELTA else
                                               "numeric_0.1" if difference <= _TENTH_CELL_DELTA else "numeric_over_0.1")
                    before = numeric_display(a, reference["number_format"])
                    if before is not None and before == numeric_display(b, candidate["number_format"]):
                        row["same_display"] = True
                elif isinstance(a, str) and isinstance(b, str) and "".join(a.split()) == "".join(b.split()):
                    row["value_comparison"] = "whitespace"
                else:
                    row["value_comparison"] = "text_or_type"
            yield row


def numeric_display(value, fmt):
    # These are the fixed/optional decimal masks used by the authored report grids.
    # Leave Excel's General, dates, fractions and custom conditions to visual review.
    mask = re.fullmatch(r"(?P<group>#,##)?0(?:\.(?P<places>0+|#+))?", fmt)
    if not mask:
        return None
    places = mask["places"] or ""
    number = Decimal(str(value))
    if not number.is_finite() or number.adjusted() + len(places) > 24:
        return None
    rounded = number.quantize(Decimal(1).scaleb(-len(places)), rounding=ROUND_HALF_UP)
    group = "," if mask["group"] else ""
    text = format(rounded, f"{group}.{len(places)}f")
    return text.rstrip("0").rstrip(".") if places.startswith("#") else text


_PRINTED_NUMBER = re.compile(r"(?<![0-9.,])[+-]?(?:[0-9]{1,3}(?:,[0-9]{3})+|[0-9]+)(?:\.[0-9]+)?(?![0-9.,])")


_KHCA_ONLY_MARKERS = (
    "세부 조건 변경", "* 기본값에서 변경", "결과 요약 ·", "[산출 원칙]",
    "미산정: 해당 단위의 결과 없음",
)


def output_content_issues(workbook_path, pdf_path=None):
    issues = Counter()
    drawings = drawing_profile(workbook_path)
    if drawings["drawing_program_marks"]:
        issues["xlsx_drawing_program_brand"] = drawings["drawing_program_marks"]

    def scan(text, source, roundabout=False):
        text = str(text or "")
        if _PROGRAM_BRAND.search(text):
            issues[f"{source}_program_brand"] += 1
        if any(marker in text and not (roundabout and marker == "[산출 원칙]") for marker in _KHCA_ONLY_MARKERS):
            issues[f"{source}_khca_only_content"] += 1

    with ZipFile(workbook_path) as archive:
        for name in archive.namelist():
            if name.startswith("docProps/") and name.endswith(".xml"):
                metadata = ElementTree.fromstring(archive.read(name))
                if _REFERENCE_PROGRAM_BRAND.search(" ".join(metadata.itertext())):
                    issues["xlsx_reference_brand_metadata"] += 1
    workbook = load_workbook(workbook_path)
    roundabout = workbook.active["A1"].value == "회전교차로 서비스수준 계산을 위한 분석지"
    try:
        for sheet in workbook.worksheets:
            if sheet["A2"].value not in (None, ""):
                issues["xlsx_program_cell_not_blank"] += 1
            scan(xml_value(sheet.HeaderFooter), "xlsx")
            for row in sheet.iter_rows():
                for cell in row:
                    scan(cell.value, "xlsx", roundabout)
                    if cell.comment is not None:
                        issues["xlsx_comment"] += 1
    finally:
        workbook.close()
    if pdf_path is None:
        return issues
    text = subprocess.check_output(
        ["pdftotext", "-layout", str(pdf_path), "-"], text=True, encoding="utf-8", timeout=30)
    for page in text.split("\f"):
        for line in page.splitlines():
            scan(line, "pdf", roundabout)
    for flag in ([], ["-meta"]):
        metadata = subprocess.check_output(
            ["pdfinfo", *flag, str(pdf_path)], text=True, encoding="utf-8", timeout=30)
        if _REFERENCE_PROGRAM_BRAND.search(metadata):
            issues["pdf_reference_brand_metadata"] += 1
    return issues


def check_native_number_display(workbook_path, pdf_path, include_values=False):
    text = subprocess.check_output(["pdftotext", str(pdf_path), "-"], text=True, encoding="utf-8", timeout=30)
    numbers = Counter(_PRINTED_NUMBER.findall(text.replace("−", "-")))
    workbook = load_workbook(workbook_path, read_only=True, data_only=True)
    checked = skipped = 0
    missing = []
    try:
        for index, sheet in enumerate(workbook.worksheets, 1):
            for row in sheet:
                for cell in row:
                    number = cell.value
                    if type(number) not in (int, float):
                        continue
                    if cell.number_format == "General" and type(number) is int and abs(number) < 1000:
                        display = str(number)
                    else:
                        display = numeric_display(number, cell.number_format)
                    if display is None:
                        skipped += 1
                        continue
                    checked += 1
                    if numbers[display] > 0:
                        numbers[display] -= 1
                    else:
                        difference = {"sheet": index, "at": cell.coordinate}
                        if include_values:
                            difference["display"] = display
                        missing.append(difference)
    finally:
        workbook.close()
    return {"checked": checked, "unsupported_number_format": skipped, "missing": missing}


def check_native_report_set(workbooks, pdfs, include_values=False):
    pairs = []
    for workbook in sorted(workbooks.rglob("*.xlsx")):
        name = workbook.relative_to(workbooks)
        pdf = (pdfs / name).with_suffix(".pdf")
        result = (check_native_number_display(workbook, pdf, include_values) if pdf.is_file()
                  else {"checked": 0, "unsupported_number_format": 0, "missing": [{"reason": "missing PDF"}]})
        pairs.append({"workbook": name.as_posix(), **result})
    return {"pairs": pairs, "checked": sum(pair["checked"] for pair in pairs),
            "unsupported_number_format": sum(pair["unsupported_number_format"] for pair in pairs),
            "missing": sum(len(pair["missing"]) for pair in pairs)}


def pdf_differences(reference, candidate, local, dpi):
    local.mkdir(parents=True, exist_ok=False)
    with TemporaryDirectory(dir=local) as scratch:
        work = Path(scratch)
        for document, prefix in ((reference, "reference"), (candidate, "candidate")):
            subprocess.run(["pdftoppm", "-r", str(dpi), "-png", str(document), str(work / prefix)], check=True)
        before_pages = sorted(work.glob("reference-*.png"), key=lambda path: int(path.stem.rsplit("-", 1)[1]))
        after_pages = sorted(work.glob("candidate-*.png"), key=lambda path: int(path.stem.rsplit("-", 1)[1]))
        for index, (before, after) in enumerate(zip_longest(before_pages, after_pages), 1):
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
                    yield {
                        "page": index,
                        "property": "render",
                        "reference_size": a.size,
                        "candidate_size": b.size,
                        "bounds": diff.getbbox(),
                        "reference_ink_bounds": ink_bounds(a),
                        "candidate_ink_bounds": ink_bounds(b),
                        "ink_overlap": ink_overlap(left, right),
                    }


def ink_bounds(image):
    # The paper is white in both renders. Count content including small print and footers.
    return ImageChops.difference(image, Image.new("RGB", image.size, "white")).getbbox()


def ink_overlap(reference, candidate):
    # Ignore very faint antialiasing and report only numeric geometry, never page text.
    threshold = [255 if level < 225 else 0 for level in range(256)]
    before = reference.convert("L").point(threshold)
    after = candidate.convert("L").point(threshold)
    shared = ImageChops.darker(before, after).histogram()[255]
    reference_only = before.histogram()[255] - shared
    candidate_only = after.histogram()[255] - shared
    union = shared + reference_only + candidate_only
    return {
        "shared_pixels": shared,
        "reference_only_pixels": reference_only,
        "candidate_only_pixels": candidate_only,
        "mismatched_ink_percent": round(100 * (reference_only + candidate_only) / union, 2) if union else 0,
    }


def property_fingerprint(row, ignore_generated_time=False):
    if "reference" not in row or "candidate" not in row:
        return None
    if ignore_generated_time and not row.get("candidate_generation_time"):
        return None
    value = "__generated_analysis_time__" if ignore_generated_time else row.get("candidate")
    pair = json.dumps([row.get("reference"), value], ensure_ascii=False, sort_keys=True, default=str)
    return sha256(pair.encode("utf-8")).hexdigest()


def classify(row, rules, case=None, strict=False):
    if row.get("value_comparison") == "equivalent_blank":
        return "equivalent", "An empty string and a missing value display the same blank cell."
    if row.get("same_display"):
        return "equivalent", "Both numeric cells display the same text with their number formats."
    if strict:
        if row.get("blank_program_position"):
            return "program_blank", "The reference program mark occupies the same blank styled cell."
        if row.get("candidate_program_brand") or row["property"] == "comment_present":
            return "candidate_only", None
        candidate_only = row.get("candidate_only_content")
        rule = rules.get((case, *(row.get(key) for key in _RULE_CELL_KEYS)))
        if (not candidate_only and isinstance(rule, dict) and row["property"] == "value"
                and rule.get("value_exception") == "display_policy_note"
                and rule["fingerprint"] == property_fingerprint(row)):
            return "display_policy_note", rule["reason"]
        if (row["property"] == "inline_font_runs" and isinstance(rule, dict)
                and rule.get("value_exception") == "manual_value"
                and rule["fingerprint"] == property_fingerprint(row)
                and [run[2] for run in row["reference"]] == [run[2] for run in row["candidate"]]):
            return "equivalent", "The verified calculation changes the text span lengths and retains the same font runs."
        if (proof := row.get("same_number_token_fonts")) is not None:
            value_rule = rules.get((case, row.get("sheet"), row.get("page"), row.get("at"), "value"))
            if (isinstance(value_rule, dict) and value_rule.get("value_exception") in ("los_display", "manual_value")
                    and value_rule["fingerprint"] == proof):
                return "equivalent", "The approved numeric display changes text length but keeps the same inline formatting."
        if row["property"] == "value" and isinstance(rule, dict):
            exception = rule.get("value_exception")
            # A documented RTOR allocation can put a numeric value into the other
            # existing bucket. The slot's style and cell type are still compared.
            approved_slot = not candidate_only or (
                exception == "manual_value" and row.get("reference_has_style") and type(row.get("candidate")) in (int, float))
            if (approved_slot and exception in ("los_display", "manual_value") and
                    rule.get("fingerprint") == property_fingerprint(row)):
                return exception, rule["reason"]
        return ("candidate_only" if candidate_only else "review"), None
    if row.get("generated_timestamp"):
        return "intentional", "The reports were generated at different times."
    if row.get("reference_branding"):
        return "intentional", "The candidate keeps the example name and omits the reference product and generation stamp."
    if row.get("unused_diamond_route"):
        return "intentional", "The unused origin-destination movement uses the KHCA not-applicable dash."
    rule = rules.get((case, *(row.get(key) for key in _RULE_CELL_KEYS)))
    if isinstance(rule, str):
        return "intentional", rule
    if rule and rule["fingerprint"] == property_fingerprint(row, rule.get("ignore_generated_time", False)):
        return "intentional", rule["reason"]
    return "review", None


def audit_workbook_set(reference, candidate, audit_log, rules, review_index=None, strict=False):
    sources = sorted(reference.glob("*.khcs"), key=os.fsencode)
    rows = audit_log.read_text(encoding="utf-8").splitlines()
    header = "case\ttool\tnative-roundtrip-input\tnative-roundtrip-result\treport"
    start = rows.index(header)
    entries = list(csv.DictReader(rows[start:], delimiter="\t"))
    if not sources or len(entries) != len(sources):
        raise ValueError("The audit log must contain one row per reference .khcs in its original sorted order")
    cases = []
    totals = defaultdict(Counter)
    value_totals = defaultdict(Counter)
    statuses = defaultdict(Counter)
    for index, (source, entry) in enumerate(zip(sources, entries, strict=True), 1):
        case = f"{index:03}"
        tool = entry["tool"]
        if entry["case"] != case:
            raise ValueError(f"Unexpected report case {entry['case']!r}, expected {case}")
        baseline = source.with_suffix(".xlsx")
        workbook = candidate / f"{case}.xlsx"
        properties = Counter()
        values = Counter()
        classifications = Counter()
        if baseline.is_file() and workbook.is_file():
            for item in xlsx_differences(baseline, workbook, include_values=True):
                properties[item["property"]] += 1
                classification, _ = classify(item, rules, case, strict)
                classifications[classification] += 1
                if classification in ("review", "candidate_only") and review_index is not None:
                    review_index.writerow((case, tool, item.get("sheet", ""), item.get("at", ""),
                                           item["property"], item.get("value_comparison", "")))
                if "value_comparison" in item:
                    values[item["value_comparison"]] += 1
                    if item.get("same_display"):
                        values["same_numeric_display"] += 1
        else:
            missing = "missing_reference" if not baseline.is_file() else "missing_output"
            properties[missing] += 1
            classifications["review"] += 1
            if review_index is not None:
                review_index.writerow((case, tool, "", "", missing, ""))
        if entry["native-roundtrip-input"] != "True" or entry["native-roundtrip-result"] != "True":
            properties["roundtrip"] += 1
            classifications["review"] += 1
            if review_index is not None:
                review_index.writerow((case, tool, "", "", "roundtrip", ""))
        totals[tool].update(properties)
        totals[tool]["cases"] += 1
        value_totals[tool].update(values)
        statuses[tool].update(classifications)
        cases.append({"case": case, "tool": tool, "differences": dict(sorted(properties.items())),
                      "value_comparisons": dict(sorted(values.items())), "classifications": dict(sorted(classifications.items()))})
    return {"cases": cases, "tools": {tool: dict(sorted(counts.items())) for tool, counts in sorted(totals.items())},
            "classifications": {tool: dict(sorted(counts.items())) for tool, counts in sorted(statuses.items())},
            "value_comparisons": {tool: dict(sorted(counts.items())) for tool, counts in sorted(value_totals.items())}}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("reference", type=Path)
    parser.add_argument("candidate", type=Path)
    parser.add_argument("--output", type=Path, required=True, help="new local JSON diff file")
    parser.add_argument("--intentional", type=Path, help="JSON list of exact sheet/at/property matches with a reason and case for a set")
    parser.add_argument("--include-cell-values", action="store_true", help="include raw values in the local diff")
    parser.add_argument("--check-output-content", action="store_true",
                        help="check exported workbooks and PDFs for program labels and KHCA-only elements")
    parser.add_argument("--xlsx-only", action="store_true",
                        help="check workbook content without requiring a native PDF")
    parser.add_argument("--strict-khcs", action="store_true",
                        help="only allow explicit LOS/handbook value exceptions and blank program cells")
    parser.add_argument("--dpi", type=int, default=144)
    parser.add_argument("--audit-log", type=Path, help="compare numbered Excel outputs using ReportAudit2026's TSV")
    parser.add_argument("--review-index", type=Path, help="new TSV of review locations, without original cell contents")
    parser.add_argument("--native-number-display", action="store_true",
                        help="check fixed-format numeric cells of KHCA workbooks in matching native PDFs")

    args = parser.parse_args()
    if args.xlsx_only and not args.check_output_content:
        parser.error("--xlsx-only requires --check-output-content")
    if args.check_output_content:
        if args.audit_log or args.native_number_display:
            parser.error("--check-output-content works on output pairs only")
        pairs = [(args.reference, args.candidate)] if args.reference.is_file() else [
            (path, args.candidate / path.relative_to(args.reference).with_suffix(".pdf"))
            for path in sorted(args.reference.rglob("*.xlsx"))
        ]
        counts = Counter()
        for workbook, pdf in pairs:
            if args.xlsx_only:
                counts.update(output_content_issues(workbook))
            elif pdf.is_file():
                counts.update(output_content_issues(workbook, pdf))
            else:
                counts["missing_pdf"] += 1
        with args.output.open("x", encoding="utf-8") as output:
            json.dump({"pairs": len(pairs), "issues": dict(counts)}, output, indent=2)
        print(f"pairs={len(pairs)} issues={sum(counts.values())}")
        return int(not pairs or bool(counts))

    if args.native_number_display:
        if args.audit_log or args.review_index or args.intentional:
            parser.error("--native-number-display only applies to KHCA workbook and native PDF pairs")
        if args.reference.is_dir() and args.candidate.is_dir():
            result = check_native_report_set(args.reference, args.candidate, args.include_cell_values)
            with args.output.open("x", encoding="utf-8") as output:
                json.dump(result, output, ensure_ascii=False, indent=2)
            print(f"pairs={len(result['pairs'])} checked={result['checked']} "
                  f"unsupported_format={result['unsupported_number_format']} missing={result['missing']}")
            return int(not result["pairs"] or result["missing"] > 0)
        if args.reference.suffix.lower() != ".xlsx" or args.candidate.suffix.lower() != ".pdf":
            parser.error("--native-number-display expects a KHCA .xlsx and its .pdf, or two matching directories")
        result = check_native_number_display(args.reference, args.candidate, args.include_cell_values)
        with args.output.open("x", encoding="utf-8") as output:
            json.dump(result, output, ensure_ascii=False, indent=2)
        print(f"checked={result['checked']} unsupported_format={result['unsupported_number_format']} missing={len(result['missing'])}")
        return int(bool(result["missing"]))
    keys = ("case", *_RULE_CELL_KEYS)
    rules = {tuple(item.get(key) for key in keys): item if "fingerprint" in item else item["reason"]
             for item in json.loads(args.intentional.read_text())} if args.intentional else {}
    if args.audit_log:
        if args.include_cell_values or any(rule[0] is None for rule in rules):
            parser.error("use numbered cases for aggregate rules and compare one workbook at a time to include cell values")
        if args.review_index:
            with args.review_index.open("x", encoding="utf-8", newline="") as index:
                writer = csv.writer(index, delimiter="\t", lineterminator="\n")
                writer.writerow(("case", "tool", "sheet", "cell", "property", "comparison"))
                report = audit_workbook_set(args.reference, args.candidate, args.audit_log, rules, writer, strict=args.strict_khcs)
        else:
            report = audit_workbook_set(args.reference, args.candidate, args.audit_log, rules, strict=args.strict_khcs)
        with args.output.open("x", encoding="utf-8") as output:
            json.dump(report, output, ensure_ascii=False, indent=2)
        return int(any(item["classifications"].get("review", 0) or item["classifications"].get("candidate_only", 0)
                       for item in report["cases"]))
    if args.review_index:
        parser.error("--review-index requires --audit-log")
    if any(rule[0] is not None for rule in rules):
        parser.error("case numbers only apply to an aggregate comparison")
    if args.reference.suffix.lower() != args.candidate.suffix.lower():

        parser.error("both files must have the same format")
    if args.reference.suffix.lower() == ".xlsx":
        rows = xlsx_differences(args.reference, args.candidate, include_values=True)
    elif args.reference.suffix.lower() == ".pdf":
        rows = pdf_differences(args.reference, args.candidate, args.output.with_suffix(".pages"), args.dpi)
    else:
        parser.error("expected .xlsx or .pdf")
    differences = []
    for row in rows:
        row["classification"], reason = classify(row, rules, strict=args.strict_khcs)
        if reason:
            row["reason"] = reason
        if row["property"] == "value" and not args.include_cell_values:
            row.pop("reference", None)
            row.pop("candidate", None)
        differences.append(row)
    with args.output.open("x", encoding="utf-8") as output:
        json.dump(differences, output, ensure_ascii=False, indent=2)
    counts = Counter(row["classification"] for row in differences)
    print(" ".join(f"{kind}={counts[kind]}" for kind in (
        "equivalent", "intentional", "los_display", "manual_value", "program_blank", "candidate_only", "review")))
    return int(bool(counts["review"] or counts["candidate_only"]))


if __name__ == "__main__":
    raise SystemExit(main())
