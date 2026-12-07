using System.Net;
using System.Net.Sockets;
using TownCrier.SBCompat.Runtime;
using TownCrier.SBCompat.Transport;
using Towncrier.Plugin.V1;
using Xunit;

namespace TownCrier.SBCompat.Tests;

internal sealed class FakeHostBridge : IHostBridge
{
    public List<(LogLevel Level, string Message)> Logs { get; } = [];
    public List<SendChatRequest> SentChats { get; } = [];
    public List<ModerateRequest> Moderations { get; } = [];
    public List<(string TriggerId, ActionArgs Args)> EmittedTriggers { get; } = [];
    public Dictionary<(VarScope Scope, string Platform, string UserId, string Key), ActionValue> Vars { get; } = [];

    public void Log(LogLevel level, string message) => Logs.Add((level, message));

    public void SendChat(SendChatRequest request) => SentChats.Add(request);

    public void Moderate(ModerateRequest request) => Moderations.Add(request);

    public bool TryGetVar(VarScope scope, string platform, string userId, string key, out ActionValue? value)
        => Vars.TryGetValue((scope, platform, userId, key), out value);

    public void SetVar(VarScope scope, string platform, string userId, string key, ActionValue? value, bool delete)
    {
        var k = (scope, platform, userId, key);
        if (delete || value is null)
        {
            Vars.Remove(k);
        }
        else
        {
            Vars[k] = value;
        }
    }

    public void Speak(SpeakRequest request) { }
    public void OverlayBroadcast(string eventName, string jsonPayload) { }
    public void EmitTrigger(string triggerId, ActionArgs args) => EmittedTriggers.Add((triggerId, args));
    public void RunBotAction(string actionIdOrName, ActionArgs args, bool runImmediately) { }

    public List<OBSRequest> ObsRequests { get; } = [];
    public List<PlaySoundRequest> SoundRequests { get; } = [];
    public List<GroupRequest> GroupRequests { get; } = [];
    public List<ListVarsRequest> ListVarsRequests { get; } = [];
    public List<PlatformActionRequest> PlatformRequests { get; } = [];
    public List<BotControlRequest> BotControlRequests { get; } = [];

