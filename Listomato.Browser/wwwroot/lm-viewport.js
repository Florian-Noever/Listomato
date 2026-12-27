// Browsers shrink only the visual viewport when the on-screen keyboard opens, so the app follows that one. Otherwise the
// keyboard would cover the text box at the bottom.
export function followVisualViewport(element) {
    const viewport = globalThis.visualViewport;
    const fit = () => {
        element.style.height = `${viewport.height}px`;
        element.style.transform = `translateY(${viewport.offsetTop}px)`;
    };

    viewport.addEventListener('resize', fit);
    viewport.addEventListener('scroll', fit);
    fit();
}
