using Streamer.bot.Common.Events;
using Streamer.bot.Plugin.Interface.Enums;
using Streamer.bot.Plugin.Interface.Model;
using Twitch.Common.Models.Api;

namespace Streamer.bot.Plugin.Interface
{
    public interface IInlineInvokeProxy
    {
        void LogInfo(string logLine);
        void LogWarn(string logLine);
        void LogError(string logLine);
        void LogDebug(string logLine);
        void LogVerbose(string logLine);

        bool TryGetArg<T>(string argName, out T value);
        bool TryGetArg(string argName, out object value);
        void SetArgument(string variableName, object? value);
        void UnsetArgument(string variableName);

        EventSource GetSource();
        EventType GetEventType();

        T? GetGlobalVar<T>(string varName, bool persisted = true);
        void SetGlobalVar(string varName, object? value, bool persisted = true);
        void UnsetGlobalVar(string varName, bool persisted = true);
        List<GlobalVariableValue> GetGlobalVarValues(bool persisted = true);

        T? GetUserVar<T>(string userName, string varName, bool persisted = true);
        T? GetUserVarById<T>(string userId, string varName, bool persisted = true);
        void SetUserVar(string userName, string varName, object? value, bool persisted = true);
        void SetUserVarById(string userId, string varName, object? value, bool persisted = true);
        void UnsetUserVar(string userName, string varName, bool persisted = true);
        void UnsetUserVarById(string userId, string varName, bool persisted = true);
        void UnsetAllUsersVar(string varName, bool persisted = true);

        T? GetTwitchUserVar<T>(string userName, string varName, bool persisted = true);
        T? GetTwitchUserVarById<T>(string userId, string varName, bool persisted = true);
        void SetTwitchUserVar(string userName, string varName, object? value, bool persisted = true);
        void SetTwitchUserVarById(string userId, string varName, object? value, bool persisted = true);
        void UnsetTwitchUserVar(string userName, string varName, bool persisted = true);
        void UnsetTwitchUserVarById(string userId, string varName, bool persisted = true);
        List<UserVariableValue<T>> GetTwitchUsersVar<T>(string varName, bool persisted = true);

        T? GetYouTubeUserVar<T>(string userName, string varName, bool persisted = true);
        T? GetYouTubeUserVarById<T>(string userId, string varName, bool persisted = true);
        void SetYouTubeUserVar(string userName, string varName, object? value, bool persisted = true);
        void SetYouTubeUserVarById(string userId, string varName, object? value, bool persisted = true);
        void UnsetYouTubeUserVar(string userName, string varName, bool persisted = true);
        void UnsetYouTubeUserVarById(string userId, string varName, bool persisted = true);
        List<UserVariableValue<T>> GetYouTubeUsersVar<T>(string varName, bool persisted = true);

        T? GetKickUserVar<T>(string userName, string varName, bool persisted = true);
        T? GetKickUserVarById<T>(string userId, string varName, bool persisted = true);
        void SetKickUserVar(string userName, string varName, object? value, bool persisted = true);
        void SetKickUserVarById(string userId, string varName, object? value, bool persisted = true);
        void UnsetKickUserVar(string userName, string varName, bool persisted = true);
        void UnsetKickUserVarById(string userId, string varName, bool persisted = true);
        List<UserVariableValue<T>> GetKickUsersVar<T>(string varName, bool persisted = true);

        void IncrementOrCreateTwitchUsersVarById(List<string> userIds, string varName, object value, bool persisted = true);
        void IncrementOrCreateYouTubeUsersVarById(List<string> userIds, string varName, object value, bool persisted = true);
        void IncrementOrCreateKickUsersVarById(List<string> userIds, string varName, object value, bool persisted = true);
        void IncrementAllTwitchUsersVar(string varName, object value, bool persisted = true);
        void IncrementAllYouTubeUsersVar(string varName, object value, bool persisted = true);
        void IncrementAllKickUsersVar(string varName, object value, bool persisted = true);

        void SendTrovoMessage(string message, bool bot = true);
        List<UserVariableValue<T>> GetTrovoUsersVar<T>(string varName, bool persisted = true);
        T? GetTrovoUserVarById<T>(string userId, string varName, bool persisted = true);
        void IncrementOrCreateTrovoUsersVarById(List<string> userIds, string varName, object value, bool persisted = true);

