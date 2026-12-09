// Drives the real app through every screen, in two runs with the app restarted between:
//   node app.mjs first <screenshots>   - read a lesson, grade a card, take a quiz, search, run code,
//                                        practise an exercise in every mode, review, run a sprint
//   node app.mjs second <screenshots>  - after a restart, the progress from the first run is still there
//
// On Windows it attaches to the app's web view through the debugging port the app opens
// when BLAZORCRAM_TEST_PORT is set (see MainWindow.xaml.cs). With E2E_URL set it opens that
// address in Chromium instead (the development host, tools/Cram.DevHost).
import { chromium } from 'playwright-core';
import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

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
process.on('uncaughtException', async e => {
  console.error(e);
  try { await page.screenshot({ path: `${shots}/${phase}-failed.png` }); } catch { }
  process.exit(1);
});

const text = async sel => (await page.textContent(sel)).replace(/\s+/g, ' ').trim();
const until = (fn, arg) => page.waitForFunction(fn, arg, { timeout: 15_000 });
const nav = name => page.click(`nav[aria-label=Sections] >> text=${name}`);
const due = () => page.evaluate(() => document.querySelector('#dueBig')?.textContent.trim());

// An exercise's model answer as the app shows it: gap markers out, Windows line endings undone.
const solution = path => readFileSync(fileURLToPath(new URL(`../../src/Cram.Content/Exercises/${path}`, import.meta.url)), 'utf8')
  .replace(/\r\n/g, '\n').replace(/[⟦⟧]/g, '');
// What a learner types in Type it: the app fills in the spaces at the start of each line.
// The code editor (Monaco): set its code as if typed, and read it back once it is shown.
const setCode = async t => {
  await until(() => document.querySelector('#editor')?.cramEditor);
  await page.evaluate(t => cram.editor.type('#editor', t), t);
};
const code = async () => {
  await until(() => document.querySelector('#editor')?.cramEditor);
  return page.evaluate(() => cram.editor.value('#editor'));
};
const typed = code => code.split('\n').map(l => l.replace(/^[ \t]+/, '')).join('\n');

await page.waitForSelector('.lesson h2', { timeout: 60_000 });
console.log('app is up:', page.url());

