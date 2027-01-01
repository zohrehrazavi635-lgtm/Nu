using Basic.Reference.Assemblies;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.JSInterop;
using System.Reflection;
using System.Runtime.Loader;

namespace CSharpWebRuntime;

public sealed record CSharpRunResult(bool Success, string Output, string Message);

public static class CSharpRunner
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    [JSInvokable("RunCSharp")]
    public static Task<CSharpRunResult> RunFromJavaScript(string code, string standardInput = "", string helperCode = "") => RunAsync(code, standardInput, helperCode);

    public static async Task<CSharpRunResult> RunAsync(string code, string standardInput = "", string helperCode = "")
    {
        if (code is null) return new(false, "Source code is missing.", "Invalid source");
        if (code.Length + (helperCode?.Length ?? 0) > 100_000) return new(false, "Source is too large for this browser build (limit: 100,000 characters).", "Source limit exceeded");

        await Gate.WaitAsync();
        var previousOut = Console.Out;
        var previousIn = Console.In;
        using var writer = new StringWriter();
        try
        {
            Console.SetOut(writer);
            Console.SetIn(new StringReader(standardInput ?? ""));

            // Roslyn parses and emits a real managed PE assembly in memory.
            var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
            var globalUsings = CSharpSyntaxTree.ParseText("""
global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Net.Http;
global using System.Threading;
global using System.Threading.Tasks;
""", parseOptions, path: "BrowserGlobalUsings.g.cs");
            var syntaxTree = CSharpSyntaxTree.ParseText(code, parseOptions, path: "Program.cs");
            var helperTree = CSharpSyntaxTree.ParseText(helperCode ?? "", parseOptions, path: "Helper.cs");
            var compilation = CSharpCompilation.Create(
                assemblyName: "UserProgram_" + Guid.NewGuid().ToString("N"),
                syntaxTrees: new[] { globalUsings, syntaxTree, helperTree },
                references: ReferenceAssemblies.Net90,
                options: new CSharpCompilationOptions(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));

            using var peStream = new MemoryStream();
            var emit = compilation.Emit(peStream);
            if (!emit.Success)
            {
                var diagnostics = emit.Diagnostics
                    .Where(d => d.Severity == DiagnosticSeverity.Error || d.IsWarningAsError)
                    .Select(d => d.ToString());
                return new(false, string.Join(Environment.NewLine, diagnostics), "Roslyn compilation failed");
            }

            // Execute the emitted assembly in the browser's .NET WebAssembly runtime.
            peStream.Position = 0;
            var assembly = AssemblyLoadContext.Default.LoadFromStream(peStream);
            var entryPoint = assembly.EntryPoint;
            if (entryPoint is null)
                return new(false, "The compiled assembly has no entry point. Add top-level statements or a Main method.", "No entry point");

            var parameters = entryPoint.GetParameters().Length == 0
                ? null
                : new object?[] { Array.Empty<string>() };
            var returned = entryPoint.Invoke(null, parameters);
            if (returned is Task task)
                await task;

            var text = writer.ToString();
            var warnings = emit.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Warning).Select(d => d.ToString()).ToArray();
            var message = warnings.Length == 0 ? "Compiled to IL and executed successfully" : $"Executed successfully with {warnings.Length} warning(s).";
            if (warnings.Length > 0) text = string.Join(Environment.NewLine, warnings) + Environment.NewLine + Environment.NewLine + text;
            return new(true, string.IsNullOrWhiteSpace(text) ? "(Program completed with no console output.)" : text, message);
        }
        catch (TargetInvocationException ex)
        {
            var cause = ex.InnerException ?? ex;
            var partialOutput = writer.ToString();
            var details = string.IsNullOrEmpty(partialOutput) ? cause.ToString() : partialOutput + Environment.NewLine + cause;
            return new(false, details, "Program crashed during execution");
        }
        catch (Exception ex)
        {
            var partialOutput = writer.ToString();
            var details = string.IsNullOrEmpty(partialOutput) ? ex.ToString() : partialOutput + Environment.NewLine + ex;
            return new(false, details, "Compiler/runtime error");
        }
        finally
        {
            Console.SetOut(previousOut);
            Console.SetIn(previousIn);
            Gate.Release();
        }
    }
}