        void ShowToastNotification(string id, string title, string message, string? attribution = null, string? iconPath = null);
        void ShowToastNotification(string title, string message);
        bool DiscordPostTextToWebhook(string webhookUrl, string content, string? username = null, string? avatarUrl = null);
        void KeyboardPress(string keys);

        int AddQuoteForTwitch(string userId, string quote, bool byId = false);
        QuoteData? GetQuote(int quoteId);
        int GetQuoteCount();
        bool DeleteQuote(int quoteId);

        void StreamDeckSetTitle(string buttonId, string title);
        void StreamDeckSetBackgroundColor(string buttonId, string color);
        void StreamDeckSetValue(string buttonId, string value);

        bool AddGroup(string groupName);
        bool DeleteGroup(string groupName);
        bool GroupExists(string groupName);
        List<string> GetGroups();
        bool ClearUsersFromGroup(string groupName);
        bool AddUserToGroup(string userName, Platform platform, string groupName);
        bool AddUserIdToGroup(string userId, Platform platform, string groupName);
        bool RemoveUserFromGroup(string userName, Platform platform, string groupName);
        bool RemoveUserIdFromGroup(string userId, Platform platform, string groupName);
        bool UserInGroup(string userName, Platform platform, string groupName);
        bool UserIdInGroup(string userId, Platform platform, string groupName);
        List<GroupUser> UsersInGroup(string groupName);

        bool RunAction(string actionName, bool runImmediately = true);
        bool RunActionById(string actionId, bool runImmediately = true);
        bool ActionExists(string actionName);
        void EnableAction(string actionName);
        void DisableAction(string actionName);
        void EnableActionById(string actionId);
        void DisableActionById(string actionId);
        List<ActionData> GetActions();

        void EnableCommand(string id);
        void DisableCommand(string id);
        List<CommandData> GetCommands();
        void CommandResetGlobalCooldown(string id);
        void CommandRemoveGlobalCooldown(string id);
        void CommandAddToGlobalCooldown(string id, int seconds);
        void CommandResetUserCooldown(string id, string userId, Platform platform);
        void CommandRemoveUserCooldown(string id, string userId, Platform platform);
        void CommandAddToUserCooldown(string id, string userId, Platform platform, int seconds);
        void CommandResetAllUserCooldowns(string id);
        void CommandRemoveAllUserCooldowns(string id);
        void CommandSetGlobalCooldownDuration(string id, int seconds);
        void CommandSetUserCooldownDuration(string id, int seconds);

        void EnableTimer(string timerName);
        void DisableTimer(string timerName);
        void EnableTimerById(string timerId);
        void DisableTimerById(string timerId);
        bool GetTimerState(string timerId);
        void SetTimerInterval(string timerId, int interval);

        void PauseActionQueue(string name);
        void ResumeActionQueue(string name, bool clear = false);
        void PauseAllActionQueues();
        void ResumeAllActionQueues(bool clear = false);

        void Wait(int milliseconds);

        int Between(int min, int max);
        double NextDouble();
        string UrlEncode(string text);
        string EscapeString(string text);
        string GetVersion();
        string Parse(string text, Dictionary<string, object>? args = null);

        void SendMessage(string message, bool useBot = true, bool fallback = true);
        void SendAction(string action, bool useBot = true, bool fallback = true);
        void SendYouTubeMessage(string message, bool useBot = true, bool fallback = true, string? broadcastId = null);
        void SendYouTubeMessageToLatestMonitored(string message, bool useBot = true, bool fallback = true);
        void SendKickMessage(string message, bool useBot = true, bool fallback = true);

