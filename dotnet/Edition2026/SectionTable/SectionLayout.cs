using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

// Physical column indices in the grid and clipboard never depend on the pinned LOS display position.
public sealed class SectionLayout
{
    public static readonly SectionLayout Multilane = new(false, Enum.GetValues<SectionField>().Where(f=>f<=Grade).ToArray());
    public static readonly SectionLayout Freeway = new(true,
        [Number,Route,Segment,Area,Lanes,Design,Daily,K,D,Hour,Phf,Middle,Peak,Ratio,Density,Grade]);

    public bool IsFreeway { get; }
    public IReadOnlyList<SectionField> Fields { get; }
    public int FirstResult { get; }

    private SectionLayout(bool freeway,SectionField[] fields)
    {
        IsFreeway=freeway;
        Fields=Array.AsReadOnly(fields);
        FirstResult=Array.IndexOf(fields,Peak);
    }

    // The view appends its button column, then sets DisplayIndex after Design.
    internal bool DataColumn(int index) => index>=0 && index<Fields.Count;

    public bool Accepts(SectionField f) => f>=Light ? (IsFreeway ? f is <=Other or OpenLanes or WorkLength : f<=Maximum) :
        f>Number && f<Peak && Fields.Contains(f);

    public SectionRow Resolve(SectionRow source,SectionRow? above)
    {
        var row=source.Resolve(above);
        if(IsFreeway)
        {
            row[Road]="고속국도";
            row[Flow]="연속류";
        }
        return row;
    }
}
