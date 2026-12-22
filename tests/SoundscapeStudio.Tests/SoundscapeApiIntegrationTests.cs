using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

using SoundscapeStudio.Web.Domain;

namespace SoundscapeStudio.Tests;

public sealed class SoundscapeApiIntegrationTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(
        Path.GetTempPath(),
        "soundscape-api-tests-" + Guid.NewGuid().ToString("N")[..8]);

    private readonly SoundscapeWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public SoundscapeApiIntegrationTests()
    {
        _factory = new SoundscapeWebApplicationFactory(Path.Combine(_tempDir, "presets.json"));
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task RootPage_ServesProceduralSoundscapeHtml()
    {
        var response = await _client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("SoundMixer Studio", html, StringComparison.Ordinal);
        Assert.Contains("Procedural Soundscape", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FaviconAssets_AreServedSuccessfully()
    {
        var svgResponse = await _client.GetAsync("/favicon.svg");
        Assert.Equal(HttpStatusCode.OK, svgResponse.StatusCode);
        Assert.Equal("image/svg+xml", svgResponse.Content.Headers.ContentType?.MediaType);

        var icoResponse = await _client.GetAsync("/favicon.ico");
        Assert.Equal(HttpStatusCode.OK, icoResponse.StatusCode);
    }

    [Fact]
    public async Task PresetsApi_FullCrudLifecycle_WorksEndToEnd()
    {
        var seeded = await _client.GetFromJsonAsync<List<SoundscapePreset>>("/api/presets");
        Assert.NotNull(seeded);
        Assert.Equal(4, seeded.Count);

        var createResponse = await _client.PostAsJsonAsync(
            "/api/presets",
            new CreatePresetRequest("Cloud Mix", new SoundChannelLevels(70, 30, 50, 20, 10)));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<SoundscapePreset>();
        Assert.NotNull(created);
        Assert.Equal("Cloud Mix", created.Name);

        var fetched = await _client.GetFromJsonAsync<SoundscapePreset>($"/api/presets/{created.Id}");
        Assert.NotNull(fetched);
        Assert.Equal(70, fetched.Channels.Rain);

        var updateResponse = await _client.PutAsJsonAsync(
            $"/api/presets/{created.Id}",
            new UpdatePresetRequest("Cloud Storm", new SoundChannelLevels(95, 45, 35, 10, 0)));

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<SoundscapePreset>();
        Assert.NotNull(updated);
        Assert.Equal("Cloud Storm", updated.Name);
        Assert.Equal(95, updated.Channels.Rain);

        var deleteResponse = await _client.DeleteAsync($"/api/presets/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var afterDelete = await _client.GetAsync($"/api/presets/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task DeleteBuiltInPreset_ReturnsProblemDetailsBadRequest()
    {
        var response = await _client.DeleteAsync("/api/presets/preset-rainy-loft");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();

        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private sealed class SoundscapeWebApplicationFactory(string presetsFilePath)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["SoundscapeStorage:PresetsFilePath"] = presetsFilePath
                });
            });
        }
    }
}
