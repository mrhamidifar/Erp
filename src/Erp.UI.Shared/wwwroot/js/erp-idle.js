export function startIdle(minutes, touch) {
    if (!(minutes > 0)) return () => {};
    const abort = new AbortController();
    let last = Date.now(), reported = 0;
    const activity = event => {
        if (!event.isTrusted) return;
        last = Date.now();
        if (last - reported >= 10000) { reported = last; touch(); }
    };
    for (const event of ['pointerdown', 'keydown', 'pointermove', 'wheel', 'touchstart'])
        document.addEventListener(event, activity, {signal: abort.signal, passive: true});
    const timer = window.setInterval(() => {
        if (Date.now() - last >= minutes * 60000) window.location.assign('/logout?expired=1');
    }, 1000);
    return () => { abort.abort(); window.clearInterval(timer); };
}
