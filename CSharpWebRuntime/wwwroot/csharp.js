// Public JavaScript facade for the real Roslyn/.NET WebAssembly runner.
// Load this file together with the Blazor WebAssembly app.
(function (global) {
  "use strict";
  const ready = new Promise((resolve) => {
    if (global.Blazor && global.Blazor.runtime) resolve();
    else document.addEventListener("DOMContentLoaded", () => {
      const timer = setInterval(() => {
        if (global.Blazor && global.DotNet) { clearInterval(timer); resolve(); }
      }, 50);
    }, { once: true });
  });

  global.CSharp = {
    async run(source) {
      if (typeof source !== "string") throw new TypeError("CSharp.run expects C# source text.");
      await ready;
      if (!global.DotNet) throw new Error(".NET WebAssembly has not started. Load blazor.webassembly.js first.");
      return global.DotNet.invokeMethodAsync("CSharpWebRuntime", "RunCSharp", source);
    }
  };
})(window);
