using System.Text.Json;

using Microsoft.Extensions.Options;

using SoundscapeStudio.Web.Domain;
using SoundscapeStudio.Web.Options;

namespace SoundscapeStudio.Web.Storage;

public sealed partial class JsonFilePresetRepository : IPresetRepository, IDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly ILogger<JsonFilePresetRepository> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonFilePresetRepository(
        IOptions<SoundscapeStorageOptions> options,
        IHostEnvironment environment,
        TimeProvider timeProvider,
        ILogger<JsonFilePresetRepository> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);

        var configuredPath = options.Value.PresetsFilePath;
        _filePath = Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, configuredPath));
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SoundscapePreset>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await ReadOrSeedUnlockedAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<SoundscapePreset?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var presets = await GetAllAsync(cancellationToken);
        return presets.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public async Task SaveAllAsync(IReadOnlyList<SoundscapePreset> presets, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(presets);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            await WriteAtomicUnlockedAsync(presets, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<IReadOnlyList<SoundscapePreset>> ReadOrSeedUnlockedAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            var defaults = CreateDefaultPresets(_timeProvider.GetUtcNow());
            await WriteAtomicUnlockedAsync(defaults, cancellationToken);
            LogSeededDefaults(_filePath, defaults.Count);
            return defaults;
        }

        try
        {
            await using var stream = File.OpenRead(_filePath);
            var presets = await JsonSerializer.DeserializeAsync<List<SoundscapePreset>>(
                stream,
                SerializerOptions,
                cancellationToken);

            if (presets is { Count: > 0 })
            {
                return presets;
            }
        }
        catch (JsonException ex)
        {
            LogCorruptedStorage(_filePath, ex);
        }

        var fallback = CreateDefaultPresets(_timeProvider.GetUtcNow());
        await WriteAtomicUnlockedAsync(fallback, cancellationToken);
        return fallback;
    }

    private async Task WriteAtomicUnlockedAsync(
        IReadOnlyList<SoundscapePreset> presets,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempFile = _filePath + "." + Guid.NewGuid().ToString("N")[..8] + ".tmp";
        await using (var stream = File.Create(tempFile))
        {
            await JsonSerializer.SerializeAsync(stream, presets, SerializerOptions, cancellationToken);
        }

        File.Move(tempFile, _filePath, overwrite: true);
    }

    private static List<SoundscapePreset> CreateDefaultPresets(DateTimeOffset now) =>
    [
        new SoundscapePreset(
            Id: "preset-rainy-loft",
            Name: "Rainy Loft",
            IsBuiltIn: true,
            Channels: new SoundChannelLevels(Rain: 65, Brown: 25, Drone: 40, Chimes: 20, Fire: 45),
            UpdatedAtUtc: now),
        new SoundscapePreset(
            Id: "preset-deep-nebula",
            Name: "Deep Nebula",
            IsBuiltIn: true,
            Channels: new SoundChannelLevels(Rain: 15, Brown: 55, Drone: 75, Chimes: 35, Fire: 0),
            UpdatedAtUtc: now),
        new SoundscapePreset(
            Id: "preset-cabin-hearth",
            Name: "Cabin Hearth",
            IsBuiltIn: true,
            Channels: new SoundChannelLevels(Rain: 40, Brown: 15, Drone: 20, Chimes: 0, Fire: 80),
            UpdatedAtUtc: now),
        new SoundscapePreset(
            Id: "preset-zen-garden",
            Name: "Zen Garden",
            IsBuiltIn: true,
            Channels: new SoundChannelLevels(Rain: 30, Brown: 10, Drone: 45, Chimes: 60, Fire: 0),
            UpdatedAtUtc: now)
    ];

    public void Dispose() => _gate.Dispose();

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {Count} default soundscape presets to {FilePath}.")]
    private partial void LogSeededDefaults(string filePath, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Preset file at {FilePath} could not be parsed; restoring default scenes.")]
    private partial void LogCorruptedStorage(string filePath, Exception ex);
}
