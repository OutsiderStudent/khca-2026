import unittest
from decimal import Decimal as D

from khcm.freeway_facility import SegmentAssessment, TrafficPeriod, assess_facility, assess_queue


class ChapterFiveTests(unittest.TestCase):
    def test_figure_5_7_facility_level(self):
        result = assess_facility(
            SegmentAssessment(str(index), (level,))
            for index, level in enumerate("BCCECCB", start=1)
        )
        self.assertEqual(result.level, "E")
        self.assertEqual(result.bottlenecks, ("4",))

    def test_worst_applicable_method_and_tied_bottlenecks(self):
        result = assess_facility([
            SegmentAssessment("합류", ("A", "D")),
            SegmentAssessment("엇갈림", ("C", "D")),
        ])
        self.assertEqual(result.bottlenecks, ("합류", "엇갈림"))

    def test_figure_5_8_traffic_queue(self):
        result = assess_queue([
            TrafficPeriod(D(".25"), D(5500), D(3000)),
            TrafficPeriod(D(".75"), D(5500), D(4500)),
            TrafficPeriod(D(1), D(4500), D(4500)),
            TrafficPeriod(D(1), D(3000), D(4500)),
        ], queue_lanes=3, effective_vehicle_length_m=D(10))
        self.assertEqual(
            [period.vehicles_queued for period in result.periods],
            [D(625), D(1375), D(1375), D(0)],
        )
        self.assertEqual(result.peak_length_km.quantize(D(".001")), D("4.583"))
        self.assertEqual(result.periods[-1].cleared_at_hours.quantize(D(".01")), D("2.92"))
        self.assertEqual(result.periods[-1].departures, D(4375))
