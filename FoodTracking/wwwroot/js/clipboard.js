window.clipboardInterop = {
  copy: async (text) => {
    // Try the modern API first
    if (navigator.clipboard && window.isSecureContext) {
      try {
        await navigator.clipboard.writeText(text);
        return true;
      } catch (_) { /* fall through to fallback */ }
    }
    // Fallback: textarea + execCommand. Works on HTTP, in iframes, and when
    // the page does not have user-activation focus.
    try {
      const ta = document.createElement('textarea');
      ta.value = text;
      ta.setAttribute('readonly', '');
      ta.style.position = 'fixed';
      ta.style.top = '0';
      ta.style.left = '0';
      ta.style.width = '1px';
      ta.style.height = '1px';
      ta.style.padding = '0';
      ta.style.border = 'none';
      ta.style.opacity = '0';
      document.body.appendChild(ta);
      ta.focus();
      ta.select();
      ta.setSelectionRange(0, text.length);
      const ok = document.execCommand('copy');
      document.body.removeChild(ta);
      return ok === true;
    } catch (_) {
      return false;
    }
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
