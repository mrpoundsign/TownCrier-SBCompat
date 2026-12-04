using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using Streamer.bot.Plugin.Interface;
using Towncrier.Plugin.V1;

namespace TownCrier.SBCompat.Runtime;

public sealed class CachedScriptEntry : IDisposable
{
    public required CompiledScript Compiled { get; init; }
    public required CPHInlineBase Instance { get; init; }
    public SemaphoreSlim ExecLock { get; } = new(1, 1);

    public void Dispose()
    {
        try
        {
            Compiled.DisposeMethod?.Invoke(Instance, null);
        }
        catch
        {
            // Ignore errors in user script Dispose() on unload.
        }
        ExecLock.Dispose();
        Compiled.LoadContext.Unload();
    }
}

public sealed class ScriptCache : IDisposable
{
    private readonly ConcurrentDictionary<string, CachedScriptEntry> _entries = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _compileLock = new(1, 1);

    public CachedScriptEntry GetOrCompile(
        string scriptId,
        string code,
        IReadOnlyList<string>? references,
        IHostBridge host)
    {
        var codeHash = ScriptCompiler.ComputeCodeHash(code, references);
        if (_entries.TryGetValue(scriptId, out var existing) && string.Equals(existing.Compiled.CodeHash, codeHash, StringComparison.Ordinal))
        {
            return existing;
        }

        _compileLock.Wait();
        try
        {
            if (_entries.TryGetValue(scriptId, out existing) && string.Equals(existing.Compiled.CodeHash, codeHash, StringComparison.Ordinal))
            {
                return existing;
            }

            var compiled = ScriptCompiler.Compile(scriptId, code, references);
            var instance = (CPHInlineBase?)Activator.CreateInstance(compiled.InlineType)
                ?? throw new InvalidOperationException($"Failed to instantiate {compiled.InlineType.FullName}");

            var initCtx = new CphExecutionContext();
            instance.CPH = new CphProxy(host, initCtx);
            instance.args = initCtx.Args;
            compiled.InitMethod?.Invoke(instance, null);

            var newEntry = new CachedScriptEntry
            {
                Compiled = compiled,
                Instance = instance,
            };

            if (_entries.TryRemove(scriptId, out var old))
            {
                old.Dispose();
            }
            _entries[scriptId] = newEntry;
            return newEntry;
        }
        finally
        {
            _compileLock.Release();
        }
    }

    public RunActionResponse HandleRunAction(RunActionRequest req, IHostBridge host)
    {
        var actionId = (req.ActionId ?? string.Empty).Trim();
        var argsMap = req.Args?.Args;
        string GetMeta(string k) => argsMap is not null && argsMap.TryGetValue(k, out var v) ? CphExecutionContext.ValueToString(v) : string.Empty;

        var scriptId = GetMeta("__tc_script_id");
        if (string.IsNullOrWhiteSpace(scriptId))
        {
            scriptId = GetMeta("script_id");
        }
        if (string.IsNullOrWhiteSpace(scriptId))
        {
            return ErrorResponse(ErrorCode.InvalidArgument, "Missing __tc_script_id / script_id parameter.");
        }

        var code = GetMeta("__tc_script_code");
        var refs = ParseReferences(GetMeta("__tc_script_refs"));

        CachedScriptEntry entry;
        try
        {
            if (!string.IsNullOrWhiteSpace(code))
            {
                entry = GetOrCompile(scriptId, code, refs, host);
            }
            else if (!_entries.TryGetValue(scriptId, out entry!))
            {
                return ErrorResponse(ErrorCode.NotFound, $"C# script {scriptId} not compiled yet and no __tc_script_code was provided.");
            }
        }
        catch (ScriptCompilationException ex)
        {
            return new RunActionResponse
            {
                ContinueChain = false,
                Error = new APIError
                {
                    Code = ErrorCode.InvalidArgument,
                    Message = ex.Message,
                    Detail = string.Join(Environment.NewLine, ex.Diagnostics),
                },
            };
        }
        catch (TargetInvocationException tie)
        {
            var inner = tie.InnerException ?? tie;
            return ErrorResponse(ErrorCode.Internal, $"Script Init() threw {inner.GetType().Name}: {inner.Message}");
        }
        catch (Exception ex)
        {
            return ErrorResponse(ErrorCode.Internal, $"Script compilation error: {ex.Message}");
        }

        if (string.Equals(actionId, "compile_csharp_script", StringComparison.Ordinal))
        {
            return new RunActionResponse
            {
                ContinueChain = true,
                UpdatedArgs = req.Args ?? new ActionArgs(),
            };
        }

        var methodName = GetMeta("__tc_method");
        if (string.IsNullOrWhiteSpace(methodName))
        {
            methodName = GetMeta("method");
        }
        if (string.IsNullOrWhiteSpace(methodName))
        {
            methodName = "Execute";
        }

        if (!entry.Compiled.BoolMethods.TryGetValue(methodName, out var targetMethod))
        {
            return ErrorResponse(ErrorCode.NotFound, $"Method {methodName}() returning bool/void was not found on CPHInline in script {scriptId}.");
        }

        var ctx = CphExecutionContext.FromProtoArgs(req.Args);
        entry.ExecLock.Wait();
        try
        {
            entry.Instance.CPH = new CphProxy(host, ctx);
            entry.Instance.args = ctx.Args;

            var result = targetMethod.Invoke(entry.Instance, null);
            var continueChain = result is not bool b || b;

            return new RunActionResponse
            {
                ContinueChain = continueChain,
                UpdatedArgs = ctx.ToUpdatedProtoArgs(),
            };
        }
        catch (TargetInvocationException tie)
        {
            var inner = tie.InnerException ?? tie;
            return new RunActionResponse
            {
                ContinueChain = false,
                UpdatedArgs = ctx.ToUpdatedProtoArgs(),
                Error = new APIError
                {
                    Code = ErrorCode.Internal,
                    Message = $"C# {methodName}() threw {inner.GetType().Name}: {inner.Message}",
                    Detail = inner.StackTrace ?? string.Empty,
                },
            };
        }
        catch (Exception ex)
        {
            return new RunActionResponse
            {
                ContinueChain = false,
                UpdatedArgs = ctx.ToUpdatedProtoArgs(),
                Error = new APIError
                {
                    Code = ErrorCode.Internal,
                    Message = $"C# {methodName}() execution error: {ex.Message}",
                },
            };
        }
        finally
        {
            entry.ExecLock.Release();
        }
    }

    private static IReadOnlyList<string>? ParseReferences(string rawJson)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return null;
        }
        try
        {
            return JsonSerializer.Deserialize<string[]>(rawJson);
        }
        catch
        {
            return null;
        }
    }

    private static RunActionResponse ErrorResponse(ErrorCode code, string message) =>
        new()
        {
            ContinueChain = false,
            Error = new APIError
            {
                Code = code,
                Message = message,
            },
        };

    public void Dispose()
    {
        foreach (var kv in _entries)
        {
            if (_entries.TryRemove(kv.Key, out var entry))
            {
                entry.Dispose();
            }
        }
        _compileLock.Dispose();
    }
}
