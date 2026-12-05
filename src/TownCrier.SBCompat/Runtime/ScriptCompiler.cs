using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Streamer.bot.Plugin.Interface;

namespace TownCrier.SBCompat.Runtime;

public sealed class CollectibleScriptLoadContext : AssemblyLoadContext
{
    public CollectibleScriptLoadContext(string name)
        : base(name, isCollectible: true)
    {
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        return null;
    }
}

public sealed class CompiledScript
{
    public required string ScriptId { get; init; }
    public required string CodeHash { get; init; }
    public required CollectibleScriptLoadContext LoadContext { get; init; }
    public required Assembly Assembly { get; init; }
    public required Type InlineType { get; init; }
    public MethodInfo? InitMethod { get; init; }
    public MethodInfo? DisposeMethod { get; init; }
    public IReadOnlyDictionary<string, MethodInfo> BoolMethods { get; init; } = new Dictionary<string, MethodInfo>(StringComparer.OrdinalIgnoreCase);
}

public sealed class ScriptCompilationException : Exception
{
    public IReadOnlyList<string> Diagnostics { get; }

    public ScriptCompilationException(string message, IReadOnlyList<string> diagnostics)
        : base(message)
    {
        Diagnostics = diagnostics;
    }
}

public static class ScriptCompiler
{
    private const string GlobalUsingsSource = """
        global using System;
        global using System.Collections.Generic;
        global using System.Globalization;
        global using System.IO;
        global using System.Linq;
        global using System.Net;
        global using System.Net.Http;
        global using System.Text;
        global using System.Text.Json;
        global using System.Text.RegularExpressions;
        global using System.Threading;
        global using System.Threading.Tasks;
        global using Newtonsoft.Json;
        global using Newtonsoft.Json.Linq;
        global using Streamer.bot.Common.Events;
        global using Streamer.bot.Plugin.Interface;
        global using Streamer.bot.Plugin.Interface.Enums;
        global using Streamer.bot.Plugin.Interface.Model;
        global using Twitch.Common.Models.Api;
        """;

    private static readonly ConcurrentDictionary<string, MetadataReference> ReferenceCache = new(StringComparer.OrdinalIgnoreCase);

    public static string ComputeCodeHash(string code, IEnumerable<string>? references)
    {
        var sb = new StringBuilder(code.Length + 64);
        sb.Append(code);
        sb.Append('\n');
        if (references is not null)
        {
            foreach (var r in references)
            {
                sb.Append(r?.Trim());
                sb.Append(';');
            }
        }
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(hash);
    }

    public static CompiledScript Compile(string scriptId, string code, IEnumerable<string>? additionalReferences = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ScriptCompilationException("Script source code is empty.", ["Script source code is empty."]);
        }

        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var userTree = CSharpSyntaxTree.ParseText(code, parseOptions, path: $"{scriptId}.cs");
        var root = userTree.GetRoot();
        var rewrittenRoot = new CphInlineBaseRewriter().Visit(root);
        var rewrittenUserTree = userTree.WithRootAndOptions(rewrittenRoot, parseOptions);

        var usingsTree = CSharpSyntaxTree.ParseText(GlobalUsingsSource, parseOptions, path: "__GlobalUsings.g.cs");

