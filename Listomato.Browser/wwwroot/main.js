import { dotnet } from './_framework/dotnet.js'
import { forwardText } from './lm-keyboard.js'
import { followVisualViewport } from './lm-viewport.js'

followVisualViewport(document.getElementById('out'));

const dotnetRuntime = await dotnet
    .withDiagnosticTracing(false)
    .create();

const config = dotnetRuntime.getConfig();
const exports = await dotnetRuntime.getAssemblyExports(config.mainAssemblyName);

document.addEventListener("visibilitychange", () => {
    if (document.visibilityState === "hidden")
        exports.Program.FlushStoredStateAsync().catch(error => console.error(error));
});

forwardText(exports.Program.InsertText, exports.Program.ReplaceText);

await dotnetRuntime.runMain(config.mainAssemblyName, [navigator.language]);
