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
    public static Task<CSharpRunResult> RunFromJavaScript(string code) => RunAsync(code, "");

    public static async Task<CSharpRunResult> RunAsync(string code, string standardInput = "")
    {
        await Gate.WaitAsync();
        var previousOut = Console.Out;
        var previousIn = Console.In;
        using var writer = new StringWriter();
        try
        {
            Console.SetOut(writer);
            Console.SetIn(new StringReader(standardInput ?? ""));

            // Roslyn parses and emits a real managed PE assembly in memory.
            var syntaxTree = CSharpSyntaxTree.ParseText(code);
            var compilation = CSharpCompilation.Create(
                assemblyName: "UserProgram_" + Guid.NewGuid().ToString("N"),
                syntaxTrees: new[] { syntaxTree },
                references: ReferenceAssemblies.Net90,
                options: new CSharpCompilationOptions(OutputKind.ConsoleApplication));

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
            return new(true, string.IsNullOrWhiteSpace(text) ? "(Program completed with no console output.)" : text, "Compiled to IL and executed successfully");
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
