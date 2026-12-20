// Run with node website/test-feedback.cjs. This test owns both loopback servers.
const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const crypto = require('node:crypto');
const { once } = require('node:events');
const fs = require('node:fs/promises');
const http = require('node:http');
const os = require('node:os');
const path = require('node:path');
const { chromium } = require('playwright');

const repo = path.resolve(__dirname, '..');
const host = '127.0.0.1';
const secret = 'playwright-test-secret';
const feedbackPath = '/api/tools/feedback';
const privateMarker = 'PW_PRIVATE_FEEDBACK_NOTE_123';
const providers = ['posthog', 'gtag'];
const outcomeEvents = ['tool_no_results', 'tool_success', 'tool_error'];
const feedbackTypes = [
  'feature_request', 'missing_lyrics', 'wrong_lyrics_match', 'download_format',
  'download_failed', 'view_only', 'positive'
];
const pages = [
  {
    url: '/lyrics-downloader/', lang: 'en', feedback: 'Feedback', more: 'More…',
    email: 'Email for updates (optional)',
    emailHint: 'If we fix this issue or add these lyrics, we’ll email you. No marketing emails, ever.',
    invalidEmail: 'Please enter a valid email address, or leave it blank.',
    again: 'Write another', sent: 'Thanks for your feedback. It was sent to the NotchMuse team.',
    merged: 'Feedback received. It matched your previous submission and was merged.'
  },
  {
    url: '/zh/lyrics-downloader/', lang: 'zh-Hans', feedback: '反馈', more: '其他反馈…',
    email: '通知邮箱（选填）',
    emailHint: '如果我们修复了这个问题或补充了这首歌的歌词，会通过邮件通知你。平时绝不发送任何营销邮件。',
    invalidEmail: '邮箱格式似乎不正确，请检查后再提交。',
    again: '再写一条', sent: '感谢反馈，已发送给 NotchMuse 团队',
    merged: '已收到（与刚才提交一致，已合并记录）'
  }
];
const viewports = [
  { device: 'desktop', width: 1440, height: 900 },
  { device: 'mobile', width: 390, height: 844 }
];
const syncedTrack = {
  id: 123456,
  trackName: 'Playwright Fixture Song',
  artistName: 'Playwright Fixture Artist',
  albumName: 'Playwright Fixture Album',
  duration: 120,
  instrumental: false,
  hasPlain: true,
  hasSynced: true,
  plainLyrics: 'First fixture line\nSecond fixture line',
  syncedLyrics: '[00:01.00] First fixture line\n[00:05.00] Second fixture line'
};

// Let Python bind port zero itself and report the address after it starts listening.
const launchSite = `
import http.server
from pathlib import Path
import runpy
import socketserver
import sys

site_script = Path(sys.argv[1]).resolve()
website = str(Path(sys.argv[2]).resolve())
sys.path.insert(0, str(site_script.parent))
sys.argv = [str(site_script)]

import feedback_ingest

# Synchronous delivery owns the queue during this test.
feedback_ingest.start_delivery_worker = lambda: None

original_bind = socketserver.TCPServer.server_bind
original_activate = socketserver.TCPServer.server_activate
original_handler_init = http.server.SimpleHTTPRequestHandler.__init__

def bind(server):
    server.server_address = ("127.0.0.1", 0)
    original_bind(server)

def activate(server):
    original_activate(server)
    print(f"PLAYWRIGHT_SITE_PORT={server.server_address[1]}", flush=True)

def init_handler(handler, *args, directory=None, **kwargs):
    original_handler_init(handler, *args, directory=website, **kwargs)

socketserver.TCPServer.server_bind = bind
socketserver.TCPServer.server_activate = activate
http.server.SimpleHTTPRequestHandler.__init__ = init_handler
runpy.run_path(str(site_script), run_name="__main__")
`;

