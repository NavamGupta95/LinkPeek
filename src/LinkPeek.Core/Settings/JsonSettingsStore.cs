using System.Text.Json;
using System.Text.Json.Serialization;
using LinkPeek.Core.Routing;

namespace LinkPeek.Core.Settings;

/// <summary>
/// JSON-backed <see cref="ISettingsStore"/> with defensive loading and atomic replacement.
/// </summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;

    /// <summary>
    /// Initializes a new instance of <see cref="JsonSettingsStore"/>.
    /// </summary>
    /// <param name="filePath">Full path to <c>settings.json</c>.</param>
    public JsonSettingsStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    /// <summary>
    /// Returns the standard <c>settings.json</c> path under <paramref name="localAppDataPath"/>.
    /// </summary>
    public static string GetDefaultSettingsPath(string localAppDataPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localAppDataPath);
        return Path.Combine(localAppDataPath, "LinkPeek", "settings.json");
    }

    /// <inheritdoc />
    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            return AppSettings.Default;
        }

        try
        {
            await using FileStream stream = new(
                _filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);

            if (stream.Length == 0)
            {
                return AppSettings.Default;
            }

            AppSettings? loaded = await JsonSerializer.DeserializeAsync<AppSettings>(
                stream,
                SerializerOptions,
                cancellationToken).ConfigureAwait(false);

            return loaded is null ? AppSettings.Default : Sanitize(loaded);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return AppSettings.Default;
        }
    }

    /// <inheritdoc />
    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        AppSettings sanitized = Sanitize(settings);
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (FileStream stream = new(
                tempPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                await JsonSerializer.SerializeAsync(stream, sanitized, SerializerOptions, cancellationToken)
                    .ConfigureAwait(false);
            }

            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch
        {
            TryDeleteTemp(tempPath);
            throw;
        }
    }

    private static AppSettings Sanitize(AppSettings raw)
    {
        int width = raw.WindowWidth is >= 320 and <= 7680 ? raw.WindowWidth : AppSettings.Default.WindowWidth;
        int height = raw.WindowHeight is >= 240 and <= 4320 ? raw.WindowHeight : AppSettings.Default.WindowHeight;
        ThemePreference theme = Enum.IsDefined(raw.Theme) ? raw.Theme : ThemePreference.System;

        List<RoutingRule> validRules = [];
        if (raw.RoutingRules is not null)
        {
            for (int i = 0; i < raw.RoutingRules.Count; i++)
            {
                RoutingRule? rule = raw.RoutingRules[i];
                if (rule is null || string.IsNullOrWhiteSpace(rule.Pattern))
                {
                    continue;
                }

                RoutingAction action = Enum.IsDefined(rule.Action) ? rule.Action : RoutingAction.OpenInPeek;
                validRules.Add(rule with { Pattern = rule.Pattern.Trim(), Action = action });
            }
        }

        return raw with
        {
            MainBrowserPath = string.IsNullOrWhiteSpace(raw.MainBrowserPath) ? null : raw.MainBrowserPath.Trim(),
            RoutingRules = validRules,
            WindowWidth = width,
            WindowHeight = height,
            Theme = theme
        };
    }

    private static void TryDeleteTemp(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
