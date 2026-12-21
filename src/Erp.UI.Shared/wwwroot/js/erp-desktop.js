import { startIdle } from "./erp-idle.js";
const bindings = new WeakMap();
const clamp = (v, lo, hi) => Math.max(lo, Math.min(v, hi));
const persianDigits = text => text.replace(/[0-9]/g, d => "۰۱۲۳۴۵۶۷۸۹"[Number(d)]);
const pickerSelector = '.mud-picker-calendar, .mud-picker-content, .mud-picker-container, .mud-datepicker, .mud-picker-header';
function localizePickerRegion(root) {
    if (!root || root.nodeType !== 1) return;
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, {
        acceptNode(node) {
            const parent = node.parentElement;
            if (!parent || parent.closest('script,style,textarea,option')) return NodeFilter.FILTER_REJECT;
            return /[0-9]/.test(node.nodeValue || '') ? NodeFilter.FILTER_ACCEPT : NodeFilter.FILTER_SKIP;
        }
    });
    const texts = [];
    let textNode;
    while ((textNode = walker.nextNode())) texts.push(textNode);
    for (const node of texts) node.nodeValue = persianDigits(node.nodeValue);
    for (const el of root.querySelectorAll('[aria-label],[title]')) {
        for (const attr of ['aria-label', 'title']) {
            let value = el.getAttribute(attr);
            if (!value) continue;
            value = value
                .replace(/^Previous month\b/i, 'ماه قبل')
                .replace(/^Next month\b/i, 'ماه بعد')
                .replace(/^Previous year\b/i, 'سال قبل')
                .replace(/^Next year\b/i, 'سال بعد')
                .replace(/^Open$/i, 'باز کردن تقویم');
            value = persianDigits(value);
            if (value !== el.getAttribute(attr)) el.setAttribute(attr, value);
        }
    }
}
function startPickerLocalization(signal) {
    const localizeForNode = node => {
        const el = node.nodeType === 1 ? node : node.parentElement;
        if (!el) return;
        const host = el.closest(pickerSelector) || el.closest('.mud-popover-open')?.querySelector(pickerSelector);
        if (host) localizePickerRegion(host);
        else if (el.matches?.('.mud-popover-open')) for (const region of el.querySelectorAll(pickerSelector)) localizePickerRegion(region);
    };
    for (const region of document.querySelectorAll(pickerSelector)) localizePickerRegion(region);
    const observer = new MutationObserver(mutations => {
        for (const mutation of mutations) {
            if (mutation.type === 'characterData') localizeForNode(mutation.target);
            else for (const node of mutation.addedNodes) localizeForNode(node);
        }
    });
    observer.observe(document.body, { childList: true, subtree: true, characterData: true });
    signal?.addEventListener('abort', () => observer.disconnect(), { once: true });
}
export function init(element, dotnet, options = {}) {
    dispose(element);
    const abort = new AbortController();
    const signal = abort.signal;
    bindings.set(element, { abort, dotnet });
    const viewport = () => {
        const workspace = element.closest('.erp-shell').querySelector('.erp-workspace');
        return { width: workspace.clientWidth, height: workspace.clientHeight };
    };
    if (options.shell) {
        const stopIdle = startIdle(options.idleTimeoutMinutes, () => dotnet.invokeMethodAsync("Activity").catch(() => {}));
        signal.addEventListener("abort", stopIdle, { once: true });
        startPickerLocalization(signal);
        const report = () => { const v = viewport(); dotnet.invokeMethodAsync('Viewport', v.width, v.height).catch(() => {}); };
        document.addEventListener('keydown', e => {
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); dotnet.invokeMethodAsync('Shortcut', 'palette').catch(() => {}); }
            else if (e.key === 'F1') { e.preventDefault(); dotnet.invokeMethodAsync('Shortcut', 'help').catch(() => {}); }
            else if (e.key === 'Escape') {
                const target = e.target instanceof Element ? e.target : document.activeElement;
                const popover = document.querySelector('.mud-popover-open, .mud-dialog-container .mud-dialog') ||
                    [...document.querySelectorAll('.mud-overlay')].some(overlay =>
                        !overlay.hidden && getComputedStyle(overlay).visibility !== 'hidden' &&
                        getComputedStyle(overlay).display !== 'none' && overlay.getClientRects().length > 0);
                const editable = target?.closest('input,textarea,select,[contenteditable]:not([contenteditable="false"])');
                const overlay = element.querySelector('.erp-palette, .erp-launcher:not([hidden])');
                // Dismiss shell overlays without ever falling through to window close.
                if (popover) return;
                if (overlay) {
                    if (!editable) e.preventDefault();
                    dotnet.invokeMethodAsync('Shortcut', 'dismiss').catch(() => {});
                } else if (!popover && !editable && target?.matches('.erp-window, .window-titlebar, .window-titlebar *')) {
                    e.preventDefault();
                    dotnet.invokeMethodAsync('Shortcut', 'escape').catch(() => {});
                }
            }
        }, { signal });
        document.addEventListener('pointerdown', e => {
            const launcher = element.querySelector('.erp-launcher:not([hidden])');
            if (launcher && !e.target.closest('.erp-launcher, .launcher-toggle')) dotnet.invokeMethodAsync('Shortcut', 'dismiss').catch(() => {});
        }, { signal });
        window.addEventListener('resize', report, { signal }); report();
        return;
    }
    let drag = null, pending = null, restoring = false, capture = element;
    element.addEventListener('pointerdown', async e => {
        if (e.button !== 0 || e.target.closest('button,input,textarea,select,[contenteditable]')) return;
        if (e.target.closest('[data-drag]')) element.focus({ preventScroll: true });
        const handle = e.target.closest('[data-resize]');
        if (!handle && !e.target.closest('[data-drag]')) return;
        capture = handle ? element : element.querySelector('[data-drag]');
        if (element.dataset.mode !== 'Normal') {
            if (handle) return;
            capture.setPointerCapture(e.pointerId); if (handle) e.preventDefault();
            pending = { id: e.pointerId, x: e.clientX, y: e.clientY };
            return;
        }
        const rect = element.getBoundingClientRect();
        const parent = element.parentElement.getBoundingClientRect();
        drag = { id: e.pointerId, px: e.clientX, py: e.clientY, x: rect.x - parent.x, y: rect.y - parent.y, w: rect.width, h: rect.height, direction: handle?.dataset.resize || '', final: null };
        capture.setPointerCapture(e.pointerId); if (handle) e.preventDefault();
    }, { signal });
    element.addEventListener('pointermove', async e => {
        if (pending && !restoring && Math.hypot(e.clientX - pending.x, e.clientY - pending.y) > 3) {
            restoring = true;
            const point = pending, parent = element.parentElement.getBoundingClientRect();
            const g = await dotnet.invokeMethodAsync('RestoreForDrag', e.clientX - parent.x, e.clientY - parent.y);
            restoring = false;
            if (!pending || !capture.hasPointerCapture(point.id)) return;
            pending = null;
            drag = { id: point.id, px: e.clientX, py: e.clientY, x: g.x, y: g.y, w: g.width, h: g.height, direction: '', final: null };
        }
        if (!drag || drag.id !== e.pointerId) return;
        const v = viewport(), d = drag, dx = e.clientX - d.px, dy = e.clientY - d.py;
        const minW = Math.min(options.minWidth, v.width), minH = Math.min(options.minHeight, v.height);
        let x = d.x, y = d.y, w = d.w, h = d.h;
        if (!d.direction) { x = clamp(x + dx, 0, v.width - w); y = clamp(y + dy, 0, v.height - h); }
        else {
            if (d.direction.includes('e')) w = clamp(d.w + dx, minW, v.width - x);
            if (d.direction.includes('s')) h = clamp(d.h + dy, minH, v.height - y);
            if (d.direction.includes('w')) { x = clamp(d.x + dx, 0, d.x + d.w - minW); w = d.x + d.w - x; }
            if (d.direction.includes('n')) { y = clamp(d.y + dy, 0, d.y + d.h - minH); h = d.y + d.h - y; }
        }
        d.final = { x, y, w, h };
        element.style.transform = `translate(${x}px,${y}px)`;
        element.style.width = `${w}px`; element.style.height = `${h}px`;
    }, { signal });
    const finish = e => {
        pending = null;
        if (!drag || drag.id !== e.pointerId) return;
        const d = drag, f = d.final || { x: d.x, y: d.y, w: d.w, h: d.h }, v = viewport();
        let snap = 'Normal';
        if (e.type !== 'pointercancel' && !d.direction && d.final) {
            // Names are logical directions; RTL maps logical left to physical right.
            if (e.clientY <= 12) snap = 'Maximized';
            else if (e.clientX <= 12) snap = 'SnappedRight';
            else if (e.clientX >= v.width - 12) snap = 'SnappedLeft';
        }
        drag = null;
        if (capture.hasPointerCapture(e.pointerId)) capture.releasePointerCapture(e.pointerId);
        dotnet.invokeMethodAsync('CommitGeometry', f.x, f.y, f.w, f.h, snap, v.width, v.height).catch(() => {});
    };
    element.addEventListener('pointerup', finish, { signal });
    element.addEventListener('pointercancel', finish, { signal });
}
export function maximize(element) {
    const binding = bindings.get(element), parent = element.parentElement;
    return binding?.dotnet.invokeMethodAsync('CommitGeometry', 0, 0, parent.clientWidth, parent.clientHeight, 'Maximized', parent.clientWidth, parent.clientHeight);
}
export function dispose(element) { bindings.get(element)?.abort.abort(); bindings.delete(element); }
export function downloadFile(name, mime, base64) {
    const raw = atob(base64), bytes = new Uint8Array(raw.length);
    for (let i = 0; i < raw.length; i++) bytes[i] = raw.charCodeAt(i);
    const url = URL.createObjectURL(new Blob([bytes], { type: mime }));
    const link = document.createElement('a');
    link.href = url; link.download = name; link.rel = 'noopener';
    document.body.appendChild(link); link.click(); link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 5000);
}
export function printElement(element) {
    if (!element) return;
    const root = element.closest('.erp-grid-shell, .erp-window-content') || element;
    const cleanup = () => {
        root.classList.remove('erp-print-target');
        document.body.classList.remove('erp-printing');
        window.removeEventListener('afterprint', cleanup);
    };
    document.body.classList.add('erp-printing');
    root.classList.add('erp-print-target');
    window.addEventListener('afterprint', cleanup);
    setTimeout(() => {
        try { window.print(); } finally { setTimeout(cleanup, 1500); }
    }, 40);
}
export function focusSearchIn(rootEl) {
    const scope = (rootEl && rootEl.closest && rootEl.closest('.erp-window-content')) || document;
    const target = scope.querySelector('[data-search-input]') || scope.querySelector('input');
    if (!target) return false;
    target.focus();
    if (target.select) target.select();
    return true;
}
export function gridNav(gridEl, key) {
    if (!gridEl) return false;
    const cells = [...gridEl.querySelectorAll('td, th')].filter(c => c.getBoundingClientRect().width > 0);
    if (!cells.length) return false;
    let current = document.activeElement && document.activeElement.closest ? document.activeElement.closest('td, th') : null;
    if (current && !gridEl.contains(current)) current = null;
    if (!current) { current = cells[0]; current.tabIndex = -1; current.focus(); return true; }
    const row = current.parentElement;
    const colIndex = [...row.children].indexOf(current);
    // Walk rows across thead + tbody; per-section children never cross from header into data rows.
    const table = current.closest('table');
    const rows = table ? [...table.querySelectorAll('thead > tr, tbody > tr')] : [...row.parentElement.children];
    const rowIndex = rows.indexOf(row);
    let next = null;
    if (key === 'ArrowLeft') next = current.previousElementSibling;
    else if (key === 'ArrowRight') next = current.nextElementSibling;
    else if (key === 'ArrowDown' || key === 'ArrowUp') {
        const target = rows[rowIndex + (key === 'ArrowDown' ? 1 : -1)];
        if (target && target.children.length > 0) next = target.children[Math.min(colIndex, target.children.length - 1)];
    }
    if (!next) return false;
    next.tabIndex = -1;
    next.focus();
    return true;
}
export function activeRowIndex(gridEl) {
    if (!gridEl) return -1;
    const active = document.activeElement;
    const tr = active && active.closest ? active.closest('tbody tr') : null;
    if (!tr) return -1;
    return [...tr.parentElement.children].indexOf(tr);
}
export function focusCustomer(rootEl) {
    const scope = rootEl || document;
    const el = scope.querySelector('[data-sales-customer] input');
    if (!el) return false;
    el.focus();
    if (el.select) el.select();
    return true;
}
export function focusQuantityIndex(rootEl, index) {
    const scope = rootEl || document;
    const inputs = [...scope.querySelectorAll('[data-quantity]')];
    const el = inputs[index];
    if (!el) return false;
    el.focus();
    if (el.select) el.select();
    return true;
}
export function bindShortcuts(element, dotnetRef) {
    if (!element) return;
    const onKey = (e) => {
        const ctrl = e.ctrlKey || e.metaKey;
        if (ctrl && (e.key === 's' || e.key === 'S')) {
            e.preventDefault();
            dotnetRef.invokeMethodAsync('OnShortcut', 'save').catch(() => {});
            return;
        }
        if (ctrl && (e.key === 'f' || e.key === 'F')) {
            e.preventDefault();
            focusSearchIn(element);
            return;
        }
        if (e.key === 'F2') {
            e.preventDefault();
            const active = document.activeElement;
            const tr = active && active.closest ? active.closest('tbody tr') : null;
            const idx = tr && tr.parentElement ? [...tr.parentElement.children].indexOf(tr) : -1;
            dotnetRef.invokeMethodAsync('OnShortcut', 'f2:' + idx).catch(() => {});
            return;
        }
        if (e.target && e.target.matches && e.target.matches('[data-quantity]') && e.key === 'Enter') {
            e.preventDefault();
            const inputs = [...element.querySelectorAll('[data-quantity]')];
            const idx = inputs.indexOf(e.target);
            dotnetRef.invokeMethodAsync('OnShortcut', 'quantity-enter:' + idx).catch(() => {});
        }
    };
    element.addEventListener('keydown', onKey);
}
export function contextRow(element, dotnetRef) {
    if (!element) return;
    element.addEventListener('contextmenu', (e) => {
        const tr = e.target && e.target.closest ? e.target.closest('tbody tr') : null;
        if (!tr || !tr.parentElement) return;
        e.preventDefault();
        const idx = [...tr.parentElement.children].indexOf(tr);
        // A transformed ancestor (ErpWindow uses translate) becomes the containing block for
        // position:fixed, so report coordinates relative to the nearest window.
        const win = element.closest('.erp-window');
        const r = win ? win.getBoundingClientRect() : null;
        const x = r ? e.clientX - r.left : e.clientX;
        const y = r ? e.clientY - r.top : e.clientY;
        dotnetRef.invokeMethodAsync('OnContextRow', idx, Math.round(x), Math.round(y)).catch(() => {});
    });
}