        TwitchUserInfo? TwitchGetBroadcaster();
        TwitchUserInfo? TwitchGetBot();
        string TwitchOAuthToken { get; }
        string TwitchClientId { get; }
        TwitchUserInfo? TwitchGetUserInfoByLogin(string userLogin);
        TwitchUserInfo? TwitchGetUserInfoById(string userId);
        TwitchUserInfoEx? TwitchGetExtendedUserInfoByLogin(string userLogin);
        TwitchUserInfoEx? TwitchGetExtendedUserInfoById(string userId);
        bool TwitchAddChannelTag(string tag);
        bool TwitchRemoveChannelTag(string tag);
        bool TwitchAddBlockedTerm(string term);
        void TwitchRewardGroupEnable(string groupName);
        void TwitchRewardGroupDisable(string groupName);
        void TwitchRewardGroupPause(string groupName);
        void TwitchRewardGroupUnPause(string groupName);
        List<TwitchRewardCounter> TwitchGetRewardUserCounters(string rewardId, bool persisted = true);
        void TwitchReplyToMessage(string message, string replyId, bool useBot = true, bool fallback = true);
        void TwitchAnnounce(string message, bool bot = false, string? color = null, bool fallback = true);
        void TwitchTimeoutUser(string userName, int duration, string? reason = null, bool throwOnError = false);
        void TwitchBanUser(string userName, string? reason = null, bool throwOnError = false);
        bool TwitchUnbanUser(string userName, bool bot = false);
        void TwitchDeleteChatMessage(string messageId, bool throwOnError = false);
        bool TwitchClearChatMessages(bool bot = true);
        bool TwitchSendShoutoutByLogin(string userLogin);
        bool TwitchSendShoutoutById(string userId);
        bool TwitchStartRaidByName(string userName);
        bool TwitchStartRaidById(string userId);
        bool TwitchCancelRaid();
        bool TwitchRunCommercial(int duration);
        bool TwitchShieldModeOn();
        bool TwitchShieldModeOff();
        void TwitchSlowMode(bool enabled = true, int duration = 0);
        void TwitchEmoteOnly(bool enabled = true);
        void TwitchFollowMode(bool enabled = true, int duration = 0);
        void TwitchSubscriberOnly(bool enabled = true);
        bool SetChannelTitle(string title);
        GameInfo? SetChannelGame(string game);
        bool SetChannelGameById(string gameId);
        bool TwitchSetChannelTags(List<string> tags);
        ClipData? CreateClip(string? title = null, int duration = 30);
        StreamMarker? CreateStreamMarker(string description);
        List<TwitchReward> TwitchGetRewards();
        void EnableReward(string rewardId);
        void DisableReward(string rewardId);
        void PauseReward(string rewardId);
        void UnPauseReward(string rewardId);
        bool TwitchRedemptionFulfill(string rewardId, string redemptionId);
        bool TwitchRedemptionCancel(string rewardId, string redemptionId);
        bool TwitchPollCreate(string title, List<string> choices, int duration, int channelPointsPerVote = 0);
        void TwitchPollArchive(string pollId);
        void TwitchPollTerminate(string pollId);
        string TwitchPredictionCreate(string title, List<string> options, int duration);
        string TwitchPredictionCreate(string title, string firstOption, string secondOption, int duration);
        void TwitchPredictionCancel(string predictionId);
        void TwitchPredictionLock(string predictionId);
        void TwitchPredictionResolve(string predictionId, string winningId);
        bool SendWhisper(string userName, string message, bool bot = true);
        bool TwitchWarnUser(string userName, string reason);
        bool TwitchApproveAutoHeldMessage(string heldMessageId);
        bool TwitchDenyAutoHeldMessage(string heldMessageId);
        bool TwitchAddModerator(string userName);
        bool TwitchRemoveModerator(string userName);
        bool TwitchAddVip(string userName);
        bool TwitchRemoveVip(string userName);
        List<TwitchUserInfo> TwitchGetVips();
        List<ClipData> GetAllClips(bool? isFeatured = null);
        List<ClipData> GetClips(int count, bool? isFeatured = null);
        List<ClipData> GetClipsForUser(string username, bool? isFeatured = null);
        List<ClipData> GetClipsForUser(string userName, int count, bool? isFeatured = null);
        List<ClipData> GetClipsForUser(string username, DateTime start, DateTime end, bool? isFeatured = null);
        List<ClipData> GetClipsForUser(string username, DateTime start, DateTime end, int count, bool? isFeatured = null);
        List<ClipData> GetClipsForUser(string username, TimeSpan duration, bool? isFeatured = null);
        List<ClipData> GetClipsForUser(string username, TimeSpan duration, int count, bool? isFeatured = null);
        List<ClipData> GetClipsForUserById(string userId, bool? isFeatured = null);
        List<ClipData> GetClipsForUserById(string userId, int count, bool? isFeatured = null);
        List<ClipData> GetClipsForUserById(string userId, DateTime start, DateTime end, bool? isFeatured = null);
        List<ClipData> GetClipsForUserById(string userId, DateTime start, DateTime end, int count, bool? isFeatured = null);
        List<ClipData> GetClipsForUserById(string userId, TimeSpan duration, bool? isFeatured = null);
        List<ClipData> GetClipsForUserById(string userId, TimeSpan duration, int count, bool? isFeatured = null);
        List<ClipData> GetClipsForGame(int gameId, bool? isFeatured = null);
        List<ClipData> GetClipsForGame(int gameId, int count, bool? isFeatured = null);
        List<ClipData> GetClipsForGame(int gameId, DateTime start, DateTime end, bool? isFeatured = null);
        List<ClipData> GetClipsForGame(int gameId, DateTime start, DateTime end, int count, bool? isFeatured = null);
        List<ClipData> GetClipsForGame(int gameId, TimeSpan duration, bool? isFeatured = null);
        List<ClipData> GetClipsForGame(int gameId, TimeSpan duration, int count, bool? isFeatured = null);
        bool UpdateReward(string rewardId, string? title = null, string? prompt = null, int? cost = null, string? backgroundColor = null);
        bool UpdateRewardTitle(string rewardId, string title);
        bool UpdateRewardPrompt(string rewardId, string prompt);
        bool UpdateRewardBackgroundColor(string rewardId, string backgroundColor);
        void UpdateRewardCost(string rewardId, int cost, bool additive = false);
        void UpdateRewardCooldown(string rewardId, long cooldown, bool additive = false);
        void UpdateRewardMaxPerStream(string rewardId, long redeems, bool additive = false);
        void UpdateRewardMaxPerUserPerStream(string rewardId, long redeems, bool additive = false);

