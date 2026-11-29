"""Independent KHCM 2020 basic freeway section calculations."""

from decimal import Decimal as D

from khcm.standards import lookup, rounded, value

BASE_CAPACITY = {"80 kph": 2000, "100 kph": 2200, "120 kph": 2300}
WORK_ZONE_BASE_CAPACITY = {"80 kph": 1650, "100 kph": 1700, "120 kph": 1750}
VEHICLE_TYPES = ("소형", "중형", "대형")


def lateral_clearance_factor(db, inputs, lane_count):
    clearances = [
        float(inputs[f"v{side}측방여유폭"])
        for side in ("중앙분리대", "길어깨")
        if inputs[f"v{side}사용여부"]
    ]
    if not clearances:
        raise ValueError("측방 장애물 조건을 확인하세요.")
    width = float(inputs["v평균차로폭"])
    factors = [
        value(
            db,
            """
            SELECT 보정계수 FROM 고속도로기본구간_차로폭및측방여유폭보정계수_표2_2
            WHERE 장애물 = ? AND 차로수_초과 < ? AND 차로수_이하 >= ?
              AND 차로폭_이상 <= ? AND 차로폭_미만 > ?
              AND 측방여유폭_이상 <= ? AND 측방여유폭_미만 > ?
            """,
            len(clearances), lane_count, lane_count, width, width, clearance, clearance,
        )
        for clearance in clearances
    ]
    return rounded(sum(factors) / len(factors), 2)


def heavy_vehicle_factor(db, inputs):
    terrain = inputs["v지형선택"]
    shares = [D(inputs[f"v{kind}비율"]) for kind in VEHICLE_TYPES]
    if terrain in ("특정경사", "복합경사"):
        slope = float(inputs["v종단경사"])
        length = float(inputs["v경사길이"])
        total_share = float(sum(shares))
        equivalent = value(
            db,
            """
            SELECT 승용차환산계수 FROM 고속도로기본구간_특정경사구간의승용차환산계수_표2_4
            WHERE 경사_이상 <= ? AND 경사_미만 > ? AND 경사길이_이상 <= ? AND 경사길이_미만 > ?
              AND 중차량구성비율_이상 <= ? AND 중차량구성비율_미만 > ?
            """,
            slope, slope, length, length, total_share, total_share,
        )
        equivalents = [equivalent] * len(VEHICLE_TYPES)
    else:
        equivalents = [
            value(
                db,
                """
                SELECT 승용차환산계수 FROM 고속도로기본구간_중차량의승용차환산계수_표2_3
                WHERE 지형구분 = ? AND 차종구분 = ?
                """,
                terrain, kind,
            )
            for kind in VEHICLE_TYPES
        ]
    adjustment = sum(share / 100 * (equivalent - 1) for share, equivalent in zip(shares, equivalents))
    return rounded(1 / (1 + adjustment), 2)


def density_and_level(db, speed, ratio):
    if ratio == 0:
        return D(0), "A"
    ratio_low, ratio_high, density_low, density_high = (
        D(str(item)) for item in lookup(
            db,
            """
            SELECT 교통량대용량비_초과, 교통량대용량비_이하, 밀도_초과, 밀도_이하
            FROM 고속도로기본구간_서비스수준_표2_1
            WHERE 설계속도 = ? AND 교통량대용량비_초과 < ? AND 교통량대용량비_이하 >= ?
            """,
            speed, float(ratio), float(ratio),
        )
    )
    density = rounded(
        density_high - (density_high - density_low) * (ratio_high - ratio) / (ratio_high - ratio_low),
        2,
    )
    grade, = lookup(
        db,
        """
        SELECT 서비스수준 FROM 고속도로기본구간_서비스수준_표2_1
        WHERE 밀도_초과 < ? AND 밀도_이하 >= ?
        """,
        float(density), float(density),
    )
    return density, grade


def analyze_basic_section(db, inputs):
    """Compute one highway direction from stored KHCM input fields."""
    speed = inputs["v설계속도"]
    if speed not in BASE_CAPACITY:
        raise ValueError("설계속도는 80, 100, 120 km/h 중 하나여야 합니다.")

    traffic = D(inputs["v교통량vph"])
    phf = D(inputs["vPHF"])
    if not traffic.is_finite() or not phf.is_finite() or not 0 < phf <= 1 or traffic < 0:
        raise ValueError("교통량과 첨두시간계수(PHF)를 확인하세요.")

    lane_count = int(inputs["v일방향본선차로수"].removesuffix("차로"))
    occupied = inputs["v도로점용공사차로수"]
    open_lanes = lane_count - (0 if occupied == "공사점용없음" else int(occupied.removesuffix("차로")))
    if open_lanes <= 0:
        raise ValueError("통행 가능한 차로를 확인하세요.")

    clearance = lateral_clearance_factor(db, inputs, lane_count)
    heavy = heavy_vehicle_factor(db, inputs)
    weather = value(
        db,
        """
        SELECT 보정계수 FROM 고속도로기본구간_기상악화의용량산정보정계수_표2_11_1
        WHERE 설계속도 = ? AND 기상악화상황 = ?
        """,
        speed, inputs["v강우강설"],
    )
    night = value(
        db,
        """
        SELECT 보정계수 FROM 고속도로기본구간_야간상황의용량산정보정계수_표2_11_2
        WHERE 설계속도 = ? AND 주야구분 = ?
        """,
        speed, "야간" if inputs["v주간야간"] else "주간",
    )
    base = (WORK_ZONE_BASE_CAPACITY if inputs["v공사유무"] else BASE_CAPACITY)[speed]
    capacity = rounded(base * open_lanes * clearance * heavy * weather * night)
    if capacity <= 0:
        raise ValueError("가용 용량이 0 이하입니다.")
    peak = rounded(traffic / phf)
    ratio = rounded(peak / capacity, 2)
    density, grade = density_and_level(db, speed, ratio)
    return {
        "중차량보정계수": heavy,
        "차로폭및측방여유폭보정계수": clearance,
        "기상악화시보정계수": weather,
        "야간상황시보정계수": night,
        "첨두시간환산교통량": peak,
        "기본용량": D(base),
        "용량": capacity,
        "교통량대용량비": ratio,
        "밀도": density,
        "서비스수준": grade,
    }
