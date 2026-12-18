using SoundscapeStudio.Web.Domain;

namespace SoundscapeStudio.Web.Storage;

public interface IPresetRepository
{
    Task<IReadOnlyList<SoundscapePreset>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SoundscapePreset?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task SaveAllAsync(IReadOnlyList<SoundscapePreset> presets, CancellationToken cancellationToken = default);
}