        var references = CollectMetadataReferences(additionalReferences);
        var assemblyName = $"SBScript_{SanitizeIdentifier(scriptId)}_{Guid.NewGuid():N}";
        var compilation = CSharpCompilation.Create(
            assemblyName,
            syntaxTrees: [usingsTree, rewrittenUserTree],
            references: references,
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                optimizationLevel: OptimizationLevel.Release,
                allowUnsafe: false));

        using var peStream = new MemoryStream();
        var emitResult = compilation.Emit(peStream);
        if (!emitResult.Success)
        {
            var errors = emitResult.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error)
                .Select(FormatDiagnostic)
                .ToList();
            var summary = string.Join(Environment.NewLine, errors);
            throw new ScriptCompilationException($"Roslyn compilation failed for script {scriptId}:{Environment.NewLine}{summary}", errors);
        }

        peStream.Position = 0;
        var loadContext = new CollectibleScriptLoadContext(assemblyName);
        try
        {
            var assembly = loadContext.LoadFromStream(peStream);
            var inlineType = FindInlineType(assembly);
            if (inlineType is null)
            {
                throw new ScriptCompilationException(
                    $"Compiled script {scriptId} does not define a CPHInline class (or CPHInlineBase subclass).",
                    [$"Type CPHInline not found in compiled script {scriptId}."]);
            }

            var methods = new Dictionary<string, MethodInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var m in inlineType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (m.GetParameters().Length == 0 && (m.ReturnType == typeof(bool) || m.ReturnType == typeof(void)))
                {
                    methods.TryAdd(m.Name, m);
                }
            }

            return new CompiledScript
            {
                ScriptId = scriptId,
                CodeHash = ComputeCodeHash(code, additionalReferences),
                LoadContext = loadContext,
                Assembly = assembly,
                InlineType = inlineType,
                InitMethod = inlineType.GetMethod("Init", BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes),
                DisposeMethod = inlineType.GetMethod("Dispose", BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes),
                BoolMethods = methods,
            };
        }
        catch
        {
            loadContext.Unload();
            throw;
        }
    }

    private static Type? FindInlineType(Assembly assembly)
    {
        var allTypes = assembly.GetTypes();
        return allTypes.FirstOrDefault(t => string.Equals(t.Name, "CPHInline", StringComparison.Ordinal))
            ?? allTypes.FirstOrDefault(t => typeof(CPHInlineBase).IsAssignableFrom(t) && !t.IsAbstract)
            ?? allTypes.FirstOrDefault(t => t.IsPublic && !t.IsAbstract && t.GetMethod("Execute", BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes) is not null);
    }

    private static string FormatDiagnostic(Diagnostic diag)
    {
        var span = diag.Location.GetLineSpan();
        var line = span.StartLinePosition.Line + 1;
        var col = span.StartLinePosition.Character + 1;
        return $"{diag.Id} (line {line}, col {col}): {diag.GetMessage()}";
    }

    private static List<MetadataReference> CollectMetadataReferences(IEnumerable<string>? additionalReferences)
    {
        var refs = new List<MetadataReference>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAddPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }
            var fullPath = Path.GetFullPath(path.Trim());
            if (IsLegacyFrameworkPath(fullPath) || !File.Exists(fullPath) || !seen.Add(fullPath))
            {
                return;
            }
            var meta = ReferenceCache.GetOrAdd(fullPath, static p => MetadataReference.CreateFromFile(p));
            refs.Add(meta);
        }

        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string tpa)
        {
            foreach (var entry in tpa.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                TryAddPath(entry);
            }
        }

        TryAddPath(typeof(object).Assembly.Location);
        TryAddPath(typeof(Enumerable).Assembly.Location);
        TryAddPath(typeof(System.Text.RegularExpressions.Regex).Assembly.Location);
        TryAddPath(typeof(HttpClient).Assembly.Location);
        TryAddPath(typeof(Newtonsoft.Json.JsonConvert).Assembly.Location);
        TryAddPath(typeof(CPHInlineBase).Assembly.Location);

        if (additionalReferences is not null)
        {
            foreach (var extra in additionalReferences)
            {
                if (string.IsNullOrWhiteSpace(extra))
                {
                    continue;
                }
                var trimmed = extra.Trim();
                if (IsLegacyFrameworkPath(trimmed))
                {
                    continue;
                }
                if (Path.IsPathRooted(trimmed) && File.Exists(trimmed))
                {
                    TryAddPath(trimmed);
                }
            }
        }

        return refs;
    }

    private static bool IsLegacyFrameworkPath(string path)
    {
        var normalized = path.Replace('/', '\\');
        return normalized.Contains(@"\Microsoft.NET\Framework", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Path.GetFileName(normalized), "mscorlib.dll", StringComparison.OrdinalIgnoreCase);
    }

    private static string SanitizeIdentifier(string raw)
    {
        var chars = raw.Where(char.IsLetterOrDigit).ToArray();
        return chars.Length > 0 ? new string(chars) : "Script";
    }

    private sealed class CphInlineBaseRewriter : CSharpSyntaxRewriter
    {
        public override SyntaxNode? VisitClassDeclaration(ClassDeclarationSyntax node)
        {
            var visited = (ClassDeclarationSyntax?)base.VisitClassDeclaration(node);
            if (visited is null)
            {
                return null;
            }

            var name = visited.Identifier.ValueText;
            var hasBaseList = visited.BaseList is not null && visited.BaseList.Types.Count > 0;
            if (!hasBaseList && string.Equals(name, "CPHInline", StringComparison.Ordinal))
            {
                var baseType = SyntaxFactory.SimpleBaseType(
                    SyntaxFactory.ParseTypeName("global::Streamer.bot.Plugin.Interface.CPHInlineBase"));
                var baseList = SyntaxFactory.BaseList(SyntaxFactory.SingletonSeparatedList<BaseTypeSyntax>(baseType))
                    .WithColonToken(SyntaxFactory.Token(
                        SyntaxFactory.TriviaList(SyntaxFactory.Space),
                        SyntaxKind.ColonToken,
                        SyntaxFactory.TriviaList(SyntaxFactory.Space)));
                visited = visited.WithBaseList(baseList);
            }
            return visited;
        }
    }
}
