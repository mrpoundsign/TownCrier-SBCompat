using System.Globalization;
using System.Text.Json;
using Streamer.bot.Common.Events;
using Towncrier.Plugin.V1;

namespace TownCrier.SBCompat.Runtime;

public sealed class CphExecutionContext
{
    public const string MetaPrefix = "__tc_";
    public const string UnsetArgsKey = "__tc_unset_args";

    private readonly Dictionary<string, object> _args = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _unsetKeys = new(StringComparer.OrdinalIgnoreCase);

    public string Platform { get; init; } = string.Empty;
    public string Channel { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
    public string ReplyToMessageId { get; init; } = string.Empty;
    public EventSource Source { get; init; } = EventSource.General;
    public EventType EventType { get; init; } = EventType.Custom;

    public Dictionary<string, object> Args => _args;

    public static CphExecutionContext FromProtoArgs(ActionArgs? protoArgs)
    {
        var map = protoArgs?.Args;
        string GetMeta(string key) =>
            map is not null && map.TryGetValue(key, out var val) ? ValueToString(val) : string.Empty;

        var platform = GetMeta("__tc_platform");
        if (string.IsNullOrWhiteSpace(platform))
        {
            platform = GetMeta("platform");
        }
        var channel = GetMeta("__tc_channel");
        if (string.IsNullOrWhiteSpace(channel))
        {
            channel = GetMeta("channel");
        }
        var userId = GetMeta("__tc_user_id");
        if (string.IsNullOrWhiteSpace(userId))
        {
            userId = GetMeta("userId");
        }
        var replyId = GetMeta("__tc_reply_id");
        if (string.IsNullOrWhiteSpace(replyId))
        {
            replyId = GetMeta("messageId");
        }

        var ctx = new CphExecutionContext
        {
            Platform = platform,
            Channel = channel,
            UserId = userId,
            ReplyToMessageId = replyId,
            Source = ParseEventSource(GetMeta("__tc_event_source"), platform),
            EventType = ParseEventType(GetMeta("__tc_event_type")),
        };

        if (map is not null)
        {
            foreach (var kv in map)
            {
                if (kv.Key.StartsWith(MetaPrefix, StringComparison.Ordinal))
                {
                    continue;
                }
                var obj = ProtoValueToObject(kv.Value);
                if (obj is not null)
                {
                    ctx._args[kv.Key] = obj;
                }
            }
        }

        return ctx;
    }

    public bool TryGetArg<T>(string argName, out T value)
    {
        if (!string.IsNullOrWhiteSpace(argName) && _args.TryGetValue(argName, out var raw))
        {
            if (TryConvertValue<T>(raw, out value))
            {
                return true;
            }
        }
        value = default!;
        return false;
    }

    public bool TryGetArgObject(string argName, out object value)
    {
        if (!string.IsNullOrWhiteSpace(argName) && _args.TryGetValue(argName, out var raw) && raw is not null)
        {
            value = raw;
            return true;
        }
        value = null!;
        return false;
    }

    public void SetArgument(string key, object? value)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }
        if (value is null)
        {
            UnsetArgument(key);
            return;
        }
        _unsetKeys.Remove(key);
        _args[key] = value;
    }

    public void UnsetArgument(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }
        _args.Remove(key);
        _unsetKeys.Add(key);
    }

    public ActionArgs ToUpdatedProtoArgs()
    {
        var outArgs = new ActionArgs();
        foreach (var kv in _args)
        {
            if (kv.Key.StartsWith(MetaPrefix, StringComparison.Ordinal))
            {
                continue;
            }
            var pv = ObjectToProtoValue(kv.Value);
            if (pv is not null)
            {
                outArgs.Args[kv.Key] = pv;
            }
        }
        if (_unsetKeys.Count > 0)
        {
            var json = JsonSerializer.Serialize(_unsetKeys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
            outArgs.Args[UnsetArgsKey] = new ActionValue { StringVal = json };
        }
        return outArgs;
    }

    public static bool TryConvertValue<T>(object? raw, out T value)
    {
        if (raw is null)
        {
            value = default!;
            return false;
        }
        if (raw is T typed)
        {
            value = typed;
            return true;
        }

        var targetType = typeof(T);
        var underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;
        var str = Convert.ToString(raw, CultureInfo.InvariantCulture);

        try
        {
            if (underlying == typeof(string))
            {
                value = (T)(object)(str ?? string.Empty);
                return true;
            }
            if (underlying == typeof(bool))
            {
                if (raw is bool b)
                {
                    value = (T)(object)b;
                    return true;
                }
                if (bool.TryParse(str, out var parsedBool))
                {
                    value = (T)(object)parsedBool;
                    return true;
                }
                if (str == "1" || str == "0")
                {
                    value = (T)(object)(str == "1");
                    return true;
                }
                value = default!;
                return false;
            }
            if (underlying.IsEnum && !string.IsNullOrWhiteSpace(str))
            {
                if (Enum.TryParse(underlying, str, ignoreCase: true, out var enumObj) && enumObj is not null)
                {
                    value = (T)enumObj;
                    return true;
                }
            }
            if (underlying == typeof(int) && int.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var iVal))
            {
                value = (T)(object)iVal;
                return true;
            }
            if (underlying == typeof(long) && long.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var lVal))
            {
                value = (T)(object)lVal;
                return true;
            }
            if (underlying == typeof(double) && double.TryParse(str, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var dVal))
            {
                value = (T)(object)dVal;
                return true;
            }
            if (underlying == typeof(float) && float.TryParse(str, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var fVal))
            {
                value = (T)(object)fVal;
                return true;
            }
            if (underlying == typeof(decimal) && decimal.TryParse(str, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var decVal))
            {
                value = (T)(object)decVal;
                return true;
            }
            if (str is not null && (str.StartsWith('{') || str.StartsWith('[')))
            {
                var deserialized = JsonSerializer.Deserialize<T>(str);
                if (deserialized is not null)
                {
                    value = deserialized;
                    return true;
                }
            }
            if (raw is IConvertible && typeof(IConvertible).IsAssignableFrom(underlying))
            {
                var converted = Convert.ChangeType(raw, underlying, CultureInfo.InvariantCulture);
                value = (T)converted;
                return true;
            }
        }
        catch
        {
            // Fall through to false for Streamer.bot TryGetArg semantics.
        }

        value = default!;
        return false;
    }

    public static ActionValue? ObjectToProtoValue(object? val)
    {
        if (val is null)
        {
            return null;
        }
        return val switch
        {
            string s => new ActionValue { StringVal = s },
            bool b => new ActionValue { BoolVal = b },
            int i => new ActionValue { IntVal = i },
            long l => new ActionValue { IntVal = l },
            short sh => new ActionValue { IntVal = sh },
            byte by => new ActionValue { IntVal = by },
            float f => new ActionValue { DoubleVal = f },
            double d => new ActionValue { DoubleVal = d },
            decimal m => new ActionValue { DoubleVal = (double)m },
            _ => new ActionValue { StringVal = Convert.ToString(val, CultureInfo.InvariantCulture) ?? JsonSerializer.Serialize(val) },
        };
    }

    public static object? ProtoValueToObject(ActionValue? val)
    {
        if (val is null)
        {
            return null;
        }
        return val.KindCase switch
        {
            ActionValue.KindOneofCase.StringVal => val.StringVal,
            ActionValue.KindOneofCase.IntVal => val.IntVal,
            ActionValue.KindOneofCase.DoubleVal => val.DoubleVal,
            ActionValue.KindOneofCase.BoolVal => val.BoolVal,
            _ => null,
        };
    }

    public static string ValueToString(ActionValue? val)
    {
        if (val is null)
        {
            return string.Empty;
        }
        return val.KindCase switch
        {
            ActionValue.KindOneofCase.StringVal => val.StringVal,
            ActionValue.KindOneofCase.IntVal => val.IntVal.ToString(CultureInfo.InvariantCulture),
            ActionValue.KindOneofCase.DoubleVal => val.DoubleVal.ToString(CultureInfo.InvariantCulture),
            ActionValue.KindOneofCase.BoolVal => val.BoolVal ? "true" : "false",
            _ => string.Empty,
        };
    }

    private static EventSource ParseEventSource(string raw, string platformFallback)
    {
        if (!string.IsNullOrWhiteSpace(raw) && Enum.TryParse<EventSource>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        if (!string.IsNullOrWhiteSpace(platformFallback) && Enum.TryParse<EventSource>(platformFallback, ignoreCase: true, out var platParsed))
        {
            return platParsed;
        }
        return EventSource.General;
    }

    private static EventType ParseEventType(string raw)
    {
        if (!string.IsNullOrWhiteSpace(raw) && Enum.TryParse<EventType>(raw, ignoreCase: true, out var parsed))
        {
            return parsed;
        }
        return EventType.Custom;
    }
}
