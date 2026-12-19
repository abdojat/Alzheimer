// Hardware acceptance fixture. Requires the 2400x1080 landscape table layout,
// an Android-hosted room, web/node_modules and an unlocked USB-debuggable phone.
// Both clients act through their real UI. No production test endpoint is used.
const fs = require('node:fs');
const path = require('node:path');
const { promisify } = require('node:util');
const { execFile } = require('node:child_process');
const { performance } = require('node:perf_hooks');
const { chromium } = require('../web/node_modules/@playwright/test');
const run = promisify(execFile);
const root = path.resolve(__dirname, '..');
const room = process.argv[2];
const minutes = Number(process.argv[3] || 60);
if (!/^\d{6}$/.test(room || '') || !Number.isFinite(minutes) || minutes <= 0 || minutes > 120)
  throw Error('Usage: node scripts/android-browser-soak.cjs SIX_DIGIT_ROOM [minutes, default 60]');
const adb = process.env.ALZHEIMER_ADB || 'C:/Program Files/Unity/Hub/Editor/6000.6.10f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe';
const base = process.env.ALZHEIMER_BROWSER_URL || 'https://alzheimer-web-hdnk.onrender.com';
const androidPackage = process.env.ALZHEIMER_ANDROID_PACKAGE || 'com.yourstudio.alzheimer';
if (!['com.yourstudio.alzheimer', 'com.abdojat.alzheimer'].includes(androidPackage))
  throw Error('Unsupported Android package');
const out = path.join(root, 'builds/validation/android-browser-soak', new Date().toISOString().replace(/[:.]/g, '-'));
fs.mkdirSync(out, { recursive: true });
fs.writeFileSync(path.join(root, 'builds/validation/android-browser-soak-latest.json'), JSON.stringify({ out }));
const log = (kind, data = {}) => fs.appendFileSync(path.join(out, 'events.jsonl'), JSON.stringify({ utc: new Date().toISOString(), kind, ...data }) + '\n');
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
const shell = async (...args) => (await run(adb, ['shell', ...args], { timeout: 20000, maxBuffer: 2 * 1024 * 1024 })).stdout;
async function foreground() {
  const windows = await shell('dumpsys', 'window');
  const focusedWindow = windows.split(/\r?\n/).find(line => line.includes('mCurrentFocus=Window{'));
  if (!focusedWindow || !focusedWindow.split(/\s+/).some(part => part.startsWith(androidPackage + '/')))
    throw Error('Phone foreground changed; stopping without sending further taps');
}
async function tap(x, y) { await foreground(); await shell('input', 'swipe', String(x), String(y), String(x), String(y), '250'); }
async function screenshot(name) {
  await foreground();
  const { stdout } = await run(adb, ['exec-out', 'screencap', '-p'], { encoding: 'buffer', timeout: 20000, maxBuffer: 16 * 1024 * 1024 });
  if (stdout.readUInt32BE(16) !== 2400 || stdout.readUInt32BE(20) !== 1080)
    throw Error('Phone geometry changed; this fixture only supports 2400x1080 landscape');
  fs.writeFileSync(path.join(out, name), stdout);
}
let browser, page, view, sequence = -1, generation = 1, previousCompleted = false;
let rounds = 0, matches = 0, hostPeeked = false, hostPeekAttempted = false, roundNumber = 0;
let lastRestartAttempt = 0, lastPeekAttempt = 0, lastActionAttempt = 0;
let resultHandled = '', restartHandled = '', lastProgress = performance.now(), lastHostAction = '';
let originalStay, error = null, completed = false, start = 0;
const resultKeys = new Set();
const reactionAttempts = new Set();
const timeoutWindows = new Set();
let abilityWindowKey = '', presentationChangedFor = '';
const coverage = { jack: 0, queen: 0, king: 0, abilityWindows: 0, abilityExpired: 0,
  incorrectThrows: 0, validThrows: 0, androidCalls: 0, androidFinalDraws: 0, reducedMotionChanges: 0 };