function startSite(directory, webhook) {
  const child = spawn('python3', [
    '-B', '-u', '-c', launchSite, path.join(repo, 'scripts/vps/site_server.py'), __dirname
  ], {
    cwd: repo,
    env: {
      ...process.env,
      NOTCHMUSE_RELEASE_DIR: __dirname,
      NOTCHMUSE_FEEDBACK_DB: path.join(directory, 'feedback.sqlite'),
      NOTCHMUSE_FEEDBACK_FEISHU_WEBHOOK: webhook,
      NOTCHMUSE_FEEDBACK_FEISHU_SECRET: secret,
      NOTCHMUSE_FEEDBACK_SYNC_DELIVERY: '1',
      NOTCHMUSE_FEEDBACK_TRANSLATE_ZH: '0',
      NOTCHMUSE_FEEDBACK_DEDUP_SECONDS: '900',
      NOTCHMUSE_FEEDBACK_PROJECT: 'NotchMuse',
      NO_PROXY: '127.0.0.1,localhost',
      no_proxy: '127.0.0.1,localhost'
    },
    stdio: ['ignore', 'pipe', 'pipe']
  });

  let stdout = '';
  let stderr = '';
  child.stdout.setEncoding('utf8');
  child.stderr.setEncoding('utf8');
  child.stderr.on('data', chunk => { stderr = (stderr + chunk).slice(-8000); });
  const stopped = new Promise(resolve => child.once('close', resolve));
  const ready = new Promise((resolve, reject) => {
    const timeout = setTimeout(() => {
      reject(new Error(`Timed out starting site_server.py\n${stdout}\n${stderr}`));
    }, 15000);
    child.once('error', reject);
    child.once('close', (code, signal) => {
      reject(new Error(`site_server.py exited (${code ?? signal})\n${stdout}\n${stderr}`));
    });
    child.stdout.on('data', chunk => {
      stdout = (stdout + chunk).slice(-8000);
      const match = stdout.match(/^PLAYWRIGHT_SITE_PORT=(\d+)$/m);
      if (match) resolve(`http://${host}:${match[1]}`);
    });
    stopped.then(() => clearTimeout(timeout));
    child.stdout.on('data', () => {
      if (/^PLAYWRIGHT_SITE_PORT=\d+$/m.test(stdout)) clearTimeout(timeout);
    });
  });

  return {
    ready,
    async close() {
      if (child.pid && child.exitCode === null && child.signalCode === null) child.kill();
      await stopped;
    }
  };
}

function createFeishuMock(requests) {
  return http.createServer(async (request, response) => {
    const delivery = { method: request.method, url: request.url };
    requests.push(delivery);
    try {
      const chunks = [];
      for await (const chunk of request) chunks.push(chunk);
      delivery.body = JSON.parse(Buffer.concat(chunks).toString('utf8'));
      response.writeHead(200, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify({ code: 0, msg: 'success' }));
    } catch (error) {
      delivery.error = error.message;
      response.writeHead(400, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify({ code: 1, msg: 'invalid JSON' }));
    }
  });
}

async function interceptAnalytics(context) {
  await context.route('**/cdn-cgi/trace', route => route.fulfill({
    status: 200,
    contentType: 'text/plain',
    body: 'loc=US\n'
  }));
  await context.route(
    /^https:\/\/(?:[^/]+\.)?(?:googletagmanager\.com|google-analytics\.com|googlesyndication\.com|pvuv\.ai)\//,
    route => route.fulfill({
      contentType: 'application/javascript',
      body: ''
    })
  );
  await context.route('**/t/static/array.js', route => route.fulfill({
    contentType: 'application/javascript',
    body: 'window.posthog = { init() {}, capture(name, props) { window.__capture("posthog", name, props); } };'
  }));
  await context.addInitScript(() => {
    window.__toolEvents = [];
    window.__capture = (provider, name, props) => {
      if (typeof name === 'string' && name.startsWith('tool_')) {
        window.__toolEvents.push({ provider, name, props: structuredClone(props) });
      }
    };
    let gtag;
    Object.defineProperty(window, 'gtag', {
      configurable: true,
      get: () => gtag,
      set: next => {
        gtag = (command, name, props) => {
          if (command === 'event') window.__capture('gtag', name, props);
          next(command, name, props);
        };
      }
    });
  });
}

function monitor(page, base) {
  const errors = [];
  const feedbackRequests = [];
  page.on('pageerror', error => errors.push(error.message));
  page.on('console', message => {
    if (message.type() === 'error') errors.push(message.text());
  });
  page.on('response', response => {
    if (response.status() >= 400) errors.push(`${response.status()} ${response.url()}`);
  });
  page.on('requestfailed', request => {
    if (new URL(request.url()).origin === base) {
      errors.push(`${request.failure()?.errorText} ${request.url()}`);
    }
  });
  page.on('request', request => {
    if (new URL(request.url()).pathname === feedbackPath) feedbackRequests.push(request.method());
  });
  return { errors, feedbackRequests };
}

