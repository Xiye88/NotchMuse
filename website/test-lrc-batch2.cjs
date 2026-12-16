const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const fs = require('node:fs/promises');
const os = require('node:os');
const path = require('node:path');
const { chromium } = require('playwright');

const repo = path.resolve(__dirname, '..');
const host = '127.0.0.1';
const timeout = 10000;
const installerUrl = 'https://dl.notchmuse.com/latest/NotchMuse.dmg';
const providers = ['posthog', 'gtag'];
const workflowEvents = new Set([
  'tool_success', 'tool_export', 'tool_app_download_click'
]);
const languages = [
  { lang: 'en', prefix: '' },
  { lang: 'zh-Hans', prefix: '/zh' }
];
const viewports = [
  { name: 'desktop', width: 1280, height: 800 },
  { name: 'mobile', width: 390, height: 844 }
];
const toolRoutes = ['lrc-generator', 'lyrics-to-lrc', 'lrc-editor'];
const guideUrl = '/guides/what-is-an-lrc-file/';
const unpublishedPaths = new Set([
  '/lrc-player',
  '/zh/lrc-player',
  '/guides/how-to-open-and-play-an-lrc-file',
  '/guides/how-to-create-synced-lyrics-for-a-song'
]);
const lyrics = [
  '海风把城市的灯光吹向远方',
  'Old piers keep every quiet echo',
  '我们在夜色里听见城市呼吸'
];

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

