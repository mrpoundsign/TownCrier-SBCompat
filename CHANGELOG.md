# Changelog

All notable changes to **TownCrier-SBCompat** will be documented in this file.

## [Unreleased]

## [0.3.0] - 2026-12-07

### Added
- **Community Script Parity (`CphInterfaces.cs`, `CphProxy.cs`, `CphProxy.Platforms.cs`)**:
  - Added toast notifications (`ShowToastNotification`), Discord webhook posting (`DiscordPostTextToWebhook`), Twitch basic user lookup (`TwitchGetUserInfoByLogin`, `TwitchGetUserInfoById`), channel tags (`TwitchAddChannelTag`, `TwitchRemoveChannelTag`), blocked terms (`TwitchAddBlockedTerm`), reward group toggles (`TwitchRewardGroupEnable`/`Disable`/`Pause`/`UnPause`), and per-user reward redemption counters (`TwitchGetRewardUserCounters`).
  - Added batch user variable increment helpers (`IncrementOrCreateTwitchUsersVarById`, `IncrementOrCreateYouTubeUsersVarById`, `IncrementOrCreateKickUsersVarById`, `IncrementAllTwitchUsersVar`, `IncrementAllYouTubeUsersVar`, `IncrementAllKickUsersVar`), SQLite-backed Quotes CRUD (`AddQuoteForTwitch`, `GetQuote`, `GetQuoteCount`, `DeleteQuote`), and Stream Deck visual updates (`StreamDeckSetTitle`, `StreamDeckSetBackgroundColor`, `StreamDeckSetValue`).
  - Added safe Trovo compile stubs (`SendTrovoMessage`, `GetTrovoUsersVar<T>`, `GetTrovoUserVarById<T>`, `IncrementOrCreateTrovoUsersVarById`) and security-logged no-op stub for `KeyboardPress`.

## [0.2.1] - 2026-12-05

### Added
- Added `TwitchOAuthToken`, `TwitchClientId`, `TwitchApproveAutoHeldMessage`, `TwitchDenyAutoHeldMessage`, and `YouTubeGetMonitoredBroadcasts` bindings to `IInlineInvokeProxy` / `CphProxy.Platforms.cs`.

### Changed
- Updated `README.md` with cross-platform Windows, macOS (`darwin/amd64`, `darwin/arm64`), and Linux (`linux/amd64`) setup instructions, default plugin directories, and full `v0.2.x` `CPH` API coverage.

## [0.2.0] - 2026-12-05

