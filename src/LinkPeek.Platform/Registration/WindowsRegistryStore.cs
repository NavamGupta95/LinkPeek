using LinkPeek.Core.Registration;
using Microsoft.Win32;

namespace LinkPeek.Platform.Registration;

/// <summary>
/// Windows HKCU registry implementation of <see cref="IRegistryStore"/>.
/// </summary>
public sealed class WindowsRegistryStore : IRegistryStore
{
    /// <inheritdoc />
    public void SetCurrentUserString(string subKeyPath, string? valueName, string value)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(subKeyPath, writable: true)
            ?? throw new InvalidOperationException("Unable to open HKCU subkey.");
        key.SetValue(valueName, value, RegistryValueKind.String);
    }

    /// <inheritdoc />
    public void DeleteCurrentUserValue(string subKeyPath, string valueName)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(subKeyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }

    /// <inheritdoc />
    public void DeleteCurrentUserSubKeyTree(string subKeyPath)
    {
        Registry.CurrentUser.DeleteSubKeyTree(subKeyPath, throwOnMissingSubKey: false);
    }

    /// <inheritdoc />
    public string? GetCurrentUserString(string subKeyPath, string? valueName)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(subKeyPath, writable: false);
        return key?.GetValue(valueName) as string;
    }
}
