namespace LinkPeek.Core.Registration;

/// <summary>
/// Registers and unregisters LinkPeek as an HTTP/HTTPS browser candidate under HKCU only.
/// Never touches UserChoice.
/// </summary>
public sealed class DefaultBrowserRegistrar
{
    public const string ProgId = "LinkPeekURL";
    public const string AppId = "LinkPeek";

    private const string ProgIdPath = @"Software\Classes\" + ProgId;
    private const string ClientPath = @"Software\Clients\StartMenuInternet\" + AppId;
    private const string CapabilitiesPath = ClientPath + @"\Capabilities";
    private const string RegisteredApplicationsPath = @"Software\RegisteredApplications";

    private readonly IRegistryStore _registry;

    public DefaultBrowserRegistrar(IRegistryStore registry)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    }

    /// <summary>
    /// Registers LinkPeek's HKCU ProgId, Capabilities, and RegisteredApplications entries.
    /// </summary>
    public void Register(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

        string command = $"\"{executablePath}\" \"%1\"";
        string icon = $"\"{executablePath}\",0";

        _registry.SetCurrentUserString(ProgIdPath, null, "LinkPeek URL");
        _registry.SetCurrentUserString(ProgIdPath, "URL Protocol", string.Empty);
        _registry.SetCurrentUserString(ProgIdPath + @"\DefaultIcon", null, icon);
        _registry.SetCurrentUserString(ProgIdPath + @"\shell\open\command", null, command);

        _registry.SetCurrentUserString(ClientPath, null, "LinkPeek");
        _registry.SetCurrentUserString(CapabilitiesPath, "ApplicationName", "LinkPeek");
        _registry.SetCurrentUserString(CapabilitiesPath, "ApplicationDescription", "InPrivate, ad-blocked link-peek browser");
        _registry.SetCurrentUserString(CapabilitiesPath + @"\URLAssociations", "http", ProgId);
        _registry.SetCurrentUserString(CapabilitiesPath + @"\URLAssociations", "https", ProgId);
        _registry.SetCurrentUserString(ClientPath + @"\DefaultIcon", null, icon);
        _registry.SetCurrentUserString(ClientPath + @"\shell\open\command", null, command);

        _registry.SetCurrentUserString(RegisteredApplicationsPath, AppId, CapabilitiesPath);
    }

    /// <summary>
    /// Removes exactly the HKCU entries added by <see cref="Register"/>.
    /// </summary>
    public void Unregister()
    {
        _registry.DeleteCurrentUserValue(RegisteredApplicationsPath, AppId);
        _registry.DeleteCurrentUserSubKeyTree(ClientPath);
        _registry.DeleteCurrentUserSubKeyTree(ProgIdPath);
    }

    /// <summary>
    /// Returns <see langword="true"/> if LinkPeek is currently registered under HKCU\Software\RegisteredApplications.
    /// </summary>
    public bool IsRegistered()
    {
        string? value = _registry.GetCurrentUserString(RegisteredApplicationsPath, AppId);
        return string.Equals(value, CapabilitiesPath, StringComparison.OrdinalIgnoreCase);
    }
}
