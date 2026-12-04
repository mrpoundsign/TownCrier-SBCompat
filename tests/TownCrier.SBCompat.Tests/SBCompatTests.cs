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
    public void RunBotAction(string actionIdOrName, ActionArgs args, bool runImmediately) { }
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
            HostMinor = 1,
            HostPatch = 0,
            SupportedCapabilities = { "core.v1", "bot.actions.v1", "bot.chat.v1", "compat.streamerbot.v1" },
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
}
