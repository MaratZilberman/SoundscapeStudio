# Soundscape Studio (.NET 10 + Kestrel)

**Live Production App:** https://soundscape.marat-ai.com

A standalone **Procedural Soundscape Mixer** powered by **ASP.NET Core 10 (Kestrel)** on the backend and a modular **vanilla JavaScript (ES Modules) + Web Audio API** synthesizer on the client.

## Features
- **Real-time Web Audio DSP**: Synthesizes 5 procedural ambient channels (*Soft Rain*, *Warm Brown Noise*, *Nebula Harmonic Drone*, *Pentatonic Glass Chimes*, and *Hearth Crackle*) with zero external audio files.
- **Interactive Mixer Controls**: Master power/mute, master gain, per-channel mute toggles, live frequency spectrum & waveform canvas visualizer, randomize/clear actions, and dark/light themes.
- **Scene Presets REST API**: Built-in scenes plus persistent custom scenes (`GET`, `POST`, `PUT`, `DELETE /api/presets`) backed by atomic, thread-safe JSON storage.
- **Health Endpoint**: `GET /health` via ASP.NET Core Health Checks.

## Solution Architecture

```text
SoundscapeStudio/
├── Directory.Build.props                    # Solution-wide Nullable, Analyzers, TreatWarningsAsErrors
├── SoundscapeStudio.slnx                    # .NET 10 solution file
├── src/SoundscapeStudio.Web/
│   ├── Domain/                              # Immutable records, domain validation, ServiceResult<T>
│   ├── Options/                             # Strongly typed configuration with startup validation
│   ├── Storage/                             # IPresetRepository & atomic JsonFilePresetRepository
│   ├── Services/                            # IPresetService & PresetService business logic
│   ├── Endpoints/                           # Modular Minimal API endpoints & ProblemDetails mapping
│   ├── wwwroot/                             # Vanilla JS ES-module client (HTML, CSS, Audio DSP, Visualizer)
│   ├── appsettings.json                     # Kestrel URL (http://127.0.0.1:5216) & storage path
│   └── Program.cs                           # Lean DI composition root
└── tests/SoundscapeStudio.Tests/            # xUnit tests for services and atomic JSON repository
```

## Running Locally

```powershell
# Run automated tests
dotnet test

# Start the Kestrel web server (default: http://127.0.0.1:5216)
dotnet run --project src/SoundscapeStudio.Web
```

Override the listening URL at runtime with `--urls`, e.g.:

```powershell
dotnet run --project src/SoundscapeStudio.Web -- --urls http://127.0.0.1:5300
```
