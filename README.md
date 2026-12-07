# TownCrier-SBCompat

Optional **.NET 8 Roslyn C# Sidecar** native plugin (`compat.streamerbot.v1`, ABI `v1.2.0`) for [TownCrier](https://github.com/mrpoundsign/TownCrier).

Provides a clean-room `CPHInlineBase` / `IInlineInvokeProxy` (`CPH.*`) runtime that dynamically compiles and executes imported Streamer.bot **Execute C# Code** (`99999`) and **Execute C# Method** (`99998`) sub-actions in an isolated `AssemblyLoadContext`.

**Cross-Platform Native Execution**: `TownCrier-SBCompat` runs natively on **Windows (`windows/amd64`)**, **macOS (`darwin/amd64`, `darwin/arm64`)**, and **Linux (`linux/amd64`)** — enabling macOS and Linux streamers to import Streamer.bot `.sb` packages and run their C# scripts inside TownCrier without Wine or a Windows VM.

## Prerequisites

- **Prebuilt Releases** ([GitHub Releases](https://github.com/mrpoundsign/TownCrier-SBCompat/releases)): Self-contained builds — **no separate .NET 8 runtime installation required**.
- **Building from Source**: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- **TownCrier Host**: Requires a TownCrier build supporting plugin ABI `v1.2.0` (`compat.streamerbot.v1`, `bot.obs.v1`, `bot.groups.v1`, `bot.sound.v1`, `bot.platform.v1`, `bot.control.v1`).

## Installing into TownCrier

1. Download the release archive for your platform (`TownCrier-SBCompat-v<version>-windows-amd64.zip`, `darwin-arm64.tar.gz`, `darwin-amd64.tar.gz`, or `linux-amd64.tar.gz`).
2. Extract it into TownCrier's native plugins folder for your OS (or extract anywhere and add it via TownCrier → **Settings → Plugins → Add Folder...**):

   | OS | Default Native Plugin Folder |
   | --- | --- |
   | **Windows** | `%APPDATA%\com.github.mrpoundsign.towncrier\plugins\native\streamerbot-csharp\` |
   | **macOS** | `~/Library/Application Support/com.github.mrpoundsign.towncrier/plugins/native/streamerbot-csharp/` |
   | **Linux** | `~/.config/com.github.mrpoundsign.towncrier/plugins/native/streamerbot-csharp/` |

3. **macOS Gatekeeper Note**: Unsigned release archives downloaded from GitHub may need macOS quarantine cleared before execution:
   ```bash
   xattr -dr com.apple.quarantine "~/Library/Application Support/com.github.mrpoundsign.towncrier/plugins/native/streamerbot-csharp"
   ```
4. **Native Trust Gate**: Because C# Roslyn scripts execute **unsandboxed native .NET code**, TownCrier holds the plugin in **Awaiting Trust**. Click **Approve Native Trust** on the plugin card in TownCrier's **Plugins** tab (and re-approve after upgrading the binary).
5. Verify **Bot → Streamer.bot** shows **C# Script Sidecar: Running**, then import `.sb` files or click **Verify Compile**.

## Cross-Platform Compatibility Notes (macOS & Linux)

- Scripts using `CPH.*`, standard cross-platform `.NET` APIs (`System.*`, `HttpClient`, etc.), and `Newtonsoft.Json` work identically across Windows, macOS, and Linux.
- Scripts that depend on Windows-only APIs (`System.Windows.Forms`, `System.Drawing.Common` GDI+, Win32 P/Invoke such as `user32.dll`, COM, or hardcoded `C:\...` file paths) will fail on macOS/Linux unless adjusted.
- Covers imported Streamer.bot `.sb` packages and C# code/method sub-actions — not precompiled third-party `.NET Framework` Windows `.dll` extensions.

## Clean-Room `CPH` Surface Supported (`v0.3.x` / Streamer.bot `1.0.4` parity)

- **Logging & Arguments**: `LogInfo`, `LogWarn`, `LogError`, `LogDebug`, `LogVerbose`, `TryGetArg<T>`, `TryGetArg`, `SetArgument`, `UnsetArgument`
- **Event Context, Enums & Models**: `GetSource()`, `GetEventType()`, official Streamer.bot `1.0.4` `Platform` / `EventSource` / `EventType` integer IDs, bundled `Newtonsoft.Json` (`13.0.3`), and Streamer.bot `1.0.4` models (`TwitchUserInfo`, `TwitchUserInfoEx`, `YouTubeUserInfo`, `KickUserInfo`, `TwitchReward`, `ActionData`, `CommandData`, `ClipData`, etc.)
- **Variables & Permission Groups**: Global and platform-scoped (`Twitch` / `YouTube` / `Kick`) user variables (`GetGlobalVarValues`, `UnsetAllUsersVar`, `Get*UserVar*`, `Set*UserVar*`, `Unset*UserVar*`, batch `IncrementOrCreate*UsersVarById` & `IncrementAll*UsersVar`) plus 12 persistent permission group APIs (`AddGroup`, `DeleteGroup`, `GroupExists`, `GetGroups`, `AddUserToGroup`, `UserInGroup`, `UsersInGroup`, etc.)
- **OBS Studio v5 (~48 methods)**: Connection status & control, scene switching, source visibility (`0=Visible, 1=Hidden, 2=Toggle`), scene & group randomization, source & scene filters, audio mute, GDI text / Browser / Image / Media / Color source updates, media playback controls, recording/streaming/replay buffer, screenshots, and `ObsSendRaw` / `ObsSendBatchRaw`
- **Twitch, YouTube & Kick Platform Actions**: Chat messages, announcements (`TwitchAnnounce`), replies (`TwitchReplyToMessage`), whispers (`SendWhisper`), warnings (`TwitchWarnUser`), shoutouts, raids, commercials, shield & chat modes, title/game/tags (`TwitchAddChannelTag`, `TwitchRemoveChannelTag`), blocked terms (`TwitchAddBlockedTerm`), user lookup (`TwitchGetUserInfoByLogin`/`ById`), stream markers (`StreamMarker`), clips & clip queries (`GetAllClips`, `GetClips`, `GetClipsForUser`, `GetClipsForGame`), polls, predictions, moderator & VIP management, custom rewards/reward groups/redemption counters (`TwitchRewardGroup*`, `TwitchGetRewardUserCounters`), and YouTube/Kick moderation & metadata helpers
- **Bot Control, Quotes, Notifications, Stream Deck, TTS, Sound & Overlays**: `RunAction`, `RunActionById`, `Wait` (up to 300s), 22 action/command/cooldown/timer/queue control APIs (`ActionExists`, `GetActions`, `Enable/DisableAction*`, `GetCommands`, `Pause/ResumeActionQueue*`), SQLite-backed Quotes CRUD (`AddQuoteForTwitch`, `GetQuote`, `GetQuoteCount`, `DeleteQuote`), toast notifications & Discord webhooks (`ShowToastNotification`, `DiscordPostTextToWebhook`), Stream Deck visual updates (`StreamDeckSetTitle`, `StreamDeckSetBackgroundColor`, `StreamDeckSetValue`), custom triggers (`RegisterCustomTrigger`, `TriggerCodeEvent`, `TriggerEvent`), `TtsSpeak`, `PlaySound` (returning duration), `PlaySoundFromFolder`, `WebsocketBroadcastJson`, `WebsocketBroadcastString`, and pure-C# helpers (`Between`, `NextDouble`, `UrlEncode`, `EscapeString`, `GetVersion`, `Parse`, `ObsConvertColorHex`, `ObsConvertRgb`)

## Build & Test from Source

Windows (PowerShell):

```powershell
.\build.ps1
# or self-contained:
.\build.ps1 -SelfContained
```

Cross-platform (.NET 8 SDK):

```bash
dotnet test TownCrier.SBCompat.sln -c Release

# Self-contained publish (rid: win-x64, linux-x64, osx-x64, or osx-arm64)
dotnet publish src/TownCrier.SBCompat/TownCrier.SBCompat.csproj -c Release -r osx-arm64 --self-contained true -o dist/osx-arm64
```
