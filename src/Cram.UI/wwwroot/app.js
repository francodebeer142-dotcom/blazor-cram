// Small helpers the Blazor screens call through JS interop.
window.cram = {
  // Space flips a flashcard; stop it from also scrolling the page.
  noSpaceScroll(el) {
    el?.addEventListener('keydown', e => { if (e.key === ' ') e.preventDefault(); });
  },
};
