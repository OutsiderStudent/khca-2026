using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class Beta51FollowupCheck
{
    private static async Task CheckUTurnColumns(SignalWindow signal, WorkspaceWindow workspace, string output, Action<bool, string> require)
    {
        const SignalDirection sb = SignalDirection.Southbound, wb = SignalDirection.Westbound;
        var input = SignalExamples.FourLegBlank();
        Call(signal, "LoadInput", input, null);
        var tabs = Field<TabControl>(signal, "tabs");
        var traffic = Field<TabPage>(signal, "trafficPage");
        var grid = Field<TrafficVolumeGrid>(signal, "volumeMatrix");
        void Select(SignalDirection direction)
        {
            tabs.SelectedTab = traffic;
            Call(signal, "SelectTrafficDirection", direction);
        }

        SignalApproach South() => ((SignalInput)Call(signal, "ReadInput")!).Approaches.Single(approach => approach.Direction == sb);
        void Pick(SignalTurn turn)
        {
            using var picker = (LaneMarkingDialog)Call(signal, "CreateLaneMarkingDialog", sb, 0, false)!;
            picker.Pick(turn);
        }

        Select(sb);
        await Task.Delay(160);
        require(grid.Columns.GetColumnCount(DataGridViewElementStates.Visible) == 3 && !grid.Columns[0].Visible,
            "4지 SB · 유턴 차로 없을 때 좌·직·우 3열");
        Capture(workspace.Bounds, Path.Combine(output, "01-no-u-turn-lane.png"));
        Pick(SignalTurn.Left | SignalTurn.UTurn);
        require(grid.Columns.GetColumnCount(DataGridViewElementStates.Visible) == 4 && grid.Columns[0].Visible,
            "4지 SB · 차로를 좌·유턴으로 변경하면 유턴 열 즉시 표기");
        await Task.Delay(160);
        Capture(workspace.Bounds, Path.Combine(output, "02-u-turn-lane.png"));
        Select(wb);
        require(!grid.Columns[0].Visible, "4지 WB · 유턴 열은 접근로별로 판정");
        Select(sb);
        grid[0, 0].Value = "37";
        grid[0, 1].Value = "5";
        grid[0, 2].Value = "3";
        require(South().UTurn.Total == 45, "유턴 교통량 세 차종 합계 45대/시");

        var previous = AppMessage.Automatic;
        string? warning = null;
        try
        {
            AppMessage.Automatic = (text, _) => { warning = text; return DialogResult.Cancel; };
            Pick(SignalTurn.Left);
            require(warning?.Contains("SB 유턴 45대/시", StringComparison.Ordinal) == true &&
                South().Lanes[0].Turns == (SignalTurn.Left | SignalTurn.UTurn) && South().UTurn.Total == 45 && grid.Columns[0].Visible,
                "마지막 유턴 표시 해제 취소 · 확인창 목록, 차로와 교통량 유지");

            AppMessage.Automatic = null;
            using var timer = new System.Windows.Forms.Timer { Interval = 100 };
            timer.Tick += (_, _) =>
            {
                if (Form.ActiveForm is not AppMessage.MessageDialog dialog) return;
                timer.Stop();
                Capture(workspace.Bounds, Path.Combine(output, "03-confirm-clear.png"), dialog);
                dialog.DialogResult = DialogResult.OK;
            };
            timer.Start();
            Pick(SignalTurn.Left);
            require(South().Lanes[0].Turns == SignalTurn.Left && South().UTurn.Total == 0 && !grid.Columns[0].Visible,
                "마지막 유턴 표시 해제 확인 · 세 차종 0, 유턴 열 숨김");

            var invalid = input with
            {
                Name = "유턴 차로 없는 기존 파일",
                Approaches = input.Approaches.Select(approach => approach.Direction == sb
                    ? approach with { UTurn = new(37, 3, 5) } : approach).ToArray(),
            };
            var source = Path.Combine(output, invalid.Name + ".khcm26");
            SignalFiles.Write(source, invalid);
            string? message = null;
            AppMessage.Automatic = (text, buttons) =>
            {
                message = text;
                return buttons == MessageBoxButtons.YesNoCancel ? DialogResult.No : DialogResult.OK;
            };
            signal.Open(source);
            Select(sb);
            await Task.Delay(160);
            require(message?.Contains("유턴 차로가 없는 접근로에 유턴 교통량이 있습니다", StringComparison.Ordinal) == true &&
                message.Contains("SB 유턴 45대/시", StringComparison.Ordinal) &&
                grid.Columns[0].Visible && grid[0, 0].ErrorText.Length > 0 && South().UTurn.Total == 45,
                "유턴 차로 없는 기존 파일 · 값 유지, 열과 오류 표시");
            Capture(workspace.Bounds, Path.Combine(output, "04-imported-error.png"));
            var notice = message;
            require(Call(signal, "TryRun") is false && message == notice, "유턴 차로 없는 교통량 · 같은 목록으로 분석 차단");
            require(Call(signal, "Save", false) is true &&
                SignalFiles.Read(source).Approaches.Single(approach => approach.Direction == sb).UTurn.Total == 45,
                "유턴 오류 파일 저장 · 입력값 보존");
            grid[0, 0].Value = "0";
            grid[0, 1].Value = "0";
            grid[0, 2].Value = "0";
            await Task.Delay(100);
            require(!grid.Columns[0].Visible && South().UTurn.IsEmpty(), "기존 유턴 교통량을 0으로 정정하면 열 숨김");

            var exchange = Path.Combine(output, "synthetic-u-turn.khcs");
            var valid = input with
            {
                Stages = input.Stages.Select(stage => stage with { Green = 30, MinimumGreen = 0 }).ToArray(),
            };
            SignalFiles.WriteOfficial(exchange, valid);
            require(SignalFiles.Read(exchange).Approaches.Single(approach => approach.Direction == sb).UTurn.IsEmpty(),
                "차로 없는 유턴 교통량은 KHCS 왕복에서 0");
            var lines = File.ReadAllLines(exchange);
            var section = Array.IndexOf(lines, "[Volumes]");
            require(section >= 0, "합성 KHCS · Volumes 섹션 확인");
            var volumeRow = section + 1;
            var fields = lines[volumeRow].Split('|');
            require(fields[0] == "1" && fields.Skip(1).Take(3).All(value => value == "0"),
                "합성 KHCS · SB 유턴 교통량 세 칸이 0");
            fields[1] = "37"; fields[2] = "3"; fields[3] = "5";
            lines[volumeRow] = string.Join('|', fields);
            File.WriteAllLines(exchange, lines);
            signal.Open(exchange);
            Select(sb);
            require(message?.Contains("SB 유턴 45대/시", StringComparison.Ordinal) == true &&
                grid.Columns[0].Visible && grid[0, 0].ErrorText.Length > 0 && South().UTurn.Total == 45 &&
                Call(signal, "TryRun") is false,
                "유턴 차로 없는 KHCS 교환 파일 · 원래 값과 오류 표시, 분석 차단");
        }
        finally { AppMessage.Automatic = previous; }
    }
}
