namespace Khcm.Desktop;

// An analysis window as one document tab of the workspace (user request 2026-12-01: several analyses of a tool open
// at once as tabs at the bottom). The workspace reads these to name the tab, to find a file that is already open
// and to reuse an untouched new analysis when a file is opened.
internal interface IAnalysisDocument
{
    // The .khcm26 file the analysis was opened from or saved to; null for a new analysis or an imported file.
    string? DocumentPath { get; }

    // Changed since it was opened or saved.
    bool IsDirty { get; }

    // A name the user gave the analysis (신호교차로: 교차로명). Null or empty uses the file name.
    string? DocumentName => null;
}
