using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using SoundscapeStudio.Web.Domain;
using SoundscapeStudio.Web.Options;
using SoundscapeStudio.Web.Storage;

namespace SoundscapeStudio.Tests;

public sealed class JsonFilePresetRepositoryTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), "soundscape-tests-" + Guid.NewGuid().ToString("N")[..8]);

    [Fact]
    public async Task GetAllAsync_FirstRun_SeedsBuiltInPresetsAtomically()
    {
        var filePath = Path.Combine(_tempDir, "presets.json");
        using var repo = CreateRepository(filePath);

        var presets = await repo.GetAllAsync();

        Assert.True(File.Exists(filePath));
        Assert.Equal(4, presets.Count);
        Assert.All(presets, p => Assert.True(p.IsBuiltIn));
    }

    [Fact]
    public async Task SaveAllAsync_PersistsAndReloadsCustomPresets()
    {
        var filePath = Path.Combine(_tempDir, "presets.json");
        using var repo = CreateRepository(filePath);

        var seeded = (await repo.GetAllAsync()).ToList();
        var custom = new SoundscapePreset(
            Id: "scene-study-001",
            Name: "Late Study",
            IsBuiltIn: false,
            Channels: new SoundChannelLevels(55, 35, 25, 15, 40),
            UpdatedAtUtc: DateTimeOffset.UtcNow);

        seeded.Add(custom);
        await repo.SaveAllAsync(seeded);

        var reloaded = await repo.GetByIdAsync("scene-study-001");
        Assert.NotNull(reloaded);
        Assert.Equal("Late Study", reloaded.Name);
        Assert.Equal(55, reloaded.Channels.Rain);
    }

    private JsonFilePresetRepository CreateRepository(string filePath) =>
        new(
            Microsoft.Extensions.Options.Options.Create(new SoundscapeStorageOptions { PresetsFilePath = filePath }),
            new FakeHostEnvironment(_tempDir),
            TimeProvider.System,
            NullLogger<JsonFilePresetRepository>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class FakeHostEnvironment(string contentRootPath) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "SoundscapeStudio.Tests";
        public string ContentRootPath { get; set; } = contentRootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
