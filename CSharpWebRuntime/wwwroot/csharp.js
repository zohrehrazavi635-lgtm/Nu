// Public JavaScript facade for the real Roslyn/.NET WebAssembly runner.
// Load this file together with the Blazor WebAssembly app.
(function (global) {
  "use strict";

  const ready = new Promise((resolve) => {
    const check = () => {
      if (global.Blazor && global.DotNet) {
        clearInterval(timer);
        resolve();
      }
    };
    const timer = setInterval(check, 50);
    check();
  });

  global.CSharp = {
    async run(source, standardInput = "", helperSource = "") {
      if (typeof source !== "string") throw new TypeError("CSharp.run expects C# source text.");
      if (typeof standardInput !== "string") throw new TypeError("standardInput must be a string.");
      if (typeof helperSource !== "string") throw new TypeError("helperSource must be a string.");
      await ready;
      return global.DotNet.invokeMethodAsync("CSharpWebRuntime", "RunCSharp", source, standardInput, helperSource);
    }
  };
})(window);
