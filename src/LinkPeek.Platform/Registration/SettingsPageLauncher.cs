using System.Diagnostics;

namespace LinkPeek.Platform.Registration;

/// <summary>
/// Opens the Windows Default Apps settings page so the user can choose LinkPeek as their default browser.
/// </summary>
public static class SettingsPageLauncher
{
    public static void OpenDefaultAppsSettings()
    {
        ProcessStartInfo psi = new("ms-settings:defaultapps")
        {
            UseShellExecute = true
        };
        Process.Start(psi);
    }
}
