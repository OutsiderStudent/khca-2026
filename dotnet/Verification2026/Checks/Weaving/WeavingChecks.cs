using System.Globalization;
using Khcm.Edition2026;

internal static class WeavingChecks
{
    public static void Run(string folder)
    {
        VerifyTables(folder);
        VerifyBeta(folder);
        VerifyBoundaries(folder);
        VerifyRampSpeed(Path.Combine(folder, "RampSpeed"));
        VerifyMainSpeed(Path.Combine(folder, "MainSpeed"));
        VerifyDesignSelection(Path.Combine(folder, "DesignSelection"));
        VerifyDesignRange(Path.Combine(folder, "DesignRange"));
        VerifyMainlineDemand(Path.Combine(folder, "MainlineDemand"));
        VerifyFileScalars(Path.Combine(folder, "FileScalars"));
        VerifyTrafficPrecision(Path.Combine(folder, "TrafficPrecision"));
        VerifyOutsideManualPhf(Path.Combine(folder, "OutsideManualPhf"));
        VerifyRampGeometry(Path.Combine(folder, "RampGeometry"));
        VerifyRampLosBoundaries(Path.Combine(folder, "RampLos"));
    }

    private static void VerifyTrafficPrecision(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 12, "엇갈림구간 경사·PHF 입력 경계 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-weaving-precision-");
        try
        {
            var project = Path.Combine(work.FullName, "precision.khcm26");
            var exchange = Path.Combine(work.FullName, "precision.khcs");
            foreach (var sample in cases)
            {
                var file = sample.Key + ".khcs";
                var input = WeavingFiles.Read(Path.Combine(folder, "input", file));
                var betaSaved = WeavingFiles.Read(Path.Combine(folder, "beta", file));
                WeavingFiles.Write(project, input);
                WeavingFiles.WriteOfficial(exchange, WeavingFiles.Read(project));
                var exported = WeavingFiles.Read(exchange);
                Check(exported == input && betaSaved == input, sample.Key + " 경사·교통량·PHF 저장·재열기");
                foreach (var (stage, source) in new[] { ("open", exported), ("reopen", betaSaved) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = WeavingAnalysis.Calculate(source);
                    if (source.IsRampRamp)
                    {
                        var beta = result.RampBeta ?? throw new InvalidDataException(sample.Key + " 연결로 베타 비교 없음");
                        Metric(beta.PeakVolume, "V");
                        Metric(beta.RampOneFlow, "R1_p");
                        Metric(beta.RampTwoFlow, "R2_p");
                        Metric(beta.HeavyVehicleFactor, "Fhv");
                        Metric(beta.Evaluated.Density ?? 0, "Density");
                        Check(beta.Evaluated.Los == expected["LOSText"] && beta.CapacityOk == bool.Parse(expected["LimitVwOk"]),
                            sample.Key + " 연결로 서비스수준과 용량");
                    }
                    else
                    {
                        var demand = result.BetaDemand ?? throw new InvalidDataException(sample.Key + " 본선 베타 비교 없음");
                        var evaluated = (source.IsDesign ? result.BetaDesign?.EvaluatedAt : result.BetaOperation)!;
                        Metric(demand.PeakVolume, "V");
                        Metric(demand.WeavingVolume, "Vw");
                        Metric(demand.Ratio, "VR");
                        Metric(demand.HeavyVehicleFactor, "Fhv");
                        Metric(evaluated.Length, "AnalyzedLength");
                        Metric(evaluated.Density!.Value, "Density");
                        Metric(evaluated.Speed!.Value, "SpaceMeanSpeed");
                        Check(evaluated.Los == expected["LOSText"], sample.Key + " 본선 서비스수준");
                        if (result.BetaDesign is { } design)
                        {
                            Metric(design.MinimumLength ?? 0, "OptimalLength");
                            Metric(design.TrialsEvaluated, "Trials.Count");
                            Metric(evaluated.Capacity!.Value, "Capacity");
                        }
                    }

                    void Metric(double actual, string key)
                    {
                        var reference = Number(expected[key]);
                        Check(Math.Abs(actual - reference) <= Math.Max(1e-9, Math.Abs(reference) * 1e-12),
                            $"{sample.Key} {stage} {key}: {actual:R} / {reference:R}");
                    }
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제4장 경사·PHF·구성비 정밀도 베타 비교와 파일 교환 {cases.Count}건");
    }

    private static void VerifyOutsideManualPhf(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 9, "편람 범위 밖 PHF 베타 대조 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-weaving-extended-phf-");
        try
        {
            var project = Path.Combine(work.FullName, "weaving.khcm26");
            var exchange = Path.Combine(work.FullName, "weaving.khcs");
            foreach (var sample in cases)
            {
                var file = sample.Key + ".khcs";
                var input = WeavingFiles.Read(Path.Combine(folder, "input", file));
                var betaSaved = WeavingFiles.Read(Path.Combine(folder, "beta", file));
                WeavingFiles.Write(project, input);
                WeavingFiles.WriteOfficial(exchange, WeavingFiles.Read(project));
                var exported = WeavingFiles.Read(exchange);
                Check(exported == input && betaSaved == input, sample.Key + " PHF 자체·교환 파일 보존");
                Check(input.Phf == (sample.Key == "phf-negative" ? .9m : sample.Key.StartsWith("phf-zero", StringComparison.Ordinal) ? 0 : 1.01m),
                    sample.Key + " 베타에서 적용되는 PHF");
                if (!input.HasManualPhf)
                {
                    try
                    {
                        WeavingAnalysis.Calculate(input);
                        throw new InvalidOperationException("편람 적용 범위 밖 PHF를 편람 결과로 계산");
                    }
                    catch (InvalidDataException error) when (error.Message.Contains("첨두시간계수", StringComparison.Ordinal)) { }
                }
                foreach (var (stage, value) in new[] { ("open", exported), ("reopen", betaSaved) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = value.HasManualPhf ? WeavingAnalysis.Calculate(value) : WeavingAnalysis.CalculateOutsideManualPhf(value);
                    Check(result.IsBetaOnly == !value.HasManualPhf, sample.Key + " 베타 전용 결과 표시");
                    var ramp = result.RampBeta;
                    var demand = result.BetaDemand;
                    var trial = ramp?.Evaluated ?? result.BetaDesign?.EvaluatedAt ?? result.BetaOperation!;
                    Near(ramp?.PeakVolume ?? demand!.PeakVolume, Number(expected["V"]), sample.Key + " 첨두 교통량");
                    Near(ramp?.HeavyVehicleFactor ?? demand!.HeavyVehicleFactor, Number(expected["Fhv"]), sample.Key + " 중차량 보정");
                    Near(trial.Density ?? 0, Number(expected["Density"]), sample.Key + " 밀도");
                    Near(trial.Speed ?? 0, Number(expected["SpaceMeanSpeed"]), sample.Key + " 평균속도");
                    Near(trial.Capacity ?? 0, Number(expected["Capacity"]), sample.Key + " 용량");
                    Near(trial.Length, Number(expected["AnalyzedLength"]), sample.Key + " 평가 길이");
                    Check(trial.Los == expected["LOSText"] && trial.Density.HasValue == bool.Parse(expected["DensityAvailable"]),
                        sample.Key + " 서비스수준과 밀도 표시 여부");
                    if (ramp is not null)
                    {
                        Near(ramp.RampOneFlow, Number(expected["R1_p"]), sample.Key + " 연결로1 교통량");
                        Near(ramp.RampTwoFlow, Number(expected["R2_p"]), sample.Key + " 연결로2 교통량");
                        Check(ramp.CapacityOk == bool.Parse(expected["LimitVwOk"]), sample.Key + " 연결로 용량 충족 여부");
                    }
                    else
                    {
                        Near(demand!.WeavingVolume, Number(expected["Vw"]), sample.Key + " 엇갈림 교통량");
                        Near(demand.Ratio, Number(expected["VR"]), sample.Key + " 엇갈림 교통량비");
                        Near(trial.WeavingSpeed, Number(expected["SpeedW"]), sample.Key + " 엇갈림 속도");
                        Near(trial.NonweavingSpeed, Number(expected["SpeedNW"]), sample.Key + " 비엇갈림 속도");
                        Near(result.BetaDesign?.MinimumLength ?? 0, Number(expected["OptimalLength"]), sample.Key + " 베타 선정 길이");
                        Near(result.BetaDesign?.TrialsEvaluated ?? 0, Number(expected["Trials.Count"]), sample.Key + " 설계 검토 횟수");
                    }
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제4장 PHF 0·1 초과·음수 파일 표기 베타 비교와 재열기 {cases.Count}건");
    }

    private static void VerifyRampLosBoundaries(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 36, "연결로–연결로 서비스수준 경계 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-ramp-los-");
        try
        {
            var project = Path.Combine(work.FullName, "ramp.khcm26");
            var exchange = Path.Combine(work.FullName, "ramp.khcs");
            var corridor = Path.Combine(work.FullName, "corridor.khcm26");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var file = name + ".khcs";
                var input = WeavingFiles.Read(Path.Combine(folder, "input", file));
                var reopened = WeavingFiles.Read(Path.Combine(folder, "beta", file));
                WeavingFiles.Write(project, input);
                var saved = WeavingFiles.Read(project);
                WeavingFiles.WriteOfficial(exchange, saved);
                Check(input == saved && input == reopened && input == WeavingFiles.Read(exchange), name + " 파일 왕복");

                var parts = name.Split('-');
                var limitLosIndex = parts[0] == "mix" ? (parts[1] == "flow" ? 1 : 3) : int.Parse(parts[1], CultureInfo.InvariantCulture) - 1;
                var expectedManualLos = "ABCDEF"[limitLosIndex + (parts[2] == "2" ? 1 : 0)].ToString();
                var overManual = limitLosIndex == 4 && parts[2] == "2";
                foreach (var sourceFile in new[] { project, exchange })
                {
                    var segment = CorridorFiles.ImportSegment(sourceFile);
                    var recalculated = segment with { IndependentDensity = null, IndependentLos = null };
                    var model = new CorridorInput { Segments = [segment, recalculated] };
                    CorridorFiles.Write(corridor, model);
                    var loaded = CorridorFiles.Read(corridor);
                    Check(loaded.Segments.SequenceEqual(model.Segments), name + " 제5장 저장·재열기");
                    var expectedRamp = WeavingAnalysis.Calculate(saved);
                    foreach (var row in CorridorAnalysis.Calculate(loaded).Rows)
                    {
                        Near(row.Demand, expectedRamp.PeakVolume, name + " 제5장 두 연결로 수요 합");
                        Check(row.Los == expectedManualLos, name + " 제5장 서비스수준 경계 재계산");
                        if (expectedRamp.Selected.Density is double density)
                            Near(row.Density, density, name + " 제5장 밀도 재계산");
                        else
                            Check(row.Density is null, name + " 제5장 밀도 공란");
                    }
                }
                foreach (var (stage, source) in new[] { ("open", saved), ("reopen", reopened) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = WeavingAnalysis.Calculate(source);
                    var beta = result.RampBeta ?? throw new InvalidDataException(name + " 베타 비교 없음");
                    double Metric(string key) => Number(expected[key]);
                    Near(beta.PeakVolume, Metric("V"), name + " 베타 첨두교통량");
                    Near(beta.RampOneFlow, Metric("R1_p"), name + " 베타 연결로 1 교통량");
                    Near(beta.RampTwoFlow, Metric("R2_p"), name + " 베타 연결로 2 교통량");
                    Near(beta.Evaluated.Density ?? 0, Metric("Density"), name + " 베타 밀도");
                    Check(beta.Evaluated.Los == expected["LOSText"] && beta.CapacityOk == bool.Parse(expected["LimitVwOk"]) &&
                        beta.Evaluated.Density.HasValue == bool.Parse(expected["DensityAvailable"]), name + " 베타 경계 판정");
                    Check(result.Selected.Los == expectedManualLos && result.RampCapacityOk == !overManual &&
                        result.Selected.Density.HasValue == (source.ObservedSpeed.HasValue && !overManual),
                        name + " 편람 표 4-7 경계 이하 판정");
                    if (parts[0] != "mix" && parts[2] == "1")
                        Check(beta.Evaluated.Los == "BCDEF"[limitLosIndex].ToString(), name + " 베타 부동소수점 바로 위 판정");
                }
            }
            WeavingFiles.Write(project, new() { Facility = WeavingFacility.RampRamp, Phf = 1, RampOne = 1000, ObservedSpeed = 1 });
            var slow = CorridorFiles.ImportSegment(project);
            CorridorFiles.Write(corridor, new() { Segments = [slow] });
            var slowRow = CorridorAnalysis.Calculate(CorridorFiles.Read(corridor)).Rows[0];
            Check(slowRow.Los == "F" && slowRow.Density == 500, "제5장 저속 실측 밀도 재계산");
        }
        finally { work.Delete(true); }

        var flat = new WeavingInput { Facility = WeavingFacility.RampRamp, Phf = .55m, Middle = 20 };
        Check(WeavingAnalysis.Calculate(flat with { RampOne = 750 }).Selected.Los == "B" &&
            WeavingAnalysis.Calculate(flat with { RampOne = 750.00000000001m }).Selected.Los == "C", "중차량 보정 교통량 미세 초과");
        Check(WeavingAnalysis.Calculate(flat with { RampOne = 1000, ObservedSpeed = 40 }).Selected.Los == "D" &&
            WeavingAnalysis.Calculate(flat with { RampOne = 1000.00000000001m, ObservedSpeed = 40 }).Selected.Los == "E",
            "중차량 보정 밀도 미세 초과");
        Check(WeavingAnalysis.Calculate(flat with { RampOne = 1500, ObservedSpeed = 40 }).RampCapacityOk == true &&
            WeavingAnalysis.Calculate(flat with { RampOne = 1500.00000000001m, ObservedSpeed = 40 }).RampCapacityOk == false,
            "중차량 보정 용량 미세 초과");
        Console.WriteLine($"제4장 연결로–연결로 표 4-7 {cases.Count}건 · 교통량·밀도·용량 경계와 베타 판정 대조");
        Console.WriteLine($"제5장 연결로 엇갈림구간 가져오기 {cases.Count * 2}건 · 참조값 유무, 저장·재열기와 재계산");
    }

    private static void VerifyRampGeometry(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 23, "연결로–연결로 차로와 속도 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-ramp-geometry-");
        try
        {
            var project = Path.Combine(work.FullName, "ramp.khcm26");
            var exchange = Path.Combine(work.FullName, "ramp.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var file = name + ".khcs";
                var input = WeavingFiles.Read(Path.Combine(folder, "input", file));
                var betaFile = Path.Combine(folder, "beta", file);
                var reopened = WeavingFiles.Read(betaFile);
                WeavingFiles.Write(project, input);
                var saved = WeavingFiles.Read(project);
                WeavingFiles.WriteOfficial(exchange, saved);
                Check(input == saved && input == reopened && input == WeavingFiles.Read(exchange),
                    name + " 차로·관측속도 자체 및 베타 교환");
                Check(File.ReadLines(exchange).Where(line => line.StartsWith("ObsSpeed", StringComparison.Ordinal))
                    .SequenceEqual(File.ReadLines(betaFile).Where(line => line.StartsWith("ObsSpeed", StringComparison.Ordinal))),
                    name + " 속도 공란·0·사용 여부 보존");
                if (name is "lane-11-blank" or "lane-11-zero")
                {
                    var segment = CorridorFiles.ImportSegment(exchange);
                    Check(segment.ObservedSpeed is null && segment.IndependentDensity is null, name + " 종합분석 관측속도 미입력 연계");
                }
                foreach (var (stage, source) in new[] { ("open", saved), ("reopen", reopened) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    double Metric(string key) => Number(expected[key]);
                    var result = source.HasManualRampGeometry ? WeavingAnalysis.Calculate(source) : WeavingAnalysis.CalculateRampBeta(source);
                    var beta = result.RampBeta ?? throw new InvalidDataException(name + " 베타 비교 없음");
                    Near(beta.RampOneFlow, Metric("R1_p"), name + " 연결로 1 보정교통량");
                    Near(beta.RampTwoFlow, Metric("R2_p"), name + " 연결로 2 보정교통량");
                    Near(beta.PeakVolume, Metric("V"), name + " 총교통량");
                    Near(beta.HeavyVehicleFactor, Metric("Fhv"), name + " 중차량 보정");
                    Near(beta.Evaluated.Capacity, Metric("Capacity"), name + " 용량");
                    Near(beta.PeakVolume / beta.Evaluated.Capacity, Metric("VcRatio"), name + " 교통량 대 용량비");
                    Near(result.Input.Lanes, Metric("TotalLanes"), name + " 적용 차로 수");
                    Near(beta.Evaluated.Speed ?? 0, Metric("SpaceMeanSpeed"), name + " 적용 속도");
                    Near(beta.Evaluated.Density ?? 0, Metric("Density"), name + " 밀도");
                    Check(beta.Evaluated.Density.HasValue == bool.Parse(expected["DensityAvailable"]) &&
                        beta.CapacityOk == bool.Parse(expected["LimitVwOk"]) &&
                        beta.Evaluated.Los == expected["LOSText"], name + " 밀도 유효성과 서비스수준");
                    Check(result.RampBetaOnly == !source.HasManualRampGeometry, name + " 편람 적용 범위 표시");
                    if (source.HasManualRampGeometry && source.RampSpeedBlank)
                        Check(result.Selected.Density is null && beta.Evaluated.Speed == 55, name + " 편람 공란 및 베타 기본 속도");
                }
                if (!input.HasManualRampGeometry)
                {
                    try
                    {
                        WeavingAnalysis.Calculate(input);
                        throw new InvalidOperationException(name + " 편람 적용 범위 밖의 기본 분석 허용");
                    }
                    catch (InvalidDataException) { }
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제4장 연결로–연결로 {cases.Count}건 · 차로 구성, 관측속도 공란·0, 용량 경계 및 경사지 대조");
    }

    private static void VerifyFileScalars(string folder)
    {
        var expected = File.ReadLines(Path.Combine(folder, "exported-beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var files = Directory.GetFiles(Path.Combine(folder, "input"), "*.khcs");
        Check(files.Length == 13 && expected.Count == 11, "엇갈림구간 KHCS 숫자 표기 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-weaving-scalars-");
        try
        {
            var project = Path.Combine(work.FullName, "project.khcm26");
            var exchange = Path.Combine(work.FullName, "project.khcs");
            WeavingFiles.WriteOfficial(exchange, WeavingExamples.Load(1));
            foreach (var file in files)
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var input = WeavingFiles.Read(file);
                var rawBeta = WeavingFiles.Read(Path.Combine(folder, "raw-beta", Path.GetFileName(file)));
                WeavingFiles.Write(project, input);
                var saved = WeavingFiles.Read(project);
                Check(input == saved, name + " 자체 파일 원래 수치 보존");
                if (name is "05-fraction-length" or "06-fraction-grade-length")
                {
                    Check(input.Length != rawBeta.Length || input.GradeLength != rawBeta.GradeLength, name + " 베타 길이 유실");
                    var previous = File.ReadAllBytes(exchange);
                    try
                    {
                        WeavingFiles.WriteOfficial(exchange, saved);
                        throw new InvalidOperationException(name + " 베타에서 유실되는 소수 길이 내보내기");
                    }
                    catch (InvalidDataException)
                    {
                        Check(previous.SequenceEqual(File.ReadAllBytes(exchange)), name + " 기존 교환 파일 보존");
                    }
                    continue;
                }
                if (name is "02-scaled-movements" or "03-scaled-length" or "04-scaled-range")
                    Check(rawBeta != input, name + " 0 소수부가 있는 정수 필드의 베타 원본 입력 유실");
                else
                    Check(rawBeta == input, name + " 베타 선택값 복원");

                WeavingFiles.WriteOfficial(exchange, saved);
                var reopened = WeavingFiles.Read(Path.Combine(folder, "exported-beta", Path.GetFileName(file)));
                Check(WeavingFiles.Read(exchange) == input && reopened == input, name + " 내보내기 및 베타 재저장 입력 일치");
                var integerFields = new[] { "WeavingLength", "GradeLength", "MinLength", "MaxLength", "DesignStep",
                    "VMT", "VMI", "VMO", "VRT", "VR1", "VR2" };
                foreach (var line in File.ReadLines(exchange).Skip(1))
                {
                    var parts = line.Split('=', 2);
                    if (integerFields.Contains(parts[0]))
                        Check(decimal.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out _),
                            name + " 정수 문자열 형식 " + parts[0]);
                }

                foreach (var (stage, model) in new[] { ("open", saved), ("reopen", reopened) })
                {
                    var rows = expected[name].Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = WeavingAnalysis.Calculate(model);
                    var beta = result.BetaDemand ?? throw new InvalidDataException(name + " 베타 보정교통량 없음");
                    var trial = result.BetaDesign?.EvaluatedAt ?? result.BetaOperation
                        ?? throw new InvalidDataException(name + " 베타 결과 없음");
                    double Metric(string key) => Number(rows[key]);
                    Near(model.DesignSpeed, Metric("DesignSpeed"), name + " 베타 설계속도");
                    Near(beta.PeakVolume, Metric("V"), name + " 베타 보정교통량");
                    Near(beta.HeavyVehicleFactor, Metric("Fhv"), name + " 베타 중차량 보정");
                    Near(trial.Length, Metric("AnalyzedLength"), name + " 베타 적용 길이");
                    Near(trial.Density, Metric("Density"), name + " 베타 밀도");
                    Check(trial.Los == rows["LOSText"], name + " 베타 서비스수준");
                    if (model.IsDesign)
                        Near(result.BetaDesign?.MinimumLength ?? 0, Metric("OptimalLength"), name + " 베타 선정 길이");
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine("제4장 KHCS 숫자 표기 13건 · 내보내기·베타 재저장 11건 및 소수 길이 보존 2건");
    }

    private static void VerifyMainlineDemand(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 46, "본선–연결로 교통량 적용 한계 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-weaving-demand-");
        try
        {
            var project = Path.Combine(work.FullName, "weaving.khcm26");
            var exchange = Path.Combine(work.FullName, "weaving.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var file = name + ".khcs";
                var input = WeavingFiles.Read(Path.Combine(folder, "input", file));
                var reopened = WeavingFiles.Read(Path.Combine(folder, "beta", file));
                WeavingFiles.Write(project, input);
                var saved = WeavingFiles.Read(project);
                WeavingFiles.WriteOfficial(exchange, saved);
                Check(saved == input && reopened == input && WeavingFiles.Read(exchange) == input, name + " 파일 왕복 입력값");

                foreach (var (stage, source) in new[] { ("open", saved), ("reopen", reopened) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = WeavingAnalysis.Calculate(source);
                    var demand = result.BetaDemand ?? throw new InvalidDataException(name + " 베타 비교 없음");
                    var evaluated = (source.IsDesign ? result.BetaDesign?.EvaluatedAt : result.BetaOperation)
                        ?? throw new InvalidDataException(name + " 베타 적용 길이 없음");
                    var manual = result.DemandLimits!.Value;
                    double Metric(string key) => Number(expected[key]);
                    bool Flag(string key) => bool.Parse(expected[key]);
                    Check(demand.Limits == new WeavingDemandLimits(Flag("LimitVwOk"), Flag("LimitVrOk"), Flag("LimitVbyNOk")),
                        name + " 베타 교통량 적용 한계 판정");
                    Near(demand.WeavingVolume, Metric("Vw"), name + " 베타 엇갈림 교통량");
                    Near(demand.PeakVolume, Metric("V"), name + " 베타 첨두 교통량");
                    Near(demand.Ratio, Metric("VR"), name + " 베타 VR");
                    Near(result.RatioLimit, Metric("VrLimit"), name + " 차로 수별 VR 한계");
                    Near(demand.PeakVolume / input.Lanes, Metric("VbyN"), name + " 베타 차로당 교통량");
                    Near(demand.HeavyVehicleFactor, Metric("Fhv"), name + " 베타 중차량 보정");
                    Near(evaluated.Length, Metric("AnalyzedLength"), name + " 베타 적용 길이");
                    Near(evaluated.Density, Metric("Density"), name + " 밀도");
                    Near(evaluated.Speed, Metric("SpaceMeanSpeed"), name + " 공간평균속도");
                    Near(evaluated.WeavingSpeed, Metric("SpeedW"), name + " 엇갈림 속도");
                    Near(evaluated.NonweavingSpeed, Metric("SpeedNW"), name + " 비엇갈림 속도");
                    Check(evaluated.Los == expected["LOSText"], name + " 베타 서비스수준");

                    var weave = input.Entry + input.Exit;
                    var total = weave + input.MainThrough + input.RampThrough;
                    if (input.Grade == 0)
                    {
                        var ratioLimit = input.Lanes switch { 3 => .50m, 4 => .45m, _ => .40m };
                        var manualExpected = new WeavingDemandLimits(weave <= 2800 * input.Phf,
                            weave <= total * ratioLimit, total <= 2000 * input.Phf * input.Lanes);
                        Check(manual == manualExpected, name + " 편람 경계 이하 판정");
                    }
                    if (source.IsDesign)
                    {
                        var beta = result.BetaDesign!;
                        Near(beta.MinimumLength ?? 0, Metric("OptimalLength"), name + " 설계 선정 길이");
                        Near(evaluated.Capacity, Metric("Capacity"), name + " 설계 용량");
                        if (beta.MinimumLength.HasValue && manual is { VolumeOk: false } or { RatioOk: false } or { PerLaneOk: false })
                            Check(result.RecommendedLength is null, name + " 편람 한계 초과 시 권장 길이 없음");
                    }
                    if (name is "vr-4-29-1" or "vr-4-74-1")
                        Check(manual.RatioOk && !demand.Limits.RatioOk, name + " 정확히 45% 경계에서 판정 차이");
                    if (name is "round-volume-0" or "round-volume-1")
                        Check(manual.VolumeOk && !demand.Limits.VolumeOk, name + " 정확히 2,800 경계에서 판정 차이");
                    if (name is "round-lane-0" or "round-lane-1")
                        Check(manual.PerLaneOk && !demand.Limits.PerLaneOk, name + " 정확히 차로당 2,000 경계에서 판정 차이");
                }
            }
        }
        finally { work.Delete(true); }

        var precise = LoadGeometry("A1-c") with { Entry = 2240, MainThrough = 5600, Phf = .8m };
        var limitsAt = WeavingAnalysis.Calculate(precise).DemandLimits!.Value;
        var limitsAbove = WeavingAnalysis.Calculate(precise with { Entry = 2240.0000000001m }).DemandLimits!.Value;
        Check(limitsAt.VolumeOk && !limitsAbove.VolumeOk, "편람 엇갈림 교통량 2,800의 미세 초과");
        Console.WriteLine($"제4장 본선–연결로 교통량 적용 한계 {cases.Count}건 · 편람 판정 및 KHCS 베타 원시 결과");
    }

    private static void VerifyDesignRange(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 14, "본선–연결로 설계 범위 경계 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-weaving-design-range-");
        try
        {
            var project = Path.Combine(work.FullName, "design.khcm26");
            var exchange = Path.Combine(work.FullName, "design.khcs");
            WeavingFiles.WriteOfficial(exchange, WeavingExamples.Load(1));
            foreach (var sample in cases)
            {
                var file = sample.Key + ".khcs";
                var source = Path.Combine(folder, "input", file);
                var input = WeavingFiles.Read(source);
                var originalValues = File.ReadLines(source).Skip(1)
                    .Select(line => line.Split('=', 2)).ToDictionary(parts => parts[0], parts => parts[1]);
                decimal Entered(string key, decimal fallback) =>
                    originalValues.TryGetValue(key, out var text) && text.Length > 0
                        ? decimal.Parse(text, CultureInfo.InvariantCulture) : fallback;
                Check(input.Minimum == Entered("MinLength", 150) && input.Maximum == Entered("MaxLength", 400) &&
                    input.Step == Entered("DesignStep", 100), file + " 원래 숫자 입력 보존");
                WeavingFiles.Write(project, input);
                var own = WeavingFiles.Read(project);
                Check(own == input, file + " 자체 프로젝트 왕복");
                var reopened = WeavingFiles.Read(Path.Combine(folder, "beta", file));
                var losesInput = sample.Key is "06-negative" or "07-decimal" or "08-fractional-grid" or "11-floor-step";
                if (losesInput)
                {
                    Check(reopened != own && WeavingAnalysis.Calculate(own).BetaDesign is null, file + " 베타에서 원래 입력 유실");
                    var saved = File.ReadAllBytes(exchange);
                    try
                    {
                        WeavingFiles.WriteOfficial(exchange, own);
                        throw new Exception(file + " 베타에서 바뀌는 값의 내보내기를 허용함");
                    }
                    catch (InvalidDataException)
                    {
                        Check(saved.SequenceEqual(File.ReadAllBytes(exchange)), file + " 기존 교환 파일 보존");
                    }
                }
                else
                {
                    WeavingFiles.WriteOfficial(exchange, own);
                    Check(WeavingFiles.Read(exchange) == input && reopened == input, file + " KHCS 내보내기 원래 입력");
                }
                foreach (var (stage, data) in new[] { ("open", losesInput ? reopened : own), ("reopen", reopened) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = WeavingAnalysis.Calculate(data);
                    var range = result.DesignRange!.Value;
                    var beta = result.BetaDesign ?? throw new InvalidDataException(file + " 베타 비교 없음");
                    double Metric(string key) => Number(expected[key]);
                    Near(data.DesignSpeed, Metric("DesignSpeed"), file + " 설계속도");
                    Near((double)range.Minimum, Metric("SearchMinLength"), file + " 검색 하한");
                    Near((double)range.Maximum, Metric("SearchMaxLength"), file + " 검색 상한");
                    Near((double)range.Step, Metric("DesignStep"), file + " 검색 간격");
                    Near(beta.MinimumLength ?? 0, Metric("OptimalLength"), file + " 베타 선정 길이");
                    Near(beta.EvaluatedAt.Length, Metric("AnalyzedLength"), file + " 베타 평가 길이");
                    Near(beta.TrialsEvaluated, Metric("Trials.Count"), file + " 베타 검토 횟수");
                    Near(beta.EvaluatedAt.Density, Metric("Density"), file + " 베타 밀도");
                    Near(beta.EvaluatedAt.Capacity, Metric("Capacity"), file + " 베타 용량");
                    Check(beta.EvaluatedAt.Los == expected["LOSText"], file + " 베타 LOS");
                    Check(result.Trials[0].Length == (double)range.Maximum &&
                        result.Trials.All(trial => trial.Length >= (double)range.Minimum), file + " 기본 분석 보정 범위");
                    var changed = range != new WeavingDesignRange(data.Minimum, data.Maximum, data.Step);
                    Check(changed == result.Warnings.Any(warning => warning.StartsWith("설계 검토에는 보정된 범위", StringComparison.Ordinal)),
                        file + " 범위 보정 안내");
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제4장 본선–연결로 설계 범위 {cases.Count}건 · 베타 열기·재열기 적용 범위, 선택 길이와 결과 대조");
    }

    private static void VerifyDesignSelection(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 32, "본선–연결로 설계 검증 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-weaving-design-");
        try
        {
            var project = Path.Combine(work.FullName, "weaving.khcm26");
            var exchange = Path.Combine(work.FullName, "weaving.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var file = name + ".khcs";
                var input = WeavingFiles.Read(Path.Combine(folder, "input", file));
                var reopened = WeavingFiles.Read(Path.Combine(folder, "beta", file));
                var appliesWidth = name == "width-ignored";
                Check(appliesWidth ? reopened == input with { LaneWidth = 3.5m, Shoulder = 1.5m } : reopened == input,
                    name + " 베타 저장 입력값");
                WeavingFiles.Write(project, input);
                Check(WeavingFiles.Read(project) == input, name + " 자체 프로젝트 왕복");
                var manual = WeavingAnalysis.Calculate(input);
                if (appliesWidth)
                {
                    var standard = WeavingAnalysis.Calculate(reopened);
                    Check(manual.BetaDesign is null && manual.Trials.Zip(standard.Trials)
                        .All(pair => pair.First.Capacity < pair.Second.Capacity),
                        name + " 편람 폭 보정 및 동일 입력 비교 제한");
                }
                else
                {
                    WeavingFiles.WriteOfficial(exchange, WeavingFiles.Read(project));
                    Check(WeavingFiles.Read(exchange) == reopened, name + " 교환 파일 왕복");
                }

                foreach (var stage in new[] { "open", "reopen" })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var source = stage == "open" && !appliesWidth ? WeavingFiles.Read(exchange) : reopened;
                    var result = WeavingAnalysis.Calculate(source);
                    var beta = result.BetaDesign ?? throw new InvalidDataException(name + " 베타 비교 없음");
                    var trial = beta.EvaluatedAt;
                    double Metric(string key) => Number(expected[key]);
                    Near(beta.MinimumLength ?? 0, Metric("OptimalLength"), name + " 베타 선정 길이");
                    Near(trial.Length, Metric("AnalyzedLength"), name + " 베타 평가 길이");
                    Near(beta.TrialsEvaluated, Metric("Trials.Count"), name + " 베타 검토 횟수");
                    Near(beta.HeavyVehicleFactor, Metric("Fhv"), name + " 베타 중차량 보정");
                    Near(beta.PeakVolume, Metric("V"), name + " 베타 첨두 수요");
                    Near(beta.WeavingVolume, Metric("Vw"), name + " 베타 엇갈림 교통류율");
                    Near(trial.Density, Metric("Density"), name + " 베타 밀도");
                    Near(trial.Speed, Metric("SpaceMeanSpeed"), name + " 베타 공간평균속도");
                    Near(trial.WeavingSpeed, Metric("SpeedW"), name + " 베타 엇갈림 속도");
                    Near(trial.NonweavingSpeed, Metric("SpeedNW"), name + " 베타 비엇갈림 속도");
                    Near(trial.Capacity, Metric("Capacity"), name + " 베타 용량");
                    Near(beta.PeakVolume / trial.Capacity, Metric("VcRatio"), name + " 베타 교통량 대 용량비");
                    Check(trial.Los == expected["LOSText"], name + " 베타 LOS");
                    if (name == "manual-example-1")
                        Check(result.RecommendedLength == 300 && beta.MinimumLength == 200 &&
                            trial.Capacity < beta.PeakVolume && result.Selected.Capacity >= result.PeakVolume,
                            name + " 편람 예제 밀도 기준 및 용량 충족 조건");
                    if (name == "none-pass")
                        Check(result.RecommendedLength is null && beta.MinimumLength is null &&
                            beta.TrialsEvaluated == 1 && trial.Length == (double)input.Maximum, name + " 상한 길이에서도 목표 미달");
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제4장 본선–연결로 설계 {cases.Count}건 · 베타 선정·평가 길이, 검토 횟수, 속도·밀도·용량·LOS 대조");
    }

    private static void VerifyMainSpeed(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        Check(cases.Count == 16, "본선 KHCS 단일 속도 시험 사례 수");
        var work = Directory.CreateTempSubdirectory("khcm-weaving-main-speed-");
        try
        {
            var project = Path.Combine(work.FullName, "weaving.khcm26");
            var exchange = Path.Combine(work.FullName, "weaving.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key + ".khcs";
                var input = WeavingFiles.Read(Path.Combine(folder, "input", name));
                var betaPath = Path.Combine(folder, "beta", name);
                var beta = WeavingFiles.Read(betaPath);
                var rows = File.ReadLines(betaPath).Where(line => line.StartsWith("ObsSpeed", StringComparison.Ordinal)).ToArray();
                var speedText = rows.Single(row => row.StartsWith("ObsSpeed=", StringComparison.Ordinal))[9..];
                var enabled = rows.Contains("ObsSpeedUse=1");
                decimal? value = speedText.Length == 0 ? null : decimal.Parse(speedText, CultureInfo.InvariantCulture);
                Check(input.MainKhcsSpeed == new WeavingKhcsSpeed(enabled, value) && input == beta,
                    name + " 베타 단일 속도 공란·0·사용 여부 및 소수 정밀도");
                WeavingFiles.Write(project, input);
                var saved = WeavingFiles.Read(project);
                WeavingFiles.WriteOfficial(exchange, saved);
                var exported = WeavingFiles.Read(exchange);
                Check(input == saved && input == exported && File.ReadLines(exchange).Contains($"ObsSpeed={speedText}"),
                    name + " 자체 프로젝트 및 KHCS 파일 왕복");
                foreach (var (stage, source) in new[] { ("open", exported), ("reopen", beta) })
                {
                    var expected = sample.Where(row => row[1] == stage).ToDictionary(row => row[2], row => row[3]);
                    var result = WeavingAnalysis.Calculate(source);
                    Near(result.Selected.Density, Metric("Density"), name + " 밀도");
                    Near(result.Selected.WeavingSpeed, Metric("SpeedW"), name + " 엇갈림 속도");
                    Near(result.Selected.NonweavingSpeed, Metric("SpeedNW"), name + " 비엇갈림 속도");
                    Near(result.Selected.Speed, Metric("SpaceMeanSpeed"), name + " 공간평균속도");
                    Near(result.PeakVolume, Metric("V"), name + " 첨두 보정교통량");
                    Check(result.Selected.Los == expected["LOSText"], name + " LOS");
                    if (source.IsDesign)
                    {
                        Near(result.DensityOnlyLength, Metric("OptimalLength"), name + " 베타의 밀도 기준 설계 길이");
                        Near(result.Selected.Capacity, Metric("Capacity"), name + " 설계 용량");
                    }
                    double Metric(string key) => double.Parse(expected[key], CultureInfo.InvariantCulture);
                }
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine($"제4장 본선 KHCS 단일 속도 {cases.Count}건 · 자체·교환 파일 왕복과 베타 수치 일치");
    }

    private static void VerifyRampSpeed(string folder)
    {
        var cases = File.ReadLines(Path.Combine(folder, "beta-results.csv")).Skip(1)
            .Select(line => line.Split(',', 4)).ToLookup(row => row[0]);
        var work = Directory.CreateTempSubdirectory("khcm-ramp-speed-");
        var retainedSpeeds = 0;
        var maximumError = 0d;
        try
        {
            var project = Path.Combine(work.FullName, "ramp.khcm26");
            var exchange = Path.Combine(work.FullName, "ramp.khcs");
            foreach (var sample in cases)
            {
                var name = sample.Key;
                var source = Path.Combine(folder, name + ".khcs");
                var input = WeavingFiles.Read(source);
                var recorded = decimal.Parse(File.ReadLines(source).Single(line => line.StartsWith("ObsSpeed="))[9..],
                    CultureInfo.InvariantCulture);
                var active = !File.ReadLines(source).Contains("ObsSpeedUse=0");
                Check(input.ObservedSpeed == (active ? recorded : null) &&
                    input.InactiveRampSpeed == (!active && recorded != 55 ? recorded : null), name + " 관측값과 사용 여부 읽기");
                WeavingFiles.Write(project, input);
                Check(WeavingFiles.Read(project) == input, name + " 자체 프로젝트에 관측값 보존");
                WeavingFiles.WriteOfficial(exchange, WeavingFiles.Read(project));
                Check(WeavingFiles.Read(exchange) == input &&
                    File.ReadLines(exchange).Contains(FormattableString.Invariant($"ObsSpeed={recorded}")), name + " KHCS 교환 시 관측값 보존");
                var open = sample.Where(row => row[1] == "open").ToDictionary(row => row[2], row => row[3]);
                var reopen = sample.Where(row => row[1] == "reopen").ToDictionary(row => row[2], row => row[3]);
                Check(open.OrderBy(row => row.Key).SequenceEqual(reopen.OrderBy(row => row.Key)), name + " 베타 재열기 결과");
                var result = WeavingAnalysis.Calculate(WeavingFiles.Read(exchange));
                Check(result.Selected.Los == open["LOSText"] &&
                    result.Selected.Density.HasValue == bool.Parse(open["DensityAvailable"]), name + " LOS와 밀도 적용 여부");
                Check(result.Input.Lanes == (int)Number(open["TotalLanes"]), name + " 적용 차로 수");
                Compare(result.Selected.Density ?? 0, "Density");
                Compare(result.Selected.Speed ?? 0, "SpaceMeanSpeed");
                Compare(result.Selected.Capacity!.Value, "Capacity");
                Compare(result.HeavyVehicleFactor, "Fhv");
                Compare(result.PeakVolume, "V");
                Compare(result.WeavingVolume, "Vw");
                Compare(result.PerLane, "VbyN");
                Compare(result.PeakVolume / result.Selected.Capacity.Value, "VcRatio");
                if (input.InactiveRampSpeed.HasValue) retainedSpeeds++;

                void Compare(double value, string metric)
                {
                    var expected = Number(open[metric]);
                    Near(value, expected, name + " " + metric);
                    maximumError = Math.Max(maximumError, Math.Abs(value - expected));
                }
            }

            var fractional = WeavingFiles.Read(Path.Combine(folder, "capacity-0-0.khcs")) with { RampOne = 600.01m, Phf = .2m };
            var observations = Rows(folder, "fractional-volume-beta.csv");
            Check(observations.Count(row => row[2] == "V" && row[3] == "0") == 4, "KHCS가 소수 교통량을 제거해서 보정 교통량을 0으로 계산");
            WeavingFiles.Write(project, fractional);
            Check(WeavingFiles.Read(project) == fractional && WeavingAnalysis.Calculate(fractional).Selected.Los == "F",
                "자체 프로젝트의 소수 교통량·용량 초과 판정 보존");
            var priorExchange = File.ReadAllBytes(exchange);
            try
            {
                WeavingFiles.WriteOfficial(exchange, fractional);
                throw new InvalidOperationException("KHCS의 소수 교통량 손실이 차단되지 않았습니다.");
            }
            catch (InvalidDataException error) when (error.Message.Contains("정수 교통량", StringComparison.Ordinal)) { }
            Check(File.ReadAllBytes(exchange).SequenceEqual(priorExchange), "교환 범위를 벗어날 때 기존 파일 보존");
        }
        finally { work.Delete(true); }
        Check(cases.Count == 33 && retainedSpeeds == 14, "연결로 관측속도 베타 대조 사례");
        Console.WriteLine($"제4장 연결로–연결로 베타 {cases.Count}건 · 미사용 속도 보존 {retainedSpeeds}건 · 최대 수치 차이 {maximumError:G9}");
    }

    private static void VerifyBoundaries(string folder)
    {
        var cases = Rows(folder, "beta-boundary-results.csv");
        Check(cases.Length == 52 && cases.Select(row => row[0]).Distinct().Count() == 52, "적용 한계 베타 회귀 사례");
        foreach (var row in cases)
        {
            decimal Value(int index) => decimal.Parse(row[index], CultureInfo.InvariantCulture);
            var name = row[0];
            var input = new WeavingInput
            {
                Facility = (WeavingFacility)(int)Value(1),
                MainUp = (int)Value(2), MainDown = (int)Value(3), RampUp = (int)Value(4), RampDown = (int)Value(5),
                Length = Value(6), MainThrough = Value(7), Entry = Value(8), Exit = Value(9), RampThrough = Value(10),
                RampOne = Value(11), RampTwo = Value(12), Phf = Value(13),
                ObservedSpeed = row[14].Length == 0 ? null : Value(14),
            };
            var result = WeavingAnalysis.Calculate(input);
            Check(result.Selected.Los == row[16], name + " 서비스수준");
            if (row[15] == "0")
                Check(result.Selected.Density is null, name + " 교통량 기준 적용");
            else
                Near(result.Selected.Density, Number(row[15]), name + " 밀도");

            void Warning(string prefix, bool expected) =>
                Check(result.Warnings.Any(warning => warning.StartsWith(prefix, StringComparison.Ordinal)) == expected, name + " " + prefix);

            Warning("차로 수에 따른", name is "vr-3-2001" or "vr-4-1801" or "vr-5-1601");
            Warning("엇갈림 교통량 2,800", name == "weave-2801");
            Warning("차로당 교통량 2,000", name is "perlane-10001");
            Warning("엇갈림 길이", name is "length-149" or "length-751");
            Warning("절차의 변수 점검값", input.IsRampRamp && input.RampOne + input.RampTwo > 2800);
        }

        var ramp = new WeavingInput { Facility = WeavingFacility.RampRamp, Phf = .22m, RampOne = 660, ObservedSpeed = 40 };
        var exact = WeavingAnalysis.Calculate(ramp);
        Check(exact.Selected.Los == "E", "PHF 보정 후 정확히 3,000의 서비스수준");
        Near(exact.Selected.Density, 37.5, "PHF 보정 후 정확히 3,000의 밀도");
        var over = WeavingAnalysis.Calculate(ramp with { RampOne = 660.01m });
        Check(over.Selected.Los == "F" && over.Selected.Density is null, "PHF 보정 후 3,000 초과");

        var main = LoadGeometry("A1-b") with { Phf = .74m, Entry = 1800, MainThrough = 2200 };
        Check(WeavingAnalysis.Calculate(main).Warnings.Count == 0, "동일 PHF 보정에서 VR 0.45 판정");
        Check(WeavingAnalysis.Calculate(main with { Entry = 1800.01m }).Warnings.Count == 1, "VR 0.45 바로 초과");
        var observed = WeavingAnalysis.Calculate(main with { ObservedWeaving = 35, ObservedNonweaving = 60 });
        Near(observed.Selected.Speed, 4000 / (1800d / 35 + 2200d / 60), "본선 관측 구간평균속도");
        Near(observed.Selected.Density, (1800d / 35 + 2200d / 60) / (.74 * 4), "본선 두 관측속도를 적용한 밀도");
        try
        {
            WeavingAnalysis.Calculate(main with { ObservedWeaving = 35 });
            throw new InvalidOperationException("본선 관측속도 한 값만으로 분석");
        }
        catch (InvalidDataException) { }
        var nonweavingOnly = main with { Entry = 0, ObservedNonweaving = 60 };
        var weavingOnly = main with { Entry = 900, MainThrough = 0, ObservedWeaving = 35 };
        var work = Directory.CreateTempSubdirectory("khcm26-weaving-one-flow-");
        try
        {
            foreach (var (input, speed, flow, los) in new[]
            {
                (nonweavingOnly, 60d, 2200d, "C"), (weavingOnly, 35d, 900d, "B"),
            })
            {
                var file = Path.Combine(work.FullName, "single-flow.khcm26");
                WeavingFiles.Write(file, input);
                var saved = WeavingFiles.Read(file);
                var result = WeavingAnalysis.Calculate(saved);
                Check(saved == input, "본선 교통류 한쪽만 있는 관측속도 저장·재열기");
                Near(result.Selected.Speed, speed, "한 교통류의 관측속도");
                Near(result.Selected.Density, flow / (.74 * 4 * speed), "식 4-5·4-6 단일 교통류 밀도");
                Check(result.Selected.Los == los &&
                    result.Selected.WeavingSpeed.HasValue == input.ObservedWeaving.HasValue &&
                    result.Selected.NonweavingSpeed.HasValue == input.ObservedNonweaving.HasValue,
                    "빈 관측속도를 생성하지 않고 서비스수준 산정");

                var segment = CorridorFiles.ImportSegment(file) with { IndependentDensity = null, IndependentLos = null };
                var corridor = Path.Combine(work.FullName, "corridor.khcm26");
                CorridorFiles.Write(corridor, new() { Segments = [segment] });
                var corridorResult = CorridorAnalysis.Calculate(CorridorFiles.Read(corridor));
                Near(corridorResult.Rows[0].Density, result.Selected.Density!.Value, "제5장 참조값 없이 동일 관측속도로 재계산");
                Near(corridorResult.Rows[0].Demand, result.PeakVolume, "제5장 엇갈림 본선과 연결로 보정교통량 합");
                Check(corridorResult.Rows[0].Los == result.Selected.Los, "제5장 참조값 없이 동일 관측속도 LOS");
                Console.WriteLine($"제4·5장 단일 교통류 관측 · {speed:F1}km/h · 밀도 {result.Selected.Density:F8} · LOS {los}");
            }
        }
        finally { work.Delete(true); }
        foreach (var incomplete in new[]
        {
            nonweavingOnly with { Entry = .01m },
            weavingOnly with { MainThrough = .01m },
            nonweavingOnly with { ObservedWeaving = 35, ObservedNonweaving = null },
        })
        {
            try
            {
                WeavingAnalysis.Calculate(incomplete);
                throw new InvalidOperationException("교통량이 있는 교통류에 관측속도가 누락된 경우 허용");
            }
            catch (InvalidDataException error) when (error.Message.Contains("교통량이 있는")) { }
        }
        Console.WriteLine("제4장 적용 한계 베타 52건 · 관측속도 · PHF 보정 경계");
    }

    private static void VerifyTables(string folder)
    {
        var capacities = Rows(folder, "manual-capacities.csv");
        Check(capacities.Length == 88 && capacities.Select(row => (row[0], row[1], row[2])).Distinct().Count() == 88,
            "표 4-1~4-4 용량표 행");
        foreach (var row in capacities)
        {
            var input = LoadGeometry(row[0]) with
            {
                DesignSpeed = int.Parse(row[1], CultureInfo.InvariantCulture), Mode = WeavingMode.Design,
                MainThrough = 4000 * (1 - decimal.Parse(row[2], CultureInfo.InvariantCulture)),
                Entry = 4000 * decimal.Parse(row[2], CultureInfo.InvariantCulture),
            };
            var result = WeavingAnalysis.Calculate(input with { Minimum = 150, Maximum = 150 });
            Check(result.Input.TypeLabel == row[0], row[0] + " 세부 형상");
            for (var column = 0; column < 4; column++)
            {
                var length = 150 + column * 150;
                var sample = input with { Minimum = length, Maximum = length };
                var label = $"{row[0]} {row[1]}km/h VR {row[2]} {length}m";
                Near(WeavingAnalysis.Calculate(sample).Selected.Capacity, Number(row[column + 3]), label);
                if (input.DesignSpeed == 100)
                    Near(WeavingAnalysis.Calculate(sample with { DesignSpeed = 120 }).Selected.Capacity,
                        Number(row[column + 3]) * 2300 / 2200, label + " 120km/h 용량 보정");
            }
        }
        var strengths = Rows(folder, "manual-strength.csv");
        Check(strengths.Length == 8, "표 4-5 유형·속도별 행");
        foreach (var row in strengths)
        {
            var speed = int.Parse(row[1], CultureInfo.InvariantCulture);
            foreach (var designSpeed in speed == 100 ? new[] { 100, 120 } : [80])
            {
                var input = LoadGeometry(row[0] + "-a") with
                {
                    DesignSpeed = designSpeed, Length = 375, MainThrough = 3100,
                    Entry = 450, Exit = 550, RampThrough = 100, Phf = .8m,
                };
                var result = WeavingAnalysis.Calculate(input);
                const double total = 5250, weaving = 1250;
                var ratio = weaving / total;
                var perLane = total / (input.MainUp + input.RampUp);
                double ExpectedSpeed(int offset)
                {
                    var intensity = Number(row[offset]) * Math.Pow(1 + ratio, Number(row[offset + 1])) *
                        Math.Pow(perLane, Number(row[offset + 2])) / Math.Pow(375, Number(row[offset + 3]));
                    return 30 + (designSpeed - 20) / (1 + intensity);
                }
                var sw = ExpectedSpeed(2);
                var snw = ExpectedSpeed(6);
                var label = $"{row[0]} {designSpeed}km/h";
                Near(result.Selected.WeavingSpeed, sw, label + " 엇갈림 속도");
                Near(result.Selected.NonweavingSpeed, snw, label + " 비엇갈림 속도");
                Near(result.Selected.Density, (weaving / sw + (total - weaving) / snw) / input.Lanes, label + " 밀도");
            }
        }
        Console.WriteLine("제4장 표 4-1~4-4 용량 352칸 · 표 4-5 계수 8조합 · 120km/h 보정");
    }

    private static void VerifyBeta(string folder)
    {
        var cases = Rows(folder, "beta-results.csv");
        Check(cases.Length == 47 && cases.Select(row => row[0]).Distinct().Count() == 47, "KHCS 베타 회귀 사례");
        var work = Directory.CreateTempSubdirectory("khcm26-weaving-beta-");
        try
        {
            foreach (var row in cases)
            {
                var name = row[0];
                var input = WeavingFiles.Read(Path.Combine(folder, name + ".khcs"));
                var result = WeavingAnalysis.Calculate(input);
                var betaLength = Number(row[3]);
                var trial = input.IsDesign ? result.Trials.Single(candidate => candidate.Length == betaLength) : result.Selected;
                Near(result.HeavyVehicleFactor, Number(row[5]), name + " 중차량 보정");
                Near(trial.Density, Number(row[1]), name + " 비교 길이 밀도");
                Check(trial.Los == row[2], name + " 비교 길이 서비스수준");
                if (trial.Capacity is { } capacity)
                    Near(capacity, Number(row[4]), name + " 비교 길이 용량");
                if (input.IsDesign)
                    Near(result.DensityOnlyLength, betaLength, name + " 밀도 기준 길이");
                if (name == "examples-example-1")
                    Check(result.RecommendedLength == 300 && betaLength == 200, "편람 예제 1 용량 기준까지 포함한 길이");
                else if (input.IsDesign)
                    Near(result.RecommendedLength, betaLength, name + " 권장 길이");
                var official = Path.Combine(work.FullName, name + ".khcs");
                WeavingFiles.WriteOfficial(official, input);
                Check(WeavingFiles.Read(official) == input, name + " KHCS 다시 저장");
            }
            var exchange = Path.Combine(work.FullName, "protected.khcs");
            var basis = LoadGeometry("A1-c");
            WeavingFiles.WriteOfficial(exchange, basis);
            var original = File.ReadAllBytes(exchange);
            var example = WeavingExamples.Load(2);
            foreach (var setting in new[] { new WeavingKhcsSpeed(true, 31.35m), new(false, 107), new(true, 128.25m) })
            {
                var archived = example with { MainKhcsSpeed = setting };
                var archive = Path.Combine(work.FullName, "recorded-speed.khcm26");
                var betaFile = Path.ChangeExtension(archive, "khcs");
                WeavingFiles.WriteOfficial(betaFile, archived);
                var official = WeavingFiles.Read(betaFile);
                WeavingFiles.Write(archive, official);
                var reopened = WeavingFiles.Read(archive);
                Check(reopened.MainKhcsSpeed == setting && reopened.ObservedSpeed is null &&
                    reopened.ObservedWeaving is null && reopened.ObservedNonweaving is null,
                    "본선 KHCS 단일 속도값 및 사용 여부 보존");
                var unmeasured = WeavingAnalysis.Calculate(reopened).Selected;
                Near(unmeasured.Density, 20.567428250089119, "베타 본선 단일 속도값은 밀도에 적용되지 않음");
                Check(unmeasured.Los == "D", "베타 본선 단일 속도값은 서비스수준에 적용되지 않음");
                var measured = WeavingAnalysis.Calculate(reopened with { ObservedWeaving = 35, ObservedNonweaving = 60 }).Selected;
                Check(measured.Density != unmeasured.Density && measured.WeavingSpeed == 35 && measured.NonweavingSpeed == 60,
                    "본선 조사값과 KHCS 단일 속도 기록을 별도로 적용");
            }
            foreach (var extended in new[]
            {
                basis with { DesignSpeed = 120 },
                basis with { LaneWidth = 3.25m, Shoulder = 1 },
                basis with { ObservedSpeed = 55 },
                basis with { ObservedWeaving = 35, ObservedNonweaving = 60 },
            })
            {
                try
                {
                    WeavingFiles.WriteOfficial(exchange, extended);
                    throw new InvalidOperationException("KHCS 교환으로 고유 입력값이 바뀜");
                }
                catch (InvalidDataException) { }
                Check(original.SequenceEqual(File.ReadAllBytes(exchange)), "KHCS 내보내기 제한 시 기존 파일 보존");
                var local = Path.ChangeExtension(exchange, ".khcm26");
                WeavingFiles.Write(local, extended);
                Check(WeavingFiles.Read(local) == extended, "자체판의 설계속도·폭·관측값 보존");
            }
        }
        finally { work.Delete(true); }
        Console.WriteLine("제4장 베타 47건 · 11개 세부 형상과 80·100km/h의 운영·설계 · 편람 예제 3건");
    }

    private static WeavingInput LoadGeometry(string label)
    {
        var subtype = label[3] - 'a';
        var (mainUp, mainDown, rampUp, rampDown) = label[..2] switch
        {
            "A1" => (2 + subtype, 2 + subtype, 1, 1),
            "A2" => (3 + subtype, 3 + subtype, 2, 2),
            "B1" => (3 + subtype, 2 + subtype, 1, 2),
            "B2" => (2 + subtype, 3 + subtype, 2, 1),
            _ => throw new InvalidDataException(label),
        };
        return new() { MainUp = mainUp, MainDown = mainDown, RampUp = rampUp, RampDown = rampDown, Phf = 1 };
    }

    private static string[][] Rows(string folder, string name) =>
        File.ReadLines(Path.Combine(folder, name)).Skip(1).Select(line => line.Split(',')).ToArray();
    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);
    private static void Near(double? actual, double expected, string label) =>
        Check(actual.HasValue && Math.Abs(actual.Value - expected) <= 1e-8, $"{label}: {actual} / {expected}");
    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException("제4장 " + label);
    }
}
