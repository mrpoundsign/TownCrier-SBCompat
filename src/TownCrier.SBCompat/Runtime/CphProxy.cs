using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Streamer.bot.Common.Events;
using Streamer.bot.Plugin.Interface;
using Streamer.bot.Plugin.Interface.Enums;
using Streamer.bot.Plugin.Interface.Model;
using Towncrier.Plugin.V1;

namespace TownCrier.SBCompat.Runtime;

public sealed partial class CphProxy : IInlineInvokeProxy
{
    private static readonly ConcurrentDictionary<string, (string TriggerName, string[] Categories)> CustomTriggers =
        new(StringComparer.OrdinalIgnoreCase);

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

    public List<GlobalVariableValue> GetGlobalVarValues(bool persisted = true)
    {
        var scope = persisted ? VarScope.GlobalPersistent : VarScope.GlobalEphemeral;
        var resp = _host.ListVars(new ListVarsRequest { Scope = scope });
        if (resp is null)
        {
            return [];
        }
        var outList = new List<GlobalVariableValue>(resp.Items.Count);
        foreach (var item in resp.Items)
        {
            outList.Add(new GlobalVariableValue
            {
                VariableName = item.Key,
                Value = CphExecutionContext.ProtoValueToObject(item.Value),
                LastWrite = item.UpdatedAtUnix > 0 ? DateTimeOffset.FromUnixTimeSeconds(item.UpdatedAtUnix).UtcDateTime : DateTime.MinValue,
            });
        }
        return outList;
    }

    public void UnsetAllUsersVar(string varName, bool persisted = true)
        => _host.ListVars(new ListVarsRequest
        {
            Scope = VarScope.UserPersistent,
            Key = varName ?? string.Empty,
            DeleteAll = true,
        });

    public T? GetTwitchUserVar<T>(string userName, string varName, bool persisted = true)
        => GetPlatformUserVar<T>("twitch", userName, varName);

    public T? GetTwitchUserVarById<T>(string userId, string varName, bool persisted = true)
        => GetPlatformUserVar<T>("twitch", userId, varName);

    public void SetTwitchUserVar(string userName, string varName, object? value, bool persisted = true)
        => SetPlatformUserVar("twitch", userName, varName, value);

    public void SetTwitchUserVarById(string userId, string varName, object? value, bool persisted = true)
        => SetPlatformUserVar("twitch", userId, varName, value);

    public void UnsetTwitchUserVar(string userName, string varName, bool persisted = true)
        => SetPlatformUserVar("twitch", userName, varName, null);

    public void UnsetTwitchUserVarById(string userId, string varName, bool persisted = true)
        => SetPlatformUserVar("twitch", userId, varName, null);

    public List<UserVariableValue<T>> GetTwitchUsersVar<T>(string varName, bool persisted = true)
        => GetPlatformUsersVar<T>("twitch", varName);

    public T? GetYouTubeUserVar<T>(string userName, string varName, bool persisted = true)
        => GetPlatformUserVar<T>("youtube", userName, varName);

    public T? GetYouTubeUserVarById<T>(string userId, string varName, bool persisted = true)
        => GetPlatformUserVar<T>("youtube", userId, varName);

    public void SetYouTubeUserVar(string userName, string varName, object? value, bool persisted = true)
        => SetPlatformUserVar("youtube", userName, varName, value);

    public void SetYouTubeUserVarById(string userId, string varName, object? value, bool persisted = true)
        => SetPlatformUserVar("youtube", userId, varName, value);

    public void UnsetYouTubeUserVar(string userName, string varName, bool persisted = true)
        => SetPlatformUserVar("youtube", userName, varName, null);

    public void UnsetYouTubeUserVarById(string userId, string varName, bool persisted = true)
        => SetPlatformUserVar("youtube", userId, varName, null);

    public List<UserVariableValue<T>> GetYouTubeUsersVar<T>(string varName, bool persisted = true)
        => GetPlatformUsersVar<T>("youtube", varName);

    public T? GetKickUserVar<T>(string userName, string varName, bool persisted = true)
        => GetPlatformUserVar<T>("kick", userName, varName);

    public T? GetKickUserVarById<T>(string userId, string varName, bool persisted = true)
        => GetPlatformUserVar<T>("kick", userId, varName);

