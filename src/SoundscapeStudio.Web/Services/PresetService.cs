using SoundscapeStudio.Web.Domain;
using SoundscapeStudio.Web.Storage;

namespace SoundscapeStudio.Web.Services;

public sealed partial class PresetService(
    IPresetRepository repository,
    TimeProvider timeProvider,
    ILogger<PresetService> logger) : IPresetService
{
    private const int MaxNameLength = 40;

    public Task<IReadOnlyList<SoundscapePreset>> GetAllAsync(CancellationToken cancellationToken = default) =>
        repository.GetAllAsync(cancellationToken);

    public async Task<ServiceResult<SoundscapePreset>> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var preset = await repository.GetByIdAsync(id, cancellationToken);
        return preset is null
            ? ServiceResult.NotFound<SoundscapePreset>($"Soundscape scene '{id}' was not found.")
            : ServiceResult.Success(preset);
    }

    public async Task<ServiceResult<SoundscapePreset>> CreateAsync(
        CreatePresetRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateNameAndChannels(request.Name, request.Channels);
        if (validation.Count > 0)
        {
            return ServiceResult.Validation<SoundscapePreset>("Preset validation failed.", validation);
        }

        var trimmedName = request.Name.Trim();
        var existing = (await repository.GetAllAsync(cancellationToken)).ToList();

        if (existing.Any(p => string.Equals(p.Name, trimmedName, StringComparison.OrdinalIgnoreCase)))
        {
            return ServiceResult.Conflict<SoundscapePreset>($"A scene named '{trimmedName}' already exists.");
        }

        var created = new SoundscapePreset(
            Id: CreateSlugId(trimmedName),
            Name: trimmedName,
            IsBuiltIn: false,
            Channels: request.Channels,
            UpdatedAtUtc: timeProvider.GetUtcNow());

        existing.Add(created);
        await repository.SaveAllAsync(existing, cancellationToken);
        LogPresetCreated(created.Id, created.Name);

        return ServiceResult.Success(created);
    }

    public async Task<ServiceResult<SoundscapePreset>> UpdateAsync(
        string id,
        UpdatePresetRequest request,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateNameAndChannels(request.Name, request.Channels);
        if (validation.Count > 0)
        {
            return ServiceResult.Validation<SoundscapePreset>("Preset validation failed.", validation);
        }

        var existing = (await repository.GetAllAsync(cancellationToken)).ToList();
        var index = existing.FindIndex(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

        if (index < 0)
        {
            return ServiceResult.NotFound<SoundscapePreset>($"Soundscape scene '{id}' was not found.");
        }

        var current = existing[index];
        if (current.IsBuiltIn)
        {
            return ServiceResult.Validation<SoundscapePreset>(
                "Built-in scenes cannot be overwritten; save your mix as a new custom scene instead.");
        }

        var trimmedName = request.Name.Trim();
        var duplicate = existing.Any(p =>
            !string.Equals(p.Id, current.Id, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.Name, trimmedName, StringComparison.OrdinalIgnoreCase));

        if (duplicate)
        {
            return ServiceResult.Conflict<SoundscapePreset>($"A scene named '{trimmedName}' already exists.");
        }

        var updated = current with
        {
            Name = trimmedName,
            Channels = request.Channels,
            UpdatedAtUtc = timeProvider.GetUtcNow()
        };

        existing[index] = updated;
        await repository.SaveAllAsync(existing, cancellationToken);
        LogPresetUpdated(updated.Id, updated.Name);

        return ServiceResult.Success(updated);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var existing = (await repository.GetAllAsync(cancellationToken)).ToList();
        var index = existing.FindIndex(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));

        if (index < 0)
        {
            return ServiceResult.NotFound<bool>($"Soundscape scene '{id}' was not found.");
        }

        if (existing[index].IsBuiltIn)
        {
            return ServiceResult.Validation<bool>("Built-in scenes cannot be deleted.");
        }

        var removed = existing[index];
        existing.RemoveAt(index);
        await repository.SaveAllAsync(existing, cancellationToken);
        LogPresetDeleted(removed.Id, removed.Name);

        return ServiceResult.Success(true);
    }

    private static Dictionary<string, string[]> ValidateNameAndChannels(string? name, SoundChannelLevels? channels)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var trimmed = (name ?? string.Empty).Trim();

        if (trimmed.Length == 0)
        {
            errors["name"] = ["Scene name is required."];
        }
        else if (trimmed.Length > MaxNameLength)
        {
            errors["name"] = [$"Scene name must be {MaxNameLength} characters or fewer."];
        }

        if (channels is null)
        {
            errors["channels"] = ["Channel levels are required."];
        }
        else
        {
            foreach (var entry in channels.Validate())
            {
                errors[entry.Key] = entry.Value;
            }
        }

        return errors;
    }

    private static string CreateSlugId(string name)
    {
        var chars = name
            .ToLowerInvariant()
            .Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-')
            .ToArray();

        var slug = new string(chars).Trim('-');
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }

        if (slug.Length > 24)
        {
            slug = slug[..24].TrimEnd('-');
        }

        var suffix = Guid.NewGuid().ToString("N")[..6];
        return string.IsNullOrEmpty(slug) ? $"scene-{suffix}" : $"scene-{slug}-{suffix}";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Created soundscape preset {PresetId} ({PresetName}).")]
    private partial void LogPresetCreated(string presetId, string presetName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Updated soundscape preset {PresetId} ({PresetName}).")]
    private partial void LogPresetUpdated(string presetId, string presetName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Deleted soundscape preset {PresetId} ({PresetName}).")]
    private partial void LogPresetDeleted(string presetId, string presetName);
}
