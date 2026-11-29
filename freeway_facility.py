"""Freeway facility analysis from Korea Highway Capacity Manual 2013, chapter 5."""

from dataclasses import dataclass
from decimal import Decimal
from typing import Iterable

LEVELS = "ABCDEF"
ZERO = Decimal(0)


@dataclass(frozen=True)
class SegmentAssessment:
    name: str
    service_levels: tuple[str, ...]


@dataclass(frozen=True)
class FacilityAssessment:
    level: str
    bottlenecks: tuple[str, ...]
    segment_levels: tuple[tuple[str, str], ...]


def assess_facility(segments: Iterable[SegmentAssessment]) -> FacilityAssessment:
    """Combine the chapter 2–4 assessments that apply to each segment."""
    segment_levels = []
    for segment in segments:
        if not segment.name or not segment.service_levels:
            raise ValueError("각 소구간에 이름과 분석 결과가 필요합니다.")
        if any(level not in tuple(LEVELS) for level in segment.service_levels):
            raise ValueError("서비스수준은 A부터 F까지입니다.")
        level = max(segment.service_levels, key=LEVELS.index)
        segment_levels.append((segment.name, level))

    if not segment_levels:
        raise ValueError("분석할 소구간을 입력하세요.")

    worst = max((level for _, level in segment_levels), key=LEVELS.index)
    bottlenecks = tuple(name for name, level in segment_levels if level == worst)
    return FacilityAssessment(worst, bottlenecks, tuple(segment_levels))


@dataclass(frozen=True)
class TrafficPeriod:
    hours: Decimal
    arrival_rate: Decimal
    discharge_capacity: Decimal


@dataclass(frozen=True)
class QueuePeriod:
    elapsed_hours: Decimal
    arrivals: Decimal
    departures: Decimal
    vehicles_queued: Decimal
    cleared_at_hours: Decimal | None


@dataclass(frozen=True)
class QueueAssessment:
    periods: tuple[QueuePeriod, ...]
    peak_vehicles: Decimal
    peak_length_km: Decimal


def assess_queue(
    periods: Iterable[TrafficPeriod],
    queue_lanes: int,
    effective_vehicle_length_m: Decimal,
) -> QueueAssessment:
    """Track arrivals and departures for the periods in the user's scenario."""
    if queue_lanes <= 0 or not effective_vehicle_length_m.is_finite() or effective_vehicle_length_m <= 0:
        raise ValueError("대기 차로 수와 차량 유효 길이는 양수여야 합니다.")

    elapsed = queue = peak = ZERO
    results = []
    for period in periods:
        hours, arrival_rate, capacity = period.hours, period.arrival_rate, period.discharge_capacity
        if not all(x.is_finite() for x in (hours, arrival_rate, capacity)):
            raise ValueError("시간 구간의 입력값은 유한한 수여야 합니다.")
        if hours <= 0 or min(arrival_rate, capacity) < 0:
            raise ValueError("구간 시간은 양수여야 하며 수요와 통과용량은 음수일 수 없습니다.")

        arrivals = hours * arrival_rate
        departures = min(queue + arrivals, hours * capacity)
        ending_queue = queue + arrivals - departures
        cleared = None
        if queue > 0 and ending_queue == 0:
            cleared = elapsed + queue / (capacity - arrival_rate)
        elapsed += hours
        queue = ending_queue
        peak = max(queue, peak)
        results.append(QueuePeriod(elapsed, arrivals, departures, queue, cleared))

    if not results:
        raise ValueError("분석할 시간 구간을 입력하세요.")
    return QueueAssessment(tuple(results), peak, peak * effective_vehicle_length_m / queue_lanes / 1000)
