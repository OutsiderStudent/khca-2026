using static Khcm.Edition2026.SectionField;

namespace Khcm.Edition2026;

// Track the source independently of the rows retained in each destination.
internal sealed class SectionSheetFilter(SectionLayout layout)
{
    private string route="", lastRoute="";
    private bool filtered;
    private SectionRow? previous;
    internal string RoadName { get; private set; } = "";
    internal int WrongRoad { get; private set; }
    internal int Interrupted { get; private set; }

    internal void Blank()
    {
        RoadName=route=lastRoute="";
        previous=null;
        filtered=false;
    }

    internal bool Keep(SectionRow source, string road)
    {
        if(road!="") RoadName=road;
        if(source.ContainsKey(Route)) route=source.Text(Route);
        previous=source.Resolve(previous);
        if(RoadName!="" && (RoadName=="고속국도")!=layout.IsFreeway) WrongRoad++;
        else if(layout.IsFreeway && previous.Interrupted) Interrupted++;
        else return true;
        filtered=true;
        return false;
    }

    internal void Restore(SectionRow row, SectionRow? above)
    {
        if(filtered && previous!=null)
        {
            if(route!=lastRoute && route!="") row.Put(Route,route);
            var applied=layout.Resolve(row,above);
            foreach(var f in SectionRow.Inherited)
                if(layout.Accepts(f) && previous.ContainsKey(f) && previous.Text(f)!=applied.Text(f))
                    row.Put(f,previous.Text(f));
        }
        lastRoute=route;
    }
}
