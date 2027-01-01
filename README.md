# CSharp Web Runtime

A browser-hosted C# compiler and execution environment built with **Microsoft Roslyn** and **.NET 9 WebAssembly**.

## This is a real compiler

The browser app uses `Microsoft.CodeAnalysis.CSharp` / `CSharpCompilation` to parse and compile C# source into a managed PE/IL assembly in memory. It then loads that emitted assembly into the .NET WebAssembly runtime and invokes its entry point. It does not translate C# into JavaScript, return hard-coded output, or send source to a remote compiler service.

The project uses `Basic.Reference.Assemblies.Net90` to provide the .NET 9 reference assemblies that Roslyn needs when compiling inside a browser. Publish trimming and AOT are disabled because dynamically compiled code needs the framework metadata and interpreter-compatible runtime.

## Run locally

Install the .NET 9 SDK, then:

```bash
dotnet workload install wasm-tools
dotnet restore CSharpWebRuntime/CSharpWebRuntime.csproj
dotnet run --project CSharpWebRuntime/CSharpWebRuntime.csproj
```

Open the local URL printed by the .NET CLI.

## JavaScript API

The app also exposes a small JS facade from `wwwroot/csharp.js`. The second argument supplies standard input to `Console.ReadLine()`, and the optional third argument is the source for `Helper.cs`:

```js
const result = await CSharp.run(`
Console.Write("Name: ");
var name = Console.ReadLine();
Console.WriteLine($"Hello, {name}!");
`, "Ada", `public static class Greeting { public static string Message => "Welcome"; }`);

console.log(result.success, result.output, result.message);
```

The Blazor WebAssembly app and its .NET runtime must be loaded on the page for this API to work.

## Current scope

- Real Roslyn compilation to an in-memory managed assembly.
- Execution of the emitted assembly inside .NET WebAssembly.
- Compiler diagnostics and captured console output.
- Pre-filled standard input for `Console.ReadLine()`.
- Two source files (`Program.cs` and `Helper.cs`) compiled into the same assembly.
- Common global usings (`System`, LINQ, collections, IO, tasks, and HTTP).
- A 100,000-character source limit to reduce accidental browser memory pressure.
- JavaScript API for HTML integrations.
- Mobile-friendly browser interface.

This first version supports two source files (`Program.cs` and `Helper.cs`), not a complete MSBuild/Visual Studio replacement. It runs user code in the browser tab; an infinite loop can make that tab unresponsive, so only run code you trust. Arbitrary NuGet restore, native libraries, desktop-only APIs, and multi-project solutions are not included yet. The initial app load downloads the .NET WebAssembly runtime and app assets; offline-first caching is not configured.

## Verification

GitHub Actions restores and publishes the WebAssembly app. A successful publish confirms the app builds, but browser runtime execution still needs a smoke test on a real browser/device.

## License

MIT
