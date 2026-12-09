// Small helpers the Blazor screens call through JS interop.
window.cram = {
  // The Monaco code editor (lib/monaco), one per code box. The editor object is kept on its element.
  editor: {
    create(el, dotnet, value, language, readOnly, label) {
      const ed = monaco.editor.create(el, {
        value, language, readOnly, ariaLabel: label,
        automaticLayout: true, minimap: { enabled: false }, scrollBeyondLastLine: false,
        fontFamily: getComputedStyle(document.documentElement).getPropertyValue('--mono').trim() || 'Consolas, monospace',
        fontSize: 14, lineHeight: 21, tabSize: 4, insertSpaces: true, detectIndentation: false,
        renderWhitespace: 'none', wordWrap: 'off', fixedOverflowWidgets: true, theme: 'vs',
        padding: { top: 8 },
      });
      ed.onDidChangeModelContent(() => { if (!el.cramQuiet) dotnet.invokeMethodAsync('Changed', ed.getValue()); });
      ed.addCommand(monaco.KeyMod.CtrlCmd | monaco.KeyCode.Enter, () => dotnet.invokeMethodAsync('CtrlEnter'));
      el.cramEditor = ed;
    },
    // Replace the code without reporting it back as the learner's typing.
    set(el, value) {
      const ed = el?.cramEditor;
      if (!ed || ed.getValue() === value) return;
      el.cramQuiet = true;
      try { ed.setValue(value); } finally { el.cramQuiet = false; }
    },
    readOnly(el, readOnly) { el?.cramEditor?.updateOptions({ readOnly }); },
    // Underline compile errors (red) and warnings (amber) from the line and column given to the line's end.
    markers(el, list) {
      const model = el?.cramEditor?.getModel();
      if (!model) return;
      monaco.editor.setModelMarkers(model, 'compiler', list
        .filter(m => m.line >= 1 && m.line <= model.getLineCount())
        .map(m => ({
          startLineNumber: m.line, startColumn: Math.max(1, m.column),
          endLineNumber: m.line, endColumn: model.getLineMaxColumn(m.line),
          message: m.message,
          severity: m.isError ? monaco.MarkerSeverity.Error : monaco.MarkerSeverity.Warning,
        })));
    },
    dispose(el) { el?.cramEditor?.dispose(); },
    // For the automated tests: the code in an editor, and setting it as if typed.
    value(selector) { return document.querySelector(selector)?.cramEditor?.getValue(); },
    type(selector, text) { document.querySelector(selector)?.cramEditor?.setValue(text); },
  },
  // Space flips a flashcard; stop it from also scrolling the page.
  noSpaceScroll(el) {
    el?.addEventListener('keydown', e => { if (e.key === ' ') e.preventDefault(); });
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