        YouTubeUserInfo? YouTubeGetBroadcaster();
        YouTubeUserInfo? YouTubeGetBot();
        List<YouTubeBroadcastInfo> YouTubeGetMonitoredBroadcasts();
        bool YouTubeSetTitle(string title, string? broadcastId = null);
        bool YouTubeSetDescription(string description, string? broadcastId = null);
        bool YouTubeTimeoutUserById(string userId, int duration, string? broadcastId = null);
        bool YouTubeTimeoutUserByName(string userName, int duration, string? broadcastId = null);
        bool YouTubeBanUserById(string userId, string? broadcastId = null);
        bool YouTubeBanUserByName(string userName, string? broadcastId = null);

        KickUserInfo? KickGetBroadcaster();
        KickUserInfo? KickGetBot();
        void KickReplyToMessage(string message, string replyId, bool useBot = true, bool fallback = true);
        bool KickSetTitle(string title);
        KickCategory? KickSetCategory(string categoryName);
        bool KickTimeoutUser(string username, int duration, string? reason = null, bool bot = false);
        bool KickBanUser(string userName, string? reason = null, bool bot = false);
        bool KickUnbanUser(string userName, bool bot = false);
        bool KickDeleteChatMessage(string messageId);

        int TtsSpeak(string voiceAlias, string message, bool badWordFilter = false);
        double PlaySound(string fileName, float volume = 1.0f, bool finishBeforeContinuing = false, string? name = null, bool useFileName = true);
        double PlaySoundFromFolder(string path, float volume = 1.0f, bool recursive = false, bool finishBeforeContinuing = false, string? name = null, bool useFileName = true);

        void WebsocketBroadcastJson(string data);
        void WebsocketBroadcastString(string data);
        bool RegisterCustomTrigger(string triggerName, string eventName, string[] categories);
        void TriggerCodeEvent(string eventName, bool useArgs = true);
        void TriggerCodeEvent(string eventName, Dictionary<string, object> args);
        void TriggerCodeEvent(string eventName, string json);
        void TriggerEvent(string eventName, bool useArgs = true);

