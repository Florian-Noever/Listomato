// Avalonia takes text from key presses and from words the keyboard has composed. Phones insert text in other ways too, such
// as the space after a word, a word picked above the keyboard, or dictation.
export function forwardText(insertText, replaceText) {
    document.addEventListener('beforeinput', event => {
        const text = event.data ?? event.dataTransfer?.getData('text/plain');
        if (event.isComposing || !text)
            return;

        if (event.inputType === 'insertText')
            insertText(text);
        else if (event.inputType === 'insertReplacementText')
            replaceText(text, event.target.selectionStart, event.target.selectionEnd);
        else
            return;

        event.preventDefault();
    });
}

// Losing the focus ends the composition. Getting it back right away keeps the keyboard open.
export function finishWord() {
    const input = document.activeElement;
    input?.blur();
    input?.focus();
}
