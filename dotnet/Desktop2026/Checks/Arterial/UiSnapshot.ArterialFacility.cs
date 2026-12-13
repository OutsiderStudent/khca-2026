using System.Reflection;
using System.Text;
using System.IO.Compression;
using System.Xml.Linq;
using Khcm.Edition2026;

namespace Khcm.Desktop;

internal static partial class UiSnapshot
{
    private static bool ApplyArterialBoundary(Form active)
    {
        var input = ArterialExamples.Load(1);
        var result = ArterialAnalysis.Calculate(input);
        var boundary = result.SpeedBoundaries[2];
        var speed = Math.Ceiling(boundary * 100) / 100 + .001;
        if (ResultNumber.PreserveBand(speed, 1, result.SpeedBoundaries, ResultMeasure.HigherInclusive).Digits <= 1) return false;
        var grid = Member<DataGridView>(active, "samples");
        foreach (DataGridViewRow row in grid.Rows)
            if (!row.IsNewRow) { row.Cells[1].Value = 3.6 * result.Length / speed; row.Cells[2].Value = null; }
        return true;
    }
}
