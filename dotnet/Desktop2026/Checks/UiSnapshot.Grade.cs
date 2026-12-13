using System.Text;
using System.Text.Json;
using Khcm.Edition2026.GradeSeparation;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void CheckGradeNavigation(WorkspaceWindow host, GradeWindow form, string folder, StringBuilder log)
    {
        var previous = AppSettings.ReduceMotion;
        try
        {
            AppSettings.ReduceMotion = true;
            CheckGradeCommands(host, form, folder, log);
            var arm = DesktopTheme.Descendants(form).Single(c => c.AccessibleName == "편집 방위");
            var row = arm.Parent!;
            var expected = row.Controls.Cast<Control>().Where(c => c.TabStop).ToList();
            if (expected.Count != 7 || expected[4] != arm || !expected[0].Focus())
                throw new InvalidOperationException("입체화검토 전제 4개와 방위·편집 버튼의 포커스 확인");
            for (int i = 1; i < expected.Count; i++)
                if (!row.SelectNextControl(expected[i - 1], true, true, false, false) || !expected[i].ContainsFocus)
                    throw new InvalidOperationException($"입체화검토 Tab 순서 {i + 1}번째 항목");
            if (!form.SelectNextControl(expected[^1], true, true, true, false) ||
                !DesktopTheme.Descendants(form).OfType<DataGridView>().Any(g => g.Visible && g.ContainsFocus))
                throw new InvalidOperationException("입체화검토 교통량 표로 Tab 이동");
            Save(host, folder, $"grade-keyboard-reduced-{host.Width}", log);
            log.AppendLine($"입체화검토 {host.Width} · 전제 → 방위 → 편집 버튼 → 교통량 표 포커스, 모션 줄이기");
        }
        finally { AppSettings.ReduceMotion = previous; }
    }

    private static void CheckGradeCommands(WorkspaceWindow host, GradeWindow form, string folder, StringBuilder log)
    {
        var targets = host.SnapshotTargets().ToDictionary(t => t.Name);
        string[] commands = ["분석지 내보내기", Program.ConvertKhcsCommand, "결과 CSV", "일괄 분석"];
        var menus = host.MainMenuStrip!.Items.OfType<ToolStripMenuItem>().ToArray();
        var result = menus.Single(m => m.Text == "결과");
        void Verify(bool grade)
        {
            if ((grade ? host.ActiveAnalysis != form : host.ActiveAnalysis is not SignalWindow) ||
                result.Available == grade || host.SnapshotCommand("저장") is null)
                throw new InvalidOperationException("도구 전환 후 활성 탭·결과 메뉴·저장 명령 확인");
            foreach (var command in commands)
            {
                // Signal has used the worksheet instead of standalone CSV since 2026-12-01.
                var expected = !grade && command != "결과 CSV";
                var shown = host.SnapshotToolbar()!.Items.Cast<ToolStripItem>()
                    .Any(i => i.Available && i.Text == command);
                if (shown != expected || (host.SnapshotCommand(command) != null) != expected)
                    throw new InvalidOperationException($"도구 전환 후 명령 표시 오류 · {command}");
            }
            foreach (var menu in menus.Where(m => m.Available && m.Text is "파일" or "분석" or "결과"))
            {
                menu.ShowDropDown();
                try
                {
                    var entries = menu.DropDownItems.OfType<ToolStripMenuItem>().Where(i => i.Available).ToArray();
                    if (grade && entries.Any(i => commands.Contains(i.Text)) ||
                        !grade && menu.Text == "파일" && !entries.Any(i => i.Text == Program.ConvertKhcsCommand) ||
                        !grade && menu == result && !entries.Any(i => i.Text == "분석지 내보내기"))
                        throw new InvalidOperationException($"도구 전환 후 {menu.Text} 메뉴 확인");
                }
                finally { menu.HideDropDown(); }
            }
            if (!grade) return;
            // No dedicated export keys are assigned. Exercise typical chords via the real key route.
            foreach (var key in new[] { Keys.E, Keys.K, Keys.P, Keys.B })
            {
                var message = Message.Create(host.Handle, 0x0100, (IntPtr)key, IntPtr.Zero);
                if (host.ProcessSnapshotKey(ref message, Keys.Control | key))
                    throw new InvalidOperationException($"입체화검토에서 Ctrl+{key} 명령 실행");
            }
        }
        Verify(true);
        targets[nameof(SignalWindow)].Open();
        Verify(false);
        Save(host, folder, $"signal-commands-{host.Width}", log);
        targets[nameof(GradeWindow)].Open();
        Verify(true);
        log.AppendLine($"입체화검토 → 신호 → 입체화검토 {host.Width} · 출력 명령 숨김·복원 및 키 경로 통과");
    }

    private static void CheckGradeInputs(string folder, StringBuilder log)
    {
        var path = Path.Combine("dotnet", "Verification2026", "Checks", "GradeSeparation", "Fixtures", "review.json");
        if (!File.Exists(path)) throw new FileNotFoundException("입체화검토 화면 검사용 합성 입력", path);
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        using var coords = JsonDocument.Parse(File.ReadAllText(Path.Combine("dotnet","Desktop2026","Checks","GradeSeparationCoordinates.json")));
        using var windows = new AnalysisWindows();
        using var form = new GradeWindow(windows);
        using var preview = new GradeIntersectionView { Size = new Size(600,300), Change = (_,_) => { } };
        foreach (int n in new[] { 3,4,5,6 })
        {
            preview.Arms = GradeIntersectionView.Defaults(n).ToDictionary(code => code, _ => n);
            using var image = new Bitmap(preview.Width,preview.Height);
            preview.DrawToBitmap(image,preview.ClientRectangle);
            image.Save(Path.Combine(folder,$"grade-{n}-legs.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        var count = 0;
        foreach (var c in json.RootElement.GetProperty("charts").EnumerateArray())
        {
            var id = c.GetProperty("id").ToString();
            var codes = new[] { Bearing.SB, Bearing.WB, Bearing.NB, Bearing.EB };
            var arms = codes.Select((code,i) => new Approach(code,c.GetProperty("lanes").GetInt32(),
                new(new(0),new(c.GetProperty("q")[i].GetDouble()),new(0)),
                Correction.Direct(c.GetProperty("factors")[i%2].GetDouble(),1,id)));
            var green = c.GetProperty("green").GetDouble();
            form.LoadModel(new(new(codes,arms,new(true,true,true,true),
                new(id,id.StartsWith("R1-G") ? 100 : 80,green,green,1800,600,2,.9))), null,false);
            var file = Path.Combine(folder, $"chart-{count}.khca26");
            GradeFiles.Write(file, form.ReadModel());
            form.LoadModel(GradeFiles.Read(file),file,false);
            var chart = form.AnalyzeModel().Aggregate!;
            if (chart.Grade.ToString()!=c.GetProperty("grade").GetString() ||
                Math.Abs(chart.F-c.GetProperty("F").GetDouble())>1e-8 ||
                Math.Abs(chart.H-c.GetProperty("H").GetDouble())>1e-8) throw new InvalidOperationException(id);
            var plot = DesktopTheme.Descendants(form).OfType<GradeChart>().Single();
            plot.Pair = chart.Governing.OrderByDescending(p => p.H).First();
            using var bitmap = plot.Export();
            if (bitmap.Size != new Size(839,839) || Math.Abs(bitmap.HorizontalResolution - 300) > .1 ||
                Math.Abs(bitmap.VerticalResolution - 300) > .1)
                throw new InvalidOperationException($"도표 내보내기 규격 {id}");
            foreach (var side in new[] { 839, 1800 })
            {
                var projection = new GradeDrawing(plot.Pair!,side == 1800);
                var reference = coords.RootElement.GetProperty(id).GetProperty(side.ToString()).EnumerateArray()
                    .Select(x => x.GetDouble()).ToArray();
                var actual = projection.Coordinates(side).ToArray();
                if (actual.Length != reference.Length || actual.Zip(reference).Any(t => Math.Abs(t.First - t.Second) > 1) ||
                    Enumerable.Range(0,6).Any(i => projection.Tick(i) != (int)(reference[0] * i / 5)))
                    throw new InvalidOperationException($"{id} · {side} 차트 눈금·경계·분석점·문자 위치");
                if (side == 1800)
                {
                    using var detailed = plot.Export(true);
                    if (detailed.Width != side) throw new InvalidOperationException("상세 차트 크기");
                }
            }
            bitmap.Save(Path.Combine(folder, $"grade-{id}.png"), System.Drawing.Imaging.ImageFormat.Png);
            count++;
        }
        if (count != 15) throw new InvalidOperationException($"입체화검토 화면 검산 수 {count}");
        log.AppendLine("입체화검토 화면 입력 → 저장·재열기 → 도표 15건 일치");
    }
}


internal sealed partial class WorkspaceWindow
{
    internal bool ProcessSnapshotKey(ref Message message, Keys keys) => ProcessCmdKey(ref message, keys);
}
