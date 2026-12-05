using System.Collections.Concurrent;
using System.Net.Sockets;
using TownCrier.SBCompat.Runtime;
using Towncrier.Plugin.V1;

namespace TownCrier.SBCompat.Transport;

public sealed class TcrpClient : IHostBridge, IAsyncDisposable
{
    public const string PluginUuid = "com.mrpoundsign.towncrier.sbcompat";
    public const string PluginName = "Streamer.bot C# Sidecar";
    public const string PluginVersion = "0.1.0";

    private readonly string _addr;
    private readonly string _token;
    private readonly ScriptCache _scriptCache = new();
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly ConcurrentDictionary<ulong, TaskCompletionSource<HostCallResponse>> _pendingHostCalls = new();
    private readonly CancellationTokenSource _shutdownCts = new();

    private TcpClient? _tcp;
    private NetworkStream? _stream;
    private long _nextHostCallId = 1_000_000;

    public TcrpClient(string addr, string token)
    {
        _addr = addr;
        _token = token;
    }

    public async Task RunAsync(CancellationToken externalCt)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(externalCt, _shutdownCts.Token);
        var ct = linked.Token;

        var (host, port) = ParseHostPort(_addr);
        _tcp = new TcpClient();
        await _tcp.ConnectAsync(host, port, ct).ConfigureAwait(false);
        _stream = _tcp.GetStream();

        await TcrpFraming.WritePreambleAsync(_stream, TcrpFraming.ABIMajor, TcrpFraming.ABIMinHostMinor, _token, ct).ConfigureAwait(false);
        var handshake = await TcrpFraming.ReadFrameAsync(_stream, HandshakeResponse.Parser, ct).ConfigureAwait(false);
        if (handshake is null)
        {
            throw new EndOfStreamException("TownCrier closed socket before sending HandshakeResponse.");
        }
        if (!handshake.Ok)
        {
            var errMsg = handshake.Error?.Message ?? "Handshake rejected by TownCrier host.";
            throw new InvalidOperationException(errMsg);
        }

