// Small helpers the Blazor screens call through JS interop.
window.cram = {
  // Space flips a flashcard; stop it from also scrolling the page.
  noSpaceScroll(el) {
    el?.addEventListener('keydown', e => { if (e.key === ' ') e.preventDefault(); });
  },
  // In a code box, Tab inserts four spaces (Shift+Tab removes up to four) instead of leaving the box.
  tabIndent(el) {
    el?.addEventListener('keydown', e => {
      if (e.key !== 'Tab' || e.ctrlKey || e.altKey || e.metaKey || el.readOnly) return;
      e.preventDefault();
      const start = el.selectionStart, end = el.selectionEnd;
      if (!e.shiftKey) {
        el.setRangeText('    ', start, end, 'end');
      } else {
        const lineStart = el.value.lastIndexOf('\n', start - 1) + 1;
        const spaces = el.value.slice(lineStart, lineStart + 4).match(/^ */)[0].length;
        if (spaces === 0) return;
        el.setRangeText('', lineStart, lineStart + spaces, 'preserve');
      }
      el.dispatchEvent(new Event('input', { bubbles: true }));
    });
  },
};
