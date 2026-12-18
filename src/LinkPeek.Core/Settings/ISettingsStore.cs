namespace LinkPeek.Core.Settings;

/// <summary>
/// Persistence abstraction for <see cref="AppSettings"/>.
/// </summary>
public interface ISettingsStore
{
    /// <summary>
    /// Loads settings defensively, returning <see cref="AppSettings.Default"/> if the store is missing or corrupt.
    /// </summary>
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists <paramref name="settings"/>.
    /// </summary>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
