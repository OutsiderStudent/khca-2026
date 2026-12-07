param([int] $MinWidth = 1280, [int] $MinHeight = 850)

# Ask the Windows display driver for a larger real desktop before taking screen pixels.
# Hosted runners that decline still run the layout checks at simulated viewport widths.
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class CheckDesktopMode {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettings(string device, int mode, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettings(IntPtr data, int flags);
    public static bool TryWide(int minWidth, int minHeight) {
        var data = Marshal.AllocHGlobal(220);
        try {
            for (int i = 0; ; i++) {
                Marshal.Copy(new byte[220], 0, data, 220);
                Marshal.WriteInt16(data, 68, 220); // DEVMODEW.dmSize
                if (!EnumDisplaySettings(null, i, data)) return false;
                int width = Marshal.ReadInt32(data, 172), height = Marshal.ReadInt32(data, 176);
                if (width >= minWidth && height >= minHeight && Marshal.ReadInt32(data, 168) >= 24 &&
                    ChangeDisplaySettings(data, 2) == 0 && ChangeDisplaySettings(data, 0) == 0)
                    return true;
            }
        } finally { Marshal.FreeHGlobal(data); }
    }
}
'@
Write-Output "Windows wide desktop: $([CheckDesktopMode]::TryWide($MinWidth, $MinHeight))"
