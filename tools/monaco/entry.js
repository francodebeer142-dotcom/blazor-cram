// The editor, its standard features, and the two languages the app edits: Razor and C#.
import * as monaco from 'monaco-editor/editor';
import 'monaco-editor/features/register.all';
import 'monaco-editor/languages/definitions/csharp/register';
import 'monaco-editor/languages/definitions/razor/register';

// The editor's own worker (word highlighting, links) is editor.worker.js, beside this file.
const here = document.currentScript.src.replace(/[^/]*$/, '');
self.MonacoEnvironment = { getWorker: () => new Worker(here + 'editor.worker.js') };

window.monaco = monaco;
