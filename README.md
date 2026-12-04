# TownCrier-SBCompat

Optional **.NET 8 Roslyn C# Sidecar** native plugin (`compat.streamerbot.v1`) for [TownCrier](https://github.com/mrpoundsign/TownCrier).

Provides a clean-room `CPHInlineBase` / `IInlineInvokeProxy` (`CPH.*`) runtime that dynamically compiles and executes imported Streamer.bot **Execute C# Code** (`99999`) and **Execute C# Method** (`99998`) sub-actions in an isolated `AssemblyLoadContext`.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (for building/testing) or .NET 8 Runtime (for running the framework-dependent publish)
- TownCrier v0.4.x+ (`compat.streamerbot.v1` host capability)

## Build & Test

```powershell
.\build.ps1
```

Or to publish a self-contained single-folder build:

```powershell
.\build.ps1 -SelfContained
```

Outputs are staged to `dist\win-x64\` (`TownCrier.SBCompat.exe` + `plugin.json`).

## Installing into TownCrier

1. Open TownCrier → **Settings → Plugins → Add Folder...** and select `dist\win-x64\`, or copy `dist\win-x64\*` into `%APPDATA%\com.github.mrpoundsign.towncrier\plugins\native\streamerbot-csharp\`.
2. Because C# Roslyn scripts execute **unsandboxed native .NET code**, TownCrier holds the plugin in **Awaiting Trust**. Click **Approve Native Trust** on the plugin card.
3. Verify the **Bot → Streamer.bot** tab shows **C# Script Sidecar: Running**, then import `.sb` files or click **Verify Compile**.

## Clean-Room `CPH` Surface Supported

- **Logging**: `LogInfo`, `LogWarn`, `LogError`, `LogDebug`, `LogVerbose`
- **Arguments**: `TryGetArg<T>`, `TryGetArg`, `SetArgument`, `UnsetArgument`
- **Event Context**: `GetSource()`, `GetEventType()` (`EventSource`, `EventType`, `Platform`)
- **Variables**: `GetGlobalVar<T>`, `SetGlobalVar`, `UnsetGlobalVar`, `GetUserVar<T>`, `GetUserVarById<T>`, `SetUserVar`, `SetUserVarById`, `UnsetUserVar`, `UnsetUserVarById`
- **Actions & Timing**: `RunAction`, `RunActionById`, `Wait`
- **Chat & Moderation**: `SendMessage`, `SendYouTubeMessage`, `SendKickMessage`, `SendAction`, `TwitchAnnounce`, `TwitchTimeoutUser`, `TwitchBanUser`, `TwitchDeleteChatMessage`
- **TTS, Audio & Overlays**: `TtsSpeak`, `PlaySound`, `WebsocketBroadcastJson`, `WebsocketBroadcastString`
- **OBS Compatibility Stubs**: `ObsSetScene`, `ObsSetSourceVisibility`, `ObsSetMute`
