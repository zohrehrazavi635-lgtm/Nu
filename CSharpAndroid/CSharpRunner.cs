using Basic.Reference.Assemblies;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Reflection;
using System.Runtime.Loader;

namespace CSharpAndroid;

public sealed record CSharpSourceFile(string Name, string Content);
public sealed record CSharpRunResult(bool Success, string Output, string Message);

public static class CSharpRunner
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private const int MaxSourceCharacters = 250_000;

    public static async Task<CSharpRunResult> RunAsync(
        IReadOnlyCollection<CSharpSourceFile> sourceFiles,
        string standardInput = "")
    {
        if (sourceFiles.Count == 0)
            return new(false, "Add at least one .cs file.", "No source files");

        if (sourceFiles.Sum(f => f.Content?.Length ?? 0) > MaxSourceCharacters)
            return new(false, "The current source limit is 250,000 characters.", "Source limit exceeded");

        if (sourceFiles.Any(f => !f.Name.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
            return new(false, "Only C# source files (.cs) can be compiled in this workspace.", "Invalid file type");

        await Gate.WaitAsync();
        var previousOut = Console.Out;
        var previousIn = Console.In;
        using var writer = new StringWriter();

        try
        {
            Console.SetOut(writer);
            Console.SetIn(new StringReader(standardInput ?? ""));

            var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
            var globalUsings = CSharpSyntaxTree.ParseText("""
global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Net.Http;
global using System.Threading;
global using System.Threading.Tasks;
""", parseOptions, path: "GlobalUsings.g.cs");

            var syntaxTrees = new List<SyntaxTree> { globalUsings };
            foreach (var file in sourceFiles)
                syntaxTrees.Add(CSharpSyntaxTree.ParseText(file.Content ?? "", parseOptions, path: file.Name));

            var compilation = CSharpCompilation.Create(
                assemblyName: "UserProgram_" + Guid.NewGuid().ToString("N"),
                syntaxTrees: syntaxTrees,
                references: Net110.References.All,
                options: new CSharpCompilationOptions(
                    OutputKind.ConsoleApplication,
                    optimizationLevel: OptimizationLevel.Release,
                    nullableContextOptions: NullableContextOptions.Enable));

            using var peStream = new MemoryStream();
            var emit = compilation.Emit(peStream);
            if (!emit.Success)
            {
                var diagnostics = emit.Diagnostics
                    .Where(d => d.Severity == DiagnosticSeverity.Error || d.IsWarningAsError)
                    .Select(d => d.ToString());
                return new(false, string.Join(Environment.NewLine, diagnostics), "C# compilation failed");
            }

            peStream.Position = 0;
            var assembly = AssemblyLoadContext.Default.LoadFromStream(peStream);
            var entryPoint = assembly.EntryPoint;
            if (entryPoint is null)
                return new(false, "No entry point found. Use top-level statements or define static Main.", "No entry point");

            var parameters = entryPoint.GetParameters().Length == 0
                ? null
                : new object?[] { Array.Empty<string>() };

            var returned = entryPoint.Invoke(null, parameters);
            if (returned is Task task)
                await task;
            else if (returned is ValueTask valueTask)
                await valueTask;

            var text = writer.ToString();
            var warnings = emit.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Warning)
                .Select(d => d.ToString())
                .ToArray();

            if (warnings.Length > 0)
                text = string.Join(Environment.NewLine, warnings) + Environment.NewLine + Environment.NewLine + text;

            return new(true,
                string.IsNullOrWhiteSpace(text) ? "(Program completed with no console output.)" : text,
                warnings.Length == 0 ? "Compiled to .NET IL and executed on CoreCLR." : $"Executed with {warnings.Length} warning(s).");
        }
        catch (TargetInvocationException ex)
        {
            var cause = ex.InnerException ?? ex;
            var partialOutput = writer.ToString();
            return new(false, string.IsNullOrEmpty(partialOutput) ? cause.ToString() : partialOutput + Environment.NewLine + cause,
                "Program crashed during execution");
        }
        catch (Exception ex)
        {
            var partialOutput = writer.ToString();
            return new(false, string.IsNullOrEmpty(partialOutput) ? ex.ToString() : partialOutput + Environment.NewLine + ex,
                "Compiler/runtime error");
        }
        finally
        {
            Console.SetOut(previousOut);
            Console.SetIn(previousIn);
            Gate.Release();
        }
    }
}
