using Streamer.bot.Common.Events;
using Streamer.bot.Plugin.Interface;
using Towncrier.Plugin.V1;

namespace TownCrier.SBCompat.Runtime;

public sealed class CphProxy : IInlineInvokeProxy
{
    private readonly IHostBridge _host;
    private readonly CphExecutionContext _ctx;

    public CphProxy(IHostBridge host, CphExecutionContext ctx)
    {
        _host = host;
        _ctx = ctx;
    }

    public void LogInfo(string logLine) => _host.Log(LogLevel.Info, logLine);
    public void LogWarn(string logLine) => _host.Log(LogLevel.Warn, logLine);
    public void LogError(string logLine) => _host.Log(LogLevel.Error, logLine);
    public void LogDebug(string logLine) => _host.Log(LogLevel.Debug, logLine);
    public void LogVerbose(string logLine) => _host.Log(LogLevel.Debug, "[Verbose] " + logLine);

    public bool TryGetArg<T>(string argName, out T value) => _ctx.TryGetArg(argName, out value);
    public bool TryGetArg(string argName, out object value) => _ctx.TryGetArgObject(argName, out value);
    public void SetArgument(string variableName, object? value) => _ctx.SetArgument(variableName, value);
    public void UnsetArgument(string variableName) => _ctx.UnsetArgument(variableName);

    public EventSource GetSource() => _ctx.Source;
    public EventType GetEventType() => _ctx.EventType;

    public T? GetGlobalVar<T>(string varName, bool persisted = true)
    {
        var scope = persisted ? VarScope.GlobalPersistent : VarScope.GlobalEphemeral;
        if (!_host.TryGetVar(scope, string.Empty, string.Empty, varName, out var val))
        {
            return default;
        }
        return CphExecutionContext.TryConvertValue<T>(CphExecutionContext.ProtoValueToObject(val), out var converted)
            ? converted
            : default;
    }

    public void SetGlobalVar(string varName, object? value, bool persisted = true)
    {
        var scope = persisted ? VarScope.GlobalPersistent : VarScope.GlobalEphemeral;
        if (value is null)
        {
            _host.SetVar(scope, string.Empty, string.Empty, varName, null, delete: true);
            return;
        }
        _host.SetVar(scope, string.Empty, string.Empty, varName, CphExecutionContext.ObjectToProtoValue(value), delete: false);
    }

    public void UnsetGlobalVar(string varName, bool persisted = true)
    {
        var scope = persisted ? VarScope.GlobalPersistent : VarScope.GlobalEphemeral;
        _host.SetVar(scope, string.Empty, string.Empty, varName, null, delete: true);
    }

    public T? GetUserVar<T>(string userName, string varName, bool persisted = true)
        => GetUserVarById<T>(userName, varName, persisted);

    public T? GetUserVarById<T>(string userId, string varName, bool persisted = true)
    {
        var plat = string.IsNullOrWhiteSpace(_ctx.Platform) ? "twitch" : _ctx.Platform;
        if (!_host.TryGetVar(VarScope.UserPersistent, plat, userId, varName, out var val))
        {
            return default;
        }
        return CphExecutionContext.TryConvertValue<T>(CphExecutionContext.ProtoValueToObject(val), out var converted)
            ? converted
            : default;
    }

    public void SetUserVar(string userName, string varName, object? value, bool persisted = true)
        => SetUserVarById(userName, varName, value, persisted);

    public void SetUserVarById(string userId, string varName, object? value, bool persisted = true)
    {
        var plat = string.IsNullOrWhiteSpace(_ctx.Platform) ? "twitch" : _ctx.Platform;
        if (value is null)
        {
            _host.SetVar(VarScope.UserPersistent, plat, userId, varName, null, delete: true);
            return;
        }
        _host.SetVar(VarScope.UserPersistent, plat, userId, varName, CphExecutionContext.ObjectToProtoValue(value), delete: false);
    }

    public void UnsetUserVar(string userName, string varName, bool persisted = true)
        => UnsetUserVarById(userName, varName, persisted);

    public void UnsetUserVarById(string userId, string varName, bool persisted = true)
    {
        var plat = string.IsNullOrWhiteSpace(_ctx.Platform) ? "twitch" : _ctx.Platform;
        _host.SetVar(VarScope.UserPersistent, plat, userId, varName, null, delete: true);
    }

    public bool RunAction(string actionName, bool runImmediately = true)
    {
        _host.RunBotAction(actionName, _ctx.ToUpdatedProtoArgs(), runImmediately);
        return true;
    }

