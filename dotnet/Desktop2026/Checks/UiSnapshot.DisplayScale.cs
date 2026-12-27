using System.Runtime.InteropServices;
using System.Text;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static void CheckDialogControls(Form shown, Action<string> fail)
    {
        if (shown.DeviceDpi != 144) fail($"{shown.Text} · 144 DPI 확인 실패");
        foreach (var item in DesktopTheme.Descendants(shown).Where(c => c.Visible && (c is ButtonBase or Label || c.GetType().Name == "CloseGlyph")))
        {
            var bounds = shown.RectangleToClient(item.Parent!.RectangleToScreen(item.Bounds));
            if (item.Text == "닫기" || item.GetType().Name == "CloseGlyph")
            {
                var center = item.PointToScreen(new Point(item.Width / 2, item.Height / 2));
                for (Control child = item; child.Parent is { } parent; child = parent)
                    if (parent.GetChildAtPoint(parent.PointToClient(center), GetChildAtPointSkip.Invisible) != child)
                    {
                        fail($"{shown.Text} · {item.Text} 닫기 클릭 영역 가림");
                        break;
                    }
            }
            if (!shown.ClientRectangle.Contains(bounds))
                fail($"{shown.Text} · {item.Text} {bounds} 창 영역 {shown.ClientRectangle} 밖");
        }
    }

    private static void CheckDialogBounds(WorkspaceWindow owner, List<string> errors)
    {
        void Check(ThemedDialog dialog)
        {
            using (dialog)
            {
                if (!Modal<ThemedDialog>(() => dialog.ShowDialog(owner), shown =>
                {
                    CheckDialogControls(shown, errors.Add);
                })) errors.Add($"{dialog.Text} · 창 표시 실패");
            }
        }
        Check(new AppMessage.MessageDialog("변경한 입력값을 저장할까요?", "저장 확인",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1));
        Check(new CalculationDialog(new("계산 과정", "계산 과정 배치 확인",
            new[] { new CalculationDialog.Step("합계", "합성 검토", "1 + 2", "3") }, 0, Facility: true)));
        Check(new AnalysisToolDialog(Member<TreeView>(owner, "navigation").Nodes));
        Check(new LaneMarkingDialog("SB", 2, 0, true, LaneMarkingDialog.StandardChoices,
            _ => Khcm.Edition2026.SignalTurn.Through, (_, _) => { }));
        Check(new WorkspaceSaveSelection(["신호교차로", "비신호교차로", "회전교차로"]));
    }

    private static async Task CaptureDisplayScale(WorkspaceWindow workspace, string folder, StringBuilder log, bool probe, int highDpi, bool switchesOnly)
    {
        if (Screen.AllScreens.Length != 1)
            throw new InvalidOperationException("배율 검사는 CI의 단일 모니터에서 실행하세요.");
        if (!DisplayScaleNotice.AutomatedSession || DisplayScaleNotice.ShouldWarn(168, DisplayScaleNotice.AutomatedSession) ||
            DisplayScaleNotice.ShouldWarn(144, automated: false) || !DisplayScaleNotice.ShouldWarn(145, automated: false))
            throw new InvalidOperationException("자동 검사에서는 배율 안내를 생략하고, 일반 실행에서는 144 DPI 초과에서만 안내합니다.");
        var runtimeDpi = highDpi == 144 ? 120 : 144;
        var display = DisplayScale.Primary();
        var original = workspace.DeviceDpi;
        using var bounds = new CaptureBounds(workspace);
        var changes = new List<string>();
        var completed = false;
        var basis = new Dictionary<string, (int height, int font)>();
        var errors = new List<string>();
        workspace.DpiChanged += (_, e) => changes.Add($"{e.DeviceDpiOld}→{e.DeviceDpiNew}");
        try
        {
            if (probe)
            {
                await SetDpi(192);
                log.AppendLine("실제 192 DPI 적용을 확인했습니다.");
                completed = true;
                return;
            }
            if (switchesOnly)
            {
                await SetDpi(144);
                await MeasureToolSwitches(folder, log, errors);
                File.WriteAllLines(Path.Combine(folder, "ratios.txt"), errors);
                if (errors.Count > 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
                completed = true;
                return;
            }
            // Exercise the same live transition before the capture sequence.
            await SetDpi(runtimeDpi);
            workspace.Activate();
            await CaptureAt(96, "before");
            await CheckFirstOpenFrames(96,folder,log, errors);
            await CaptureAt(runtimeDpi, "runtime");
            await CheckFirstOpenFrames(runtimeDpi,folder,log, errors);
            await CaptureAt(highDpi, "large");
            await CheckFirstOpenFrames(highDpi,folder,log, errors);
            await CaptureAt(96, "restored");
            if (!changes.Contains($"96→{runtimeDpi}") || !changes.Contains($"{runtimeDpi}→{highDpi}") || !changes.Contains($"{highDpi}→96"))
                throw new InvalidOperationException("실행 중 WM_DPICHANGED 두 방향을 확인하지 못했습니다.");
            foreach (var dpi in new[] { 96, runtimeDpi, highDpi })
            {
                await SetDpi(dpi);
                CheckSaveSelection(workspace, dpi, folder, log);
            }
            File.WriteAllLines(Path.Combine(folder, "ratios.txt"), errors);
            foreach (var error in errors) log.AppendLine($"오류: {error}");
            if (errors.Count > 0) Environment.ExitCode = 1;
            completed = true;
        }
        finally
        {
            display.Restore();
            if (completed) await WaitForDpi(original);
            log.AppendLine($"실제 배율 변경 · 시작 {original} DPI · {string.Join(", ", changes)}");
        }

        async Task SetDpi(int dpi)
        {
            display.Set(dpi);
            await WaitForDpi(dpi);
        }

        async Task WaitForDpi(int dpi)
        {
            for (var attempts = 0; attempts < 50 && workspace.DeviceDpi != dpi; attempts++)
                await Task.Delay(100);
            if (workspace.DeviceDpi != dpi)
                throw new InvalidOperationException($"Windows 배율 {dpi} DPI 요청 후 작업 창은 {workspace.DeviceDpi} DPI입니다.");
        }

        async Task CaptureAt(int dpi, string stage)
        {
            await SetDpi(dpi);
            using (var emptyContext = new AnalysisWindows())
            {
                emptyContext.Start(null);
                using var empty = (WorkspaceWindow)emptyContext.MainForm!;
                empty.CheckEmptyButtons(errors);
            }
            workspace.Activate();
            var area = Screen.FromControl(workspace).WorkingArea;
            workspace.WindowState = FormWindowState.Normal;
            workspace.Location = area.Location;
            foreach (var width in new[] { 1280, 1024 })
            {
                var size = new Size(workspace.LogicalToDeviceUnits(width), workspace.LogicalToDeviceUnits(780));
                bounds.Resize(size);
                if (workspace.Size != size)
                    throw new InvalidOperationException($"{dpi} DPI {width}px 논리 창 크기 설정이 {workspace.Size}로 바뀌었습니다.");
                if (size.Width > area.Width || size.Height > area.Height)
                    log.AppendLine($"데스크톱 {area.Size}에서 {size} 창을 구역별로 캡처합니다. 배율은 {dpi} DPI입니다.");
                foreach (var target in workspace.SnapshotTargets())
                {
                    Form active;
                    try
                    {
                        target.Open();
                        workspace.Activate();
                        await Task.Delay(70);
                        active = workspace.ActiveAnalysis ?? throw new InvalidOperationException("도구가 열리지 않았습니다.");

                        if (stage == "before" && width == 1280 && workspace.SnapshotCommand("편람 예제") is ToolStripDropDownItem { DropDownItems.Count: > 0 } handbook)
                            handbook.DropDownItems[0].PerformClick();
                        active = workspace.ActiveAnalysis ?? throw new InvalidOperationException("도구가 열리지 않았습니다.");
                        var mainTabs = active is SignalWindow ? Member<TabControl>(active, "tabs") :
                            DesktopTheme.Descendants(active).OfType<TabControl>()
                                .FirstOrDefault(tabs => tabs.TabCount > 1 && tabs.TabPages.Cast<TabPage>().Any(p => p.Text is "입력" or "상세 입력"));
                        if (mainTabs is not null) mainTabs.SelectedIndex = active is ITableDocument
                            ? mainTabs.TabPages.IndexOf(mainTabs.TabPages.Cast<TabPage>().Single(p => p.Text == "상세 입력")) : 0;
                        CheckDpiTool(errors, target.Name, () =>
                        {
                            if (mainTabs is not null &&
                                active is ConnectorWindow or WeavingWindow or CorridorWindow or MultilaneWindow or TwoLaneWindow &&
                                mainTabs.Height + active.LogicalToDeviceUnits(125) < active.ClientSize.Height)
                                throw new InvalidOperationException($"탭 본문이 {mainTabs.Height}px로 잘렸습니다.");
                            if (active is SignalWindow && mainTabs?.SelectedTab?.Text != "기본 정보")
                                throw new InvalidOperationException("신호교차로 기본 정보 입력 탭이 표시되지 않았습니다.");
                        });
                    }
                    catch (InvalidOperationException error)
                    {
                        errors.Add($"{target.Name} · {dpi} DPI {stage} {width}px · {error.Message}");
                        continue;
                    }

                    // A slow child DPI update is an assertion, not a reason to discard both captures.
                    for (var attempt = 0; attempt < 10 && active.DeviceDpi != dpi; attempt++)
                        await Task.Delay(50);
                    CheckDpiTool(errors, target.Name, () =>
                    {
                        if (active.DeviceDpi != dpi)
                            throw new InvalidOperationException($"컨트롤이 {dpi} DPI에 맞춰 배치되지 않았습니다. 실제 {active.DeviceDpi} DPI입니다.");
                    });
                    CheckDpiTool(errors, target.Name, () => CheckInputLayout(active, target.Title));
                    if (stage != "restored" && active is SignalWindow optimizer)
                        CheckDpiTool(errors, target.Name, () => CheckSignalOptimizer(workspace, optimizer, dpi, width, folder, log));
                    CheckDpiTool(errors, target.Name, () =>
                    {
                        foreach (var diagram in DesktopTheme.Descendants(active).Where(control => control.Visible &&
                            control is FacilityPreview or ConnectorSketch or WeavingSketch or TwoLaneSketch))
                            if (diagram.Height < diagram.LogicalToDeviceUnits(110))
                                throw new InvalidOperationException($"{target.Title}의 도면 높이 {diagram.Height}px.");
                        foreach (var check in DesktopTheme.Descendants(active).OfType<FacilityCheckBox>().Where(control => control.Visible))
                            if (Math.Min(check.Height, check.Width) < check.LogicalToDeviceUnits(18))
                                throw new InvalidOperationException($"{target.Title}의 체크박스 {check.Size}.");
                    });
                    Measure("입력");
                    await CaptureWindow($"dpi-{dpi}-{stage}-{width}-{target.Name}-input", area);

                    if (workspace.SnapshotCommand("분석 실행") is not { Enabled: true } run) continue;
                    try { await ClickAnalysisCommand(run); }
                    catch (InvalidOperationException error)
                    {
                        errors.Add($"{target.Name} · {dpi} DPI {stage} {width}px 분석 실행 · {error.Message}");
                        continue;
                    }
                    // The columns are fitted to the numbers after the results are shown.
                    for (var attempt = 0; attempt < 40 && DesktopTheme.Descendants(active).OfType<DataGridView>().Any(grid => grid.Visible && grid.ReadOnly &&
                        grid.Rows.Cast<DataGridViewRow>().Any(row => row.Cells.Cast<DataGridViewCell>().Any(cell => cell.Visible && DesktopTheme.NumberWidth(cell) > cell.OwningColumn!.Width))); attempt++)
                        await Task.Delay(50);
                    CheckDpiTool(errors, target.Name, () =>
                    {
                        foreach (var grid in DesktopTheme.Descendants(active).OfType<DataGridView>()
                                     .Where(control => control.Visible && control.ReadOnly))
                        {
                            foreach (DataGridViewRow row in grid.Rows)
                                foreach (DataGridViewCell cell in row.Cells)
                                    if (cell.Visible && DesktopTheme.NumberWidth(cell) > cell.OwningColumn!.Width)
                                        errors.Add($"{target.Name} · {dpi} DPI 숫자 폭 {cell.ColumnIndex}/{row.Index}");
                            if (grid.Rows.Cast<DataGridViewRow>().Any(row => row.Visible && row.Height < grid.Font.Height))
                                throw new InvalidOperationException($"{target.Title} 결과 행이 글자보다 낮습니다.");
                        }
                    });
                    Measure("결과");
                    await CaptureWindow($"dpi-{dpi}-{stage}-{width}-{target.Name}-result", area);

                    void Measure(string page)
                    {
                        workspace.CheckWorkspaceAlignment(errors);
                        var alignmentErrors = new List<string>();
                        CheckAlignment(active, target.Title + page, alignmentErrors);
                        errors.AddRange(alignmentErrors.Select(error => $"{target.Name} · {error}"));
                        var heading = DesktopTheme.Descendants(active).OfType<Label>()
                            .FirstOrDefault(label => label.Visible && label.Text.Contains("2026 도로용량편람 제"));
                        if (heading != null)
                        {
                            var offset = active.PointToClient(heading.PointToScreen(new Point(heading.Padding.Left, heading.Padding.Top))).Y;
                            if (Math.Abs(offset - active.LogicalToDeviceUnits(16)) > active.LogicalToDeviceUnits(3))
                                errors.Add($"{target.Name} · {dpi} DPI {width}px/{page} 제목 위치 {offset}");
                        }
                        var seen = new HashSet<string>();
                        foreach (var c in DesktopTheme.Descendants(active).Where(c => c.Visible))
                        {
                            var kind = c switch
                            {
                                ReferenceField => "입력칸", ComboBox => "콤보", Button => "버튼",
                                RadioButton => "세그먼트", DataGridView { RowCount: > 0 } => "행",
                                GroupBox => "카드 제목", TabControl { TabCount: > 0 } => "탭", _ => null
                            };
                            if (kind == null || !seen.Add(kind)) continue;
                            int height = c switch
                            {
                                ReferenceField field => field.GetRowHeights()[1],
                                TabControl tab => tab.GetTabRect(0).Height,
                                DataGridView table => table.Rows[0].Height,
                                GroupBox => c.Font.Height, _ => c.Height
                            };
                            var key = $"{target.Name}/{width}/{page}/{kind}";
                            if (stage == "before") basis[key] = (height, c.Font.Height);
                            else if (basis.TryGetValue(key, out var baseline))
                            {
                                bool Off(int current, int initial) => Math.Abs(current * 96d / dpi - initial) > initial * .15;
                                if (Off(height, baseline.height) || Off(c.Font.Height, baseline.font))
                                    errors.Add($"{target.Name} · {dpi} DPI {key} {baseline} → ({height}, {c.Font.Height})");
                            }
                        }
                    }
                }
                if (stage != "restored")
                {
                    using var reviewContext = new AnalysisWindows();
                    reviewContext.Start(null);
                    using var review = (WorkspaceWindow)reviewContext.MainForm!;
                    using var reviewBounds = new CaptureBounds(review);
                    review.Location = area.Location;
                    reviewBounds.Resize(size);
                    review.Show();
                    if (width == 1280)
                    {
                        var release = new ReleaseVersion(1, 0, 0, "beta");
                        using var splash = new StartupSplash(release);
                        using var image = splash.RenderSurface(dpi, StartupSplash.Duration);
                        if (!splash.VersionFits) errors.Add($"{dpi} DPI 시작 화면 버전 표시 영역 부족");
                        using var about = new AppMessage.MessageDialog(WorkspaceWindow.AboutText(release),
                            Program.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1);
                        if (!Modal<ThemedDialog>(() => about.ShowDialog(review), shown =>
                        {
                            var label = DesktopTheme.Descendants(shown).OfType<Label>().Single(l => l.Text.Contains(release.DisplayName()));
                            var bounds = shown.RectangleToClient(label.RectangleToScreen(label.ClientRectangle));
                            if (shown.DeviceDpi != dpi || !shown.ClientRectangle.Contains(bounds) ||
                                TextRenderer.MeasureText(label.Text.Split('\n')[0], label.Font).Width > label.Width)
                                errors.Add($"{dpi} DPI 버전 정보 표시 영역 부족");
                        })) errors.Add($"{dpi} DPI 버전 정보 창 표시 실패");
                    }
                    if (dpi == 144 && width == 1280)
                        CheckDialogBounds(review, errors);
                    await CaptureDefaultPhf(review, dpi, width, CaptureReviewWindow, errors);
                    try
                    {
                        review.SnapshotTargets().Single(target => target.Name == nameof(RoundaboutWindow)).Open();
                        review.Activate();
                        var roundabout = (RoundaboutWindow)review.ActiveAnalysis!;
                        if (dpi is 96 or 144 && width == 1280)
                            RoundaboutScreenCheck.CheckBypassEnds((ok, message) =>
                            {
                                if (!ok) errors.Add($"{nameof(RoundaboutWindow)} · {message}");
                            }, review);
                        await CaptureRoundaboutInput(roundabout, dpi, width, CaptureReviewWindow);
                    }
                    catch (InvalidOperationException error)
                    {
                        errors.Add($"{nameof(RoundaboutWindow)} · {error.Message}");
                    }
                    try { await CaptureSignalInput(review, dpi, width, CaptureReviewWindow); }
                    catch (InvalidOperationException error)
                    {
                        errors.Add($"{nameof(SignalWindow)} · {error.Message}");
                    }

                    async Task CaptureReviewWindow(string name)
                    {
                        try { await CaptureWindow(name, area, review, reviewBounds); }
                        catch (InvalidOperationException error)
                        {
                            // A failure in the shared capture machinery is not a tool assertion.
                            throw new IOException($"공통 화면 캡처 실패 · {name}", error);
                        }
                    }
                    workspace.Activate();
                }
            }
        }

        async Task CaptureWindow(string name, Rectangle area, WorkspaceWindow? target = null, CaptureBounds? targetBounds = null)
        {
            target ??= workspace;
            targetBounds ??= bounds;
            var source = target.Bounds;
            if (area.Contains(source))
            {
                Save(target, folder, name, log);
                return;
            }

            // Capture on-screen tiles to include native tab captions and scrolling child controls.
            using var capture = new Bitmap(source.Width, source.Height);
            using var pixels = Graphics.FromImage(capture);
            try
            {
                for (var y = 0; y < source.Height; y += area.Height)
                    for (var x = 0; x < source.Width; x += area.Width)
                    {
                        var position = new Point(area.Left - x, area.Top - y);
                        targetBounds.Move(position);
                        if (target.Location != position)
                            throw new InvalidOperationException($"창 캡처 위치가 {position}에서 {target.Location}으로 변했습니다.");
                        target.Refresh();
                        await Task.Delay(45);
                        var size = new Size(Math.Min(area.Width, source.Width - x), Math.Min(area.Height, source.Height - y));
                        ScreenCaptureGuard.RequireNoUnexpectedDialog(new Rectangle(area.Location, size), target);
                        pixels.CopyFromScreen(area.Location, new Point(x, y), size);
                    }
            }
            finally { targetBounds.Move(source.Location); }

            capture.Save(Path.Combine(folder, name + "-tiled.png"), System.Drawing.Imaging.ImageFormat.Png);
            log.AppendLine("구역별 화면 픽셀 저장 " + name);
            File.WriteAllText(Path.Combine(folder, "log.txt"), log.ToString(), new UTF8Encoding(false));
        }
    }

    private static void CheckInputLayout(Form active, string tool)
    {
        foreach (var panel in DesktopTheme.Descendants(active).OfType<TableLayoutPanel>().Where(panel => panel.Visible))
        {
            var fields = panel.Controls.Cast<Control>().Where(control =>
                control.Visible && control is (ComboBox or NumericUpDown or TextBox or FacilityCheckBox)).ToArray();
            foreach (var field in fields)
            {
                if (!panel.AutoScroll && !panel.ClientRectangle.Contains(field.Bounds))
                    throw new InvalidOperationException($"{tool} · {field.AccessibleName} 입력칸이 구역을 벗어납니다.");
                if (panel.Controls.OfType<Label>().Any(label => label.Visible && field.Bounds.IntersectsWith(label.Bounds)))
                    throw new InvalidOperationException($"{tool} · {field.AccessibleName} 입력칸과 라벨이 겹칩니다.");
            }
        }
        foreach (var title in DesktopTheme.Descendants(active).OfType<Label>().Where(label =>
            label.Visible && label.Text.Contains("· 2026 도로용량편람 제", StringComparison.Ordinal)))
        {
            var measured = TextRenderer.MeasureText(title.Text, title.Font, Size.Empty,
                TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            var area = Size.Subtract(title.ClientSize, title.Padding.Size);
            if (measured.Height > area.Height || measured.Width > area.Width)
                throw new InvalidOperationException($"{tool} · 제목이 잘립니다. 글자 {measured}, 표시 영역 {area}.");
        }
    }

    // Hosted CI monitors can be narrower than the target layout. Keep the real HWND and DPI
    // notifications while allowing a larger layout to be captured across multiple screen tiles.
    private sealed class CaptureBounds : NativeWindow, IDisposable
    {
        private readonly Form form;

        internal CaptureBounds(Form form)
        {
            this.form = form;
            AssignHandle(form.Handle);
        }

        internal void Resize(Size size)
        {
            form.Size = size;
            if (form.Size == size) return;
            const uint noMove = 0x0002, noZOrder = 0x0004, noActivate = 0x0010;
            if (!SetWindowPos(Handle, IntPtr.Zero, 0, 0, size.Width, size.Height, noMove | noZOrder | noActivate))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }

        internal void Move(Point location)
        {
            const uint noSize = 0x0001, noZOrder = 0x0004, noActivate = 0x0010;
            if (!SetWindowPos(Handle, IntPtr.Zero, location.X, location.Y, 0, 0, noSize | noZOrder | noActivate))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            const int getMinMaxInfo = 0x0024;
            if (message.Msg != getMinMaxInfo || message.LParam == IntPtr.Zero) return;
            Marshal.WriteInt32(message.LParam, 32, 8192); // MINMAXINFO.ptMaxTrackSize.x
            Marshal.WriteInt32(message.LParam, 36, 8192); // MINMAXINFO.ptMaxTrackSize.y
        }

        public void Dispose() => ReleaseHandle();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter,
            int x, int y, int width, int height, uint flags);
    }

    // Display configuration queries use the primary CI display's source adapter. The relative scale
    // request is available on recent Windows but is omitted by some virtual display drivers.
    private sealed class DisplayScale(long adapter, uint id, int minimum, int current, int maximum)
    {
        private static readonly int[] DpiChoices = [96, 120, 144, 168, 192, 216, 240, 288, 336, 384, 432, 480];

        internal static DisplayScale Primary()
        {
            const uint active = 2;
            var error = GetDisplayConfigBufferSizes(active, out var pathCount, out var modeCount);
            if (error != 0) throw new InvalidOperationException($"디스플레이 구성 조회 오류 {error}.");
            var paths = new PathInfo[pathCount];
            var modes = new ModeInfo[modeCount];
            error = QueryDisplayConfig(active, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
            if (error != 0 || pathCount != 1)
                throw new InvalidOperationException($"활성 디스플레이 {pathCount}개, 조회 결과 {error}.");
            var source = paths[0];
            var state = new GetScale { Header = new(-3, Marshal.SizeOf<GetScale>(), source.Adapter, source.Id) };
            error = DisplayConfigGetDeviceInfo(ref state);
            if (error != 0) throw new InvalidOperationException($"이 Windows CI 디스플레이의 실배율 조회 오류 {error}.");
            return new(source.Adapter, source.Id, state.Minimum, state.Current, state.Maximum);
        }

        internal void Set(int dpi)
        {
            var index = Array.IndexOf(DpiChoices, dpi);
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(dpi));
            if (index + minimum > maximum)
            {
                try { SetRelative(index + minimum); }
                catch (InvalidOperationException error)
                {
                    throw new InvalidOperationException($"CI 디스플레이가 {dpi} DPI를 지원하지 않습니다.", error);
                }
                return;
            }
            SetRelative(index + minimum);
        }

        internal void Restore() => SetRelative(current);

        private void SetRelative(int value)
        {
            var scale = new SetScale { Header = new(-4, Marshal.SizeOf<SetScale>(), adapter, id), Relative = value };
            var error = DisplayConfigSetDeviceInfo(ref scale);
            if (error != 0) throw new InvalidOperationException($"이 Windows CI 디스플레이의 실배율 변경 오류 {error}.");
        }

        [StructLayout(LayoutKind.Explicit, Size = 72)]
        private struct PathInfo
        {
            [FieldOffset(0)] public long Adapter;
            [FieldOffset(8)] public uint Id;
        }

        [StructLayout(LayoutKind.Explicit, Size = 64)]
        private struct ModeInfo;

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct DeviceHeader(int kind, int bytes, long adapter, uint id)
        {
            public int Kind = kind;
            public int Bytes = bytes;
            public long Adapter = adapter;
            public uint Id = id;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct GetScale
        {
            public DeviceHeader Header;
            public int Minimum, Current, Maximum;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct SetScale
        {
            public DeviceHeader Header;
            public int Relative;
        }

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out uint paths, out uint modes);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref uint paths, [Out] PathInfo[] pathInfo,
            ref uint modes, [Out] ModeInfo[] modeInfo, IntPtr topology);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref GetScale request);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigSetDeviceInfo(ref SetScale request);
    }
}