async function toolEvents(page) {
  return page.evaluate(() => window.__toolEvents);
}

async function checkEvent(page, name, expected) {
  await page.waitForFunction(({ name, providers }) => providers.every(provider =>
    window.__toolEvents.some(event => event.provider === provider && event.name === name)),
  { name, providers });

  const events = await toolEvents(page);
  for (const provider of providers) {
    const event = events.find(item => item.provider === provider && item.name === name);
    for (const [key, value] of Object.entries(expected)) {
      assert.equal(event.props[key], value, `${provider} ${name}.${key}`);
    }
  }
}

async function checkNoOverflow(page) {
  assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth),
    'Page fits horizontally in the viewport');
}

async function checkHidden(locator) {
  await locator.waitFor({ state: 'attached' });
  assert(await locator.evaluate(node => node.hidden));
  assert.equal(await locator.isVisible(), false);
}

async function search(page, query, results) {
  await page.route(url => url.pathname === '/api/tools/lyrics-search', route => route.fulfill({
    status: 200,
    json: { ok: true, source: 'LRCLIB + iTunes', results }
  }), { times: 1 });
  await page.locator('#lyrics-query').fill(query);
  await page.locator('#lyrics-search button[type=submit]').click();
}

async function checkShortcuts(inline, types, more) {
  await inline.waitFor({ state: 'visible' });
  const chips = inline.locator('button[data-feedback-trigger="results_inline"][data-feedback-type]:visible');
  assert.deepEqual(await chips.evaluateAll(buttons => buttons.map(button => button.dataset.feedbackType)), types);
  const other = inline.getByRole('button', { name: more, exact: true });
  assert(await other.isVisible());
  assert.equal(await other.getAttribute('data-feedback-trigger'), 'results_inline');
}

async function submitFeedback(page, sheet, message, status, confirmation, contactEmail) {
  await sheet.locator('#nm-feedback-message').fill(message);
  const [response] = await Promise.all([
    page.waitForResponse(item => new URL(item.url()).pathname === feedbackPath &&
      item.request().method() === 'POST'),
    sheet.locator('button[type=submit]').click()
  ]);
  assert.equal(response.request().postDataJSON().contact_email, contactEmail);
  const data = await response.json();
  assert.equal(response.status(), status, JSON.stringify(data));
  assert.equal(data.ok, true);
  assert.equal(data.deduplicated, status === 200);
  const success = sheet.locator('.nm-feedback-success-message');
  await success.waitFor({ state: 'visible' });
  assert.equal(await success.textContent(), confirmation);
  return data;
}

