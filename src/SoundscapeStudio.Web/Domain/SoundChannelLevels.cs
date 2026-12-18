namespace SoundscapeStudio.Web.Domain;

public sealed record SoundChannelLevels(
    int Rain,
    int Brown,
    int Drone,
    int Chimes,
    int Fire)
{
    public const int MinLevel = 0;
    public const int MaxLevel = 100;

    public IReadOnlyDictionary<string, string[]> Validate()
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        ValidateChannel(nameof(Rain), Rain, errors);
        ValidateChannel(nameof(Brown), Brown, errors);
        ValidateChannel(nameof(Drone), Drone, errors);
        ValidateChannel(nameof(Chimes), Chimes, errors);
        ValidateChannel(nameof(Fire), Fire, errors);

        return errors;
    }

    private static void ValidateChannel(string name, int value, Dictionary<string, string[]> errors)
    {
        if (value is < MinLevel or > MaxLevel)
        {
            errors[$"channels.{name.ToLowerInvariant()}"] =
                [$"{name} level must be between {MinLevel} and {MaxLevel}."];
        }
    }
}