    public void SetKickUserVar(string userName, string varName, object? value, bool persisted = true)
        => SetPlatformUserVar("kick", userName, varName, value);

    public void SetKickUserVarById(string userId, string varName, object? value, bool persisted = true)
        => SetPlatformUserVar("kick", userId, varName, value);

    public void UnsetKickUserVar(string userName, string varName, bool persisted = true)
        => SetPlatformUserVar("kick", userName, varName, null);

    public void UnsetKickUserVarById(string userId, string varName, bool persisted = true)
        => SetPlatformUserVar("kick", userId, varName, null);

    public List<UserVariableValue<T>> GetKickUsersVar<T>(string varName, bool persisted = true)
        => GetPlatformUsersVar<T>("kick", varName);

    public void IncrementOrCreateTwitchUsersVarById(List<string> userIds, string varName, object value, bool persisted = true)
        => IncrementPlatformUsersVarById("twitch", userIds, varName, value);

    public void IncrementOrCreateYouTubeUsersVarById(List<string> userIds, string varName, object value, bool persisted = true)
        => IncrementPlatformUsersVarById("youtube", userIds, varName, value);

    public void IncrementOrCreateKickUsersVarById(List<string> userIds, string varName, object value, bool persisted = true)
        => IncrementPlatformUsersVarById("kick", userIds, varName, value);

    public void IncrementAllTwitchUsersVar(string varName, object value, bool persisted = true)
        => IncrementAllPlatformUsersVar("twitch", varName, value);

    public void IncrementAllYouTubeUsersVar(string varName, object value, bool persisted = true)
        => IncrementAllPlatformUsersVar("youtube", varName, value);

    public void IncrementAllKickUsersVar(string varName, object value, bool persisted = true)
        => IncrementAllPlatformUsersVar("kick", varName, value);

    private void IncrementPlatformUsersVarById(string platform, List<string> userIds, string varName, object value)
    {
        if (userIds is null || userIds.Count == 0 || string.IsNullOrWhiteSpace(varName))
        {
            return;
        }
        var req = new PlatformActionRequest
        {
            Platform = platform,
            Operation = "increment_users_var",
            Target = varName.Trim(),
            Text = Convert.ToString(value ?? 1, CultureInfo.InvariantCulture) ?? "1",
        };
        foreach (var uid in userIds)
        {
            if (!string.IsNullOrWhiteSpace(uid))
            {
                req.Choices.Add(uid.Trim());
            }
        }
        if (req.Choices.Count > 0)
        {
            _host.PlatformAction(req);
        }
    }

