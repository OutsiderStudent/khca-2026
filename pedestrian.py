"""KHCM 2020 pedestrian facility calculations."""

from decimal import Decimal as D

from khcm.standards import rounded


def level(db, table, lower, upper, measurement, *, include_lower=False, include_upper=True):
    lower_operator = "<=" if include_lower else "<"
    upper_operator = ">=" if include_upper else ">"
    query = (
        f'SELECT 서비스수준 FROM "{table}" '
        f'WHERE "{lower}" {lower_operator} ? AND "{upper}" {upper_operator} ?'
    )
    levels = db.execute(query, (float(measurement), float(measurement))).fetchall()
    return levels[-1][0] if levels else ""


def analyze_pedestrian(db, inputs):
    def number(field):
        result = D(inputs["v" + field])
        if not result.is_finite() or result < 0:
            raise ValueError(f"{field} 입력값은 0 이상이어야 합니다.")
        return result

    facility = inputs["v보행자시설분석종류"]
    if facility == "보행자도로":
        width = number("보행자_보행자도로폭") - number("보행자_방해보도폭")
        if width <= 0:
            raise ValueError("유효보도폭은 양수여야 합니다.")
        flow = rounded(number("보행자_첨두15분보행자교통량") / 15 / width, 2)
        grade = level(db, "보행자시설_보행자서비스수준_표14_1", "보행교통류율_초과", "보행교통류율_이하", flow, include_lower=flow == 0)
        return {"보행자_보행자도로유효보도폭": width, "보행자_첨두보행교통류율": flow, "서비스수준": grade}

    if facility == "대기공간":
        people = number("대기공간_최대관측보행자수")
        if people <= 0:
            raise ValueError("최대관측 보행자수는 양수여야 합니다.")
        space = number("대기공간_대기공간면적") / people
        grade = level(db, "보행자시설_대기공간에서의서비스수준_표14_5", "점유공간_이상", "점유공간_미만", space, include_lower=True, include_upper=False)
        return {"대기공간_보행자점유공간": rounded(space, 2), "서비스수준": grade}

    if facility == "계단":
        width = number("계단_유효보도폭")
        if width <= 0:
            raise ValueError("계단의 유효보도폭은 양수여야 합니다.")
        flow = rounded(number("계단_첨두15분보행자교통량") / 15 / width, 2)
        is_platoon = flow >= 30
        table = "보행자시설_보행군일때의서비스수준_표14_3" if is_platoon else "보행자시설_비보행군일때의서비스수준_표14_2"
        grade = level(db, table, "보행교통류율_초과", "보행교통류율_이하", flow, include_lower=flow == 0)
        return {"계단_첨두보행교통류율": flow, "계단_보행군여부": "O" if is_platoon else "X", "서비스수준": grade}

    if facility != "신호횡단보도":
        raise ValueError(f"보행자시설 분석 유형을 확인하세요. {facility}")

    cycle = number("신호_주기")
    green = number("신호_보행자녹색시간") - number("신호_보행자손실시간")
    if cycle <= 0 or not 0 <= green <= cycle:
        raise ValueError("주기와 보행자 유효녹색시간을 확인하세요.")
    result = {"신호_보행자유효녹색시간": green}
    if inputs["v신호_분석유형"] == "평균보행자지체":
        delay = rounded((cycle - green) ** 2 / (2 * cycle), 2)
        grade = level(db, "보행자시설_신호횡단보도서비스수준_표14_6", "평균보행자지체_초과", "평균보행자지체_이하", delay)
        return result | {"신호_평균보행자지체": delay, "서비스수준": grade}

    length = number("신호_횡단보도길이")
    width = number("신호_유효횡단보도폭")
    speed = number("신호_보행자속도")
    if min(length, width, speed) <= 0:
        raise ValueError("횡단보도의 길이, 폭과 보행 속도는 양수여야 합니다.")
    entered = rounded(number("신호_첨두15분횡단보행자수_진입") * cycle / 900)
    exited = rounded(number("신호_첨두15분횡단보행자수_진출") * cycle / 900)
    crossed = rounded(exited * (cycle - green) / cycle)
    crossing_time = rounded(D("3.2") + length / speed + D(".81") * crossed / width, 2)
    available_space = rounded(length * width * (green - length / (2 * speed)), 2)
    occupied_time = rounded((entered + exited) * crossing_time, 2)
    if occupied_time <= 0:
        raise ValueError("총횡단보도점유시간은 양수여야 합니다.")
    space = rounded(available_space / occupied_time, 2)
    grade = level(db, "보행자시설_보행자서비스수준_표14_1", "점유공간_이상", "점유공간_미만", space, include_lower=True, include_upper=False)
    return result | {
        "신호_주기당진입횡단보행자수": entered,
        "신호_주기당진출횡단보행자수": exited,
        "신호_한주기동안횡단한보행자수": crossed,
        "신호_총횡단시간": crossing_time,
        "신호_총여유공간": available_space,
        "신호_총횡단보도점유시간": occupied_time,
        "신호_보행자당횡단보도점유공간": space,
        "서비스수준": grade,
    }
