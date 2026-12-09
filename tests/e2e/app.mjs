// Drives the real app through every screen, in two runs with the app restarted between:
//   node app.mjs first <screenshots>   - read a lesson, grade a card, take a quiz, search, run code
//   node app.mjs second <screenshots>  - after a restart, the progress from the first run is still there
//
// On Windows it attaches to the app's web view through the debugging port the app opens
// when BLAZORCRAM_TEST_PORT is set (see MainWindow.xaml.cs). With E2E_URL set it opens that
// address in Chromium instead (the development host, tools/Cram.DevHost).
import { chromium } from 'playwright-core';
import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';

const phase = process.argv[2];
const shots = process.argv[3] ?? 'screenshots';
assert.ok(phase === 'first' || phase === 'second', 'say first or second');
mkdirSync(shots, { recursive: true });
const shot = name => page.screenshot({ path: `${shots}/${phase}-${name}.png` });

async function attach() {
  const until = Date.now() + 90_000;
  for (;;) {
    try { return await chromium.connectOverCDP('http://127.0.0.1:9222'); }
    catch (e) { if (Date.now() > until) throw e; await new Promise(r => setTimeout(r, 1000)); }
  }
}

let browser, page;
if (process.env.E2E_URL) {
  browser = await chromium.launch(process.env.E2E_CHROMIUM ? { executablePath: process.env.E2E_CHROMIUM } : {});
  page = await browser.newPage({ viewport: { width: 1280, height: 860 } });
  await page.goto(new URL('learn', process.env.E2E_URL).href);
} else {
  browser = await attach();
  const context = browser.contexts()[0];
  // BlazorWebView serves the app from https://0.0.0.0/ or https://0.0.0.1/ depending on the version.
  const isApp = p => /^https:\/\/0\.0\.0\.\d\//.test(p.url());
  for (let i = 0; !page && i < 60; i++) {
    page = context.pages().find(isApp);
    if (!page) await new Promise(r => setTimeout(r, 1000));
  }
  assert.ok(page, 'the app page did not open');
}
const errors = [];
page.on('pageerror', e => errors.push(e.message));

const text = async sel => (await page.textContent(sel)).replace(/\s+/g, ' ').trim();
const until = (fn, arg) => page.waitForFunction(fn, arg, { timeout: 15_000 });
const nav = name => page.click(`nav >> text=${name}`);

await page.waitForSelector('.lesson h2', { timeout: 60_000 });
console.log('app is up:', page.url());

if (phase === 'first') {
  // Learn: the first lesson opens; marking it read moves to the next and ticks it.
  assert.equal(await text('.lesson h2'), 'Components & Razor');
  assert.match(await text('.readout'), /94 \/ 94/);
  await shot('1-learn');
  await page.click('#doneL');
  await until(() => document.querySelector('.lesson h2')?.textContent.includes('Parameters'));
  assert.match(await text('.readout p'), /1 of 16 lessons read/);

  // Flashcards for that lesson: flip with Space, grade Good with 3.
  await page.click('text=Drill these cards');
  await page.waitForSelector('#flash .face.q');
  assert.match(await text('#flash .meta'), /Parameters & EventCallback · box 1/);
  await page.focus('#flash');
  await page.keyboard.press('Space');
  await page.waitForSelector('#flash .face.a');
  await shot('2-card');
  await page.keyboard.press('3');
  await until(() => document.querySelector('#dueBig')?.textContent.replace(/\s+/g, ' ').includes('93 / 94'));

  // Quiz: ten untimed questions, always picking the second option shown; the score is saved as the best.
  await nav('Quiz');
  await page.click('#qz10');
  for (let i = 0; i < 10; i++) {
    await page.click('.opt >> nth=1');
    await page.click('#qNext');
  }
  await page.waitForSelector('#qResult');
  const score = await text('#qResult');
  console.log('quiz score:', score);
  writeFileSync(`${shots}/quiz-score.txt`, score); // checked again after the restart
  await until(s => document.querySelector('.readout p')?.textContent.includes(`best quiz ${s}`), score);
  await shot('3-quiz');

  // Cheat sheet: search narrows the table.
  await nav('Cheat sheet');
  await page.waitForSelector('tbody tr');
  const all = await page.locator('tbody tr').count();
  await page.fill('#q', '@bind:after');
  await until(() => document.querySelectorAll('tbody tr').length === 1);
  console.log(`cheat sheet: ${all} rows, 1 after search`);
  await shot('4-sheet');

  // Playground: typed code compiles, runs and responds; a typo is shown on its line.
  await nav('Playground');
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
  console.log('status:', await text('#status'));
  const heading = t => until(t => document.querySelector('.preview h3')?.textContent.trim() === t, t);
  for (let i = 1; i <= 3; i++) { await page.click('.preview button'); await heading(`Count: ${i * 2}`); }
  await shot('5-playground');
  await page.fill('#editor', counter.replace('count += Step', 'cuont += Step'));
  await page.click('#run');
  await page.waitForSelector('.errors li.err', { timeout: 60_000 });
  const error = await text('.errors li.err');
  console.log('error shown:', error);
  assert.match(error, /Counter\.razor line 6/);
  assert.match(error, /CS0103/);
  await shot('6-error');
} else {
  // After a restart: the app opens on the lesson it was left on, with progress kept.
  assert.equal(await text('.lesson h2'), 'Parameters & EventCallback');
  const readout = await text('.readout');
  console.log('after restart:', readout);
  assert.match(readout, /93 \/ 94/);
  assert.match(readout, /1 of 16 lessons read/);
  const score = readFileSync(`${shots}/quiz-score.txt`, 'utf8');
  assert.ok(readout.includes(`best quiz ${score}`), `best quiz should still be ${score}`);
  assert.ok(await page.locator('.toc a >> nth=0 >> .tick').count() === 1, 'lesson 1 is ticked');
  await shot('1-restarted');
}

assert.deepEqual(errors, [], 'no script errors');
console.log(`${phase} run: passed`);
await browser.close();
