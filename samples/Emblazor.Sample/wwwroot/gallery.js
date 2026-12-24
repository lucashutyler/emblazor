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

// ── Navigation: the sidebar shows the current page's link, and its drawer closes once a link is followed ──

const sidebar = () => document.getElementById("gallery-nav");

function revealCurrentLink() {
    const nav = sidebar();
    const link = nav?.querySelector("[aria-current=page]");
    if (!link || nav.getClientRects().length === 0) {
        return;
    }

    const view = nav.getBoundingClientRect();
    const box = link.getBoundingClientRect();
    if (box.top < view.top || box.bottom > Math.min(view.bottom, innerHeight)) {
        nav.scrollTop += box.top - view.top - nav.clientHeight / 3;
    }
}

document.addEventListener("click", event => {
    if (event.target.closest("#gallery-nav a") && sidebar().matches(":popover-open")) {
        sidebar().hidePopover();
    }
});

document.addEventListener("toggle", event => {
    if (event.target === sidebar()) {
        revealCurrentLink();
    }
}, true);

globalThis.Blazor?.addEventListener("enhancedload", revealCurrentLink);
revealCurrentLink();

// ── Switching the theme or color mode loads the page again, which should show the same demo in the same place ──

const placeKey = "gallery-place";
const demos = () => [...document.querySelectorAll(".demo-section, .sink-tile")];

document.addEventListener("click", event => {
    if (!event.target.closest(".gallery-switcher a") || scrollY === 0) {
        return;
    }

    const index = demos().findLastIndex(demo => demo.getBoundingClientRect().top < innerHeight / 2);
    const offset = index < 0 ? scrollY : demos()[index].getBoundingClientRect().top;
    sessionStorage.setItem(placeKey, JSON.stringify({ index, offset }));
});

const place = JSON.parse(sessionStorage.getItem(placeKey));
sessionStorage.removeItem(placeKey);
if (place) {
    const demo = demos()[place.index];
    scrollTo({ top: demo ? scrollY + demo.getBoundingClientRect().top - place.offset : place.offset, behavior: "instant" });
}
