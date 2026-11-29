"""Compare implemented calculations with the values saved in original KHCM files."""

import argparse
from collections import Counter
from contextlib import closing
from decimal import Decimal as D
from pathlib import Path

from khcm.freeway_basic import analyze_basic_section
from khcm.legacy_files import FILE_TYPES, read_original_analysis
from khcm.pedestrian import analyze_pedestrian
from khcm.signal_aggregation import (
    Approach, LaneGroup, assess_intersection, lane_capacity, lane_delay, lane_saturation,
)
from khcm.standards import open_standards


def compare(actual, expected, field):
    if isinstance(actual, D):
        expected = D(expected)
    if actual != expected:
        raise ValueError(f"{field} 결과가 다릅니다. 재계산 {actual}, 원본 {expected}")


def compare_signal(db, record):
    approaches, saved_approaches = [], []
    group_count = 0
    for enabled, approach in zip(record["v접근로활성"], record["접근로결과"], strict=True):
        if not enabled:
            continue
        general_lanes, bus_lanes = [], []
        for number in range(1, 4):
            values = {
                name: D(approach[f"v{name}{number}"])
                for name in (
                    "차로군교통량", "차로군차량당평균제어지체", "차로군용량", "포화교통량",
                    "차로군녹색시간비", "차로군포화도", "차로군균일지체", "차로군연동계수",
                    "차로군증분지체", "차로군추가지체",
                )
            }
            capacity = values["차로군용량"]
            volume = values["차로군교통량"]
            delay = values["차로군차량당평균제어지체"]
            if capacity:
                compare(lane_capacity(values["포화교통량"], values["차로군녹색시간비"]), capacity, "차로군 용량")
                compare(lane_saturation(volume, capacity), values["차로군포화도"], "차로군 포화도")
                compare(
                    lane_delay(
                        values["차로군균일지체"], values["차로군연동계수"],
                        values["차로군증분지체"], values["차로군추가지체"],
                    ),
                    delay, "차로군 평균 제어지체",
                )
                group_count += 1
            general_lanes.append(LaneGroup(volume, delay))
        for number, direction in enumerate(("좌회전", "직진"), start=1):
            bus_lanes.append(LaneGroup(
                D(approach[f"v중앙버스전용{direction}보정교통량"]),
                D(approach[f"v차로군버스당평균제어지체{number}"]),
            ))
        approaches.append(Approach(tuple(general_lanes), tuple(bus_lanes)))
        saved_approaches.append(approach)

    result, approach_results = assess_intersection(db, approaches)
    compare(result.volume, record["v교차로교통량"], "교차로 교통량")
    compare(result.delay, record["v교차로평균제어지체"], "교차로 평균 제어지체")
    compare(result.service_level, record["v교차로서비스수준"], "교차로 서비스수준")
    for actual, expected in zip(approach_results, saved_approaches, strict=True):
        compare(actual.volume, expected["v접근로교통량"], "접근로 교통량")
        compare(actual.delay, expected["v접근로평균제어지체"], "접근로 평균 제어지체")
    return group_count


def verify(examples, db_path):
    read_count, calculated, checked, signal_groups = Counter(), Counter(), Counter(), 0
    with closing(open_standards(db_path)) as db:
        for path in sorted(examples.rglob("*")):
            module = FILE_TYPES.get(path.suffix.lower())
            if not path.is_file() or not module:
                continue
            record = read_original_analysis(path)
            read_count[module] += 1
            if path.suffix.lower() == ".nks":
                signal_groups += compare_signal(db, record)
                calculated[module] += 1
                checked[module] += 1
            else:
                analyzer = {
                    ".nkf": analyze_basic_section,
                    ".nkp": analyze_pedestrian,
                }.get(path.suffix.lower())
                if analyzer is None:
                    continue
                actual = analyzer(db, record)
                calculated[module] += 1
                if record["v서비스수준"]:
                    for field, result in actual.items():
                        compare(result, record["v" + field], field)
                    checked[module] += 1

    if not read_count:
        raise ValueError("검증에 사용할 원본 예제 파일을 찾을 수 없습니다.")
    for module in sorted(read_count):
        print(f"{module} | 읽기 {read_count[module]} | 계산 {calculated[module]} | 저장값 비교 {checked[module]}")
    print(f"신호교차로 일반 차로군 비교 {signal_groups}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("examples", type=Path)
    parser.add_argument("standards", type=Path)
    arguments = parser.parse_args()
    verify(arguments.examples, arguments.standards)


if __name__ == "__main__":
    main()
