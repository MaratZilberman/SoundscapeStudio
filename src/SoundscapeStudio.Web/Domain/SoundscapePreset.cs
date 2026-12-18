namespace SoundscapeStudio.Web.Domain;

public sealed record SoundscapePreset(
    string Id,
    string Name,
    bool IsBuiltIn,
    SoundChannelLevels Channels,
    DateTimeOffset UpdatedAtUtc);

public sealed record CreatePresetRequest(
    string Name,
    SoundChannelLevels Channels);

public sealed record UpdatePresetRequest(
    string Name,
    SoundChannelLevels Channels);
