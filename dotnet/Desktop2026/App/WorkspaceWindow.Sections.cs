using Khcm.Edition2026;

namespace Khcm.Desktop;

internal sealed partial class WorkspaceWindow
{
    internal string SectionTitle(Form form) => TabTitle(form);

    internal void ImportSections(Form source, SectionImport data, string title)
    {
        // Prepare fresh tabs first. Only the invoking table may be reused, and only if still empty.
        var created=new List<Form>();
        var pending=new List<Form>();
        SectionTableView? reused=null;
        bool background=OpenInBackground;
        try
        {
            OpenInBackground=true;
            bool highway=source is HighwayWindow;
            foreach(bool freeway in new[]{!highway,highway})
            {
                var rows=freeway ? data.Highway : data.Multilane;
                if(rows.Length==0) continue;
                Form target;
                if(freeway==highway && source==ActiveAnalysis && source is IAnalysisDocument { IsDirty:false }
                    && source is ISectionDocument { ActiveTable: { } table } && table.Snapshot().Length==0)
                {
                    target=source;
                    reused=table;
                }
                else
                {
                    target=freeway ? GetAnalysis(()=>new HighwayWindow(owner,null),DocumentReuse.Fresh)
                        : GetAnalysis(()=>new MultilaneWindow(owner,null),DocumentReuse.Fresh);
                    created.Add(target);
                }
                ((ISectionDocument)target).ActiveTable!.LoadRows(rows);
                pending.Add(target);
            }
        }
        catch
        {
            foreach(var form in created) form.Close();
            reused?.LoadRows([]);
            throw;
        }
        finally { OpenInBackground=background; }

        foreach(var form in pending)
        {
            openSources.Remove(form);
            ((ITableDocument)form).MarkImported(title);
        }
        if(pending.Count>0)
        {
            ShowAnalysis(pending[^1]);
            RefreshTabs();
            UpdateSidebar();
        }
    }

    // A table that is still empty takes the rows. Otherwise they open in a new tab.
    internal void ImportTables(Form source, FacilityImport[] data, string title)
    {
        var target=(IFacilityTableDocument)source;
        bool reuse=source==ActiveAnalysis && source is IAnalysisDocument { IsDirty:false } && target.ResultTable!=null
            && target.Tables.All(table=>table.Snapshot().Length==0);
        bool background=OpenInBackground;
        Form form=source;
        try
        {
            OpenInBackground=true;
            if(!reuse) form=target.OpenFresh(this);
            foreach(var (table,item) in ((IFacilityTableDocument)form).Tables.Zip(data)) table.LoadRows(item.Rows);
        }
        catch
        {
            if(!reuse && form!=source) form.Close();
            throw;
        }
        finally { OpenInBackground=background; }
        openSources.Remove(form);
        ((ITableDocument)form).MarkImported(title);
        ShowAnalysis(form);
        RefreshTabs();
        UpdateSidebar();
    }
}
