using Streamer.bot.Common.Events;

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

        T? GetUserVar<T>(string userName, string varName, bool persisted = true);
        T? GetUserVarById<T>(string userId, string varName, bool persisted = true);
        void SetUserVar(string userName, string varName, object? value, bool persisted = true);
        void SetUserVarById(string userId, string varName, object? value, bool persisted = true);
        void UnsetUserVar(string userName, string varName, bool persisted = true);
        void UnsetUserVarById(string userId, string varName, bool persisted = true);

        bool RunAction(string actionName, bool runImmediately = true);
        bool RunActionById(string actionId, bool runImmediately = true);
        void Wait(int milliseconds);

        void SendMessage(string message, bool useBot = true, bool fallback = true);
        void SendAction(string action, bool useBot = true, bool fallback = true);
        void SendYouTubeMessage(string message, bool useBot = true, bool fallback = true);
        void SendKickMessage(string message, bool useBot = true, bool fallback = true);

        void TwitchAnnounce(string message, bool bot = false, string? color = null, bool fallback = true);
        void TwitchTimeoutUser(string userName, int duration, string? reason = null, bool throwOnError = false);
        void TwitchBanUser(string userName, string? reason = null, bool throwOnError = false);
        void TwitchDeleteChatMessage(string messageId, bool throwOnError = false);

        int TtsSpeak(string voiceAlias, string message, bool badWordFilter = false);
        void PlaySound(string fileName, float volume = 1.0f, bool finishBeforeContinuing = false);

        void WebsocketBroadcastJson(string data);
        void WebsocketBroadcastString(string data);

        void ObsSetScene(string scene, int connection = 0);
        void ObsSetSourceVisibility(string scene, string source, bool visible, int connection = 0);
        void ObsSetMute(string inputName, bool muted, int connection = 0);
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
