"""Capacity, delay, and LOS computations downstream of signal lane-group modeling."""

from dataclasses import dataclass
from decimal import Decimal as D, ROUND_CEILING, ROUND_HALF_UP

from khcm.standards import rounded


@dataclass(frozen=True)
class LaneGroup:
    volume: D
    delay: D


@dataclass(frozen=True)
class Approach:
    general_lanes: tuple[LaneGroup, ...]
    bus_lanes: tuple[LaneGroup, ...] = ()


@dataclass(frozen=True)
class SignalResult:
    volume: D
    delay: D
    service_level: str


def service_level(db, delay):
    row = db.execute(
        """
        SELECT 서비스수준 FROM 신호교차로_서비스수준_표8_2
        WHERE 차량당제어지체_초과 < ? AND 차량당제어지체_이하 >= ?
        """,
        (float(delay), float(delay)),
    ).fetchall()
    return row[-1][0] if row else ""


def lane_capacity(saturation_flow, effective_green_ratio):
    return (saturation_flow * effective_green_ratio).to_integral_value(rounding=ROUND_CEILING)


def lane_saturation(volume, capacity):
    return (volume / capacity).quantize(D(".01"), rounding=ROUND_HALF_UP)


def lane_delay(uniform_delay, progression_factor, incremental_delay, additional_delay):
    return rounded(uniform_delay * progression_factor + incremental_delay + additional_delay, 1)


def assess_approach(db, approach):
    total_general = sum((lane.volume for lane in approach.general_lanes), D(0))
    all_lanes = approach.general_lanes + approach.bus_lanes
    total = sum((lane.volume for lane in all_lanes), D(0))
    delay = sum((lane.volume * lane.delay for lane in all_lanes), D(0))
    delay = rounded(delay / total, 1) if total else D(0)
    return SignalResult(total_general, delay, service_level(db, delay))


def assess_intersection(db, approaches):
    results = tuple(assess_approach(db, approach) for approach in approaches)
    total = sum((result.volume for result in results), D(0))
    delay = sum((result.volume * result.delay for result in results), D(0))
    delay = rounded(delay / total, 2) if total else D(0)
    return SignalResult(total, delay, service_level(db, delay)), results
