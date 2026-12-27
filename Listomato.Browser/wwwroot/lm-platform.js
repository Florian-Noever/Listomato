export function canSend() {
    return typeof navigator.share === 'function';
}

export async function send(title, url) {
    try {
        await navigator.share({ title, url });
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
