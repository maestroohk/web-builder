let undoListener;

export const copy = text => navigator.clipboard.writeText(text);

/** Ctrl+Z / Ctrl+Y, unless the user is typing in a field that has its own undo. */
export function onUndoKeys(target, dotnet) {
    const listener = event => {
        if (!(event.ctrlKey || event.metaKey) || event.target.closest('input, textarea, [contenteditable]')) return;
        const key = event.key.toLowerCase();
        const action = key === 'y' || (key === 'z' && event.shiftKey) ? 'Redo' : key === 'z' ? 'Undo' : null;
        if (!action) return;
        event.preventDefault();
        dotnet.invokeMethodAsync(action);
    };
    target.addEventListener('keydown', listener);
    return listener;
}

export function listenForUndo(dotnet) {
    undoListener = onUndoKeys(document, dotnet);
}

export function stopListening() {
    document.removeEventListener('keydown', undoListener);
}