function startSite(directory) {
  const child = spawn('python3', [
    '-B', '-u', '-c', launchSite, path.join(repo, 'scripts/vps/site_server.py'), __dirname
  ], {
    cwd: repo,
    env: {
      ...process.env,
      NOTCHMUSE_RELEASE_DIR: __dirname,
      NOTCHMUSE_FEEDBACK_DB: path.join(directory, 'feedback.sqlite'),
      NOTCHMUSE_FEEDBACK_SYNC_DELIVERY: '1',
      NOTCHMUSE_FEEDBACK_TRANSLATE_ZH: '0',
      NO_PROXY: '127.0.0.1,localhost',
      no_proxy: '127.0.0.1,localhost'
    },
    stdio: ['ignore', 'pipe', 'pipe']
  });

  let stdout = '';
  let stderr = '';
  child.stdout.setEncoding('utf8');
  child.stderr.setEncoding('utf8');
  child.stderr.on('data', chunk => {
    stderr = (stderr + chunk).slice(-8000);
  });

  const stopped = new Promise(resolve => child.once('close', resolve));
  const ready = new Promise((resolve, reject) => {
    const timer = setTimeout(() => {
      reject(new Error(`Timed out starting site_server.py\n${stdout}\n${stderr}`));
    }, 15000);

    child.once('error', error => {
      clearTimeout(timer);
      reject(error);
    });
    child.once('close', (code, signal) => {
      clearTimeout(timer);
      reject(new Error(`site_server.py exited (${code ?? signal})\n${stdout}\n${stderr}`));
    });
    child.stdout.on('data', chunk => {
      stdout = (stdout + chunk).slice(-8000);
      const match = stdout.match(/^PLAYWRIGHT_SITE_PORT=(\d+)\r?$/m);
      if (match) {
        clearTimeout(timer);
        resolve(`http://${host}:${match[1]}`);
      }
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

async function readProductionOrigin(browser, base) {
  const page = await browser.newPage();
  try {
    const response = await page.request.get(`${base}/sitemap.xml`, { timeout });
    assert.equal(response.status(), 200, 'sitemap.xml HTTP status');
    const home = await page.evaluate(xml => {
      const doc = new DOMParser().parseFromString(xml, 'application/xml');
      const namespace = 'http://www.sitemaps.org/schemas/sitemap/0.9';
      return [...doc.getElementsByTagNameNS(namespace, 'loc')]
        .map(node => node.textContent.trim())
        .find(url => /^https:\/\/(?:www\.)?notchmuse\.com\/$/.test(url));
    }, await response.text());
    assert(home, 'Sitemap contains the production home URL');
    return new URL(home).origin;
  } finally {
    await page.close();
  }
}

async function interceptAnalytics(context) {
  await context.route('**/cdn-cgi/trace', route => route.fulfill({
    status: 200,
    contentType: 'text/plain',
    body: 'loc=US\n'
  }));
  await context.route(
    /^https:\/\/(?:[^/]+\.)?(?:googletagmanager\.com|google-analytics\.com|googlesyndication\.com|pvuv\.ai)\//,
    route => route.fulfill({ status: 200, contentType: 'application/javascript', body: '' })
  );
  await context.route('**/t/static/array.js', route => route.fulfill({
    status: 200,
    contentType: 'application/javascript',
    body: `window.posthog = {
      init() {},
      capture(name, props) { window.__captureToolEvent('posthog', name, props); }
    };`
  }));
  await context.addInitScript(() => {
    window.__toolEvents = [];
    window.__captureToolEvent = (provider, name, props) => {
      if (typeof name === 'string' && name.startsWith('tool_')) {
        window.__toolEvents.push({ provider, name, props: structuredClone(props) });
      }
    };

    let gtag;
    Object.defineProperty(window, 'gtag', {
      configurable: true,
      get: () => gtag,
      set: next => {
        gtag = (command, name, ...args) => {
          if (command === 'event') window.__captureToolEvent('gtag', name, args[0]);
          return next(command, name, ...args);
        };
      }
    });
  });
}

async function checkEventSequence(page, expected) {
  const names = expected.map(event => event.name);
  if (names.length) {
    await page.waitForFunction(({ providers, names }) => providers.every(provider =>
      names.every(name => window.__toolEvents.some(event =>
        event.provider === provider && event.name === name
      ))
    ), { providers, names });
  }

  const events = await page.evaluate(() => window.__toolEvents);
  for (const provider of providers) {
    const actual = events.filter(event => event.provider === provider &&
      workflowEvents.has(event.name));
    assert.deepEqual(actual.map(event => event.name), names, `${provider} workflow event sequence`);
    for (const [index, { name, props }] of expected.entries()) {
      for (const [key, value] of Object.entries(props)) {
        assert.equal(actual[index].props?.[key], value, `${provider} ${name}.${key}`);
      }
    }
  }
}

async function checkNoOverflow(page) {
  const { scrollWidth, viewportWidth } = await page.evaluate(() => ({
    scrollWidth: document.documentElement.scrollWidth,
    viewportWidth: innerWidth
  }));
  assert(scrollWidth <= viewportWidth + 1,
    `Horizontal overflow (${scrollWidth}px > ${viewportWidth}px + 1px)`);
}

async function checkPage(page, base, origin, item) {
  const response = await page.goto(base + item.url, { waitUntil: 'networkidle' });
  assert.equal(response?.status(), 200, 'Page HTTP status');
  assert.equal(page.url(), base + item.url, 'Final page URL');
  assert.equal(await page.locator('html').getAttribute('lang'), item.lang, 'Page language');

  const metadata = await page.evaluate(() => ({
    canonicals: [...document.querySelectorAll('link[rel~="canonical"]')]
      .map(link => link.getAttribute('href')),
    alternates: [...document.querySelectorAll('link[rel~="alternate"][hreflang]')]
      .map(link => [link.getAttribute('hreflang'), link.getAttribute('href')]),
    schemas: [...document.querySelectorAll('script[type="application/ld+json"]')]
      .map(script => JSON.parse(script.textContent)),
    hrefs: [...document.querySelectorAll('[href]')].flatMap(element => {
      const href = element.getAttribute('href');
      try {
        const url = new URL(href, document.baseURI);
        return ['http:', 'https:'].includes(url.protocol) ? [{ href, pathname: url.pathname }] : [];
      } catch {
        return [];
      }
    })
  }));

  const isGuide = item.url === guideUrl;
  const isTool = toolRoutes.includes(item.route);
  if (isGuide || isTool) {
    assert.deepEqual(metadata.canonicals, [origin + item.url], 'Self-referencing canonical');
    assert.equal(metadata.schemas.length, 3, 'JSON-LD block count');
    const types = metadata.schemas.flatMap(schema => [schema['@type']].flat()).sort();
    assert.deepEqual(types, ['BreadcrumbList', 'FAQPage', isGuide ? 'Article' : 'WebApplication'].sort(),
      'JSON-LD schema types');
  }

  if (isTool) {
    const en = `${origin}/${item.route}/`;
    const zh = `${origin}/zh/${item.route}/`;
    assert.deepEqual(metadata.alternates.sort(), [
      ['en', en], ['x-default', en], ['zh-Hans', zh]
    ], 'Three hreflang targets');
    await page.locator('.nm-feedback-fab').waitFor({ state: 'visible' });
  }

  const forbidden = metadata.hrefs.filter(({ pathname }) => {
    const normalized = pathname.replace(/%[0-9a-f]{2}/gi, part =>
      String.fromCharCode(Number.parseInt(part.slice(1), 16))
    ).replace(/\/+/g, '/').replace(/\/index\.html$/, '').replace(/\/$/, '');
    return unpublishedPaths.has(normalized) ||
      (item.lang === 'zh-Hans' && /^\/guides(?:\/|$)/.test(normalized)) ||
      (isGuide && /^\/zh(?:\/|$)/.test(normalized));
  });
  assert.deepEqual(forbidden.map(({ href }) => href), [], 'Unpublished or disallowed links');

  if (isGuide) {
    const heading = page.locator('h1');
    await heading.waitFor({ state: 'visible' });
    assert.match(await heading.innerText(), /what is an lrc file/i, 'Guide heading');
    const figure = page.locator('figure').filter({ has: page.locator('img') }).first();
    await figure.waitFor({ state: 'visible' });
    assert.equal(await page.locator('figure[data-demo], figure [data-demo]').count(), 0,
      'Guide figures have no interactive demo');
  }

  await checkNoOverflow(page);
}

async function waitForDisabled(page, selector) {
  await page.locator(`${selector}:disabled`).waitFor({ state: 'visible' });
}

async function checkError(page, selector, message) {
  const status = page.locator(`${selector}[data-state="error"]`);
  await status.waitFor({ state: 'visible' });
  assert.match(await status.innerText(), message, 'Visible error message');
}

async function waitForOutput(page, selector, lines) {
  await page.waitForFunction(({ selector, lines }) => {
    const actual = document.querySelector(selector)?.value.split(/\r?\n/) ?? [];
    return lines.every(line => actual.includes(line));
  }, { selector, lines });
  return page.locator(selector).inputValue();
}

async function checkLrcDownload(page, selector, output) {
  const [download] = await Promise.all([
    page.waitForEvent('download'),
    page.locator(selector).click()
  ]);
  assert.match(download.suggestedFilename(), /\.lrc$/i, 'LRC download filename');
  assert.equal(await download.failure(), null, 'Browser download completed');

  const bytes = await fs.readFile(await download.path());
  const normalizeText = text => text.replace(/^\uFEFF/, '').replace(/\r\n/g, '\n');
  assert.equal(normalizeText(bytes.toString('utf8')), normalizeText(output),
    'Downloaded LRC matches the displayed output');
}

async function setWavInput(page) {
  const wav = await page.evaluate(async () => {
    const sampleRate = 8000;
    const sampleCount = sampleRate;
    const bytesPerSample = 2;
    const dataSize = sampleCount * bytesPerSample;
    const buffer = new ArrayBuffer(44 + dataSize);
    const view = new DataView(buffer);
    const writeTag = (offset, tag) => {
      for (const [index, character] of [...tag].entries()) {
        view.setUint8(offset + index, character.charCodeAt(0));
      }
    };

    writeTag(0, 'RIFF');
    view.setUint32(4, buffer.byteLength - 8, true);
    writeTag(8, 'WAVE');
    writeTag(12, 'fmt ');
    view.setUint32(16, 16, true);
    view.setUint16(20, 1, true);
    view.setUint16(22, 1, true);
    view.setUint32(24, sampleRate, true);
    view.setUint32(28, sampleRate * bytesPerSample, true);
    view.setUint16(32, bytesPerSample, true);
    view.setUint16(34, 16, true);
    writeTag(36, 'data');
    view.setUint32(40, dataSize, true);

    for (let sample = 0; sample < sampleCount; sample += 1) {
      const amplitude = Math.round(4000 * Math.sin(2 * Math.PI * 440 * sample / sampleRate));
      view.setInt16(44 + sample * bytesPerSample, amplitude, true);
    }

    const blob = new Blob([buffer], { type: 'audio/wav' });
    return { mimeType: blob.type, bytes: Array.from(new Uint8Array(await blob.arrayBuffer())) };
  });

  await page.locator('#lrcgen-audio-file').setInputFiles({
    name: 'one-second-tone.wav',
    mimeType: wav.mimeType,
    buffer: Buffer.from(wav.bytes)
  });
  await page.waitForFunction(() => {
    const audio = document.querySelector('#lrcgen-audio');
    return audio?.readyState >= 1 && !audio.error;
  });
  assert.equal(await page.locator('#lrcgen-audio').evaluate(audio => audio.duration), 1,
    'Browser decoded a one-second WAV');
}

async function seekAudio(page, time) {
  await page.locator('#lrcgen-audio').evaluate((audio, time) => {
    audio.pause();
    audio.currentTime = time;
  }, time);
  await page.waitForFunction(time => {
    const audio = document.querySelector('#lrcgen-audio');
    return !audio.seeking && Math.abs(audio.currentTime - time) < 0.005;
  }, time);
}

async function checkInstallerClick(context, page, events) {
  await context.route(installerUrl, route => route.fulfill({
    status: 200,
    contentType: 'application/octet-stream',
    headers: { 'Content-Disposition': 'attachment; filename="NotchMuse.dmg"' },
    body: 'Playwright installer fixture'
  }));

  const mac = page.locator(
    `a[href="${installerUrl}"][data-download-placement][data-platform="mac"]:visible`
  ).first();
  const placement = await mac.getAttribute('data-download-placement');
  assert.match(placement ?? '', /\S/, 'Installer link has an analytics placement');

  const [request] = await Promise.all([
    context.waitForEvent('request', {
      predicate: request => request.url() === installerUrl,
      timeout
    }),
    mac.click()
  ]);
  assert.equal(request.method(), 'GET', 'Installer request method');

  events.push({
    name: 'tool_app_download_click',
    props: { placement, platform: 'mac' }
  });
  await checkEventSequence(page, events);
}

async function checkGenerator(page, item, context) {
  const input = page.locator('#lrcgen-lyrics-input');
  const stamp = page.locator('#lrcgen-stamp-btn');
  const isZh = item.lang === 'zh-Hans';

  await input.fill(lyrics.join('\n'));
  await page.locator('#lrcgen-load-lines').click();
  assert.equal(await page.locator('#lrcgen-line-list .lrcgen-row').count(), 3,
    'Generator loaded all three lyric lines');

  await stamp.click();
  await checkError(page, '#lrcgen-stats', isZh ? /请先加载音频/ : /load an audio file first/i);
  await waitForDisabled(page, '#lrcgen-download');
  await checkEventSequence(page, []);

  await setWavInput(page);
  await seekAudio(page, 0.25);
  await stamp.click();
  await seekAudio(page, 0.75);
  await stamp.click();

  const expected = [`[00:00.25]${lyrics[0]}`, `[00:00.75]${lyrics[1]}`];
  const output = await waitForOutput(page, '#lrcgen-output', expected);
  assert.deepEqual(output.split(/\r?\n/).filter(line => /^\[\d/.test(line)), expected,
    'Generator output contains the two stamped lyric lines in order');
  const events = [{ name: 'tool_success', props: { action: 'generate_lrc' } }];
  await checkEventSequence(page, events);

  await checkLrcDownload(page, '#lrcgen-download', output);
  events.push({ name: 'tool_export', props: { format: 'lrc' } });
  await checkEventSequence(page, events);
  await checkInstallerClick(context, page, events);

  await input.fill('');
  await waitForDisabled(page, '#lrcgen-download');
  await page.locator('#lrcgen-load-lines').click();
  await checkError(page, '#lrcgen-stats', isZh ? /请输入或导入歌词/ : /enter or import lyrics/i);
  assert.equal(await input.inputValue(), '', 'Generator lyrics input is empty');
  assert.equal(await page.locator('#lrcgen-output').inputValue(), '', 'Generator output is cleared');
  return events;
}

async function checkLyricsToLrc(page, item) {
  const notice = page.locator('.lrc-draft-notice');
  await notice.waitFor({ state: 'visible' });
  assert.match(await notice.innerText(), /\S/, 'Estimated draft notice has visible text');

  // Set timing before entering lyrics so the debounce records one successful conversion.
  await page.locator('#l2l-start').fill('5');
  await page.locator('#l2l-interval').fill('3.5');
  await page.locator('#l2l-input').fill(lyrics.join('\n'));

  const expected = [
    `[00:05.00]${lyrics[0]}`,
    `[00:08.50]${lyrics[1]}`,
    `[00:12.00]${lyrics[2]}`
  ];
  const output = await waitForOutput(page, '#l2l-output', expected);
  assert.deepEqual(output.split(/\r?\n/).filter(line => /^\[\d/.test(line)), expected,
    'Draft timestamps follow the specified start and interval');
  const events = [{ name: 'tool_success', props: { action: 'estimate_lrc' } }];
  await checkEventSequence(page, events);

  await checkLrcDownload(page, '#l2l-download', output);
  events.push({ name: 'tool_export', props: { format: 'lrc' } });
  await checkEventSequence(page, events);

  for (const interval of ['0', '-2']) {
    await page.locator('#l2l-interval').fill(interval);
    await waitForDisabled(page, '#l2l-download');
    await checkError(page, '#l2l-stats', item.lang === 'zh-Hans'
      ? /每行间隔必须大于 0/
      : /interval must be greater than 0/i);
  }
  return events;
}

async function checkEditor(page, item) {
  const source = [
    '[ti:夜航灯塔 · Midnight Lighthouse]',
    `[00:01.25]${lyrics[0]}`,
    `[00:04.20]${lyrics[1]}`,
    `[00:08.10]${lyrics[2]}`
  ].join('\n');
  const input = page.locator('#lrced-raw-input');
  const load = page.locator('#lrced-load-btn');
  const firstRow = page.locator('#lrced-rows .lrced-row').first();
  const edited = '海风把最后一盏灯吹向远方';

  await input.fill(source);
  await load.click();
  await waitForOutput(page, '#lrced-output', [`[00:01.25]${lyrics[0]}`]);

  await firstRow.locator('.lrced-text-input').fill(edited);
  const editedOutput = await waitForOutput(page, '#lrced-output', [`[00:01.25]${edited}`]);
  assert(!editedOutput.includes(lyrics[0]), 'Editor replaces the original first lyric line');

  await firstRow.getByRole('button', { name: '+0.5s', exact: true }).click();
  await waitForOutput(page, '#lrced-output', [`[00:01.75]${edited}`, `[00:04.20]${lyrics[1]}`]);

  await page.locator('#lrced-shift-ms').fill('200');
  await page.locator('#lrced-apply-shift').click();
  const expected = [
    `[00:01.95]${edited}`,
    `[00:04.40]${lyrics[1]}`,
    `[00:08.30]${lyrics[2]}`
  ];
  const output = await waitForOutput(page, '#lrced-output', expected);
  assert.deepEqual(output.split(/\r?\n/).filter(line => /^\[\d/.test(line)), expected,
    'Batch shift adds 200 milliseconds to every timestamp');
  const events = [{ name: 'tool_success', props: { action: 'edit_lrc' } }];
  await checkEventSequence(page, events);

  await checkLrcDownload(page, '#lrced-download', output);
  events.push({ name: 'tool_export', props: { format: 'lrc' } });
  await checkEventSequence(page, events);

  await input.fill(lyrics.join('\n'));
  await load.click();
  await waitForDisabled(page, '#lrced-download');
  await checkError(page, '#lrced-stats', item.lang === 'zh-Hans'
    ? /未检测到有效的 LRC 时间戳/
    : /no valid LRC timestamps/i);

  await input.fill(source);
  await load.click();
  await waitForOutput(page, '#lrced-output', [`[00:01.25]${lyrics[0]}`]);
  await page.locator('#lrced-download:enabled').waitFor({ state: 'visible' });
  events.push({ name: 'tool_success', props: { action: 'edit_lrc' } });

  await firstRow.locator('.lrced-time-input').fill('bad-time');
  await firstRow.locator('.lrced-time-input.is-invalid').waitFor({ state: 'visible' });
  await waitForDisabled(page, '#lrced-download');
  await checkError(page, '#lrced-stats', item.lang === 'zh-Hans'
    ? /时间戳格式无效/
    : /invalid timestamp/i);
  return events;
}

const workflows = {
  'lrc-generator': checkGenerator,
  'lyrics-to-lrc': checkLyricsToLrc,
  'lrc-editor': checkEditor
};

async function checkCase(browser, base, origin, item, viewport) {
  const { name, width, height } = viewport;
  const label = `${item.url} ${name} ${width}x${height}`;
  const context = await browser.newContext({
    viewport: { width, height },
    reducedMotion: 'reduce',
    acceptDownloads: true
  });
  context.setDefaultTimeout(timeout);

  try {
    await interceptAnalytics(context);
    const errors = [];
    context.on('page', page => {
      page.on('pageerror', error => errors.push(`JavaScript: ${error.message}`));
    });
    context.on('console', message => {
      if (message.type() === 'error') errors.push(`Console: ${message.text()}`);
    });
    const page = await context.newPage();

    await checkPage(page, base, origin, item);
    assert.deepEqual(errors, [], 'Initial page load has no browser errors');
    await checkEventSequence(page, []);

    const workflow = workflows[item.route];
    const events = workflow ? await workflow(page, item, context) : [];
    await page.waitForLoadState('networkidle');
    await checkEventSequence(page, events);
    await checkNoOverflow(page);
    assert.deepEqual(errors, [], 'Page and workflow have no browser errors');
    console.log(`PASS ${label}`);
  } catch (error) {
    throw new Error(`${label} failed`, { cause: error });
  } finally {
    await context.close();
  }
}

async function main() {
  const directory = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-lrc-batch2-'));
  let site;
  let browser;

  try {
    site = startSite(directory);
    const base = await site.ready;
    browser = await chromium.launch({
      headless: true,
      ...(process.env.PLAYWRIGHT_EXECUTABLE_PATH
        ? { executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH }
        : { channel: 'chrome' })
    });
    const origin = await readProductionOrigin(browser, base);
    const items = [...toolRoutes, 'lrc-tools'].flatMap(route =>
      languages.map(({ lang, prefix }) => ({ route, lang, url: `${prefix}/${route}/` }))
    );
    items.push({ lang: 'en', url: guideUrl });

    for (const item of items) {
      for (const viewport of viewports) {
        await checkCase(browser, base, origin, item, viewport);
      }
    }
    console.log('PASS Issue #11 batch 2: 9 URLs, 2 viewports');
  } finally {
    try {
      await browser?.close();
    } finally {
      try {
        await site?.close();
      } finally {
        await fs.rm(directory, { recursive: true, force: true });
      }
    }
  }
}

main().catch(error => {
  console.error(error);
  process.exitCode = 1;
});