        bool ObsIsConnected(int connection = 0);
        bool ObsConnect(int connection = 0);
        void ObsDisconnect(int connection = 0);
        int ObsGetConnectionByName(string name);
        string ObsGetCurrentScene(int connection = 0);
        void ObsSetScene(string sceneName, int connection = 0);
        bool ObsIsSourceVisible(string scene, string source, int connection = 0);
        void ObsSetSourceVisibility(string scene, string source, bool visible, int connection = 0);
        void ObsSetSourceVisibilityState(string scene, string source, int state, int connection = 0);
        void ObsShowSource(string scene, string source, int connection = 0);
        void ObsHideSource(string scene, string source, int connection = 0);
        string ObsGetSceneItemProperties(string scene, string source, int connection = 0);
        void ObsHideSceneSources(string scene, int connection = 0);
        string ObsSetRandomSceneSourceVisible(string scene, int connection = 0);
        List<string> ObsGetGroupSources(string scene, string groupName, int connection = 0);
        void ObsHideGroupsSources(string scene, string groupName, int connection = 0);
        string ObsSetRandomGroupSourceVisible(string scene, string groupName, int connection = 0);
        bool ObsIsFilterEnabled(string scene, string filterName, int connection = 0);
        bool ObsIsFilterEnabled(string scene, string source, string filterName, int connection = 0);
        void ObsSetFilterState(string scene, string filterName, int state, int connection = 0);
        void ObsSetFilterState(string scene, string source, string filterName, int state, int connection = 0);
        void ObsShowFilter(string scene, string filterName, int connection = 0);
        void ObsShowFilter(string scene, string source, string filterName, int connection = 0);
        void ObsHideFilter(string scene, string filterName, int connection = 0);
        void ObsHideFilter(string scene, string source, string filterName, int connection = 0);
        void ObsToggleFilter(string scene, string filterName, int connection = 0);
        void ObsToggleFilter(string scene, string source, string filterName, int connection = 0);
        void ObsHideScenesFilters(string scene, int connection = 0);
        void ObsHideSourcesFilters(string scene, string source, int connection = 0);
        void ObsSetRandomFilterState(string scene, int state, int connection = 0);
        void ObsSetRandomFilterState(string scene, string source, int state, int connection = 0);
        void ObsSetSourceMuteState(string scene, string source, int state, int connection = 0);
        void ObsSourceMute(string scene, string source, int connection = 0);
        void ObsSourceUnMute(string scene, string source, int connection = 0);
        void ObsSourceMuteToggle(string scene, string source, int connection = 0);
        void ObsSetMute(string inputName, bool muted, int connection = 0);
        void ObsSetGdiText(string scene, string source, string text, int connection = 0);
        void ObsSetBrowserSource(string scene, string source, string url, int connection = 0);
        void ObsSetImageSourceFile(string scene, string source, string file, int connection = 0);
        void ObsSetMediaSourceFile(string scene, string source, string file, int connection = 0);
        void ObsSetColorSourceColor(string scene, string source, string hexColor, int connection = 0);
        void ObsSetColorSourceColor(string scene, string source, int a, int r, int g, int b, int connection = 0);
        void ObsSetColorSourceRandomColor(string scene, string source, int connection = 0);
        void ObsMediaPlay(string scene, string source, int connection = 0);
        void ObsMediaPause(string scene, string source, int connection = 0);
        void ObsMediaRestart(string scene, string source, int connection = 0);
        void ObsMediaStop(string scene, string source, int connection = 0);
        void ObsMediaNext(string scene, string source, int connection = 0);
        void ObsMediaPrevious(string scene, string source, int connection = 0);
        void ObsSetMediaState(string scene, string source, int state, int connection = 0);
        bool ObsIsRecording(int connection = 0);
        void ObsStartRecording(int connection = 0);
        void ObsStopRecording(int connection = 0);
        void ObsPauseRecording(int connection = 0);
        void ObsResumeRecording(int connection = 0);
        bool ObsCreateRecordChapter(string chapterName, int connection = 0);
        bool ObsIsStreaming(int connection = 0);
        void ObsStartStreaming(int connection = 0);
        void ObsStopStreaming(int connection = 0);
        void ObsReplayBufferStart(int connection = 0);
        void ObsReplayBufferStop(int connection = 0);
        void ObsReplayBufferSave(int connection = 0);
        void ObsSetReplayBufferState(int state, int connection = 0);
        bool ObsTakeScreenshot(string source, string path, int quality = -1, int connection = 0);
        string ObsSendRaw(string requestType, string data, int connection = 0);
        string ObsSendBatchRaw(string data, bool haltOnFailure = false, int executionType = 0, int connection = 0);
        long ObsConvertColorHex(string colorHex);
        long ObsConvertRgb(int a, int r, int g, int b);
    }

    public class CPHInlineBase
    {
        public IInlineInvokeProxy CPH { get; set; } = null!;
        public Dictionary<string, object> args { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public virtual void Init()
        {
        }

        public virtual void Dispose()
        {
        }
    }
}