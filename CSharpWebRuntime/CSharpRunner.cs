using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using Microsoft.JSInterop;

namespace CSharpWebRuntime;

public sealed record CSharpRunResult(bool Success, string Output, string Message);

public static class CSharpRunner
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    [JSInvokable("RunCSharp")]
    public static async Task<CSharpRunResult> RunAsync(string code)
    {
        await Gate.WaitAsync();
        var previous = Console.Out;
        using var writer = new StringWriter();
        try
        {
            Console.SetOut(writer);
            var options = ScriptOptions.Default
                .AddImports("System", "System.Linq", "System.Collections.Generic", "System.Threading.Tasks")
                .AddReferences(typeof(object).Assembly, typeof(Console).Assembly, typeof(Enumerable).Assembly);
            var state = await CSharpScript.RunAsync(code, options);
            if (state.ReturnValue is not null) writer.WriteLine(state.ReturnValue);
            var text = writer.ToString();
            return new(true, string.IsNullOrWhiteSpace(text) ? "(Completed without output.)" : text, "Compiled and executed");
        }
        catch (CompilationErrorException ex)
        {
            return new(false, string.Join(Environment.NewLine, ex.Diagnostics.Select(x => x.ToString())), "Compilation failed");
        }
        catch (Exception ex)
        {
            return new(false, ex.ToString(), "Execution failed");
        }
        finally
        {
            Console.SetOut(previous);
            Gate.Release();
        }
    }
}
