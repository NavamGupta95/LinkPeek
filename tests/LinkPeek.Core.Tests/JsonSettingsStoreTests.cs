using LinkPeek.Core.Routing;
using LinkPeek.Core.Settings;
using Xunit;

namespace LinkPeek.Core.Tests;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _settingsPath;

    public JsonSettingsStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LinkPeek.Tests." + Guid.NewGuid().ToString("N"));
        _settingsPath = Path.Combine(_tempDir, "settings.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task LoadAsync_ReturnsDefaults_WhenFileDoesNotExist()
    {
        JsonSettingsStore store = new(_settingsPath);

        AppSettings loaded = await store.LoadAsync();

        Assert.Equal(AppSettings.Default, loaded);
        Assert.False(loaded.SmartScreenEnabled);
        Assert.True(loaded.BlockingEnabled);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{ not valid json")]
    [InlineData("null")]
    public async Task LoadAsync_ReturnsDefaults_WhenFileIsCorruptOrEmpty(string content)
    {
        Directory.CreateDirectory(_tempDir);
        await File.WriteAllTextAsync(_settingsPath, content);
        JsonSettingsStore store = new(_settingsPath);

        AppSettings loaded = await store.LoadAsync();

        Assert.Equal(AppSettings.Default, loaded);
    }

    [Fact]
    public async Task SaveAndLoadAsync_RoundTripsSettingsAndSanitizesInvalidValues()
    {
        JsonSettingsStore store = new(_settingsPath);
        AppSettings toSave = new()
        {
            MainBrowserPath = @"  C:\Program Files\Mozilla Firefox\firefox.exe  ",
            BlockingEnabled = false,
            SmartScreenEnabled = true,
            DevToolsEnabled = false,
            CloseOnEscape = false,
            WindowWidth = 100, // out of range -> sanitized to default 900
            WindowHeight = 720,
            RememberWindowSize = false,
            Theme = ThemePreference.Dark,
            RoutingRules =
            [
                new("  .github.com  ", RoutingAction.OpenInMainBrowser, Enabled: true),
                new("   ", RoutingAction.OpenInMainBrowser, Enabled: true) // blank -> filtered out
            ]
        };

        await store.SaveAsync(toSave);
        AppSettings loaded = await store.LoadAsync();

        Assert.Equal(@"C:\Program Files\Mozilla Firefox\firefox.exe", loaded.MainBrowserPath);
        Assert.False(loaded.BlockingEnabled);
        Assert.True(loaded.SmartScreenEnabled);
        Assert.False(loaded.DevToolsEnabled);
        Assert.False(loaded.CloseOnEscape);
        Assert.Equal(AppSettings.Default.WindowWidth, loaded.WindowWidth);
        Assert.Equal(720, loaded.WindowHeight);
        Assert.False(loaded.RememberWindowSize);
        Assert.Equal(ThemePreference.Dark, loaded.Theme);
        Assert.Single(loaded.RoutingRules);
        Assert.Equal(".github.com", loaded.RoutingRules[0].Pattern);
        Assert.Equal(RoutingAction.OpenInMainBrowser, loaded.RoutingRules[0].Action);
    }
}