function checkDelivery({ method, url, body, error }, item, message) {
  assert.equal(error, undefined);
  assert.equal(method, 'POST');
  assert.equal(url, '/feishu');
  assert.equal(body.msg_type, 'interactive');
  assert.match(body.timestamp, /^\d+$/);
  const signature = crypto.createHmac('sha256', Buffer.from(body.timestamp + '\n' + secret, 'utf8'))
    .digest('base64');
  assert.equal(body.sign, signature);

  // Feishu renders escaped Markdown punctuation as literal text.
  const fields = body.card.elements.flatMap(element => element.fields || [])
    .map(field => field.text.content.replace(/\\([\\`*_\[\]~>|#])/g, '$1'));
  assert(fields.includes('**项目名称**\nNotchMuse'));
  assert(fields.includes(`**来源页面**\n${item.url} / lyrics_downloader`));
  assert(fields.includes(`**页面语言**\n${item.lang}`));
  assert(fields.some(field => field.startsWith('**反馈类型**\n') && field.endsWith('(wrong_lyrics_match)')));
  assert(fields.includes(`**反馈原文**\n${message}`));
  assert(fields.some(field => field.startsWith('**提交时间**\n') && field.includes('UTC+8')));
}

async function checkFloating(page, floating, sheet) {
  async function open() {
    await floating.click();
    await sheet.waitFor({ state: 'visible' });
    assert.equal(await floating.getAttribute('aria-expanded'), 'true');
    const box = await sheet.boundingBox();
    const { width, height } = page.viewportSize();
    assert(box && box.x >= 0 && box.y >= 0 &&
      box.x + box.width <= width && box.y + box.height <= height,
    'Feedback sheet fits inside the viewport');
    await checkNoOverflow(page);
  }

  async function checkClosed() {
    await sheet.waitFor({ state: 'hidden' });
    await checkHidden(sheet);
    assert.equal(await floating.getAttribute('aria-expanded'), 'false');
    assert(await floating.evaluate(button => document.activeElement === button),
      'Focus returns to the floating feedback button');
  }

  await open();
  await page.keyboard.press('Escape');
  await checkClosed();

  await open();
  const point = await page.evaluate(() => {
    for (const y of [8, Math.floor(innerHeight / 4), Math.floor(innerHeight / 2)]) {
      for (const x of [8, innerWidth - 8, Math.floor(innerWidth / 2)]) {
        const target = document.elementFromPoint(x, y);
        if (target && !target.closest('#nm-feedback-sheet, [data-feedback-trigger], a, button, input, select, textarea, label, summary')) {
          return { x, y };
        }
      }
    }
    return null;
  });
  assert(point, 'An outside click target is available');
  await page.mouse.click(point.x, point.y);
  await checkClosed();
}

async function checkFeedback(browser, base, deliveries, item, { device, width, height }) {
  const context = await browser.newContext({ viewport: { width, height }, reducedMotion: 'reduce' });
  context.setDefaultTimeout(10000);
  const label = `${item.url} ${device} ${width}x${height}`;
  try {
    await interceptAnalytics(context);
    const page = await context.newPage();
    const { errors, feedbackRequests } = monitor(page, base);
    const floating = page.locator('[data-feedback-trigger="floating"]');
    const sheet = page.locator('#nm-feedback-sheet');
    const inline = page.locator('[data-feedback-inline]');
    const type = '[data-feedback-type="wrong_lyrics_match"]';
    const deliveryCount = deliveries.length;

    const navigation = await page.goto(base + item.url, { waitUntil: 'networkidle' });
    assert.equal(navigation.status(), 200);
    assert.equal(await page.locator('html').getAttribute('lang'), item.lang);
    await floating.waitFor({ state: 'visible' });
    assert.equal((await floating.textContent()).trim(), item.feedback);
    await checkHidden(sheet);
    await checkHidden(inline);
    await checkNoOverflow(page);
    await checkEvent(page, 'tool_view', { lang: item.lang, device_type: device });
    assert.deepEqual(feedbackRequests, [], 'Initial load makes no feedback requests');
    assert.deepEqual(errors, [], 'Initial load has no browser or resource errors');

    await search(page, 'Playwright Missing Song', []);
    await checkShortcuts(inline, ['missing_lyrics', 'wrong_lyrics_match', 'feature_request'], item.more);
    await checkEvent(page, 'tool_no_results', {
      result_count: 0, has_results: false, has_synced: false
    });
    let events = await toolEvents(page);
    for (const provider of providers) {
      assert.deepEqual(events.filter(event => event.provider === provider &&
        outcomeEvents.includes(event.name)).map(event => event.name), ['tool_no_results'], provider);
    }
    await checkHidden(sheet);

    await search(page, syncedTrack.trackName, [syncedTrack]);
    await checkShortcuts(inline, ['positive', 'missing_lyrics', 'wrong_lyrics_match', 'download_format'], item.more);
    await page.locator('.lyric-line time').first().waitFor({ state: 'visible' });
    await checkEvent(page, 'tool_success', {
      result_count: 1, has_results: true, has_synced: true
    });
    await checkHidden(sheet);
    assert.deepEqual(feedbackRequests, [], 'Searching makes no feedback requests');

    const shortcut = inline.locator(type);
    await shortcut.click();
    await sheet.waitFor({ state: 'visible' });
    assert.equal(await sheet.locator(type).getAttribute('aria-pressed'), 'true');
    assert(await sheet.locator('#nm-feedback-message').evaluate(node => document.activeElement === node));
    const buttons = sheet.locator('button[data-feedback-type]:visible');
    const types = await buttons.evaluateAll(nodes => nodes.map(node => node.dataset.feedbackType));
    assert.deepEqual(types.sort(), [...feedbackTypes].sort());
    await checkEvent(page, 'tool_feedback_open', { placement: 'results_inline' });

    const email = sheet.getByLabel(item.email, { exact: true });
    assert(await email.isVisible());
    assert.equal(await email.getAttribute('type'), 'email');
    assert.equal(await email.getAttribute('aria-describedby'), 'nm-feedback-email-hint');
    const emailHint = sheet.locator('#nm-feedback-email-hint');
    assert(await emailHint.isVisible());
    assert.equal(await emailHint.textContent(), item.emailHint);

    await email.fill('bad-email');
    await sheet.locator('button[type=submit]').click();
    const error = sheet.getByRole('alert');
    assert(await error.isVisible());
    assert.equal(await error.textContent(), item.invalidEmail);
    assert(await email.evaluate(node => document.activeElement === node));
    assert.deepEqual(feedbackRequests, [], 'Invalid email makes no feedback request');

    // Distinct notes isolate cases in the shared database. The retry uses the same note.
    const message = `Could you review this match? ${privateMarker} (${item.lang}, ${device})`;
    const contactEmail = 'feedback@example.com';
    await email.fill(contactEmail);
    const first = await submitFeedback(page, sheet, message, 201, item.sent, contactEmail);
    assert.equal(await email.inputValue(), '');
    assert.equal(deliveries.length, deliveryCount + 1);
    checkDelivery(deliveries[deliveryCount], item, message);
    await checkEvent(page, 'tool_feedback_submit', {
      placement: 'results_inline', feedback_type: 'wrong_lyrics_match'
    });
    assert(!(await page.evaluate(() => JSON.stringify(window.__toolEvents))).includes(privateMarker),
      'Feedback text stays out of analytics');

    await sheet.getByRole('button', { name: item.again, exact: true }).click();
    assert.equal(await email.inputValue(), '');
    await sheet.locator(type).click();
    assert.equal(await sheet.locator(type).getAttribute('aria-pressed'), 'true');
    await email.fill(contactEmail);
    const repeated = await submitFeedback(page, sheet, message, 200, item.merged, contactEmail);
    assert.equal(repeated.id, first.id);
    assert.equal(deliveries.length, deliveryCount + 1, 'Duplicate feedback sends no additional Feishu request');
    await page.keyboard.press('Escape');
    await checkHidden(sheet);

    await checkFloating(page, floating, sheet);
    events = await toolEvents(page);
    for (const provider of providers) {
      assert.deepEqual(events.filter(event => event.provider === provider &&
        outcomeEvents.includes(event.name)).map(event => event.name), ['tool_no_results', 'tool_success'], provider);
    }
    assert(!JSON.stringify(events).includes(privateMarker), 'Feedback text stays out of analytics after retry');
    assert.deepEqual(feedbackRequests, ['POST', 'POST']);
    assert.deepEqual(errors, [], 'Workflow has no browser or resource errors');
    console.log(`PASS: ${label} feedback, analytics, signed Feishu delivery and deduplication`);
  } catch (error) {
    throw new Error(`${label} feedback test failed`, { cause: error });
  } finally {
    await context.close();
  }
}

(async () => {
  const directory = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-feedback-'));
  const deliveries = [];
  const mock = createFeishuMock(deliveries);
  let site;
  let browser;
  try {
    const listening = once(mock, 'listening');
    mock.listen(Number(process.env.FEEDBACK_MOCK_PORT || 0), host);
    await listening;

    site = startSite(directory, `http://${host}:${mock.address().port}/feishu`);
    const base = await site.ready;
    browser = await chromium.launch({
      headless: true,
      ...(process.env.PLAYWRIGHT_EXECUTABLE_PATH
        ? { executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH }
        : { channel: 'chrome' })
    });

    for (const item of pages) {
      for (const viewport of viewports) {
        await checkFeedback(browser, base, deliveries, item, viewport);
      }
    }
    assert.equal(deliveries.length, pages.length * viewports.length);
  } finally {
    try {
      await browser?.close();
    } finally {
      try {
        await site?.close();
      } finally {
        try {
          if (mock.listening) {
            await new Promise((resolve, reject) => mock.close(error => error ? reject(error) : resolve()));
          }
        } finally {
          await fs.rm(directory, { recursive: true, force: true });
        }
      }
    }
  }
})().catch(error => {
  console.error(error);
  process.exitCode = 1;
});