### Added
- Added cross-platform self-contained GitHub Actions release builds for `linux/amd64`, `darwin/amd64`, and `darwin/arm64` alongside `windows/amd64`, with a consolidated `SHA256SUMS.txt`.
- Added Phase 5 Twitch Helix bindings to `IInlineInvokeProxy` / `CphProxy.Platforms.cs`: Polls (`TwitchPollCreate`, `TwitchPollArchive`, `TwitchPollTerminate`), Predictions (`TwitchPredictionCreate`, `TwitchPredictionCancel`, `TwitchPredictionLock`, `TwitchPredictionResolve`), Whispers (`SendWhisper`), Warnings (`TwitchWarnUser`), Moderator & VIP management (`TwitchAddModerator`, `TwitchRemoveModerator`, `TwitchAddVip`, `TwitchRemoveVip`, `TwitchGetVips`), Clip queries (`GetAllClips`, `GetClips`, `GetClipsForUser`, `GetClipsForUserById`, `GetClipsForGame` overloads), and Custom Reward property/cap updates (`UpdateReward`, `UpdateRewardTitle`, `UpdateRewardPrompt`, `UpdateRewardBackgroundColor`, `UpdateRewardCost`, `UpdateRewardCooldown`, `UpdateRewardMaxPerStream`, `UpdateRewardMaxPerUserPerStream`) alongside additive `PlatformActionRequest`/`PlatformActionResponse` fields in `proto/plugin/v1/bot.proto`.
- Upgraded plugin ABI compatibility to `v1.2.0` (`TcrpFraming.ABIMinHostMinor = 2`, declaring `"bot.obs.v1"`, `"bot.groups.v1"`, `"bot.sound.v1"`, `"bot.platform.v1"`, and `"bot.control.v1"`).
- Added ~48 OBS Studio v5 methods on `CPH` / `IInlineInvokeProxy` (`CphProxy.Obs.cs`), including connection status/control, scene switching, source visibility (`0=Visible, 1=Hidden, 2=Toggle`) & scene/group randomization, source/scene filter state (`0=Enabled, 1=Disabled, 2=Toggle`), audio mute, GDI text / Browser / Image / Media / Color source updates, media playback controls, recording/streaming/replay buffer, screenshots, and `ObsSendRaw` / `ObsSendBatchRaw`.
- Added 12 persistent permission group methods (`AddGroup`, `DeleteGroup`, `GroupExists`, `GetGroups`, `ClearUsersFromGroup`, `AddUserToGroup`, `AddUserIdToGroup`, `RemoveUserFromGroup`, `RemoveUserIdFromGroup`, `UserInGroup`, `UserIdInGroup`, `UsersInGroup`).
- Added 23 variable helpers (`GetGlobalVarValues`, `UnsetAllUsersVar`, and explicit `Twitch`/`YouTube`/`Kick` user variable getters/setters/list queries) plus `PlaySound` return duration + `PlaySoundFromFolder`.
- Added Twitch, YouTube, and Kick platform action methods (`TwitchGetExtendedUserInfoByLogin`/`ById`, `TwitchGetBroadcaster`/`Bot`, colored `TwitchAnnounce`, `TwitchReplyToMessage`, shoutouts, raids, commercials, shield/chat modes, title/game/tags, clips, stream markers (`StreamMarker`), rewards/redemptions, Kick/YouTube moderation & metadata) and 22 Bot Control methods (`ActionExists`, `GetActions`, `Enable/DisableAction*`, `GetCommands`, command cooldowns, timers, and `Pause/ResumeActionQueue*`).
- Bundled `Newtonsoft.Json` (`13.0.3`) and exposed `Newtonsoft.Json`, `Newtonsoft.Json.Linq`, `System.Globalization`, `System.Net`, `Streamer.bot.Plugin.Interface.Model`, and `Twitch.Common.Models.Api` global usings in Roslyn compilation (`ScriptCompiler.cs`).
- Added Streamer.bot `1.0.4` model classes (`BaseUserInfo`, `TwitchUserInfo`, `TwitchUserInfoEx`, `YouTubeUserInfo`, `YouTubeBroadcastInfo`, `KickUserInfo`, `KickCategory`, `GameInfo`, `TwitchReward`, `TwitchRewardCounter`, `PinnedMessageData`, `ActionData`, `CommandData`, `CommandCounter`, `GlobalVariableValue`, `UserVariableValue<T>`, `GroupUser`, `QuoteData`, `ClipData`).
- Added pure-C# `CPH` helpers (`Between`, `NextDouble`, `UrlEncode`, `EscapeString`, `GetVersion`, `Parse`, `ObsConvertColorHex`, `ObsConvertRgb`) and custom trigger support (`RegisterCustomTrigger`, `TriggerCodeEvent`, `TriggerEvent` wired to `EmitTrigger`).

### Changed
- Aligned `Platform`, `EventSource`, and `EventType` enums in `Enums.cs` to official Streamer.bot `1.0.4` integer IDs (`Platform.Twitch = 0`, `EventSource.Twitch = 100`, `EventType.CommandTriggered = 401`, etc.) and raised `CPH.Wait` cap to 300s.

## [0.1.0] - 2026-12-04

### Added
- Initial .NET 8 Roslyn C# sidecar plugin (`compat.streamerbot.v1`) for TownCrier.
- Compiles and executes Streamer.bot `Execute C# Code` and `Execute C# Method` sub-actions with `CPH` API bindings and TownCrier host callbacks.
- GitHub Actions CI and tag-triggered release workflow with self-contained `win-x64` zip, SHA-256 checksums, and SLSA Build Provenance attestation.