function state(seq, next, events = [], presentation = null) {
  if (!next || !Number.isFinite(seq) || seq <= sequence) return;
  sequence = seq; view = next; lastProgress = performance.now();
  if (previousCompleted && !view.matchCompleted) { generation++; roundNumber = 0; }
  if (!previousCompleted && view.matchCompleted) matches++;
  previousCompleted = !!view.matchCompleted;
  if (roundNumber !== view.roundNumber) { roundNumber = view.roundNumber; hostPeeked = false; hostPeekAttempted = false; }
  if (events.some(e => e.type === 0 && e.playerId === view.hostPlayerId)) hostPeeked = true;
  for (const event of events) {
    if (event.playerId !== view.hostPlayerId) continue;
    if (event.type === 5) {
      coverage.abilityWindows++; abilityWindowKey = `${generation}:${seq}`;
      if (coverage.abilityWindows % 5 === 0) timeoutWindows.add(abilityWindowKey);
    }
    if (event.type === 7) coverage.abilityExpired++;
    if (event.type === 11) coverage.validThrows++;
    if (event.type === 12) coverage.incorrectThrows++;
    if (event.type === 9) coverage.androidCalls++;
  }
  if (presentation?.playerId === view.hostPlayerId) {
    if (presentation.action === 5) coverage.jack++;
    if (presentation.action === 6) coverage.queen++;
    if (presentation.action === 7) coverage.king++;
  }
  const result = view.lastCompletedRound;
  const key = result && `${generation}:${result.roundNumber}`;
  if (result && !resultKeys.has(key)) {
    resultKeys.add(key); rounds++;
    log('round-scored', { generation, round: result.roundNumber, reason: result.reason,
      scores: result.scores.map(s => ({ base: s.baseScore, round: s.adjustedRoundScore, total: s.cumulativeScore })) });
  }
}
async function visible(locator) { return locator.isVisible().catch(() => false); }
async function peer() {
  const result = page.getByRole('columnheader', { name: 'Round score', exact: true });
  if (await visible(result)) {
    const button = page.getByRole('button', { name: 'Continue', exact: true });
    if (await visible(button) && await button.isEnabled()) await button.click();
    return;
  }
  const peek = page.getByRole('button', { name: 'Peek at two selected cards', exact: true });
  if (await visible(peek)) {
    if (!await peek.isEnabled()) {
      const cards = page.locator('[data-local="true"] .playing-card');
      for (const index of [0, 1]) {
        const card = cards.nth(index);
        if (await card.isEnabled() && await card.getAttribute('aria-pressed') !== 'true') await card.click();
      }
    }
    if (await peek.isEnabled()) await peek.click();
    return;
  }
  for (const label of ['Done', 'Discard drawn card', 'Call Alzheimer', 'End turn']) {
    const button = page.getByRole('button', { name: label, exact: true });
    if (await visible(button) && await button.isEnabled()) { await button.click(); return; }
  }
  const draw = page.locator('.draw-pile button');
  if (await visible(draw) && await draw.isEnabled()) await draw.click();
}
async function host() {
  if (!view) return;
  const result = view.lastCompletedRound;
  const key = result && `${generation}:${result.roundNumber}`;
  if (key && key !== resultHandled) {
    await sleep(1800); await tap(1250, 220); await sleep(500); await tap(1250, 220);
    resultHandled = key;
  }
  if (view.matchCompleted) {
    if (restartHandled !== key || performance.now() - lastRestartAttempt > 5000) {
      await tap(300, 850); await tap(1250, 220); await sleep(700);
      if (matches % 5 === 0 && presentationChangedFor !== key) {
        await tap(2140, 950); await sleep(400); await tap(1200, 410); await tap(1200, 740);
        presentationChangedFor = key; coverage.reducedMotionChanges++;
      }
      await tap(2140, 410); restartHandled = key; lastRestartAttempt = performance.now(); log('host-restart-click', { generation });
    }
    return;
  }
  if (view.phase === 0) {
    if (!hostPeeked && !hostPeekAttempted) {
      await sleep(1600); await tap(775, 850); await tap(930, 850);
      await tap(2140, result ? 410 : 300); hostPeekAttempted = true;
      lastPeekAttempt = performance.now();
      log('host-ui', { generation, phase: 0, action: 'peek' });
    } else if (!hostPeeked && performance.now() - lastPeekAttempt > 5000) {
      await tap(300, 850); await tap(2140, result ? 410 : 300); lastPeekAttempt = performance.now();
      log('host-ui', { generation, phase: 0, action: 'peek-submit-retry' });
    }
    return;
  }
  const actionKey = `${generation}:${sequence}:${view.phase}`;
  const expectedSequence = sequence;
  const expectedPhase = view.phase;
  if (lastHostAction === actionKey && performance.now() - lastActionAttempt < 5000) return;
  if (view.phase === 5) {
    if (view.reactionDonePlayerIds.includes(view.hostPlayerId)) return;
    await sleep(1200); if (sequence !== expectedSequence) return;
    const window = `${generation}:${view.reactionWindowId}`;
    if (!reactionAttempts.has(window)) {
      const count = view.players.find(p => p.playerId === view.hostPlayerId).handCount;
      await tap(Math.round(1004 - (count - 1) * 152 / 2), 850);
      await tap(2140, result ? 410 : 300); reactionAttempts.add(window);
      log('host-ui', { generation, phase: 5, action: 'reaction-attempt' });
    } else {
      await tap(300, 850); await tap(2140, result ? 410 : 300);
    }
  } else if (view.activePlayerId === view.hostPlayerId) {
    await sleep(1600);
    if (sequence !== expectedSequence) return;
    if (view.phase === 1 || view.phase === 6) {
      if (view.phase === 6) coverage.androidFinalDraws++;
      await tap(300, 850); await tap(825, 530);
    } else if (view.phase === 2) {
      // Third action activates J/Q/K when offered, otherwise only re-reveals the draw.
      // If no authoritative ability phase opens, use the first discard action.
      await tap(2140, result ? 630 : 520); await sleep(1300);
      if (view.phase === 2) await tap(2140, result ? 410 : 300);
    } else if (view.phase === 3) {
      if (timeoutWindows.has(abilityWindowKey)) return; // Exercise the real 30-second server deadline.
      const count = view.players.find(p => p.playerId === view.hostPlayerId).handCount;
      await tap(Math.round(1004 - (count - 1) * 152 / 2), 850);
      // This target is enabled only for King; Jack/Queen ignore the opponent tap.
      await tap(880, 250); await tap(2140, result ? 410 : 300);
    } else if (view.phase === 4) {
      const call = !view.callerId && view.roundNumber % 2 === 0;
      await tap(2140, (result ? 410 : 300) + (call ? 110 : 0));
    }
    else return;
  } else return;
  lastHostAction = actionKey; lastActionAttempt = performance.now();
  log('host-ui', { generation, sequence: expectedSequence, phase: expectedPhase });
}
async function sample(elapsed) {
  await foreground();
  const pid = (await shell('pidof', androidPackage)).trim();
  if (!/^\d+$/.test(pid)) throw Error('Android process is absent');
  const memory = await shell('dumpsys', 'meminfo', androidPackage);
  const cpu = (await shell('dumpsys', 'cpuinfo')).split('\n').filter(line => line.includes(`${pid}/${androidPackage}:`)).join('\n');
  const pss = /TOTAL PSS:\s+(\d+)/.exec(memory)?.[1];
  const rss = /TOTAL RSS:\s+(\d+)/.exec(memory)?.[1];
  fs.writeFileSync(path.join(out, `memory-${Math.floor(elapsed)}.txt`), memory);
  log('sample', { elapsedSeconds: Math.round(elapsed), pid, pssKb: Number(pss), rssKb: Number(rss), cpu });
  console.log(JSON.stringify({ elapsedSeconds: Math.round(elapsed), rounds, matches, pssKb: Number(pss), phase: view?.phase }));
}
(async () => {
  await screenshot('start.png');
  originalStay = (await shell('settings', 'get', 'global', 'stay_on_while_plugged_in')).trim();
  await shell('svc', 'power', 'stayon', 'usb');
  browser = await chromium.launch({ headless: true });
  page = await browser.newPage({ viewport: { width: 1280, height: 900 } });
  page.on('pageerror', e => { error = 'Browser managed error: ' + e.name; });
  page.on('websocket', socket => socket.on('framereceived', frame => {
    for (const text of String(frame.payload).split('\u001e')) {
      if (!text.trim()) continue;
      try {
        const message = JSON.parse(text);
        if (message.type === 1 && ['MatchStartedV1', 'GameStateUpdatedV1'].includes(message.target)) {
          const update = message.arguments[0]; state(update.sequence, update.view, update.events, update.presentation);
        } else if (message.type === 3 && message.result?.publicView)
          state(message.result.stateSequence, message.result.publicView, message.result.events);
      } catch { error = 'Malformed public wire observation in soak fixture'; }
    }
  }));
  await page.goto(base + '/en/lobby', { timeout: 120000 });
  await page.getByLabel('Your name').fill('Browser soak peer');
  await page.getByLabel('Room code').fill(room);
  await page.getByRole('button', { name: 'Join room', exact: true }).click();
  await page.getByTestId('room-code').waitFor({ timeout: 120000 });
  for (let attempt = 0; attempt < 30 && !/\/game$/.test(page.url()); attempt++) {
    await sleep(2000); await tap(1800, 900);
  }
  await page.waitForURL(/\/game$/, { timeout: 30000, waitUntil: 'domcontentloaded' });
  start = performance.now(); let nextSample = 0, nextCapture = 300;
  log('started', { requestedMinutes: minutes });
  while (performance.now() - start < minutes * 60000) {
    if (error) throw Error(error);
    if (fs.existsSync(path.join(out, 'stop'))) throw Error('Stopped by operator');
    await foreground(); await peer(); await host();
    const elapsed = (performance.now() - start) / 1000;
    if (elapsed >= nextSample) { await sample(elapsed); nextSample = elapsed + 60; }
    if (elapsed >= nextCapture) { await screenshot(`screen-${Math.floor(elapsed)}.png`); nextCapture = elapsed + 300; }
    if (performance.now() - lastProgress > 45000) throw Error('No authoritative progress for 45 seconds; inspect fixture and phone before classifying');
    await sleep(500);
  }
  completed = true; await screenshot('end.png');
})().catch(async e => {
    await screenshot('android-error.png').catch(() => {});
    if (page) await page.screenshot({ path: path.join(out, 'browser-error.png') }).catch(() => {});
    error = String(e.message).replace(/https?:\/\/\S+/g, '<url>').slice(0, 500); log('stopped', { error }); })
  .finally(async () => {
    if (browser) await browser.close().catch(() => {});
    if (/^[0-7]$/.test(originalStay || '')) await shell('settings', 'put', 'global', 'stay_on_while_plugged_in', originalStay).catch(() => {});
    const summary = { completed, requestedMinutes: minutes, elapsedSeconds: start ? (performance.now() - start) / 1000 : 0, rounds, matches, coverage, error };
    fs.writeFileSync(path.join(out, 'summary.json'), JSON.stringify(summary, null, 2));
    console.log(JSON.stringify(summary));
    process.exitCode = completed ? 0 : 1;
  });
