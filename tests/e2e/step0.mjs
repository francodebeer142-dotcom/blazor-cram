// Drives the real Windows app. The app's WebView2 is started with a debugging port
// (BLAZORCRAM_TEST_PORT=9222, read in MainWindow.xaml.cs) and Playwright
// attaches to it: it types a component, presses Run, clicks the result and checks it.
import { chromium } from 'playwright-core';
import assert from 'node:assert/strict';
import { mkdirSync } from 'node:fs';

const shots = process.argv[2] ?? 'screenshots';
mkdirSync(shots, { recursive: true });

async function attach() {
  const until = Date.now() + 90_000;
  for (;;) {
    try { return await chromium.connectOverCDP('http://127.0.0.1:9222'); }
    catch (e) { if (Date.now() > until) throw e; await new Promise(r => setTimeout(r, 1000)); }
  }
}

const browser = await attach();
const context = browser.contexts()[0];
// BlazorWebView serves the app from https://0.0.0.0/ or https://0.0.0.1/ depending on the version.
const isApp = p => /^https:\/\/0\.0\.0\.\d\//.test(p.url());
let page = context.pages().find(isApp);
for (let i = 0; !page && i < 60; i++) {
  await new Promise(r => setTimeout(r, 1000));
  page = context.pages().find(isApp);
}
assert.ok(page, 'the app page did not open');
await page.waitForSelector('#run', { timeout: 60_000 });
console.log('app is up:', page.url());

// 1. A component typed by the learner compiles, renders and responds to clicks.
const counter = [
  '<h3>Count: @count</h3>',
  '<button @onclick="Add">Add @Step</button>',
  '@code {',
  '    int count;',
  '    int Step => 2;',
  '    void Add() => count += Step;',
  '}',
].join('\n');
await page.fill('#file', 'Counter.razor');
await page.fill('#editor', counter);
await page.click('#run');
await page.waitForSelector('.preview h3', { timeout: 60_000 });
console.log('status:', await page.textContent('#status'));
// The app redraws a moment after each click, so wait for the text rather than read it at once.
const heading = text => page.waitForFunction(t => document.querySelector('.preview h3')?.textContent.trim() === t, text, { timeout: 10_000 });
for (let i = 1; i <= 3; i++) { await page.click('.preview button'); await heading(`Count: ${i * 2}`); }
await page.screenshot({ path: `${shots}/1-counter-running.png` });

// 2. A typing mistake is shown with its file, line and error code, and nothing runs.
const broken = counter.replace('count += Step', 'cuont += Step');
await page.fill('#editor', broken);
await page.click('#run');
await page.waitForSelector('.errors li.err', { timeout: 60_000 });
const error = await page.textContent('.errors li.err');
console.log('error shown:', error.trim());
assert.match(error, /Counter\.razor line 6/);
assert.match(error, /CS0103/);
await page.screenshot({ path: `${shots}/2-compile-error.png` });

// 3. Fixing it and running again replaces the old component with the new one.
await page.fill('#editor', counter.replace('Add @Step', 'Plus @Step'));
await page.click('#run');
await page.waitForFunction(() => document.querySelector('.preview button')?.textContent.includes('Plus'));
await heading('Count: 0');
await page.screenshot({ path: `${shots}/3-rerun.png` });

console.log('step 0 end-to-end: passed');
await browser.close();