    public bool ObsConnected { get; set; } = true;
    public string ObsScene { get; set; } = "Main Scene";
    public Dictionary<string, bool> ObsFilterEnabled { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<(string Scene, string Source), int> ObsSceneItemIds { get; } = new()
    {
        [("Main Scene", "Webcam")] = 11,
        [("Main Scene", "AlertBox")] = 12,
    };
    public Dictionary<int, bool> ObsSceneItemEnabled { get; } = new()
    {
        [11] = true,
        [12] = false,
    };
    public HashSet<string> Groups { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<(string Group, string Platform, string UserId, string UserName)> GroupMembers { get; } = [];

    public OBSResponse? ObsCall(OBSRequest request)
    {
        ObsRequests.Add(request);
        if (request.Operation == "status")
        {
            return new OBSResponse { Connected = ObsConnected, CurrentScene = ObsScene, ResponseDataJson = "{}" };
        }
        if (request.Operation == "connect")
        {
            ObsConnected = true;
            return new OBSResponse { Connected = true, CurrentScene = ObsScene, ResponseDataJson = "{}" };
        }
        if (request.Operation == "disconnect")
        {
            ObsConnected = false;
            return new OBSResponse { Connected = false, CurrentScene = ObsScene, ResponseDataJson = "{}" };
        }
        using var doc = System.Text.Json.JsonDocument.Parse(string.IsNullOrWhiteSpace(request.RequestDataJson) ? "{}" : request.RequestDataJson);
        var root = doc.RootElement;
        if (request.RequestType == "GetSceneItemId")
        {
            var sc = root.TryGetProperty("sceneName", out var sEl) ? sEl.GetString() ?? "" : "";
            var src = root.TryGetProperty("sourceName", out var srEl) ? srEl.GetString() ?? "" : "";
            if (ObsSceneItemIds.TryGetValue((sc, src), out var id))
            {
                return new OBSResponse { Connected = ObsConnected, CurrentScene = ObsScene, ResponseDataJson = $"{{\"sceneItemId\":{id}}}" };
            }
            return new OBSResponse { Connected = ObsConnected, CurrentScene = ObsScene, ResponseDataJson = "{}" };
        }
        if (request.RequestType == "GetSceneItemEnabled")
        {
            var id = root.TryGetProperty("sceneItemId", out var iEl) ? iEl.GetInt32() : 0;
            var en = ObsSceneItemEnabled.TryGetValue(id, out var v) && v;
            return new OBSResponse { Connected = ObsConnected, CurrentScene = ObsScene, ResponseDataJson = $"{{\"sceneItemEnabled\":{(en ? "true" : "false")}}}" };
        }
        if (request.RequestType == "SetSceneItemEnabled")
        {
            var id = root.TryGetProperty("sceneItemId", out var iEl) ? iEl.GetInt32() : 0;
            var en = root.TryGetProperty("sceneItemEnabled", out var eEl) && eEl.GetBoolean();
            ObsSceneItemEnabled[id] = en;
        }
        if (request.RequestType == "GetSourceFilter")
        {
            var fn = root.TryGetProperty("filterName", out var fEl) ? fEl.GetString() ?? "" : "";
            var en = ObsFilterEnabled.TryGetValue(fn, out var v) && v;
            return new OBSResponse { Connected = ObsConnected, CurrentScene = ObsScene, ResponseDataJson = $"{{\"filterEnabled\":{(en ? "true" : "false")}}}" };
        }
        if (request.RequestType == "SetSourceFilterEnabled")
        {
            var fn = root.TryGetProperty("filterName", out var fEl) ? fEl.GetString() ?? "" : "";
            var en = root.TryGetProperty("filterEnabled", out var eEl) && eEl.GetBoolean();
            ObsFilterEnabled[fn] = en;
        }
        if (request.RequestType == "SetCurrentProgramScene")
        {
            var sc = root.TryGetProperty("sceneName", out var sEl) ? sEl.GetString() ?? "" : "";
            if (!string.IsNullOrWhiteSpace(sc))
            {
                ObsScene = sc;
            }
        }
        return new OBSResponse
        {
            Connected = ObsConnected,
            CurrentScene = ObsScene,
            ResponseDataJson = "{\"ok\":true}",
        };
    }

    public double PlaySound(PlaySoundRequest request)
    {
        SoundRequests.Add(request);
        return 1.25;
    }

    public GroupResponse? GroupOp(GroupRequest request)
    {
        GroupRequests.Add(request);
        switch (request.Operation)
        {
            case "add_group":
                Groups.Add(request.GroupName);
                return new GroupResponse { Result = true };
            case "delete_group":
                GroupMembers.RemoveAll(m => string.Equals(m.Group, request.GroupName, StringComparison.OrdinalIgnoreCase));
                Groups.Remove(request.GroupName);
                return new GroupResponse { Result = true };
            case "exists":
                return new GroupResponse { Result = Groups.Contains(request.GroupName) };
            case "list_groups":
                var gResp = new GroupResponse { Result = true };
                gResp.Groups.AddRange(Groups.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
                return gResp;
            case "clear_group":
                GroupMembers.RemoveAll(m => string.Equals(m.Group, request.GroupName, StringComparison.OrdinalIgnoreCase));
                return new GroupResponse { Result = true };
            case "add_user":
                Groups.Add(request.GroupName);
                var uid = string.IsNullOrEmpty(request.UserId) ? request.UserName : request.UserId;
                GroupMembers.Add((request.GroupName, request.Platform, uid, request.UserName));
                return new GroupResponse { Result = true };
            case "in_group":
                var match = GroupMembers.Any(m =>
                    string.Equals(m.Group, request.GroupName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(m.Platform, request.Platform, StringComparison.OrdinalIgnoreCase) &&
                    ((!string.IsNullOrEmpty(request.UserId) && m.UserId == request.UserId) ||
                     (!string.IsNullOrEmpty(request.UserName) && string.Equals(m.UserName, request.UserName, StringComparison.OrdinalIgnoreCase))));
                return new GroupResponse { Result = match };
            case "list_members":
                var mResp = new GroupResponse { Result = true };
                foreach (var m in GroupMembers.Where(x => string.Equals(x.Group, request.GroupName, StringComparison.OrdinalIgnoreCase)))
                {
                    mResp.Members.Add(new GroupMemberInfo { GroupName = m.Group, Platform = m.Platform, UserId = m.UserId, UserName = m.UserName });
                }
                return mResp;
            default:
                return new GroupResponse { Result = true };
        }
    }

    public ListVarsResponse? ListVars(ListVarsRequest request)
    {
        ListVarsRequests.Add(request);
        if (request.DeleteAll && request.Scope == VarScope.UserPersistent)
        {
            var toRemove = Vars.Keys.Where(k => k.Scope == VarScope.UserPersistent && k.Key == request.Key).ToList();
            foreach (var k in toRemove)
            {
                Vars.Remove(k);
            }
            return new ListVarsResponse();
        }
        var resp = new ListVarsResponse();
        foreach (var kv in Vars)
        {
            if (kv.Key.Scope != request.Scope)
            {
                continue;
            }
            if (!string.IsNullOrEmpty(request.Platform) && kv.Key.Platform != request.Platform)
            {
                continue;
            }
            if (!string.IsNullOrEmpty(request.Key) && kv.Key.Key != request.Key)
            {
                continue;
            }
            resp.Items.Add(new VarItem
            {
                Platform = kv.Key.Platform,
                UserId = kv.Key.UserId,
                Key = kv.Key.Key,
                Value = kv.Value,
                UpdatedAtUnix = 1700000000,
            });
        }
        return resp;
    }

    public PlatformActionResponse? PlatformAction(PlatformActionRequest request)
    {
        PlatformRequests.Add(request);
        if (request.Operation == "list_rewards")
        {
            return new PlatformActionResponse
            {
                Rewards = { new PlatformRewardInfo { Id = "rw-1", Title = "Hydrate", Cost = 250, Enabled = true } },
            };
        }
        if (request.Operation == "list_vips")
        {
            return new PlatformActionResponse
            {
                JsonResult = "[{\"ID\":\"77\",\"Login\":\"vipone\",\"DisplayName\":\"VipOne\"}]",
            };
        }
        if (request.Operation == "get_clips")
        {
            return new PlatformActionResponse
            {
                JsonResult = "[{\"id\":\"clip-1\",\"url\":\"https://clips.twitch.tv/clip-1\",\"title\":\"Pog\",\"creator_id\":\"42\",\"view_count\":99,\"is_featured\":true,\"created_at\":\"2026-01-01T00:00:00Z\"}]",
            };
        }
        if (request.Operation == "oauth_credentials")
        {
            return new PlatformActionResponse
            {
                UserExists = true,
                JsonResult = "{\"token\":\"mock-oauth-tok\",\"clientId\":\"mock-client-id\"}",
            };
        }
        if (request.Operation == "monitored_broadcasts")
        {
            return new PlatformActionResponse
            {
                UserExists = true,
                JsonResult = "[{\"id\":\"yt-vid-1\",\"channelId\":\"UC999\",\"liveChatId\":\"lc-999\",\"title\":\"Chill Stream\",\"status\":\"live\"}]",
            };
        }
        if (request.Operation == "reward_user_counters")
        {
            return new PlatformActionResponse
            {
                JsonResult = "[{\"user_id\":\"u-7\",\"user_login\":\"redeemer\",\"user_name\":\"Redeemer\",\"count\":3,\"last_redeemed\":1700000000}]",
            };
        }
        if (request.Operation == "quote_add")
        {
            return new PlatformActionResponse
            {
                UserExists = true,
                ResolvedId = "7",
            };
        }
        if (request.Operation == "quote_get")
        {
            return new PlatformActionResponse
            {
                UserExists = true,
                JsonResult = "{\"id\":7,\"platform\":\"twitch\",\"user_id\":\"u-1\",\"user_name\":\"Alice\",\"game_name\":\"Coding\",\"quote\":\"Ship it!\",\"timestamp\":1700000000}",
            };
        }
        if (request.Operation == "quote_count")
        {
            return new PlatformActionResponse
            {
                UserExists = true,
                ResolvedId = "1",
            };
        }
        if (request.Operation == "quote_delete")
        {
            return new PlatformActionResponse
            {
                UserExists = true,
            };
        }
        return new PlatformActionResponse
        {
            UserExists = true,
            ResolvedId = request.Operation is "create_poll" or "create_prediction" ? "id-999" : (request.Target == "99" ? "99" : "42"),
            ResolvedUser = "alice",
            ResolvedDisplay = "Alice",
            Description = "Streamer",
            BroadcasterType = "partner",
            CreatedAt = "2020-01-01T00:00:00Z",
            ClipUrl = "https://clips.twitch.tv/TestClip",
            Category = string.IsNullOrEmpty(request.Category) ? "Just Chatting" : request.Category,
            CategoryId = "509658",
            StreamTitle = "Testing",
            Tags = { "Go", "CSharp" },
        };
    }

    public BotControlResponse? BotControl(BotControlRequest request)
    {
        BotControlRequests.Add(request);
        return request.Operation switch
        {
            "action_exists" => new BotControlResponse { Result = string.Equals(request.Target, "Greet", StringComparison.OrdinalIgnoreCase) },
            "list_actions" => new BotControlResponse
            {
                Result = true,
                Actions = { new BotActionInfo { Id = "act-1", Name = "Greet", Enabled = true, Group = "Chat", QueueId = "default" } },
            },
            "list_commands" => new BotControlResponse
            {
                Result = true,
                Commands = { new BotCommandInfo { Id = "cmd-1", Name = "HiCmd", Enabled = true, MatchMode = "prefix", Triggers = { "!hi" } } },
            },
            "get_timer_state" => new BotControlResponse { Result = true },
            _ => new BotControlResponse { Result = true },
        };
    }
}

public sealed class SBCompatTests
{
    private const string UnitConversionScript = """
        using System;
        using System.Reflection;
        using System.Text;
        using System.Collections.Generic;

        public class CPHInline
        {
            const string LOG_PREFIX = "Conversion Log:";
            private Platform currentPlatform;
            private HashSet<Platform> platformList = new HashSet<Platform>();
            private bool sendAsBot = true;
            private bool sendAllPlatforms = false;
            private bool sendFallback = true;

            public bool Execute()
            {
                CPH.TryGetArg("rawInput", out string command);
                if (string.IsNullOrEmpty(command))
                    return true;
                string value = string.Empty;
                bool isNegative = false;
                if (command[0] == '-')
                {
                    isNegative = true;
                    command = command.Substring(1);
                }
                for (int i = 0; i < command.Length; i++)
                {
                    if (Char.IsDigit(command[i]))
                        value += command[i];
                    else if (command[i] == '.' && !value.Contains("."))
                        value += '.';
                }
                if (isNegative)
                    value = "-" + value;
                CPH.SetArgument("numValue", value);
                return true;
            }

            public bool SendMessageToPlatform()
            {
                SetMessagePlatform();
                if (!CPH.TryGetArg("message", out string message))
                    return false;

                switch (currentPlatform)
                {
                    case Platform.YouTube:
                        CPH.SendYouTubeMessage(message, sendAsBot, sendFallback);
                        return true;
                    case Platform.Twitch:
                        CPH.SendMessage(message, sendAsBot, sendFallback);
                        return true;
                    case Platform.Kick:
                        CPH.SendKickMessage(message, sendAsBot, sendFallback);
                        return true;
                    default:
                        return false;
                }
            }

            private void SetMessagePlatform()
            {
                EventSource eventSource = CPH.GetSource();
                EventType eventType = CPH.GetEventType();
                switch (eventSource)
                {
                    case EventSource.Twitch:
                        currentPlatform = Platform.Twitch;
                        platformList.Add(Platform.Twitch);
                        break;
                    case EventSource.YouTube:
                        currentPlatform = Platform.YouTube;
                        platformList.Add(Platform.YouTube);
                        break;
                    case EventSource.Kick:
                        currentPlatform = Platform.Kick;
                        platformList.Add(Platform.Kick);
                        break;
                }
                if (eventType == EventType.CommandTriggered)
                {
                    CPH.TryGetArg("commandSource", out string commandSource);
                    Enum.TryParse(commandSource, true, out currentPlatform);
                    CPH.LogVerbose($"{LOG_PREFIX}commandSource '{commandSource}'");
                }
                if (!CPH.TryGetArg("sendAllPlatforms", out sendAllPlatforms))
                    sendAllPlatforms = false;
                if (!CPH.TryGetArg("sendAsBot", out sendAsBot))
                    sendAsBot = true;
                if (!CPH.TryGetArg("sendFallback", out sendFallback))
                    sendFallback = true;
            }
        }
        """;

    [Fact]
    public void UnitConversionScript_CompilesAndExecutesAcrossPlatforms()
    {
        using var cache = new ScriptCache();
        var host = new FakeHostBridge();

        var execReq = new RunActionRequest
        {
            ActionId = "run_csharp_script",
            Args = new ActionArgs
            {
                Args =
                {
                    ["__tc_script_id"] = new ActionValue { StringVal = "unit-conv" },
                    ["__tc_script_code"] = new ActionValue { StringVal = UnitConversionScript },
                    ["__tc_script_refs"] = new ActionValue { StringVal = """["C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319\\mscorlib.dll"]""" },
                    ["__tc_method"] = new ActionValue { StringVal = "Execute" },
                    ["rawInput"] = new ActionValue { StringVal = "-40f" },
                },
            },
        };

        var execResp = cache.HandleRunAction(execReq, host);
        Assert.Null(execResp.Error);
        Assert.True(execResp.ContinueChain);
        Assert.Equal("-40", execResp.UpdatedArgs.Args["numValue"].StringVal);

        foreach (var (platform, expectedSource) in new[] { ("twitch", "Twitch"), ("youtube", "YouTube"), ("kick", "Kick") })
        {
            var sendReq = new RunActionRequest
            {
                ActionId = "run_csharp_method",
                Args = new ActionArgs
                {
                    Args =
                    {
                        ["__tc_script_id"] = new ActionValue { StringVal = "unit-conv" },
                        ["__tc_method"] = new ActionValue { StringVal = "SendMessageToPlatform" },
                        ["__tc_event_source"] = new ActionValue { StringVal = expectedSource },
                        ["__tc_event_type"] = new ActionValue { StringVal = "CommandTriggered" },
                        ["__tc_platform"] = new ActionValue { StringVal = platform },
                        ["commandSource"] = new ActionValue { StringVal = platform },
                        ["sendAsBot"] = new ActionValue { StringVal = "false" },
                        ["message"] = new ActionValue { StringVal = "32°F is 0°C" },
                    },
                },
            };

            var sendResp = cache.HandleRunAction(sendReq, host);
            Assert.Null(sendResp.Error);
            Assert.True(sendResp.ContinueChain);
        }

        Assert.Equal(3, host.SentChats.Count);
        Assert.Equal("twitch", host.SentChats[0].Platform);
        Assert.Equal("broadcaster", host.SentChats[0].SendAs);
        Assert.Equal("32°F is 0°C", host.SentChats[0].Text);
        Assert.Equal("youtube", host.SentChats[1].Platform);
        Assert.Equal("kick", host.SentChats[2].Platform);
    }

    [Fact]
    public void ScriptCompiler_ReportsExactLineDiagnostics()
    {
        const string badCode = """
            public class CPHInline
            {
                public bool Execute()
                {
                    int x = "not_an_int";
                    return true;
                }
            }
            """;

        var ex = Assert.Throws<ScriptCompilationException>(() => ScriptCompiler.Compile("bad", badCode));
        Assert.Contains("line 5", ex.Message);
        Assert.Contains("CS0029", ex.Message);
    }

    [Fact]
    public void ArgsUnsetVarsAndFalseReturn_WorkAsExpected()
    {
        const string code = """
            public class CPHInline
            {
                public bool Execute()
                {
                    CPH.TryGetArg("count", out int count);
                    CPH.TryGetArg("flag", out bool flag);
                    CPH.SetGlobalVar("total", count + (flag ? 10 : 0), true);
                    int fetched = CPH.GetGlobalVar<int>("total", true);
                    CPH.SetArgument("fetched", fetched);
                    CPH.UnsetArgument("tempDrop");
                    return false;
                }
            }
            """;

        using var cache = new ScriptCache();
        var host = new FakeHostBridge();

        var resp = cache.HandleRunAction(new RunActionRequest
        {
            ActionId = "run_csharp_script",
            Args = new ActionArgs
            {
                Args =
                {
                    ["__tc_script_id"] = new ActionValue { StringVal = "vars-test" },
                    ["__tc_script_code"] = new ActionValue { StringVal = code },
                    ["count"] = new ActionValue { StringVal = "5" },
                    ["flag"] = new ActionValue { StringVal = "true" },
                    ["tempDrop"] = new ActionValue { StringVal = "bye" },
                },
            },
        }, host);

        Assert.Null(resp.Error);
        Assert.False(resp.ContinueChain);
        Assert.Equal(15, resp.UpdatedArgs.Args["fetched"].IntVal);
        Assert.False(resp.UpdatedArgs.Args.ContainsKey("tempDrop"));
        Assert.Equal("""["tempDrop"]""", resp.UpdatedArgs.Args["__tc_unset_args"].StringVal);
        Assert.True(host.TryGetVar(VarScope.GlobalPersistent, string.Empty, string.Empty, "total", out var gVal));
        Assert.Equal(15, gVal!.IntVal);
    }

    [Fact]
    public async Task TcrpClient_LoopbackHandshakeAndBidirectionalRunAction_Works()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = (IPEndPoint)listener.LocalEndpoint;
        const string token = "test-secret-token";

        await using var client = new TcrpClient($"{endpoint.Address}:{endpoint.Port}", token);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        var clientTask = client.RunAsync(cts.Token);
        using var serverTcp = await listener.AcceptTcpClientAsync(cts.Token);
        await using var stream = serverTcp.GetStream();

        // Read binary TCRP preamble: ['T','C','R','P'][uint16 maj][uint16 min][uint32 tokLen][tok]
        var hdr = new byte[12];
        await stream.ReadExactlyAsync(hdr, cts.Token);
        Assert.Equal((byte)'T', hdr[0]);
        Assert.Equal((byte)'C', hdr[1]);
        Assert.Equal((byte)'R', hdr[2]);
        Assert.Equal((byte)'P', hdr[3]);
        var tokLen = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(hdr.AsSpan(8, 4));
        var tokBuf = new byte[tokLen];
        await stream.ReadExactlyAsync(tokBuf, cts.Token);
        Assert.Equal(token, System.Text.Encoding.UTF8.GetString(tokBuf));

        await TcrpFraming.WriteFrameAsync(stream, new HandshakeResponse
        {
            Ok = true,
            HostMajor = 1,
            HostMinor = 2,
            HostPatch = 0,
            SupportedCapabilities =
            {
                "core.v1",
                "bot.actions.v1",
                "bot.chat.v1",
                "compat.streamerbot.v1",
                "bot.obs.v1",
                "bot.groups.v1",
                "bot.sound.v1",
                "bot.platform.v1",
                "bot.control.v1",
            },
        }, cts.Token);

        await TcrpFraming.WriteFrameAsync(stream, new HostEnvelope
        {
            RequestId = 1,
            GetManifest = new GetManifestRequest(),
        }, cts.Token);

        var manEnv = await TcrpFraming.ReadFrameAsync(stream, PluginEnvelope.Parser, cts.Token);
        Assert.NotNull(manEnv?.Manifest?.Manifest);
        Assert.Contains("compat.streamerbot.v1", manEnv!.Manifest.Manifest.RequiredCapabilities);

        await TcrpFraming.WriteFrameAsync(stream, new HostEnvelope
        {
            RequestId = 2,
            Init = new InitRequest(),
        }, cts.Token);
        var initEnv = await TcrpFraming.ReadFrameAsync(stream, PluginEnvelope.Parser, cts.Token);
        Assert.True(initEnv?.Ack?.Ok);

        // Invoke a script that sends a chat message via bidirectional HostCall before finishing RunAction.
        await TcrpFraming.WriteFrameAsync(stream, new HostEnvelope
        {
            RequestId = 3,
            RunAction = new RunActionRequest
            {
                ActionId = "run_csharp_script",
                Args = new ActionArgs
                {
                    Args =
                    {
                        ["__tc_script_id"] = new ActionValue { StringVal = "loopback-test" },
                        ["__tc_script_code"] = new ActionValue { StringVal = """
                            public class CPHInline
                            {
                                public bool Execute()
                                {
                                    CPH.SendMessage("hello from roslyn");
                                    CPH.SetArgument("done", "yes");
                                    return true;
                                }
                            }
                            """ },
                    },
                },
            },
        }, cts.Token);

        PluginEnvelope? runRespEnv = null;
        SendChatRequest? capturedChat = null;
        while (runRespEnv is null)
        {
            var env = await TcrpFraming.ReadFrameAsync(stream, PluginEnvelope.Parser, cts.Token);
            Assert.NotNull(env);
            if (env!.PayloadCase == PluginEnvelope.PayloadOneofCase.SendChat)
            {
                capturedChat = env.SendChat;
                await TcrpFraming.WriteFrameAsync(stream, new HostEnvelope
                {
                    RequestId = env.RequestId,
                    HostCallResponse = new HostCallResponse { Ok = true },
                }, cts.Token);
            }
            else if (env.PayloadCase == PluginEnvelope.PayloadOneofCase.RunActionResponse)
            {
                runRespEnv = env;
            }
        }

        Assert.NotNull(capturedChat);
        Assert.Equal("hello from roslyn", capturedChat!.Text);
        Assert.True(runRespEnv!.RunActionResponse.ContinueChain);
        Assert.Equal("yes", runRespEnv.RunActionResponse.UpdatedArgs.Args["done"].StringVal);

        await TcrpFraming.WriteFrameAsync(stream, new HostEnvelope
        {
            RequestId = 4,
            Shutdown = new ShutdownRequest(),
        }, cts.Token);
        var shutAck = await TcrpFraming.ReadFrameAsync(stream, PluginEnvelope.Parser, cts.Token);
        Assert.True(shutAck?.Ack?.Ok);

        await clientTask;
    }

    [Fact]
    public void Phase1_NewtonsoftModelsEnumsUtilsParseAndTriggers_Work()
    {
        const string code = """
            public class CPHInline
            {
                public bool Execute()
                {
                    var obj = JObject.Parse("{\"name\":\"TownCrier\",\"count\":3}");
                    var jsonOut = JsonConvert.SerializeObject(new { ok = true, n = (int)obj["count"] });
                    CPH.SetArgument("jsonOut", jsonOut);

                    CPH.SetArgument("enumCheck",
                        $"{(int)Platform.Twitch},{(int)Platform.Kick},{(int)EventSource.Twitch},{(int)EventType.CommandTriggered},{(int)EventType.TwitchChatMessage},{(int)EventType.Test}");

                    var u = new TwitchUserInfoEx
                    {
                        UserId = "42",
                        UserLogin = "alice",
                        UserName = "Alice",
                        IsModerator = true,
                        ChannelTitle = "Dev Stream",
                        Tags = new List<string> { "Go", "C#" }
                    };
                    var clip = new ClipData { Id = "c1", Title = "Clip!" };
                    var uv = new UserVariableValue<int> { UserId = "42", VariableName = "pts", Value = 99 };
                    CPH.SetArgument("models", $"{u.UserName}:{u.Tags.Count}:{clip.Id}:{uv.Value}");

                    int roll = CPH.Between(7, 7);
                    double dbl = CPH.NextDouble();
                    string enc = CPH.UrlEncode("hello world&1");
                    string esc = CPH.EscapeString("a\"b\nc\\d");
                    string ver = CPH.GetVersion();
                    long obsColor = CPH.ObsConvertColorHex("#112233");
                    long obsRgb = CPH.ObsConvertRgb(255, 0x11, 0x22, 0x33);
                    CPH.SetArgument("utils", $"{roll}|{(dbl >= 0.0 && dbl < 1.0)}|{enc}|{esc}|{ver}|{obsColor == obsRgb}|{obsColor}");

                    CPH.SetGlobalVar("gName", "GlobalVal", true);
                    string parsed = CPH.Parse("user=%user% global=~gName~ extra=%custom% miss=%nope% lit=~notfound~ | 50% ~gName~ ~%custom%",
                        new Dictionary<string, object> { ["custom"] = "~gName~" });
                    CPH.SetArgument("parsed", parsed);

                    bool reg = CPH.RegisterCustomTrigger("My Trigger", "my_custom_evt", new[] { "Custom" });
                    CPH.SetArgument("reg", reg);
                    CPH.TriggerCodeEvent("evt_bool", true);
                    CPH.TriggerCodeEvent("evt_dict", new Dictionary<string, object> { ["k"] = 123, ["flag"] = true });
                    CPH.TriggerCodeEvent("evt_json", "{\"msg\":\"hi\",\"n\":5}");
                    return true;
                }
            }
            """;

        using var cache = new ScriptCache();
        var host = new FakeHostBridge();

        var resp = cache.HandleRunAction(new RunActionRequest
        {
            ActionId = "run_csharp_script",
            Args = new ActionArgs
            {
                Args =
                {
                    ["__tc_script_id"] = new ActionValue { StringVal = "phase1-test" },
                    ["__tc_script_code"] = new ActionValue { StringVal = code },
                    ["user"] = new ActionValue { StringVal = "%nope%" },
                },
            },
        }, host);

        Assert.Null(resp.Error);
        Assert.True(resp.ContinueChain);
        Assert.Equal("""{"ok":true,"n":3}""", resp.UpdatedArgs.Args["jsonOut"].StringVal);
        Assert.Equal("0,3,100,401,133,702", resp.UpdatedArgs.Args["enumCheck"].StringVal);
        Assert.Equal("Alice:2:c1:99", resp.UpdatedArgs.Args["models"].StringVal);

        long expectedAbgr = (0xFFL << 24) | (0x33L << 16) | (0x22L << 8) | 0x11L;
        Assert.Equal($"7|True|hello%20world%261|a\\\"b\\nc\\\\d|1.0.4|True|{expectedAbgr}", resp.UpdatedArgs.Args["utils"].StringVal);
        Assert.Equal("user=%nope% global=GlobalVal extra=~gName~ miss=%nope% lit=~notfound~ | 50% GlobalVal ~~gName~", resp.UpdatedArgs.Args["parsed"].StringVal);
        Assert.True(resp.UpdatedArgs.Args["reg"].BoolVal);

        Assert.Equal(3, host.EmittedTriggers.Count);
        Assert.Equal("evt_bool", host.EmittedTriggers[0].TriggerId);
        Assert.Equal("%nope%", host.EmittedTriggers[0].Args.Args["user"].StringVal);
        Assert.Equal("evt_dict", host.EmittedTriggers[1].TriggerId);
        Assert.Equal(123, host.EmittedTriggers[1].Args.Args["k"].IntVal);
        Assert.True(host.EmittedTriggers[1].Args.Args["flag"].BoolVal);
        Assert.Equal("evt_json", host.EmittedTriggers[2].TriggerId);
        Assert.Equal("hi", host.EmittedTriggers[2].Args.Args["msg"].StringVal);
        Assert.Equal(5, host.EmittedTriggers[2].Args.Args["n"].IntVal);
    }

    [Fact]
    public void Phase2_ObsGroupsSoundVarsPlatformAndBotControl_Work()
    {
        var tmpDir = Path.Combine(Path.GetTempPath(), "sbcompat-snd-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmpDir);
        try
        {
            var wavPath = Path.Combine(tmpDir, "alert.wav");
            File.WriteAllBytes(wavPath, [0x52, 0x49, 0x46, 0x46]);

            const string code = """
                public class CPHInline
                {
                    public bool Execute()
                    {
                        bool obsConn = CPH.ObsIsConnected();
                        string scene = CPH.ObsGetCurrentScene();
                        CPH.ObsSetScene("Gaming");
                        bool wasVis = CPH.ObsIsSourceVisible("Main Scene", "Webcam");
                        CPH.ObsSetSourceVisibilityState("Main Scene", "Webcam", 2);
                        bool nowVis = CPH.ObsIsSourceVisible("Main Scene", "Webcam");
                        CPH.ObsSetFilterState("Main Scene", "Webcam", "Blur", 0);
                        bool fEn = CPH.ObsIsFilterEnabled("Main Scene", "Webcam", "Blur");
                        CPH.ObsSetSourceMuteState("Main Scene", "Mic", 0);
                        CPH.ObsSetGdiText("Main Scene", "Label", "Hello");
                        string raw = CPH.ObsSendRaw("GetVersion", "{}");
                        string batch = CPH.ObsSendBatchRaw("[{\"requestType\":\"GetStats\",\"requestData\":{}}]");
                        CPH.SetArgument("obs", $"{obsConn}|{scene}|{wasVis}->{nowVis}|{fEn}|{raw.Contains("ok")}|{batch.Contains("GetStats")}");

                        CPH.AddGroup("VIPs");
                        CPH.AddUserToGroup("alice", Platform.Twitch, "VIPs");
                        bool inGrp = CPH.UserInGroup("alice", Platform.Twitch, "VIPs");
                        var members = CPH.UsersInGroup("VIPs");
                        CPH.SetArgument("grp", $"{CPH.GroupExists("VIPs")}|{inGrp}|{members.Count}|{CPH.GetGroups().Count}");

                        CPH.SetGlobalVar("g1", 10, true);
                        CPH.SetTwitchUserVar("alice", "pts", 50, true);
                        CPH.SetTwitchUserVar("bob", "pts", 75, true);
                        var gVals = CPH.GetGlobalVarValues(true);
                        var uVals = CPH.GetTwitchUsersVar<int>("pts", true);
                        CPH.UnsetAllUsersVar("pts", true);
                        var uAfter = CPH.GetTwitchUsersVar<int>("pts", true);
                        CPH.SetArgument("vars", $"{gVals.Count}|{uVals.Sum(x => x.Value)}|{uAfter.Count}");

                        var ext = CPH.TwitchGetExtendedUserInfoByLogin("alice");
                        var broad = CPH.TwitchGetBroadcaster();
                        var rewards = CPH.TwitchGetRewards();
                        var clip = CPH.CreateClip("Great Shot");
                        var marker = CPH.CreateStreamMarker("Boss down");
                        var game = CPH.SetChannelGame("Minecraft");
                        CPH.TwitchAnnounce("Welcome!", false, "blue");
                        CPH.KickSetTitle("Kick Stream");
                        CPH.YouTubeSetTitle("YT Stream");
                        CPH.SetArgument("plat", $"{ext?.UserName}|{ext?.IsPartner}|{broad?.UserLogin}|{rewards.Count}|{clip?.Url}|{marker?.Description}|{game?.Name}");

                        bool exists = CPH.ActionExists("Greet");
                        var actions = CPH.GetActions();
                        var cmds = CPH.GetCommands();
                        CPH.EnableAction("Greet");
                        CPH.PauseActionQueue("default");
                        CPH.ResumeActionQueue("default", false);
                        CPH.CommandResetGlobalCooldown("cmd-1");
                        bool tState = CPH.GetTimerState("tm-1");
                        CPH.SetArgument("bot", $"{exists}|{actions.Count}|{cmds.Count}|{tState}");

                        CPH.TryGetArg("soundFolder", out string sf);
                        double dur1 = CPH.PlaySound(Path.Combine(sf, "alert.wav"), 0.5f, false);
                        double dur2 = CPH.PlaySoundFromFolder(sf, 0.7f, false, false);
                        CPH.SetArgument("snd", $"{dur1}|{dur2}");
                        return true;
                    }
                }
                """;

            using var cache = new ScriptCache();
            var host = new FakeHostBridge();

            var resp = cache.HandleRunAction(new RunActionRequest
            {
                ActionId = "run_csharp_script",
                Args = new ActionArgs
                {
                    Args =
                    {
                        ["__tc_script_id"] = new ActionValue { StringVal = "phase2-test" },
                        ["__tc_script_code"] = new ActionValue { StringVal = code },
                        ["soundFolder"] = new ActionValue { StringVal = tmpDir },
                    },
                },
            }, host);

            Assert.Null(resp.Error);
            Assert.True(resp.ContinueChain);
            Assert.Equal("True|Main Scene|True->False|True|True|True", resp.UpdatedArgs.Args["obs"].StringVal);
            Assert.Equal("True|True|1|1", resp.UpdatedArgs.Args["grp"].StringVal);
            Assert.Equal("1|125|0", resp.UpdatedArgs.Args["vars"].StringVal);
            Assert.Equal("Alice|True|alice|1|https://clips.twitch.tv/TestClip|Boss down|Minecraft", resp.UpdatedArgs.Args["plat"].StringVal);
            Assert.Equal("True|1|1|True", resp.UpdatedArgs.Args["bot"].StringVal);
            Assert.Equal("1.25|1.25", resp.UpdatedArgs.Args["snd"].StringVal);
            Assert.Equal(2, host.SoundRequests.Count);
        }
        finally
        {
            Directory.Delete(tmpDir, true);
        }
    }

    [Fact]
    public void Phase5TwitchHelixPollsPredictionsClipsVipsRewardsWorkInScripts()
    {
        var code = """
            using System;
            using System.Collections.Generic;
            using Streamer.bot.Plugin.Interface.Model;

            public class CPHInline
            {
                public bool Execute()
                {
                    bool pOk = CPH.TwitchPollCreate("Food?", new List<string> { "Pizza", "Tacos" }, 60, 100);
                    CPH.TwitchPollTerminate("poll-1");
                    CPH.TwitchPollArchive("poll-1");

                    string predId = CPH.TwitchPredictionCreate("Win?", "Yes", "No", 120);
                    CPH.TwitchPredictionLock(predId);
                    CPH.TwitchPredictionResolve(predId, "out-1");
                    CPH.TwitchPredictionCancel(predId);

                    bool wOk = CPH.SendWhisper("alice", "hey there");
                    bool warnOk = CPH.TwitchWarnUser("alice", "chill");
                    bool vipOk = CPH.TwitchAddVip("alice") && CPH.TwitchRemoveVip("alice");
                    bool modOk = CPH.TwitchAddModerator("alice") && CPH.TwitchRemoveModerator("alice");
                    var vips = CPH.TwitchGetVips();

                    var clips = CPH.GetClipsForUser("alice", 5, true);
                    var gameClips = CPH.GetClipsForGame(509658, TimeSpan.FromHours(1), 3);

                    bool rwOk = CPH.UpdateReward("rw-1", "Hydrate Now", "Drink water", 300, "#38BDF8");
                    CPH.UpdateRewardCost("rw-1", 50, true);
                    CPH.UpdateRewardCooldown("rw-1", 120);

                    CPH.SetArgument("summary", $"{pOk}|{predId}|{wOk}|{warnOk}|{vipOk}|{modOk}|{vips.Count}|{vips[0].UserLogin}|{clips.Count}|{clips[0].Id}|{gameClips.Count}|{rwOk}");
                    return true;
                }
            }
            """;

        using var cache = new ScriptCache();
        var host = new FakeHostBridge();

        var resp = cache.HandleRunAction(new RunActionRequest
        {
            ActionId = "run_csharp_script",
            Args = new ActionArgs
            {
                Args =
                {
                    ["__tc_script_id"] = new ActionValue { StringVal = "phase5-test" },
                    ["__tc_script_code"] = new ActionValue { StringVal = code },
                },
            },
        }, host);

        Assert.Null(resp.Error);
        Assert.True(resp.ContinueChain);
        Assert.Equal("True|id-999|True|True|True|True|1|vipone|1|clip-1|1|True", resp.UpdatedArgs.Args["summary"].StringVal);
    }

    [Fact]
    public void ChatRDScripts_AutoModOAuthAndYouTubeMonitoredBroadcastsCompileAndRun()
    {
        var code = """
            using System;
            using System.Collections.Generic;
            using System.Net;
            using Newtonsoft.Json;
            using Newtonsoft.Json.Linq;
            using Streamer.bot.Plugin.Interface.Model;
            using Twitch.Common.Models.Api;

            public class CPHInline
            {
                public bool Execute()
                {
                    string tok = CPH.TwitchOAuthToken;
                    string cid = CPH.TwitchClientId;
                    bool appOk = CPH.TwitchApproveAutoHeldMessage("held-1");
                    bool denyOk = CPH.TwitchDenyAutoHeldMessage("held-2");

                    List<YouTubeBroadcastInfo> broadcasts = CPH.YouTubeGetMonitoredBroadcasts();
                    foreach (YouTubeBroadcastInfo b in broadcasts)
                    {
                        CPH.SendYouTubeMessage("Hello YT", false, true, b.Id);
                    }

                    CPH.SetArgument("out", $"{tok}|{cid}|{appOk}|{denyOk}|{broadcasts.Count}|{broadcasts[0].Id}|{broadcasts[0].LiveChatId}");
                    return true;
                }
            }
            """;

        using var cache = new ScriptCache();
        var host = new FakeHostBridge();

        var resp = cache.HandleRunAction(new RunActionRequest
        {
            ActionId = "run_csharp_script",
            Args = new ActionArgs
            {
                Args =
                {
                    ["__tc_script_id"] = new ActionValue { StringVal = "chatrd-test" },
                    ["__tc_script_code"] = new ActionValue { StringVal = code },
                },
            },
        }, host);

        Assert.Null(resp.Error);
        Assert.True(resp.ContinueChain);
        Assert.Equal("mock-oauth-tok|mock-client-id|True|True|1|yt-vid-1|lc-999", resp.UpdatedArgs.Args["out"].StringVal);
        Assert.Contains(host.PlatformRequests, r => r.Platform == "twitch" && r.Operation == "automod_resolve" && r.Target == "held-1" && r.Mode == "ALLOW");
        Assert.Contains(host.PlatformRequests, r => r.Platform == "twitch" && r.Operation == "automod_resolve" && r.Target == "held-2" && r.Mode == "DENY");
        Assert.Contains(host.SentChats, c => c.Platform == "youtube" && c.Text == "Hello YT");
    }

    [Fact]
    public void CommunityAuditParityMethods_CompileAndRun()
    {
        var code = """
            using System;
            using System.Collections.Generic;
            using Streamer.bot.Plugin.Interface.Model;

            public class CPHInline
            {
                public bool Execute()
                {
                    CPH.ShowToastNotification("id-1", "Hi", "Message", "Attr");
                    CPH.ShowToastNotification("Hi2", "Message2");
                    bool wh = CPH.DiscordPostTextToWebhook("https://discord.com/api/webhooks/1/a", "hello", "Bot");

                    var u1 = CPH.TwitchGetUserInfoByLogin("alice");
                    var u2 = CPH.TwitchGetUserInfoById("99");
                    bool tagAdd = CPH.TwitchAddChannelTag("TTS");
                    bool tagRem = CPH.TwitchRemoveChannelTag("Old");
                    bool blk = CPH.TwitchAddBlockedTerm("spam");
                    CPH.TwitchRewardGroupEnable("Alerts");
                    CPH.TwitchRewardGroupDisable("Alerts");
                    CPH.TwitchRewardGroupPause("Alerts");
                    CPH.TwitchRewardGroupUnPause("Alerts");
                    var counters = CPH.TwitchGetRewardUserCounters("rw-1");

                    var ids = new List<string> { "u1", "u2" };
                    CPH.IncrementOrCreateTwitchUsersVarById(ids, "pts", 5);
                    CPH.IncrementOrCreateYouTubeUsersVarById(ids, "pts", 2);
                    CPH.IncrementOrCreateKickUsersVarById(ids, "pts", 3);
                    CPH.IncrementAllTwitchUsersVar("pts", 1);
                    CPH.IncrementAllYouTubeUsersVar("pts", 1);
                    CPH.IncrementAllKickUsersVar("pts", 1);

                    int qId = CPH.AddQuoteForTwitch("Alice", "Ship it!");
                    var q = CPH.GetQuote(qId);
                    int qCount = CPH.GetQuoteCount();
                    bool qDel = CPH.DeleteQuote(qId);

                    CPH.StreamDeckSetTitle("btn-1", "ON AIR");
                    CPH.StreamDeckSetBackgroundColor("btn-1", "#22C55E");
                    CPH.StreamDeckSetValue("btn-1", "42");

                    CPH.SendTrovoMessage("hi");
                    var trList = CPH.GetTrovoUsersVar<int>("pts");
                    int trOne = CPH.GetTrovoUserVarById<int>("u1", "pts");
                    CPH.IncrementOrCreateTrovoUsersVarById(ids, "pts", 1);
                    CPH.KeyboardPress("CTRL+A");

                    CPH.SetArgument("out", $"{wh}|{u1?.UserLogin}|{u2?.UserId}|{tagAdd}|{tagRem}|{blk}|{counters.Count}|{counters[0].Count}|{qId}|{q?.Quote}|{qCount}|{qDel}|{trList.Count}|{trOne}");
                    return true;
                }
            }
            """;

        using var cache = new ScriptCache();
        var host = new FakeHostBridge();

        var resp = cache.HandleRunAction(new RunActionRequest
        {
            ActionId = "run_csharp_script",
            Args = new ActionArgs
            {
                Args =
                {
                    ["__tc_script_id"] = new ActionValue { StringVal = "audit-parity-test" },
                    ["__tc_script_code"] = new ActionValue { StringVal = code },
                },
            },
        }, host);

        Assert.Null(resp.Error);
        Assert.True(resp.ContinueChain);
        Assert.Equal("True|alice|99|True|True|True|1|3|7|Ship it!|1|True|0|0", resp.UpdatedArgs.Args["out"].StringVal);
        Assert.Contains(host.Logs, l => l.Level == LogLevel.Warn && l.Message.Contains("KeyboardPress"));
        Assert.Contains(host.PlatformRequests, r => r.Operation == "send_notification" && r.Text == "Hi");
        Assert.Contains(host.PlatformRequests, r => r.Operation == "discord_webhook" && r.Text == "hello");
        Assert.Contains(host.PlatformRequests, r => r.Operation == "toggle_reward_group" && r.Target == "Alerts" && r.Mode == "unpause");
        Assert.Contains(host.PlatformRequests, r => r.Operation == "increment_users_var" && r.Platform == "kick" && r.Choices.Count == 2);
        Assert.Contains(host.PlatformRequests, r => r.Operation == "deck_visual_set" && r.Target == "btn-1" && r.Mode == "value" && r.Text == "42");
    }
}
