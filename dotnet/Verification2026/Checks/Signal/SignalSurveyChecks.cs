using Khcm.Edition2026;

internal static class SignalSurveyChecks
{
    public static void Verify()
    {
        var fixtures = Path.Combine(AppContext.BaseDirectory, "Fixtures");
        var folder = Directory.CreateTempSubdirectory("khcm26-signal-survey-");
        try
        {
            var native = Path.Combine(folder.FullName, "survey.khcm26");
            var source = Path.Combine(folder.FullName, "incoming.khcs");
            var official = Path.Combine(folder.FullName, "outgoing.khcs");
            var cardinal = Path.Combine(fixtures, "Cardinal", "four-separate.khcs");
            var five = Path.Combine(fixtures, "FiveLeg", "beta-saved.khcs");
            var six = Path.Combine(fixtures, "FiveLeg", "six.khcs");
            foreach (var (file, start, end, expectedHour) in new (string, string?, string?, int)[]
            {
                (cardinal, "07:20", "08:10", 7), (cardinal, "23:45", "00:15", 23),
                (cardinal, "", "", 0), (cardinal, "07:00", "", 7),
                (cardinal, "07:20:30", "08:10:05", 7), (cardinal, null, null, 0),
                (five, "06:40", "07:35", 6), (six, "23:50", "00:10", 23),
            })
            {
                var lines = File.ReadLines(file).Where(line =>
                    !line.StartsWith("SurveyTimeFrom|") && !line.StartsWith("SurveyTimeTo|")).ToList();
                var intersection = lines.IndexOf("[Intersection]") + 1;
                if (start is not null) lines.Insert(intersection, "SurveyTimeFrom|" + start);
                if (end is not null) lines.Insert(intersection, "SurveyTimeTo|" + end);
                File.WriteAllLines(source, lines);
                var input = SignalFiles.Read(source);
                var expected = start is null && end is null ? null : new SignalSurveyWindow(start ?? "", end ?? "");
                Check(input.SurveyWindow == expected && input.Hour == expectedHour, "KHCS 가져오기");
                var edited = input with { Hour = 19 };
                SignalFiles.Write(native, edited);
                var reopened = SignalFiles.Read(native);
                Check(reopened.SurveyWindow == expected && reopened.Hour == 19, "자체 프로젝트 조사시간과 분석시간대 보존");
                SignalFiles.WriteOfficial(official, reopened);
                var exchanged = SignalFiles.Read(official);
                Check(exchanged.SurveyWindow == (expected ?? new("19:00", "20:00")), "KHCS 내보내기와 재열기");
                var before = SignalAnalysis.Calculate(input);
                var after = SignalAnalysis.Calculate(exchanged);
                Check(before.Los == after.Los && Math.Abs(before.Delay!.Value - after.Delay!.Value) < 1e-8,
                    "조사시간 저장·재열기 이후 계산 결과");
            }

            var current = Path.Combine(folder.FullName, "survey" + HighwayFiles.ProjectExtension);
            var whole = SignalFiles.Read(cardinal) with { Hour = 9, SurveyWindow = null };
            SignalFiles.Write(native, whole);
            Check(!File.ReadAllText(native).Contains("hourMinute", StringComparison.OrdinalIgnoreCase) &&
                SignalFiles.Read(native).HourMinute == 0, "정시 자체 프로젝트의 이전 저장 형식");
            SignalFiles.Write(current, whole with { HourMinute = 15 });
            var partial = SignalFiles.Read(current);
            Check(partial.Hour == 9 && partial.HourMinute == 15, "비정시 자체 프로젝트 왕복");
            SignalFiles.WriteOfficial(official, partial);
            var exchange = SignalFiles.Read(official);
            Check(exchange.Hour == 9 && exchange.HourMinute == 0 &&
                exchange.SurveyWindow == new SignalSurveyWindow("09:00", "10:00"), "비정시 KHCS 내보내기");
        }
        finally { folder.Delete(true); }
        Console.WriteLine("제8장 4·5·6지 KHCS 조사 시작·종료 및 자체 분석시간대 회귀");
    }

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException($"제8장 조사시간 {label}");
    }
}
