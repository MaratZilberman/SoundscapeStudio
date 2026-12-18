using System.ComponentModel.DataAnnotations;

namespace SoundscapeStudio.Web.Options;

public sealed class SoundscapeStorageOptions
{
    public const string SectionName = "SoundscapeStorage";

    [Required(AllowEmptyStrings = false)]
    public string PresetsFilePath { get; set; } = "data/presets.json";
}
