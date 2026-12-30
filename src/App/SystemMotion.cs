using System;
using System.Runtime.InteropServices;

namespace ReDownload;

/// <summary>Whether Windows has "Animation effects" on (Settings > Accessibility > Visual effects).</summary>
internal static class SystemMotion
{
    private const uint GetClientAreaAnimation = 0x1042;

    public static bool IsEnabled =>
        !OperatingSystem.IsWindows()
        || !SystemParametersInfo(GetClientAreaAnimation, 0, out var enabled, 0)
        || enabled;

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    private static extern bool SystemParametersInfo(uint action, uint param, out bool value, uint flags);
}
