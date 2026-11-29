"""Read calculation standards without changing the installed KHCM database."""

import sqlite3
from decimal import Decimal as D
from pathlib import Path


def open_standards(path: Path):
    connection = sqlite3.connect(path.resolve().as_uri() + "?mode=ro", uri=True)
    connection.execute("PRAGMA trusted_schema=OFF")
    return connection


def lookup(db, statement, *parameters):
    rows = set(db.execute(statement, parameters).fetchall())
    if len(rows) != 1:
        raise ValueError(f"기준표에서 단일 판정 결과를 찾을 수 없습니다. 입력값 {parameters}")
    return rows.pop()


def value(db, statement, *parameters):
    return D(str(lookup(db, statement, *parameters)[0]))


def rounded(number, places=0):
    return number.quantize(D(1).scaleb(-places))
