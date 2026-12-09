// Bundles Monaco for the app: monaco.js + monaco.css (+ fonts) and editor.worker.js,
// written to src/Cram.UI/wwwroot/lib/monaco. The output is committed, so building the app
// never needs Node. Run again after changing the Monaco version in package.json.
import { build } from 'esbuild';
import { cpSync, rmSync } from 'node:fs';

const out = '../../src/Cram.UI/wwwroot/lib/monaco';
rmSync(out, { recursive: true, force: true });
const common = { bundle: true, minify: true, legalComments: 'none', logLevel: 'info', target: 'es2022' };
await build({ ...common, entryPoints: { monaco: 'entry.js' }, outdir: out, format: 'iife', loader: { '.ttf': 'file' } });
await build({ ...common, entryPoints: { 'editor.worker': 'monaco-editor/editor/editor.worker.start' }, outdir: out, format: 'iife' });
cpSync('node_modules/monaco-editor/LICENSE', `${out}/LICENSE.txt`);
cpSync('node_modules/monaco-editor/ThirdPartyNotices.txt', `${out}/ThirdPartyNotices.txt`);
