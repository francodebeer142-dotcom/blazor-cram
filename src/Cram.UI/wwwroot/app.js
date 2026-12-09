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
  // Type it: the learner copy-types `text` into the <pre> `el`. A right key moves on; a wrong key
  // is counted and marks the character red until it is typed right. Spaces and tabs at the start
  // of a line are skipped for them. When the text is done, calls Typed(chars, mistakes, ms) on `dotnet`.
  typeIt(el, statsEl, text, dotnet) {
    if (!el) return;
    el.textContent = '';
    const spans = [...text].map(ch => {
      const s = document.createElement('span');
      s.textContent = ch;
      if (ch === '\n') s.className = 'nl';
      el.appendChild(s);
      return s;
    });
    let pos = 0, typed = 0, mistakes = 0, start = 0, done = false;
    const skipIndent = () => {
      while (pos < text.length && (pos === 0 || text[pos - 1] === '\n' || spans[pos - 1].classList.contains('auto'))
             && (text[pos] === ' ' || text[pos] === '\t')) {
        spans[pos].classList.add('auto');
        pos++;
      }
    };
    const show = () => {
      spans.forEach(s => s.classList.remove('cur'));
      if (pos < spans.length) {
        spans[pos].classList.add('cur');
        spans[pos].scrollIntoView({ block: 'nearest' });
      }
      if (statsEl && start) {
        const minutes = (performance.now() - start) / 60000;
        const wpm = minutes > 0 ? Math.round(typed / 5 / minutes) : 0;
        statsEl.textContent = `${typed} of ${text.length} characters · ${wpm} words a minute · ${mistakes} ${mistakes === 1 ? 'mistake' : 'mistakes'}`;
      }
    };
    skipIndent();
    show();
    el.addEventListener('keydown', e => {
      if (done || e.ctrlKey || e.altKey || e.metaKey) return;
      let ch;
      if (e.key === 'Enter') ch = '\n';
      else if (e.key === 'Tab') { e.preventDefault(); return; }
      else if (e.key.length === 1) ch = e.key;
      else return;
      e.preventDefault();
      if (!start) start = performance.now();
      if (ch === text[pos]) {
        spans[pos].classList.add('ok');
        pos++;
        typed++;
        skipIndent();
      } else {
        mistakes++;
        spans[pos].classList.add('err');
      }
      show();
      if (pos >= text.length) {
        done = true;
        dotnet.invokeMethodAsync('Typed', typed, mistakes, Math.round(performance.now() - start));
      }
    });
    el.focus();
  },
  // The text an element shows, as the learner sees it.
  text(id) {
    return document.getElementById(id)?.innerText ?? '';
  },
};
