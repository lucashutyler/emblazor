const resetDelay = 2000;

document.addEventListener("click", async event => {
    const button = event.target.closest("[data-copy-code]");
    if (!button) {
        return;
    }

    const code = button.parentElement.querySelector("code");
    try {
        await navigator.clipboard.writeText(code.textContent);
        button.textContent = "Copied";
    } catch {
        getSelection().selectAllChildren(code);
        button.textContent = "Press Ctrl+C";
    }

    setTimeout(() => button.textContent = "Copy", resetDelay);
});