        while (!ct.IsCancellationRequested)
        {
            HostEnvelope? env;
            try
            {
                env = await TcrpFraming.ReadFrameAsync(_stream, HostEnvelope.Parser, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            if (env is null)
            {
                break;
            }

            if (env.PayloadCase == HostEnvelope.PayloadOneofCase.HostCallResponse)
            {
                if (_pendingHostCalls.TryRemove(env.RequestId, out var tcs))
                {
                    tcs.TrySetResult(env.HostCallResponse);
                }
                continue;
            }

            if (env.PayloadCase == HostEnvelope.PayloadOneofCase.Shutdown)
            {
                await SendResponseAsync(new PluginEnvelope
                {
                    RequestId = env.RequestId,
                    Ack = new AckResponse { Ok = true },
                }, CancellationToken.None).ConfigureAwait(false);
                _shutdownCts.Cancel();
                break;
            }

            // Dispatch host-initiated requests asynchronously so callbacks can execute bidirectional HostCalls.
            _ = Task.Run(() => HandleHostEnvelopeAsync(env, ct), CancellationToken.None);
        }
    }

    private async Task HandleHostEnvelopeAsync(HostEnvelope env, CancellationToken ct)
    {
        PluginEnvelope resp;
        try
        {
            resp = env.PayloadCase switch
            {
                HostEnvelope.PayloadOneofCase.GetManifest => new PluginEnvelope
                {
                    RequestId = env.RequestId,
                    Manifest = new ManifestResponse { Manifest = BuildManifest() },
                },
                HostEnvelope.PayloadOneofCase.Init => new PluginEnvelope
                {
                    RequestId = env.RequestId,
                    Ack = new AckResponse { Ok = true },
                },
                HostEnvelope.PayloadOneofCase.OnGlobalSettings or
                HostEnvelope.PayloadOneofCase.OnEvent or
                HostEnvelope.PayloadOneofCase.OnTimer or
                HostEnvelope.PayloadOneofCase.OnConfigAction => new PluginEnvelope
                {
                    RequestId = env.RequestId,
                    Ack = new AckResponse { Ok = true },
                },
                HostEnvelope.PayloadOneofCase.RunAction => new PluginEnvelope
                {
                    RequestId = env.RequestId,
                    RunActionResponse = _scriptCache.HandleRunAction(env.RunAction, this),
                },
                _ => new PluginEnvelope
                {
                    RequestId = env.RequestId,
                    Ack = new AckResponse
                    {
                        Ok = false,
                        Error = new APIError
                        {
                            Code = ErrorCode.UnsupportedCapability,
                            Message = $"Unsupported host envelope {env.PayloadCase}",
                        },
                    },
                },
            };
        }
        catch (Exception ex)
        {
            resp = new PluginEnvelope
            {
                RequestId = env.RequestId,
                Ack = new AckResponse
                {
                    Ok = false,
                    Error = new APIError
                    {
                        Code = ErrorCode.Internal,
                        Message = ex.Message,
                    },
                },
            };
        }

        try
        {
            await SendResponseAsync(resp, ct).ConfigureAwait(false);
        }
        catch
        {
            // Host disconnected; ignore send failure during teardown.
        }
    }

    public static Manifest BuildManifest() =>
        new()
        {
            Uuid = PluginUuid,
            Name = PluginName,
            Version = PluginVersion,
            Author = "mrpoundsign",
            Description = "Optional .NET 8 Roslyn C# sidecar runtime for imported Streamer.bot scripts.",
            ApiVersion = new ProtocolVersion
            {
                Major = TcrpFraming.ABIMajor,
                Minor = TcrpFraming.ABIMinHostMinor,
                Patch = 0,
                MinHostMinor = 2,
            },
            RequiredCapabilities =
            {
                "core.v1",
                "kv.v1",
                "tts.v1",
                "overlay.v1",
                "bot.chat.v1",
                "bot.moderate.v1",
                "bot.variables.v1",
                "bot.actions.v1",
                "compat.streamerbot.v1",
                "bot.obs.v1",
                "bot.groups.v1",
                "bot.sound.v1",
                "bot.platform.v1",
                "bot.control.v1",
            },
            Permissions = new Permissions
            {
                SpeakTts = true,
                ReadEvents = true,
                SendChat = true,
                Moderate = true,
                KvStorage = true,
                OverlayBroadcast = true,
                RunActions = true,
            },
            Actions =
            {
                new ActionDescriptor
                {
                    Id = "run_csharp_script",
                    Name = "Execute C# Script",
                    Category = "Streamer.bot Compatibility",
                    Description = "Compile (cached) and execute CPHInline.Execute() on an imported Streamer.bot C# script.",
                },
                new ActionDescriptor
                {
                    Id = "run_csharp_method",
                    Name = "Execute C# Method",
                    Category = "Streamer.bot Compatibility",
                    Description = "Invoke a named method on an imported Streamer.bot CPHInline C# class.",
                },
                new ActionDescriptor
                {
                    Id = "compile_csharp_script",
                    Name = "Verify Compile C# Script",
                    Category = "Streamer.bot Compatibility",
                    Description = "Compile an imported Streamer.bot C# script via Roslyn and report diagnostics.",
                },
            },
        };

    private async Task SendResponseAsync(PluginEnvelope env, CancellationToken ct)
    {
        if (_stream is null)
        {
            throw new InvalidOperationException("Not connected to TownCrier host.");
        }
        await _writeLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await TcrpFraming.WriteFrameAsync(_stream, env, ct).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private HostCallResponse CallHostSync(PluginEnvelope env, int timeoutMs = 10_000)
    {
        if (_stream is null || _shutdownCts.IsCancellationRequested)
        {
            return new HostCallResponse { Ok = false };
        }
        var reqId = unchecked((ulong)Interlocked.Increment(ref _nextHostCallId));
        env.RequestId = reqId;
        var tcs = new TaskCompletionSource<HostCallResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingHostCalls[reqId] = tcs;

        try
        {
            SendResponseAsync(env, _shutdownCts.Token).GetAwaiter().GetResult();
            using var timeoutCts = new CancellationTokenSource(timeoutMs);
            using var reg = timeoutCts.Token.Register(() => tcs.TrySetCanceled());
            return tcs.Task.GetAwaiter().GetResult();
        }
        catch
        {
            _pendingHostCalls.TryRemove(reqId, out _);
            return new HostCallResponse { Ok = false };
        }
    }

    public void Log(LogLevel level, string message)
        => CallHostSync(new PluginEnvelope { Log = new LogRequest { Level = level, Message = message ?? string.Empty } }, 3_000);

    public void SendChat(SendChatRequest request)
        => CallHostSync(new PluginEnvelope { SendChat = request });

    public void Moderate(ModerateRequest request)
        => CallHostSync(new PluginEnvelope { Moderate = request });

    public bool TryGetVar(VarScope scope, string platform, string userId, string key, out ActionValue? value)
    {
        var resp = CallHostSync(new PluginEnvelope
        {
            GetVar = new GetVarRequest
            {
                Scope = scope,
                Platform = platform ?? string.Empty,
                UserId = userId ?? string.Empty,
                Key = key ?? string.Empty,
            },
        });
        if (resp.Ok && resp.GetVar is not null && resp.GetVar.Found)
        {
            value = resp.GetVar.Value;
            return true;
        }
        value = null;
        return false;
    }

    public void SetVar(VarScope scope, string platform, string userId, string key, ActionValue? value, bool delete)
    {
        CallHostSync(new PluginEnvelope
        {
            SetVar = new SetVarRequest
            {
                Scope = scope,
                Platform = platform ?? string.Empty,
                UserId = userId ?? string.Empty,
                Key = key ?? string.Empty,
                Value = value,
                Delete = delete,
            },
        });
    }

    public void Speak(SpeakRequest request)
        => CallHostSync(new PluginEnvelope { Speak = request });

    public void OverlayBroadcast(string eventName, string jsonPayload)
        => CallHostSync(new PluginEnvelope
        {
            OverlayBroadcast = new OverlayBroadcastRequest
            {
                EventName = eventName ?? string.Empty,
                JsonPayload = jsonPayload ?? "{}",
            },
        });

    public void EmitTrigger(string triggerId, ActionArgs args)
        => CallHostSync(new PluginEnvelope
        {
            EmitTrigger = new EmitTriggerRequest
            {
                TriggerId = triggerId ?? string.Empty,
                Args = args ?? new ActionArgs(),
            },
        });

    public void RunBotAction(string actionIdOrName, ActionArgs args, bool runImmediately)
        => CallHostSync(new PluginEnvelope
        {
            RunBotAction = new RunBotActionRequest
            {
                ActionIdOrName = actionIdOrName ?? string.Empty,
                Args = args,
                RunImmediately = runImmediately,
            },
        });

    public OBSResponse? ObsCall(OBSRequest request)
    {
        var resp = CallHostSync(new PluginEnvelope { ObsRequest = request });
        return resp.Ok ? resp.ObsResponse : null;
    }

    public double PlaySound(PlaySoundRequest request)
    {
        var timeoutMs = request.FinishBeforeContinuing ? 305_000 : 15_000;
        var resp = CallHostSync(new PluginEnvelope { PlaySound = request }, timeoutMs);
        return resp.Ok && resp.PlaySound is not null ? resp.PlaySound.DurationSeconds : 0.0;
    }

    public GroupResponse? GroupOp(GroupRequest request)
    {
        var resp = CallHostSync(new PluginEnvelope { GroupRequest = request });
        return resp.Ok ? resp.GroupResponse : null;
    }

    public ListVarsResponse? ListVars(ListVarsRequest request)
    {
        var resp = CallHostSync(new PluginEnvelope { ListVars = request });
        return resp.Ok ? resp.ListVars : null;
    }

    public PlatformActionResponse? PlatformAction(PlatformActionRequest request)
    {
        var resp = CallHostSync(new PluginEnvelope { PlatformAction = request }, 15_000);
        return resp.Ok ? resp.PlatformAction : null;
    }

    public BotControlResponse? BotControl(BotControlRequest request)
    {
        var resp = CallHostSync(new PluginEnvelope { BotControl = request });
        return resp.Ok ? resp.BotControl : null;
    }

    private static (string host, int port) ParseHostPort(string addr)
    {
        var idx = addr.LastIndexOf(':');
        if (idx <= 0 || idx >= addr.Length - 1 || !int.TryParse(addr[(idx + 1)..], out var port))
        {
            throw new ArgumentException($"Invalid {TcrpFraming.EnvIPCAddr} value: {addr}");
        }
        return (addr[..idx], port);
    }

    public async ValueTask DisposeAsync()
    {
        _shutdownCts.Cancel();
        foreach (var kv in _pendingHostCalls)
        {
            kv.Value.TrySetCanceled();
        }
        _pendingHostCalls.Clear();
        _scriptCache.Dispose();
        if (_stream is not null)
        {
            await _stream.DisposeAsync().ConfigureAwait(false);
        }
        _tcp?.Dispose();
        _writeLock.Dispose();
        _shutdownCts.Dispose();
    }
}
