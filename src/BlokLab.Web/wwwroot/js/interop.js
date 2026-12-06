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
