using System;
using System.IO;
using System.Runtime.Versioning;
using System.Security;
using System.Text.Json;
using Microsoft.Win32;

namespace ReDownload;

/// <summary>
/// Tells Chrome that ReDownload may be started by its extension. Chrome looks in the registry for the path of a small
/// JSON file, and that file says where the app is and which extension may use it.
/// Everything is stored for the current user only, so it needs no administrator rights.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class BrowserConnection
{
    private const string HostName = "redownload.bridge"; // the extension asks for this name

    // Edge and other browsers based on Chrome look here too
    private const string RegistryKey = @"Software\Google\Chrome\NativeMessagingHosts\" + HostName;

    // C:\Users\<you>\AppData\Local\ReDownload\browser-bridge.json
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ReDownload", "browser-bridge.json");

    /// <summary>Runs at every start, so Chrome also finds the app again after you moved it.</summary>
    public static void Register()
    {
        try
        {
            Write();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            // The app works without Chrome, and the extension says it isn't connected
        }
    }

    private static void Write()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(new
        {
            name = HostName,
            description = "Opens links from the ReDownload extension",
            path = Environment.ProcessPath,
            type = "stdio",
            allowed_origins = new[] { BrowserBridge.ExtensionOrigin },
        }));
        using var key = Registry.CurrentUser.CreateSubKey(RegistryKey);
        key.SetValue(null, FilePath);
    }
}
