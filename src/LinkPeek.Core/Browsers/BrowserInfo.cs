namespace LinkPeek.Core.Browsers;

/// <summary>
/// Represents an installed web browser discovered on the system.
/// </summary>
/// <param name="Name">Display name of the browser.</param>
/// <param name="ExecutablePath">Full path to the browser executable.</param>
public sealed record BrowserInfo(string Name, string ExecutablePath);