if (phase === 'first') {
  // Learn: the first lesson opens; marking it read moves to the next and ticks it.
  assert.equal(await text('.lesson h2'), 'Components & Razor');
  assert.equal(await due(), '20'); // Anki's default: 20 new items a day
  await shot('1-learn');
  await page.click('#doneL');
  await until(() => document.querySelector('.lesson h2')?.textContent.includes('Parameters'));
  assert.match(await text('.readout'), /1 of 31 lessons read/);

  // Flashcards for that lesson: flip with Space, grade Good with 3.
  await page.click('text=Drill these cards');
  await page.waitForSelector('#flash .face.q');
  assert.match(await text('#flash .meta'), /Parameters & EventCallback · new/);
  await page.focus('#flash');
  await page.keyboard.press('Space');
  await page.waitForSelector('#flash .face.a');
  assert.equal(await text('.grade'), '1 · Again1m2 · Hard6m3 · Good10m4 · Easy4d');
  await shot('2-card');
  await page.keyboard.press('3');
  await until(() => document.querySelector('#dueBig')?.textContent.trim() === '19');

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
  await until(s => document.querySelector('.readout')?.textContent.includes(`best quiz ${s}`), score);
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
  await setCode(counter);
  await page.click('#run');
  await page.waitForSelector('.preview h3', { timeout: 60_000 });
  console.log('status:', await text('#status'));
  const heading = t => until(t => document.querySelector('.preview h3')?.textContent.trim() === t, t);
  for (let i = 1; i <= 3; i++) { await page.click('.preview button'); await heading(`Count: ${i * 2}`); }
  await shot('5-playground');
  await setCode(counter.replace('count += Step', 'cuont += Step'));
  await page.click('#run');
  await page.waitForSelector('.errors li.err', { timeout: 60_000 });
  const error = await text('.errors li.err');
  console.log('error shown:', error);
  assert.match(error, /Counter\.razor line 6/);
  assert.match(error, /CS0103/);
  await page.waitForSelector('#editor .squiggly-error'); // the line is underlined in the editor
  await shot('6-error');

  // An endless loop in a click handler is stopped, and the app keeps working.
  await setCode(['<button @onclick="Spin">Spin</button>', '@code {', '    void Spin() { while (true) { } }', '}'].join('\n'));
  await page.click('#run');
  await page.waitForFunction(() => document.querySelector('#preview button')?.textContent === 'Spin', null, { timeout: 60_000 });
  await page.click('#preview button');
  await page.waitForSelector('#preview .crash', { timeout: 20_000 });
  const stopped = await text('#preview .crash b');
  console.log('endless loop:', stopped);
  assert.match(stopped, /ran too long/);
  await shot('7-loop-stopped');
  await nav('Learn');
  await page.waitForSelector('.lesson h2');
  await nav('Playground');

  // A C# program runs in the runner and prints its output; one that never ends is stopped.
  await page.selectOption('#mode', 'program');
  await setCode('var name = Console.ReadLine();\nfor (var i = 1; i <= 3; i++) Console.WriteLine($"{i} {name}");');
  await page.fill('#stdin', 'Bo');
  await page.click('#run');
  await until(() => document.querySelector('#output')?.textContent.includes('3 Bo'));
  assert.equal((await page.textContent('#output')).replace(/\r/g, '').trim(), '1 Bo\n2 Bo\n3 Bo');
  console.log('program:', await text('#status'));
  await shot('8-program');
  await setCode('while (true) { }');
  await page.click('#run');
  await page.waitForFunction(() => document.querySelector('#status')?.textContent.includes('still running'), null, { timeout: 30_000 });
  console.log('endless program:', await text('#status'));
  // Typed key by key into the editor, as a person would.
  await page.click('#editor .view-lines');
  await page.keyboard.press('Control+A');
  await page.keyboard.type('Console.Write("after");');
  assert.equal(await code(), 'Console.Write("after");');
  await page.click('#run');
  await until(() => document.querySelector('#output')?.textContent === 'after');

  // An exercise: the starting code fails some checks; the right code passes all and runs.
  await nav('Exercises');
  await page.click('.toc >> text=Counter with a step');
  await page.waitForSelector('#check');
  await page.click('#check');
  await page.waitForSelector('#verdict', { timeout: 60_000 });
  const before = await text('#verdict');
  console.log('starting code:', before);
  assert.match(before, /^1 of 3 checks pass/);
  await shot('9-exercise-failing');
  await setCode([
    '<p>Count: @count</p>',
    '<button @onclick="Add">Add @Step</button>',
    '@code {',
    '    int count;',
    '    [Parameter] public int Step { get; set; } = 1;',
    '    void Add() => count += Step;',
    '}',
  ].join('\n'));
  await page.click('#check');
  await until(() => document.querySelector('#verdict')?.textContent.startsWith('All 3 checks pass'));
  // The preview still shows the starting code until the new one has compiled: wait for the new button.
  await until(() => document.querySelector('#preview button')?.textContent.trim() === 'Add 1');
  await page.click('#preview button');
  await until(() => document.querySelector('#preview p')?.textContent.trim() === 'Count: 1');
  assert.equal(await page.locator('.toc a.cur .tick').count(), 1, 'the exercise is ticked');
  await shot('10-exercise-passing');

  // Type it: one wrong key, then the model answer; when it is all typed, it runs and passes.
  const counterAnswer = solution('counter-step/solution/Counter.razor');
  await page.click('[data-mode=type]');
  await page.waitForSelector('#typeit span');
  await page.focus('#typeit');
  await page.keyboard.type('x');
  await until(() => document.querySelectorAll('#typeit span.err').length === 1);
  await page.keyboard.type(typed(counterAnswer));
  await page.waitForSelector('#typed', { timeout: 30_000 });
  const typing = await text('#typed');
  console.log('type it:', typing);
  assert.match(typing, /\d+ words a minute, 99% accurate \(1 mistake\)/);
  await until(() => document.querySelector('#verdict')?.textContent.startsWith('All 3 checks pass'));
  await page.waitForSelector('#preview button');
  await shot('11-type-it');

  // Fill the gap: three boxes; the checks grade what is typed in them.
  await page.click('[data-mode=gap]');
  await page.waitForSelector('input.gap');
  assert.equal(await page.locator('input.gap').count(), 3);
  const gaps = ['[Parameter]', '1', 'count += Step'];
  for (let i = 0; i < gaps.length; i++) await page.locator('input.gap').nth(i).fill(gaps[i]);
  await page.click('#check');
  await until(() => document.querySelector('#verdict')?.textContent.startsWith('All 3 checks pass'));
  await shot('12-fill-the-gap');

  // Fix the bug: the code adds 1 whatever the step; fixing that line passes.
  await page.click('[data-mode=bug]');
  await page.waitForSelector('.bughint');
  await until(() => /count\+\+/.test(cram.editor.value('#editor') ?? ''));
  await page.click('#check');
  await until(() => /^2 of 3 checks pass/.test(document.querySelector('#verdict')?.textContent ?? ''));
  await setCode((await code()).replace('count++', 'count += Step'));
  await page.click('#check');
  await until(() => document.querySelector('#verdict')?.textContent.startsWith('All 3 checks pass'));
  await shot('13-fix-the-bug');

  // Recall: an empty editor; written from memory, it passes. The draft is checked after the restart.
  await page.click('[data-mode=recall]');
  await until(() => cram.editor.value('#editor') === '');
  await setCode(counterAnswer);
  await page.click('#check');
  await until(() => document.querySelector('#verdict')?.textContent.startsWith('All 3 checks pass'));

  // Predict: a program's output, then a component's text.
  await page.click('.toc >> text=Join, count, step back');
  await page.fill('#guess', '5 a-b-c\nc\na');
  await page.click('#check');
  await until(() => document.querySelector('#verdict')?.textContent.startsWith('Right'));
  await page.click('.toc >> text=Which runs first?');
  await page.fill('#guess', 'params, init Ada');
  await page.click('#check');
  await until(() => document.querySelector('#verdict')?.textContent.startsWith('Not quite'));
  assert.equal((await text('#actual')), 'init Ada, params');
  await shot('14-predict');

  // Review: today's items; a flashcard is answered from the keyboard and the count drops.
  await nav('Review');
  await page.waitForSelector('#flash .face.q');
  // The card graded at the start comes back after 10 minutes, so the learning count depends on timing.
  const counts = async () => (await text('.counts')).split(' ').map(Number);
  const [fresh, learning] = await counts();
  console.log('review counts (new, learning, review):', fresh, learning);
  assert.equal(fresh, 19);
  await page.focus('#flash');
  await page.keyboard.press('Space');
  await page.waitForSelector('.grade [data-g="4"]');
  await page.keyboard.press('3');
  await page.waitForFunction(total => {
    const n = document.querySelector('.counts')?.textContent.trim().split(/\s+/).map(Number) ?? [];
    return n.length === 3 && n[0] + n[1] + n[2] === total - 1;
  }, fresh + learning, { timeout: 15_000 });
  await shot('15-review');

  // Sprint: the first code item is one to type out; typed, it runs; the sprint scores it.
  await nav('Sprint');
  await page.click('[data-min="5"]');
  await page.waitForSelector('#typeit span');
  assert.match(await text('article .meta'), /^Type it/);
  const first = await page.getAttribute('article h2[data-ex]', 'data-ex');
  await page.focus('#typeit');
  await page.keyboard.type(typed(solution(`${first}/solution/${await text('.meta.file')}`)));
  await until(() => /^All \d+ checks pass/.test(document.querySelector('#verdict')?.textContent ?? ''));
  await page.click('#next');
  await page.waitForFunction(id => document.querySelector('article h2[data-ex]')?.dataset.ex !== id, first);
  await page.click('text=End the sprint');
  await page.waitForSelector('#sprintDone');
  assert.equal(await text('#sprintDone .result'), '1 / 1');
  await shot('16-sprint');
  await nav('Learn');
  const newLeft = (await text('.readout')).match(/(\d+) new/)[1];
  writeFileSync(`${shots}/new-left.txt`, newLeft); // checked again after the restart
} else {
  // After a restart: the app opens on the lesson it was left on, with progress kept.
  assert.equal(await text('.lesson h2'), 'Parameters & EventCallback');
  const readout = await text('.readout');
  console.log('after restart:', readout);
  assert.ok(readout.includes(`${readFileSync(`${shots}/new-left.txt`, 'utf8')} new`), 'the day\'s new items used are remembered');
  assert.match(readout, /1 of 31 lessons read/);
  assert.match(readout, /1 of \d+ exercises passed/);
  const score = readFileSync(`${shots}/quiz-score.txt`, 'utf8');
  assert.ok(readout.includes(`best quiz ${score}`), `best quiz should still be ${score}`);
  assert.ok(await page.locator('.toc a >> nth=0 >> .tick').count() === 1, 'lesson 1 is ticked');
  await shot('1-restarted');

  // The exercise keeps the learner's code.
  await nav('Exercises');
  await page.click('.toc >> text=Counter with a step');
  await until(() => cram.editor.value('#editor')?.includes('[Parameter] public int Step'));
  await page.click('[data-mode=recall]');
  await until(() => cram.editor.value('#editor')?.includes('void Add() => count += Step;'));
}

assert.deepEqual(errors, [], 'no script errors');
console.log(`${phase} run: passed`);
await browser.close();
