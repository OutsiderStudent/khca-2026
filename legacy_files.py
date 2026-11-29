"""Read original analysis inputs and stored results as data records."""

from pathlib import Path

import nrbf

FILE_TYPES = {
    ".nk2": "이차로도로",
    ".nka": "도시및교외간선도로",
    ".nkb": "자전거도로",
    ".nkc": "연결로_일반도로접속부",
    ".nkf": "고속도로기본구간",
    ".nkm": "다차로도로",
    ".nkp": "보행자시설",
    ".nkr": "고속도로연결로접속부",
    ".nks": "신호교차로",
    ".nkt": "대중교통",
    ".nku": "비신호교차로",
    ".nkw": "고속도로엇갈림구간",
    ".raa": "회전교차로",
}


def read_original_analysis(path: Path):
    module = FILE_TYPES.get(path.suffix.lower())
    if module is None:
        raise ValueError(f"지원하는 KHCM 분석 파일 확장자를 확인하세요. {path.suffix}")
    with path.open("rb") as stream:
        record = nrbf.load(stream)
    record_type = record.get("__class__", "") if isinstance(record, dict) else ""
    if not record_type.startswith(f"KHCM2019.{module}."):
        raise ValueError(f"파일의 실제 분석 유형이 확장자와 일치하지 않습니다. {path.name}")
    return record