    private void IncrementAllPlatformUsersVar(string platform, string varName, object value)
    {
        if (string.IsNullOrWhiteSpace(varName))
        {
            return;
        }
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = platform,
            Operation = "increment_all_users_var",
            Target = varName.Trim(),
            Text = Convert.ToString(value ?? 1, CultureInfo.InvariantCulture) ?? "1",
        });
    }

    public void SendTrovoMessage(string message, bool bot = true)
        => LogDebug("SendTrovoMessage ignored: Trovo is not a supported TownCrier platform.");

    public List<UserVariableValue<T>> GetTrovoUsersVar<T>(string varName, bool persisted = true)
    {
        LogDebug("GetTrovoUsersVar returning empty list: Trovo is not a supported TownCrier platform.");
        return [];
    }

    public T? GetTrovoUserVarById<T>(string userId, string varName, bool persisted = true)
    {
        LogDebug("GetTrovoUserVarById returning default: Trovo is not a supported TownCrier platform.");
        return default;
    }

    public void IncrementOrCreateTrovoUsersVarById(List<string> userIds, string varName, object value, bool persisted = true)
        => LogDebug("IncrementOrCreateTrovoUsersVarById ignored: Trovo is not a supported TownCrier platform.");

    public void ShowToastNotification(string id, string title, string message, string? attribution = null, string? iconPath = null)
    {
        var body = string.IsNullOrWhiteSpace(attribution) ? (message ?? string.Empty) : $"{message ?? string.Empty}\n— {attribution}";
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "send_notification",
            Text = title ?? string.Empty,
            Description = body,
        });
    }

    public void ShowToastNotification(string title, string message)
        => ShowToastNotification(string.Empty, title, message, null, null);

    public bool DiscordPostTextToWebhook(string webhookUrl, string content, string? username = null, string? avatarUrl = null)
    {
        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            return false;
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "discord_webhook",
            Target = webhookUrl.Trim(),
            Text = content ?? string.Empty,
            Description = username ?? string.Empty,
            Prompt = avatarUrl ?? string.Empty,
        });
        return resp?.UserExists ?? false;
    }

    public void KeyboardPress(string keys)
        => LogWarn($"CPH.KeyboardPress({keys}) is disabled in TownCrier-SBCompat for security.");

    public int AddQuoteForTwitch(string userId, string quote, bool byId = false)
    {
        if (string.IsNullOrWhiteSpace(quote))
        {
            return 0;
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "quote_add",
            Target = userId ?? string.Empty,
            Text = quote,
            Mode = byId ? "by_id" : "by_name",
        });
        return resp is not null && int.TryParse(resp.ResolvedId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) ? id : 0;
    }

    public QuoteData? GetQuote(int quoteId)
    {
        if (quoteId <= 0)
        {
            return null;
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "quote_get",
            Cost = quoteId,
        });
        if (resp is null || !resp.UserExists || string.IsNullOrWhiteSpace(resp.JsonResult))
        {
            return null;
        }
        try
        {
            using var doc = JsonDocument.Parse(resp.JsonResult);
            var root = doc.RootElement;
            var tsUnix = root.TryGetProperty("timestamp", out var tsEl) && tsEl.TryGetInt64(out var tsVal) ? tsVal : 0;
            return new QuoteData
            {
                Id = root.TryGetProperty("id", out var idEl) && idEl.TryGetInt32(out var idVal) ? idVal : quoteId,
                Platform = root.TryGetProperty("platform", out var pEl) ? pEl.GetString() ?? "twitch" : "twitch",
                UserId = root.TryGetProperty("user_id", out var uidEl) ? uidEl.GetString() ?? string.Empty : string.Empty,
                User = root.TryGetProperty("user_name", out var unEl) ? unEl.GetString() ?? string.Empty : string.Empty,
                GameName = root.TryGetProperty("game_name", out var gEl) ? gEl.GetString() ?? string.Empty : string.Empty,
                Quote = root.TryGetProperty("quote", out var qEl) ? qEl.GetString() ?? string.Empty : string.Empty,
                Timestamp = tsUnix > 0 ? DateTimeOffset.FromUnixTimeSeconds(tsUnix).UtcDateTime : DateTime.MinValue,
            };
        }
        catch
        {
            return null;
        }
    }

    public int GetQuoteCount()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "quote_count",
        });
        return resp is not null && int.TryParse(resp.ResolvedId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ? count : 0;
    }

    public bool DeleteQuote(int quoteId)
    {
        if (quoteId <= 0)
        {
            return false;
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "quote_delete",
            Cost = quoteId,
        });
        return resp?.UserExists ?? false;
    }

    public void StreamDeckSetTitle(string buttonId, string title)
    {
        if (string.IsNullOrWhiteSpace(buttonId))
        {
            return;
        }
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "deck_visual_set",
            Target = buttonId.Trim(),
            Mode = "title",
            Text = title ?? string.Empty,
        });
    }

    public void StreamDeckSetBackgroundColor(string buttonId, string color)
    {
        if (string.IsNullOrWhiteSpace(buttonId))
        {
            return;
        }
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "deck_visual_set",
            Target = buttonId.Trim(),
            Mode = "background_color",
            Color = color ?? string.Empty,
        });
    }

    public void StreamDeckSetValue(string buttonId, string value)
    {
        if (string.IsNullOrWhiteSpace(buttonId))
        {
            return;
        }
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "deck_visual_set",
            Target = buttonId.Trim(),
            Mode = "value",
            Text = value ?? string.Empty,
        });
    }

    private T? GetPlatformUserVar<T>(string platform, string userIdOrName, string varName)
    {
        if (!_host.TryGetVar(VarScope.UserPersistent, platform, userIdOrName, varName, out var val))
        {
            return default;
        }
        return CphExecutionContext.TryConvertValue<T>(CphExecutionContext.ProtoValueToObject(val), out var converted)
            ? converted
            : default;
    }

    private void SetPlatformUserVar(string platform, string userIdOrName, string varName, object? value)
    {
        if (value is null)
        {
            _host.SetVar(VarScope.UserPersistent, platform, userIdOrName, varName, null, delete: true);
            return;
        }
        _host.SetVar(VarScope.UserPersistent, platform, userIdOrName, varName, CphExecutionContext.ObjectToProtoValue(value), delete: false);
    }

    private List<UserVariableValue<T>> GetPlatformUsersVar<T>(string platform, string varName)
    {
        var resp = _host.ListVars(new ListVarsRequest
        {
            Scope = VarScope.UserPersistent,
            Platform = platform,
            Key = varName ?? string.Empty,
        });
        if (resp is null)
        {
            return [];
        }
        var outList = new List<UserVariableValue<T>>(resp.Items.Count);
        foreach (var item in resp.Items)
        {
            CphExecutionContext.TryConvertValue<T>(CphExecutionContext.ProtoValueToObject(item.Value), out var typedVal);
            outList.Add(new UserVariableValue<T>
            {
                UserId = item.UserId,
                UserLogin = item.UserId,
                UserName = item.UserId,
                UserType = item.Platform,
                VariableName = item.Key,
                Value = typedVal,
                LastWrite = item.UpdatedAtUnix > 0 ? DateTimeOffset.FromUnixTimeSeconds(item.UpdatedAtUnix).UtcDateTime : DateTime.MinValue,
            });
        }
        return outList;
    }

    private static string PlatformToString(Platform platform) => platform switch
    {
        Platform.Twitch => "twitch",
        Platform.YouTube => "youtube",
        Platform.Trovo => "trovo",
        Platform.Kick => "kick",
        Platform.TikTok => "tiktok",
        _ => "twitch",
    };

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
            Thread.Sleep(Math.Min(milliseconds, 300_000));
        }
    }

    public int Between(int min, int max)
    {
        if (min > max)
        {
            (min, max) = (max, min);
        }
        if (min == max)
        {
            return min;
        }
        return (int)Random.Shared.NextInt64(min, (long)max + 1);
    }

    public double NextDouble() => Random.Shared.NextDouble();

    public string UrlEncode(string text) => Uri.EscapeDataString(text ?? string.Empty);

    public string EscapeString(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }
        var sb = new StringBuilder(text.Length + 8);
        foreach (var ch in text)
        {
            switch (ch)
            {
                case '\\':
                    sb.Append("\\\\");
                    break;
                case '"':
                    sb.Append("\\\"");
                    break;
                case '\r':
                    sb.Append("\\r");
                    break;
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                default:
                    sb.Append(ch);
                    break;
            }
        }
        return sb.ToString();
    }

    public string GetVersion() => "1.0.4";

    public string Parse(string text, Dictionary<string, object>? args = null)
    {
        if (string.IsNullOrEmpty(text) || (!text.Contains('%') && !text.Contains('~')))
        {
            return text ?? string.Empty;
        }

        var now = DateTime.Now;
        var sb = new StringBuilder(text.Length + 16);
        var i = 0;
        while (i < text.Length)
        {
            var ch = text[i];
            if (ch == '%')
            {
                var endIdx = text.IndexOf('%', i + 1);
                if (endIdx < 0)
                {
                    sb.Append('%');
                    i++;
                    continue;
                }
                var token = text[(i + 1)..endIdx].Trim();
                if (TryResolvePercentToken(token, args, now, out var replacement))
                {
                    sb.Append(replacement);
                    i = endIdx + 1;
                    continue;
                }
                sb.Append('%');
                i++;
                continue;
            }

            if (ch == '~')
            {
                var endIdx = text.IndexOf('~', i + 1);
                if (endIdx < 0)
                {
                    sb.Append('~');
                    i++;
                    continue;
                }
                var token = text[(i + 1)..endIdx].Trim();
                if (!string.IsNullOrEmpty(token) && !token.Any(char.IsWhiteSpace) && TryResolveGlobalString(token, out var gVal))
                {
                    sb.Append(gVal);
                    i = endIdx + 1;
                    continue;
                }
                sb.Append('~');
                i++;
                continue;
            }

            sb.Append(ch);
            i++;
        }
        return sb.ToString();
    }

    private bool TryResolvePercentToken(string token, Dictionary<string, object>? extraArgs, DateTime now, out string value)
    {
        if (string.IsNullOrEmpty(token))
        {
            value = string.Empty;
            return false;
        }

        if (extraArgs is not null)
        {
            if (extraArgs.TryGetValue(token, out var directObj) && directObj is not null)
            {
                value = Convert.ToString(directObj, CultureInfo.InvariantCulture) ?? string.Empty;
                return true;
            }
            foreach (var kv in extraArgs)
            {
                if (string.Equals(kv.Key, token, StringComparison.OrdinalIgnoreCase) && kv.Value is not null)
                {
                    value = Convert.ToString(kv.Value, CultureInfo.InvariantCulture) ?? string.Empty;
                    return true;
                }
            }
        }

        if (_ctx.TryGetArg<string>(token, out var ctxVal))
        {
            value = ctxVal;
            return true;
        }

        switch (token.ToLowerInvariant())
        {
            case "date":
                value = now.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
                return true;
            case "time":
                value = now.ToString("HH:mm", CultureInfo.InvariantCulture);
                return true;
            case "longtime":
                value = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
                return true;
            case "unixtime":
                value = new DateTimeOffset(now).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
                return true;
            case "filedatetime":
                value = now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
                return true;
            case "utcdate":
                value = now.ToUniversalTime().ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
                return true;
            case "utctime":
                value = now.ToUniversalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
                return true;
        }

        if (token.StartsWith("date:", StringComparison.OrdinalIgnoreCase) && token.Length > 5)
        {
            try
            {
                value = now.ToString(token[5..], CultureInfo.InvariantCulture);
                return true;
            }
            catch
            {
                value = string.Empty;
                return false;
            }
        }

        if (token.StartsWith("global.", StringComparison.OrdinalIgnoreCase) && token.Length > 7)
        {
            if (TryResolveGlobalString(token[7..].Trim(), out var gVal))
            {
                value = gVal;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private bool TryResolveGlobalString(string varName, out string value)
    {
        if (_host.TryGetVar(VarScope.GlobalPersistent, string.Empty, string.Empty, varName, out var persisted) && persisted is not null)
        {
            value = CphExecutionContext.ValueToString(persisted);
            return true;
        }
        if (_host.TryGetVar(VarScope.GlobalEphemeral, string.Empty, string.Empty, varName, out var ephemeral) && ephemeral is not null)
        {
            value = CphExecutionContext.ValueToString(ephemeral);
            return true;
        }
        value = string.Empty;
        return false;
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

    public void SendYouTubeMessage(string message, bool useBot = true, bool fallback = true, string? broadcastId = null)
    {
        if (string.IsNullOrEmpty(message))
        {
            return;
        }
        _host.SendChat(new SendChatRequest
        {
            Platform = "youtube",
            Channel = string.IsNullOrWhiteSpace(broadcastId) ? _ctx.Channel : broadcastId,
            Text = message,
            SendAs = useBot ? "bot" : "broadcaster",
        });
    }

    public void SendYouTubeMessageToLatestMonitored(string message, bool useBot = true, bool fallback = true)
        => SendYouTubeMessage(message, useBot, fallback, null);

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
        if (!string.IsNullOrWhiteSpace(color))
        {
            _host.PlatformAction(new PlatformActionRequest
            {
                Platform = "twitch",
                Operation = "announcement",
                Text = message ?? string.Empty,
                Color = color,
                SendAs = bot ? "bot" : "broadcaster",
            });
            return;
        }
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

    public double PlaySound(string fileName, float volume = 1.0f, bool finishBeforeContinuing = false, string? name = null, bool useFileName = true)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return 0.0;
        }
        return _host.PlaySound(new PlaySoundRequest
        {
            FilePath = fileName,
            Volume = volume,
            FinishBeforeContinuing = finishBeforeContinuing,
        });
    }

    public double PlaySoundFromFolder(string path, float volume = 1.0f, bool recursive = false, bool finishBeforeContinuing = false, string? name = null, bool useFileName = true)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return 0.0;
        }
        var searchOpt = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        var files = Directory.EnumerateFiles(path, "*.*", searchOpt)
            .Where(f => f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".wave", StringComparison.OrdinalIgnoreCase)
                     || f.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (files.Length == 0)
        {
            return 0.0;
        }
        var chosen = files[Random.Shared.Next(files.Length)];
        return PlaySound(chosen, volume, finishBeforeContinuing, name, useFileName);
    }

    public void WebsocketBroadcastJson(string data)
        => _host.OverlayBroadcast("streamerbot_csharp", data ?? "{}");

    public void WebsocketBroadcastString(string data)
        => _host.OverlayBroadcast("streamerbot_csharp", JsonSerializer.Serialize(new { data }));

    public bool RegisterCustomTrigger(string triggerName, string eventName, string[] categories)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            return false;
        }
        CustomTriggers[eventName.Trim()] = (triggerName?.Trim() ?? eventName.Trim(), categories ?? []);
        return true;
    }

    public void TriggerCodeEvent(string eventName, bool useArgs = true)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            return;
        }
        var pbArgs = useArgs ? _ctx.ToUpdatedProtoArgs() : new ActionArgs();
        _host.EmitTrigger(eventName.Trim(), pbArgs);
    }

    public void TriggerCodeEvent(string eventName, Dictionary<string, object> args)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            return;
        }
        var pbArgs = new ActionArgs();
        if (args is not null)
        {
            foreach (var kv in args)
            {
                if (string.IsNullOrWhiteSpace(kv.Key))
                {
                    continue;
                }
                var pv = CphExecutionContext.ObjectToProtoValue(kv.Value);
                if (pv is not null)
                {
                    pbArgs.Args[kv.Key] = pv;
                }
            }
        }
        _host.EmitTrigger(eventName.Trim(), pbArgs);
    }

    public void TriggerCodeEvent(string eventName, string json)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            return;
        }
        var pbArgs = new ActionArgs();
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        var pv = JsonElementToProtoValue(prop.Value);
                        if (pv is not null)
                        {
                            pbArgs.Args[prop.Name] = pv;
                        }
                    }
                }
                else
                {
                    pbArgs.Args["data"] = new ActionValue { StringVal = json };
                }
            }
            catch
            {
                pbArgs.Args["data"] = new ActionValue { StringVal = json };
            }
        }
        _host.EmitTrigger(eventName.Trim(), pbArgs);
    }

    public void TriggerEvent(string eventName, bool useArgs = true)
        => TriggerCodeEvent(eventName, useArgs);

    private static ActionValue? JsonElementToProtoValue(JsonElement el) =>
        el.ValueKind switch
        {
            JsonValueKind.String => new ActionValue { StringVal = el.GetString() ?? string.Empty },
            JsonValueKind.True => new ActionValue { BoolVal = true },
            JsonValueKind.False => new ActionValue { BoolVal = false },
            JsonValueKind.Number when el.TryGetInt64(out var l) => new ActionValue { IntVal = l },
            JsonValueKind.Number when el.TryGetDouble(out var d) => new ActionValue { DoubleVal = d },
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            _ => new ActionValue { StringVal = el.GetRawText() },
        };

    public long ObsConvertColorHex(string colorHex)
    {
        if (string.IsNullOrWhiteSpace(colorHex))
        {
            return 0;
        }
        var hex = colorHex.Trim().TrimStart('#');
        if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            hex = hex[2..];
        }
        if (hex.Length == 6 &&
            int.TryParse(hex[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r6) &&
            int.TryParse(hex[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g6) &&
            int.TryParse(hex[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b6))
        {
            return ObsConvertRgb(255, r6, g6, b6);
        }
        if (hex.Length == 8 &&
            int.TryParse(hex[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var a8) &&
            int.TryParse(hex[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r8) &&
            int.TryParse(hex[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g8) &&
            int.TryParse(hex[6..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b8))
        {
            return ObsConvertRgb(a8, r8, g8, b8);
        }
        return 0;
    }

    public long ObsConvertRgb(int a, int r, int g, int b)
        => ((long)(a & 0xFF) << 24) | ((long)(b & 0xFF) << 16) | ((long)(g & 0xFF) << 8) | (long)(r & 0xFF);
}