// ERP-074: anchor the header column-filter popup under the clicked filter button.
// The popup uses position:fixed, which resolves against the transformed .erp-window,
// so coordinates are reported relative to that window (same rule as contextRow).
export function filterAnchor(element, field) {
    if (!element) return null;
    const btn = element.querySelector('[data-col-filter="' + field + '"]');
    if (!btn) return null;
    const b = btn.getBoundingClientRect();
    const win = element.closest('.erp-window');
    const wr = win ? win.getBoundingClientRect() : { left: 0, top: 0, width: window.innerWidth, height: window.innerHeight };
    const borderLeft = win ? win.clientLeft : 0;
    const borderTop = win ? win.clientTop : 0;
    const width = 300;
    let left = b.left - wr.left - borderLeft - width + 48;
    if (left < 8) left = 8;
    if (left + width > wr.width - 8) left = Math.max(8, wr.width - width - 8);
    const btnBottom = b.bottom - wr.top - borderTop;
    const btnTop = b.top - wr.top - borderTop;
    const spaceBelow = Math.max(0, wr.height - btnBottom - 10);
    const spaceAbove = Math.max(0, btnTop - 10);
    let top, maxHeight;
    if (spaceBelow >= 180 || spaceBelow >= spaceAbove) {
        top = btnBottom + 6;
        maxHeight = Math.min(420, Math.max(140, spaceBelow));
    } else {
        maxHeight = Math.min(420, Math.max(140, spaceAbove));
        top = Math.max(8, btnTop - maxHeight - 6);
    }
    return { left: Math.round(left), top: Math.round(top), maxHeight: Math.round(maxHeight) };
}

// ERP-074: anchor the compact row actions menu to its toggle button inside the transformed window.
export function rowMenuAnchor(button) {
    if (!button) return null;
    const r = button.getBoundingClientRect();
    const win = button.closest('.erp-window');
    const wr = win ? win.getBoundingClientRect() : { left: 0, top: 0, width: window.innerWidth, height: window.innerHeight };
    const borderLeft = win ? win.clientLeft : 0;
    const borderTop = win ? win.clientTop : 0;
    const width = 176, height = 220;
    let left = r.right - wr.left - borderLeft - width;
    if (left < 8) left = 8;
    if (left + width > wr.width - 8) left = Math.max(8, wr.width - width - 8);
    let top = r.bottom - wr.top - borderTop + 4;
    if (top + height > wr.height - 8) {
        const above = r.top - wr.top - borderTop - height - 4;
        top = above > 8 ? above : Math.max(8, wr.height - height - 8);
    }
    return { left: Math.round(left), top: Math.round(top) };
}
