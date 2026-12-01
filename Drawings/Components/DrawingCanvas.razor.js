// Input plumbing for DrawingCanvas: pointer, wheel and size events are passed on to .NET in canvas pixels, and the viewBox
// .NET works out is applied. Which input pans, zooms or goes to a tool, and how far, is decided in .NET
// (CanvasNavigation, Viewport); here is only what must happen in the browser: preventing the browser's own scrolling and
// zooming, keeping a dragged pointer, and sending moves at most once per frame and pointer. Only asynchronous interop is
// used, so this works under Blazor Server too.

const middleButton = 1;
const space = 16;

export function attach(host, svg, dotnet) {
    const state = { spaceDown: false, pending: new Map(), frame: 0, width: host.clientWidth, height: host.clientHeight };

    const local = e => {
        const r = svg.getBoundingClientRect();
        return { x: e.clientX - r.left, y: e.clientY - r.top };
    };
    const modifiers = e => (e.shiftKey ? 1 : 0) | (e.ctrlKey ? 2 : 0) | (e.altKey ? 4 : 0) | (e.metaKey ? 8 : 0) | (state.spaceDown ? space : 0);

    function send(kind, e) {
        const p = local(e);
        dotnet.invokeMethodAsync('Input', kind, p.x, p.y, e.button ?? -1, e.buttons ?? 0, modifiers(e), e.pointerType ?? 'mouse', e.pointerId ?? 0).catch(() => { });
    }

    function flush() {
        state.frame = 0;
        for (const e of state.pending.values()) send('move', e);
        state.pending.clear();
    }

    function onPointerDown(e) {
        svg.focus({ preventScroll: true });
        svg.setPointerCapture(e.pointerId);
        // The middle button would otherwise start the browser's own scrolling.
        if (e.button === middleButton || state.spaceDown) e.preventDefault();
        send('down', e);
    }

    function onPointerMove(e) {
        state.pending.set(e.pointerId, e);
        if (!state.frame) state.frame = requestAnimationFrame(flush);
    }

    function onPointerUp(e) {
        const pending = state.pending.get(e.pointerId);
        if (pending) {
            state.pending.delete(e.pointerId);
            send('move', pending);
        }
        if (svg.hasPointerCapture(e.pointerId)) svg.releasePointerCapture(e.pointerId);
        send('up', e);
    }

    // Cancelled at once, so the page neither scrolls nor zooms; what the turn does is decided in .NET.
    function onWheel(e) {
        e.preventDefault();
        const p = local(e);
        dotnet.invokeMethodAsync('Wheel', p.x, p.y, e.deltaY, e.deltaMode).catch(() => { });
    }

    // Space, held to pan, would otherwise scroll the page. Changes of the modifier keys and Space are passed on, so .NET
    // can show what a drag will do.
    function onKey(e) {
        if (e.code === 'Space') {
            state.spaceDown = e.type === 'keydown';
            if (state.spaceDown) e.preventDefault();
        } else if (!['Control', 'Meta', 'Shift', 'Alt'].includes(e.key)) {
            return;
        }
        if (e.repeat) return;
        dotnet.invokeMethodAsync('Keys', modifiers(e)).catch(() => { });
    }

    const preventMenu = e => e.preventDefault();

    const resize = new ResizeObserver(() => {
        const width = host.clientWidth, height = host.clientHeight;
        if (width === 0 || height === 0 || (width === state.width && height === state.height)) return;
        state.width = width;
        state.height = height;
        dotnet.invokeMethodAsync('Resized', width, height).catch(() => { });
    });

    svg.addEventListener('pointerdown', onPointerDown);
    svg.addEventListener('pointermove', onPointerMove);
    svg.addEventListener('pointerup', onPointerUp);
    svg.addEventListener('pointercancel', onPointerUp);
    svg.addEventListener('wheel', onWheel, { passive: false });
    svg.addEventListener('keydown', onKey);
    svg.addEventListener('keyup', onKey);
    svg.addEventListener('contextmenu', preventMenu);
    resize.observe(host);
    if (state.width > 0 && state.height > 0) dotnet.invokeMethodAsync('Resized', state.width, state.height).catch(() => { });

    return {
        setViewBox(viewBox) {
            svg.setAttribute('viewBox', viewBox);
        },
        // The cursor .NET chose, e.g. a hand when a drag pans; null for the editor's own.
        setCursor(cursor) {
            if (cursor) svg.style.cursor = cursor;
            else svg.style.removeProperty('cursor');
        },
        detach() {
            resize.disconnect();
            if (state.frame) cancelAnimationFrame(state.frame);
            svg.removeEventListener('pointerdown', onPointerDown);
            svg.removeEventListener('pointermove', onPointerMove);
            svg.removeEventListener('pointerup', onPointerUp);
            svg.removeEventListener('pointercancel', onPointerUp);
            svg.removeEventListener('wheel', onWheel);
            svg.removeEventListener('keydown', onKey);
            svg.removeEventListener('keyup', onKey);
            svg.removeEventListener('contextmenu', preventMenu);
        },
    };
}

// Keeps the pointer's events on the element until it is released, e.g. while a scrollbar's thumb is dragged; what a drag
// does is decided in .NET (DrawingCanvas, ScrollbarLayout).
export function capturePointer(element, pointerId) {
    try {
        element.setPointerCapture(pointerId);
    } catch {
        // The pointer may already be up.
    }
}
