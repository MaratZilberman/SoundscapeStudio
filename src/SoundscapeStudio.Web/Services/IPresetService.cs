using SoundscapeStudio.Web.Domain;

namespace SoundscapeStudio.Web.Services;

public interface IPresetService
{
    Task<IReadOnlyList<SoundscapePreset>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult<SoundscapePreset>> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<ServiceResult<SoundscapePreset>> CreateAsync(CreatePresetRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<SoundscapePreset>> UpdateAsync(string id, UpdatePresetRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
