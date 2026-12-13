using System.Globalization;
using System.Text;
using Khcm.Edition2026;

namespace Khcm.Desktop;


internal sealed partial class SignalWindow
{
    private Control BuildBasic()
    {
        var panel = Stack();
        panel.SuspendLayout();
        panel.Padding = new Padding(12);
        var fields = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 3, Padding = new Padding(10, 7, 0, 0) };
        fields.SuspendLayout();
        for (var col = 0; col < fields.ColumnCount; col++)
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / fields.ColumnCount));
        var surveyTimes = new TableLayoutPanel { AutoSize = true, ColumnCount = 5, RowCount = 1, Margin = Padding.Empty };
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        surveyTimes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        separateSurvey.Anchor = AnchorStyles.Left;
        surveyStart.Anchor = surveyEnd.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        surveyTimes.Controls.Add(separateSurvey, 0, 0);
        surveyTimes.Controls.Add(new Label { Text = "시작", AutoSize = true, Anchor = AnchorStyles.Left }, 1, 0);
        surveyTimes.Controls.Add(surveyStart, 2, 0);
        surveyTimes.Controls.Add(new Label { Text = "종료", AutoSize = true, Anchor = AnchorStyles.Left }, 3, 0);
        surveyTimes.Controls.Add(surveyEnd, 4, 0);
        (string Label, Control Editor)[] inputs = [
            ("교차로명", name), ("조사자명", surveyor), ("조사일자", surveyDate),
            ("분석자명", analyst), ("분석일자", analysisDate), ("분석시간대", hour),
            ("출발손실시간 (초)", loss), ("진입신호 연장시간 (초)", extension), ("분석기간 (시간)", period)];
        for (var i = 0; i < inputs.Length; i++)
            fields.Controls.Add(new ReferenceField(inputs[i].Label, inputs[i].Editor, i), i % 3, i / 3);
        foreach (var editor in BasicTimingEditors)
            editor.TextChanged += (_, _) => ReferenceField.Of(editor).SetValidationMessage(BasicTimingMessage(editor));
        var survey = new ReferenceField("조사시간", surveyTimes, inputs.Length);
        fields.Controls.Add(survey, 0, 3);
        fields.SetColumnSpan(survey, 2);
        // Pedestrian green estimated from the crosswalk length while ‘우회전 보행녹색’ is unchecked (user decision 2026-12-01).
        walkingSpeed.SelectedIndex = 0;
        walkingSpeed.SelectedIndexChanged += (_, _) => Changed();
        fields.Controls.Add(new ReferenceField("보행속도", walkingSpeed, inputs.Length + 1), 2, 3);
        walkingSpeed.AccessibleDescription = "보행녹색 추정에 사용합니다. 7초에 횡단보도 길이를 보행속도로 나눈 시간을 더합니다.";
        fields.ResumeLayout(true);
        panel.Controls.Add(new RoundedGroupBox { Text = "교차로 기본 정보", Dock = DockStyle.Top, AutoSize = true, Controls = { fields } });
        panel.Controls.Add(singlePointSurveyNote);
        var specialRows = Specials.Select(special =>
        {
            var toggle = new ToggleSwitch { Text = special.Input, Tag = special.Input };
            specialChecks[special.Input] = toggle;
            toggle.CheckedChanged += (_, _) => SpecialToggled(special, toggle);
            return (toggle, special.When);
        }).ToArray();
        panel.Controls.Add(SpecialInputCard.Build(Font, specialRows));
        // Analysis order and when the special inputs are needed (user request 2026-11-30).
        var flow = new AnalysisFlowChart(
            ("기본 정보", "분석기간 · 출발손실\n진입연장"),
            ("접근로·차로", "차로 구성 · 노면표시\n기하구조"),
            ("현시 시간·이동", "현시별 이동류\n신호시간"),
            ("교통량·기타", "차종별 교통량\n도착률 · 상류 포화도"),
            ("분석 실행", "F5"),
            ("분석 결과", "용량 · 평균접근지체\n서비스수준"));
        panel.Controls.Add(new RoundedGroupBox { Text = "분석 순서", Dock = DockStyle.Top, AutoSize = true, Controls = { flow } });
        panel.ResumeLayout(true);
        return panel;
    }

    private const string AnalysisTimeError = "분석시간대는 HH:mm~HH:mm 형식의 1시간 구간이어야 합니다.";

    private Control[] BasicTimingEditors => [hour, loss, extension, period];

    private string? BasicTimingMessage(Control editor)
    {
        if (editor == hour)
            return SurveyTimeEditor.TryReadStart(editor.Text, out _) ? null : AnalysisTimeError;
        var name = editor.AccessibleName;
        if (!TrySignalNumber(editor.Text, out var value)) return $"{name}은 숫자여야 합니다.";
        if (editor == period)
            return value is >= .05 and <= 4 ? null : $"{name}은 0.05 이상 4 이하여야 합니다.";
        return value is >= 0 and <= 10 ? null : $"{name}은 0 이상 10 이하여야 합니다.";
    }

    private bool ConfirmBasicTiming()
    {
        var errors = BasicTimingEditors.Select(editor => (Editor: editor, Message: BasicTimingMessage(editor)))
            .Where(error => error.Message is not null).ToArray();
        if (errors.Length == 0) return true;
        foreach (var (editor, message) in errors) ReferenceField.Of(editor).SetValidationMessage(message);
        var first = errors[0];
        AppMessage.Show(this, $"입력 오류 {errors.Length}개\n{first.Message}", "입력 및 파일 확인", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        tabs.SelectedIndex = 0;
        first.Editor.Focus();
        return false;
    }

    private SignalInput ReadBasic(IReadOnlyList<SignalApproach> approaches)
    {
        if (!SurveyTimeEditor.TryReadStart(hour.Text, out var time))
            throw new InvalidDataException(AnalysisTimeError);
        return new SignalInput
        {
            CrossRoadA = legacyCrossRoads.A, CrossRoadB = legacyCrossRoads.B, CrossRoadC = legacyCrossRoads.C,
            Name = name.Text, Surveyor = surveyor.Text, Analyst = analyst.Text, Hour = time.Hour, HourMinute = time.Minute,
            SurveyWindow = separateSurvey.Checked ? new(surveyStart.Text, surveyEnd.Text) : null,
            SinglePointSurveyTime = singlePointSurveyTime,
            SurveyDate = DateOnly.FromDateTime(surveyDate.Value),
            SurveyDateOmitted = surveyDate.ShowCheckBox && !surveyDate.Checked,
            AnalysisDate = DateOnly.FromDateTime(analysisDate.Value),
            StartupLoss = Parse(loss.Text, loss.AccessibleName!), Extension = Parse(extension.Text, extension.AccessibleName!),
            AnalysisPeriod = Parse(period.Text, period.AccessibleName!),
            PedestrianWalkingSpeed = walkingSpeed.SelectedIndex > 0 ? WalkingSpeeds[walkingSpeed.SelectedIndex].Speed : null,
            Approaches = approaches,
            AutomaticPedestrianGreen = !UsesSurveyedPedestrianGreens && approaches.Any(approach =>
                approach.CrosswalkSignalized != false && (approach.CrosswalkMetres > 0 || approach.CrosswalkSignalized == true)),
        };
    }

    private void LoadBasic(SignalInput input)
    {
        name.Text = input.Name;
        legacyCrossRoads = (input.CrossRoadA, input.CrossRoadB, input.CrossRoadC);
        analyst.Text = input.Analyst;
        surveyor.Text = input.Surveyor;
        loss.Text = F(input.StartupLoss);
        extension.Text = F(input.Extension);
        period.Text = F(input.AnalysisPeriod);
        hour.Text = SurveyTimeEditor.Display(new TimeOnly(input.Hour, input.HourMinute));
        hour.SelectionLength = 0;
        var speedIndex = Array.FindIndex(WalkingSpeeds, item => Math.Abs(item.Speed - (input.PedestrianWalkingSpeed ?? 1.0)) < 1e-9);
        walkingSpeed.SelectedIndex = speedIndex >= 0 ? speedIndex : 0;
        surveyStart.Text = input.SurveyWindow?.Start ?? "";
        surveyEnd.Text = input.SurveyWindow?.End ?? "";
        separateSurvey.Checked = input.SurveyWindow is not null;
        singlePointSurveyTime = input.SinglePointSurveyTime;
        singlePointSurveyNote.Visible = !string.IsNullOrWhiteSpace(singlePointSurveyTime);
        singlePointSurveyNote.Text = singlePointSurveyNote.Visible
            ? $"결합부 원본 조사시간 · {singlePointSurveyTime}"
            : "";
        surveyDate.ShowCheckBox = input.SurveyDateOmitted;
        SetDate(surveyDate, input.SurveyDate);
        surveyDate.Checked = !input.SurveyDateOmitted;
        SetDate(analysisDate, input.AnalysisDate);
    }
}
