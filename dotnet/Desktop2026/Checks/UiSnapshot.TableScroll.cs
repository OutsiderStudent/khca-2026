using System.Text;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    // 가로 막대가 생기면 세로 막대도 필요해지는 크기에서 표 폭이 두 값을 끝없이 오가 창이 멈췄다(2026-12-29).
    // 그 경계를 1픽셀씩 지나며 폭이 자리를 잡는지 본다.
    private static void CheckTableScrollSettles(StringBuilder log)
    {
        int bar = SystemInformation.VerticalScrollBarWidth, tried = 0, most = 0;
        var restless = new List<string>();
        using var window = new Form { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-3000, -3000), ClientSize = new Size(700, 500) };
        for (var across = -2; across <= bar + 2; across += 2)
            for (var down = -2; down <= bar + 2; down += 2)
            {
                // 열 600, 머리글 30 + 줄 10개 × 24
                var frame = new Panel { Size = new Size(600 - across, 270 + down) };
                var grid = new DataGridView
                {
                    Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, RowHeadersVisible = false, AllowUserToAddRows = false,
                    ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing, ColumnHeadersHeight = 30,
                };
                grid.RowTemplate.Height = 24;
                for (var i = 0; i < 6; i++) grid.Columns.Add(new DataGridViewTextBoxColumn { Width = 100 });
                grid.Rows.Add(10);
                frame.Controls.Add(grid);
                var changes = 0;
                grid.SizeChanged += (_, _) => { if (++changes == 200) grid.ScrollBars = ScrollBars.None; };
                AutoHideScroll.Attach(grid);
                window.Controls.Add(frame);
                if (!window.Visible) window.Show();
                Application.DoEvents();
                tried++;
                most = Math.Max(most, changes);
                if (changes > 6) restless.Add($"{frame.Width}x{frame.Height} {changes}회");
                window.Controls.Remove(frame);
                frame.Dispose();
            }
        log.AppendLine($"표 스크롤 막대 경계 {tried}개 크기 · 폭 변경 최대 {most}회 · 반복 {restless.Count}곳");
        if (restless.Count > 0) throw new InvalidOperationException($"표 폭이 자리를 잡지 못했습니다: {string.Join(", ", restless.Take(5))}");
    }
}
