using SoundscapeStudio.Web.Endpoints;
using SoundscapeStudio.Web.Options;
using SoundscapeStudio.Web.Services;
using SoundscapeStudio.Web.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services
    .AddOptions<SoundscapeStorageOptions>()
    .BindConfiguration(SoundscapeStorageOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<IPresetRepository, JsonFilePresetRepository>();
builder.Services.AddScoped<IPresetService, PresetService>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHealthChecks("/health");
app.MapSoundscapeEndpoints();

app.Run();

public partial class Program;
