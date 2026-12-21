using Microsoft.Extensions.Logging.Abstractions;

using SoundscapeStudio.Web.Domain;
using SoundscapeStudio.Web.Services;
using SoundscapeStudio.Web.Storage;

namespace SoundscapeStudio.Tests;

public sealed class PresetServiceTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 18, 21, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CreateAsync_ValidRequest_PersistsCustomPreset()
    {
        var repo = new InMemoryPresetRepository(CreateBuiltInSeed());
        var service = CreateService(repo);
        var request = new CreatePresetRequest(
            "Midnight Rain",
            new SoundChannelLevels(Rain: 80, Brown: 30, Drone: 20, Chimes: 10, Fire: 50));

        var result = await service.CreateAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("Midnight Rain", result.Value.Name);
        Assert.False(result.Value.IsBuiltIn);
        Assert.Equal(FixedNow, result.Value.UpdatedAtUtc);
        Assert.Equal(2, (await repo.GetAllAsync()).Count);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ReturnsConflict()
    {
        var repo = new InMemoryPresetRepository(CreateBuiltInSeed());
        var service = CreateService(repo);
        var request = new CreatePresetRequest(
            "rainy loft",
            new SoundChannelLevels(50, 50, 50, 50, 50));

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorKind.Conflict, result.ErrorKind);
    }

    [Fact]
    public async Task CreateAsync_OutOfRangeChannel_ReturnsValidationError()
    {
        var repo = new InMemoryPresetRepository(CreateBuiltInSeed());
        var service = CreateService(repo);
        var request = new CreatePresetRequest(
            "Broken Mix",
            new SoundChannelLevels(Rain: 120, Brown: -5, Drone: 40, Chimes: 20, Fire: 10));

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorKind.Validation, result.ErrorKind);
        Assert.NotNull(result.ValidationErrors);
        Assert.Contains("channels.rain", result.ValidationErrors.Keys);
        Assert.Contains("channels.brown", result.ValidationErrors.Keys);
    }

    [Fact]
    public async Task DeleteAsync_BuiltInPreset_ReturnsValidationError()
    {
        var repo = new InMemoryPresetRepository(CreateBuiltInSeed());
        var service = CreateService(repo);

        var result = await service.DeleteAsync("preset-rainy-loft");

        Assert.False(result.IsSuccess);
        Assert.Equal(ServiceErrorKind.Validation, result.ErrorKind);
    }

    [Fact]
    public async Task UpdateAndDeleteAsync_CustomPreset_Succeeds()
    {
        var repo = new InMemoryPresetRepository(CreateBuiltInSeed());
        var service = CreateService(repo);

        var created = await service.CreateAsync(new CreatePresetRequest(
            "Ocean Drift",
            new SoundChannelLevels(40, 60, 30, 10, 0)));

        var updated = await service.UpdateAsync(
            created.Value!.Id,
            new UpdatePresetRequest("Ocean Storm", new SoundChannelLevels(90, 70, 20, 0, 0)));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Ocean Storm", updated.Value!.Name);
        Assert.Equal(90, updated.Value.Channels.Rain);

        var deleted = await service.DeleteAsync(created.Value.Id);
        Assert.True(deleted.IsSuccess);
        Assert.Single(await repo.GetAllAsync());
    }

    private static PresetService CreateService(IPresetRepository repo) =>
        new(repo, new FixedTimeProvider(FixedNow), NullLogger<PresetService>.Instance);

    private static List<SoundscapePreset> CreateBuiltInSeed() =>
    [
        new SoundscapePreset(
            Id: "preset-rainy-loft",
            Name: "Rainy Loft",
            IsBuiltIn: true,
            Channels: new SoundChannelLevels(65, 25, 40, 20, 45),
            UpdatedAtUtc: FixedNow)
    ];

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryPresetRepository(List<SoundscapePreset> initial) : IPresetRepository
    {
        private List<SoundscapePreset> _items = [.. initial];

        public Task<IReadOnlyList<SoundscapePreset>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SoundscapePreset>>(_items.ToList());

        public Task<SoundscapePreset?> GetByIdAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)));

        public Task SaveAllAsync(IReadOnlyList<SoundscapePreset> presets, CancellationToken cancellationToken = default)
        {
            _items = [.. presets];
            return Task.CompletedTask;
        }
    }
}
