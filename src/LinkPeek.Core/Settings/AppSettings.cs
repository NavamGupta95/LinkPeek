using LinkPeek.Core.Routing;

namespace LinkPeek.Core.Settings;

/// <summary>
/// UI theme preference for LinkPeek windows.
/// </summary>
public enum ThemePreference
{
    System = 0,
    Light = 1,
    Dark = 2
}

/// <summary>
/// Persistent application settings stored in <c>settings.json</c>. Contains no URLs or browsing history.
/// </summary>
public sealed record AppSettings
{
    /// <summary>
    /// Default settings instance.
    /// </summary>
    public static AppSettings Default { get; } = new();

    /// <summary>
    /// Explicit path to the user's chosen main browser executable, or <see langword="null"/> if not configured.
    /// </summary>
    public string? MainBrowserPath { get; init; }

    /// <summary>
    /// Ordered list of domain routing rules.
    /// </summary>
    public IReadOnlyList<RoutingRule> RoutingRules { get; init; } = [];

    /// <summary>
    /// Whether request and cosmetic blocking are enabled.
    /// </summary>
    public bool BlockingEnabled { get; init; } = true;

    /// <summary>
    /// Whether WebView2 SmartScreen URL reputation checking is enabled (off by default per D11).
    /// </summary>
    public bool SmartScreenEnabled { get; init; } = false;

    /// <summary>
    /// Whether DevTools (F12) are enabled in peek windows.
    /// </summary>
    public bool DevToolsEnabled { get; init; } = true;

    /// <summary>
    /// Whether pressing Escape closes the peek window when not in fullscreen or editing the URL.
    /// </summary>
    public bool CloseOnEscape { get; init; } = true;

    /// <summary>
    /// Default peek window width in device-independent pixels.
    /// </summary>
    public int WindowWidth { get; init; } = 900;

    /// <summary>
    /// Default peek window height in device-independent pixels.
    /// </summary>
    public int WindowHeight { get; init; } = 650;

    /// <summary>
    /// Whether resizing a peek window updates the saved default size.
    /// </summary>
    public bool RememberWindowSize { get; init; } = true;

    /// <summary>
    /// Theme preference.
    /// </summary>
    public ThemePreference Theme { get; init; } = ThemePreference.System;
}
