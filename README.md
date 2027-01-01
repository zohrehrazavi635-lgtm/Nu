# CSharp Web Runtime

A browser-hosted C# scripting environment built with **.NET 8 WebAssembly** and **Microsoft Roslyn**.

## Important: real C# compilation

This project uses `Microsoft.CodeAnalysis.CSharp.Scripting` (Roslyn) to parse, compile and execute C# script code inside the .NET WebAssembly runtime. It does **not** translate C# into JavaScript and does not fake the output.

## Run locally

Install the .NET 8 SDK, then:

```bash
dotnet workload install wasm-tools
dotnet restore CSharpWebRuntime/CSharpWebRuntime.csproj
dotnet run --project CSharpWebRuntime/CSharpWebRuntime.csproj
```

Open the local URL printed by the .NET CLI.

## Current scope

- Real Roslyn C# scripting compilation and execution.
- Console output capture.
- Mobile-friendly browser interface.
- Runs in the browser's .NET WebAssembly runtime after the app assets have loaded.

This is a **C# script runner**, not yet a full project/solution IDE. It does not promise support for arbitrary NuGet packages, native code, desktop-only APIs, or every C# project type. First load requires downloading the WebAssembly runtime and application assets; offline-first caching is not configured yet.

## Compatibility note

Dynamic assembly execution and the exact Roslyn scripting feature set must be verified in the target browser/runtime. The GitHub Actions workflow checks that the app restores and publishes; a successful publish alone does not prove every browser execution path works. Browser integration testing is still required.

## License

MIT
