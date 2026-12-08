let shortcutHandler;

export function getElementSize(element) {
    const bounds = element.getBoundingClientRect();
    return { width: bounds.width, height: bounds.height };
}

export function capturePointer(element, pointerId) {
    if (!element.hasPointerCapture(pointerId)) {
        element.setPointerCapture(pointerId);
    }
}

export function releasePointer(element, pointerId) {
    if (element.hasPointerCapture(pointerId)) {
        element.releasePointerCapture(pointerId);
    }
}

export async function copyText(text) {
    if (!navigator.clipboard?.writeText) {
        throw new Error("Schowek jest niedostępny w tej przeglądarce.");
    }

    await navigator.clipboard.writeText(text);
}

export async function readText() {
    if (!navigator.clipboard?.readText) {
        throw new Error("Schowek jest niedostępny w tej przeglądarce.");
    }

    return await navigator.clipboard.readText();
}

export function downloadText(fileName, text, contentType) {
    downloadBlob(fileName, new Blob([text], { type: contentType }));
}

export function downloadBytes(fileName, bytes, contentType) {
    downloadBlob(fileName, new Blob([bytes], { type: contentType }));
}

export function getStorageItem(key) {
    return localStorage.getItem(key);
}

export function setStorageItem(key, value) {
    localStorage.setItem(key, value);
}

export function removeStorageItem(key) {
    localStorage.removeItem(key);
}

export function registerShortcuts(dotNetReference, actions) {
    unregisterShortcuts();
    shortcutHandler = event => {
        const target = event.target;
        const isTextInput = target instanceof HTMLElement
            && (target.isContentEditable || target.matches("input, textarea, select"));
        if (isTextInput) {
            return;
        }

        const modifierPressed = event.ctrlKey || event.metaKey;
        const actionMatches = actions.some(action =>
            action.key.toLowerCase() === event.key.toLowerCase()
            && action.requiresControlOrMeta === modifierPressed
            && action.requiresShift === event.shiftKey);
        if (!actionMatches) {
            return;
        }

        event.preventDefault();
        void dotNetReference.invokeMethodAsync(
            "OnKeyDown",
            event.key,
            event.ctrlKey,
            event.metaKey,
            event.shiftKey,
            false);
    };

    window.addEventListener("keydown", shortcutHandler);
}

export function unregisterShortcuts() {
    if (shortcutHandler) {
        window.removeEventListener("keydown", shortcutHandler);
        shortcutHandler = undefined;
    }
}

function downloadBlob(fileName, blob) {
    const url = URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    link.hidden = true;
    document.body.append(link);
    link.click();
    link.remove();
    window.setTimeout(() => URL.revokeObjectURL(url), 0);
}

export function startFrameCounter(element, format) {
    let frames = 0;
    let last = performance.now();
    const tick = now => {
        frames++;
        if (now - last >= 1000) {
            element.textContent = format.replace("{0}", String(Math.round(frames * 1000 / (now - last))));
            frames = 0;
            last = now;
        }

        if (element.isConnected) {
            requestAnimationFrame(tick);
        }
    };
    requestAnimationFrame(tick);
}
