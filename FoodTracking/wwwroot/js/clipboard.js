window.clipboardInterop = {
  copy: async (text) => {
    try { await navigator.clipboard.writeText(text); return true; }
    catch { return false; }
  }
};

window.foodTrackingUI = {
  scrollPillIntoView: (strip) => {
    if (!strip) return;
    const active = strip.querySelector('.pill.active');
    if (!active) return;
    const target = active.offsetLeft - (strip.clientWidth / 2) + (active.clientWidth / 2);
    strip.scrollTo({ left: target, behavior: 'auto' });
  }
};