    public bool RunActionById(string actionId, bool runImmediately = true)
        => RunAction(actionId, runImmediately);

    public void Wait(int milliseconds)
    {
        if (milliseconds > 0)
        {
            Thread.Sleep(Math.Min(milliseconds, 20_000));
        }
    }

    public void SendMessage(string message, bool useBot = true, bool fallback = true)
    {
        if (string.IsNullOrEmpty(message))
        {
            return;
        }
        _host.SendChat(new SendChatRequest
        {
            Platform = "twitch",
            Channel = _ctx.Channel,
            Text = message,
            ReplyToMessageId = _ctx.ReplyToMessageId,
            SendAs = useBot ? "bot" : "broadcaster",
        });
    }

    public void SendAction(string action, bool useBot = true, bool fallback = true)
        => SendMessage("/me " + action, useBot, fallback);

    public void SendYouTubeMessage(string message, bool useBot = true, bool fallback = true)
    {
        if (string.IsNullOrEmpty(message))
        {
            return;
        }
        _host.SendChat(new SendChatRequest
        {
            Platform = "youtube",
            Channel = _ctx.Channel,
            Text = message,
            SendAs = useBot ? "bot" : "broadcaster",
        });
    }

    public void SendKickMessage(string message, bool useBot = true, bool fallback = true)
    {
        if (string.IsNullOrEmpty(message))
        {
            return;
        }
        _host.SendChat(new SendChatRequest
        {
            Platform = "kick",
            Channel = _ctx.Channel,
            Text = message,
            SendAs = useBot ? "bot" : "broadcaster",
        });
    }

    public void TwitchAnnounce(string message, bool bot = false, string? color = null, bool fallback = true)
    {
        _host.SendChat(new SendChatRequest
        {
            Platform = "twitch",
            Channel = _ctx.Channel,
            Text = message,
            AsAnnouncement = true,
            SendAs = bot ? "bot" : "broadcaster",
        });
    }

    public void TwitchTimeoutUser(string userName, int duration, string? reason = null, bool throwOnError = false)
    {
        _host.Moderate(new ModerateRequest
        {
            Platform = "twitch",
            Action = "timeout",
            UserName = userName,
            DurationSeconds = Math.Max(1, duration),
            Reason = reason ?? string.Empty,
        });
    }

    public void TwitchBanUser(string userName, string? reason = null, bool throwOnError = false)
    {
        _host.Moderate(new ModerateRequest
        {
            Platform = "twitch",
            Action = "ban",
            UserName = userName,
            Reason = reason ?? string.Empty,
        });
    }

    public void TwitchDeleteChatMessage(string messageId, bool throwOnError = false)
    {
        _host.Moderate(new ModerateRequest
        {
            Platform = "twitch",
            Action = "delete",
            MessageId = messageId,
        });
    }

    public int TtsSpeak(string voiceAlias, string message, bool badWordFilter = false)
    {
        _host.Speak(new SpeakRequest
        {
            VoiceId = voiceAlias ?? string.Empty,
            Text = message ?? string.Empty,
            Speed = 1.0f,
            Priority = 1,
        });
        return 0;
    }

    public void PlaySound(string fileName, float volume = 1.0f, bool finishBeforeContinuing = false)
    {
        _host.Log(LogLevel.Warn, $"CPH.PlaySound({fileName}) is not yet wired in TownCrier.SBCompat; use TownCrier's native Play Sound sub-action.");
    }

    public void WebsocketBroadcastJson(string data)
        => _host.OverlayBroadcast("streamerbot_csharp", data ?? "{}");

    public void WebsocketBroadcastString(string data)
        => _host.OverlayBroadcast("streamerbot_csharp", System.Text.Json.JsonSerializer.Serialize(new { data }));

    public void ObsSetScene(string scene, int connection = 0)
        => _host.Log(LogLevel.Warn, $"CPH.ObsSetScene({scene}): use TownCrier's native OBS sub-action for direct OBS control.");

    public void ObsSetSourceVisibility(string scene, string source, bool visible, int connection = 0)
        => _host.Log(LogLevel.Warn, $"CPH.ObsSetSourceVisibility({scene}, {source}, {visible}): use TownCrier's native OBS sub-action for direct OBS control.");

    public void ObsSetMute(string inputName, bool muted, int connection = 0)
        => _host.Log(LogLevel.Warn, $"CPH.ObsSetMute({inputName}, {muted}): use TownCrier's native OBS sub-action for direct OBS control.");
}
