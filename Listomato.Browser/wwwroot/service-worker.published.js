// Keeps the whole app in the browser, so that it starts without a network, too. A new version is loaded in the background and
// takes over once the app was closed, as a running app must not get files of two versions.
self.importScripts('./service-worker-assets.js');

const cachePrefix = 'listomato-';
const cacheName = cachePrefix + self.assetsManifest.version;
const startPage = 'index.html';
// lm-platform.js keeps those fonts that are in use.
const isNotNeeded = asset => /\.(map|pdb)$/.test(asset.url) || asset.url.startsWith('service-worker') || asset.url.startsWith('fonts/');

self.addEventListener('install', event => event.waitUntil(save()));
self.addEventListener('activate', event => event.waitUntil(deleteOldVersions()));
self.addEventListener('fetch', event => {
    if (event.request.method === 'GET' && new URL(event.request.url).origin === self.location.origin)
        event.respondWith(answer(event.request));
});

async function save() {
    const cache = await caches.open(cacheName);
    await cache.addAll(self.assetsManifest.assets
        .filter(asset => !isNotNeeded(asset))
        .map(asset => new Request(asset.url, { integrity: asset.hash, cache: 'no-cache' })));
}

async function deleteOldVersions() {
    const names = await caches.keys();
    await Promise.all(names.filter(name => name.startsWith(cachePrefix) && name !== cacheName).map(name => caches.delete(name)));
}

async function answer(request) {
    const cache = await caches.open(cacheName);
    return await cache.match(request.mode === 'navigate' ? startPage : request) ?? fetch(request);
}
