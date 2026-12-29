export function canSend() {
    return typeof navigator.share === 'function';
}

export function send(title, url) {
    return share({ title, url });
}

const pictureType = 'image/png';

export function canSendPictures() {
    return navigator.canShare?.({ files: [new File([], 'picture.png', { type: pictureType })] }) ?? false;
}

export async function deliverPicture(name, content) {
    const picture = new File([content], name, { type: pictureType });
    if (canSendPictures())
        await share({ files: [picture] });
    else
        save(picture);
}

function save(file) {
    const link = document.createElement('a');
    link.href = URL.createObjectURL(file);
    link.download = file.name;
    link.click();
    setTimeout(() => URL.revokeObjectURL(link.href), 60_000);
}

async function share(content) {
    try {
        await navigator.share(content);
    } catch (error) {
        if (error.name !== 'AbortError')
            throw error;
    }
}

let wantsScreenOn = false;
let lock = null;

export function canKeepScreenOn() {
    return 'wakeLock' in navigator;
}

export function keepScreenOn(isOn) {
    wantsScreenOn = isOn;
    updateLock();
}

// The browser gives the lock back whenever the page is hidden, so it is asked for again each time the page is shown.
document.addEventListener('visibilitychange', updateLock);

async function updateLock() {
    if (!canKeepScreenOn() || document.visibilityState !== 'visible')
        return;

    if (!wantsScreenOn) {
        await lock?.release();
        lock = null;
    } else if (!lock || lock.released) {
        // Browsers refuse it while the battery is low; the screen then turns off as usual.
        lock = await navigator.wakeLock.request('screen').catch(() => null);
    }
}

// Has to change together with the files in the folder "fonts", as browsers keep them for good.
const fontCacheName = 'lm-fonts-1';

export async function loadFont(file) {
    const url = `./fonts/${file}`;
    const cache = await self.caches?.open(fontCacheName);
    const kept = await cache?.match(url);
    const response = kept ?? await fetch(url);
    if (!response.ok)
        throw new Error(`The font '${file}' is not available: ${response.status}`);

    if (!kept)
        await cache?.put(url, response.clone());
    return { content: new Uint8Array(await response.arrayBuffer()) };
}
