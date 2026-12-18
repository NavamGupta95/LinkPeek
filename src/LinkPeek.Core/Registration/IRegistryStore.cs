namespace LinkPeek.Core.Registration;

/// <summary>
/// Minimal HKCU registry abstraction so default-browser registration can be unit-tested without touching the real Windows registry.
/// </summary>
public interface IRegistryStore
{
    /// <summary>
    /// Sets a string value under HKCU\<paramref name="subKeyPath"/>, creating the key if needed.
    /// </summary>
    /// <param name="subKeyPath">Relative path under HKCU.</param>
    /// <param name="valueName">Value name, or <see langword="null"/> for the default value.</param>
    /// <param name="value">String value to write.</param>
    void SetCurrentUserString(string subKeyPath, string? valueName, string value);

    /// <summary>
    /// Deletes a named value under HKCU\<paramref name="subKeyPath"/> if it exists.
    /// </summary>
    void DeleteCurrentUserValue(string subKeyPath, string valueName);

    /// <summary>
    /// Recursively deletes HKCU\<paramref name="subKeyPath"/> if it exists.
    /// </summary>
    void DeleteCurrentUserSubKeyTree(string subKeyPath);

    /// <summary>
    /// Reads a string value under HKCU\<paramref name="subKeyPath"/> if it exists.
    /// </summary>
    string? GetCurrentUserString(string subKeyPath, string? valueName);
}
