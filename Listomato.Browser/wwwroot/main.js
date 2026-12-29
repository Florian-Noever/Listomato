import { dotnet } from './_framework/dotnet.js'
import { forwardText } from './lm-keyboard.js'
import { followVisualViewport } from './lm-viewport.js'

followVisualViewport(document.getElementById('out'));

const dotnetRuntime = await dotnet
    .withDiagnosticTracing(false)
    .create();

const config = dotnetRuntime.getConfig();
const exports = await dotnetRuntime.getAssemblyExports(config.mainAssemblyName);
const address = location.origin + location.pathname;

document.addEventListener("visibilitychange", () => {
    if (document.visibilityState === "hidden")
        exports.Program.FlushStoredStateAsync().catch(error => console.error(error));
});

forwardText(exports.Program.InsertText, exports.Program.ReplaceText);

// Links to lists have them behind the "#", and other apps share text as a query. Both are taken off again, so that a reload
// does not offer the same list once more.
function receiveList() {
    const query = new URLSearchParams(location.search);
    const text = location.hash.length > 1 ? location.href : [query.get('text'), query.get('url')].filter(Boolean).join('\n');
    if (!text)
        return;

    exports.Program.Receive(text);
    history.replaceState(null, '', address);
}

receiveList();
window.addEventListener('hashchange', receiveList);

await dotnetRuntime.runMain(config.mainAssemblyName, [navigator.languages.join(','), address]);
navigator.serviceWorker?.register('./service-worker.js', { updateViaCache: 'none' });
