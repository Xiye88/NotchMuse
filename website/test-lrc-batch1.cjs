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
const installerPlacement = 'lrc-to-srt-banner';
const providers = ['posthog', 'gtag'];
const workflowEvents = new Set([
  'tool_success', 'tool_export', 'tool_error', 'tool_app_download_click'
]);
const routes = ['lrc-to-srt', 'srt-to-lrc', 'lyrics-to-pdf', 'lrc-tools'];
const languages = [
  { lang: 'en', prefix: '' },
  { lang: 'zh-Hans', prefix: '/zh' }
];
const viewports = [
  { name: 'desktop', width: 1440, height: 900 },
  { name: 'mobile', width: 390, height: 844 }
];
const unpublishedPaths = [
  '/lrc-generator',
  '/lyrics-to-lrc',
  '/lrc-editor',
  '/lrc-player',
  '/guides/what-is-an-lrc-file',
  '/guides/how-to-open-and-play-an-lrc-file',
  '/guides/how-to-create-synced-lyrics-for-a-song'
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

async function readSitemap(browser, base) {
  const page = await browser.newPage();
  try {
    const response = await page.request.get(`${base}/sitemap.xml`, { timeout });
    assert.equal(response.status(), 200, 'sitemap.xml HTTP status');

    const locations = await page.evaluate(xml => {
      const doc = new DOMParser().parseFromString(xml, 'application/xml');
      const namespace = 'http://www.sitemaps.org/schemas/sitemap/0.9';
      if (doc.documentElement.localName !== 'urlset' ||
          doc.documentElement.namespaceURI !== namespace ||
          doc.querySelector('parsererror')) {
        throw new Error('Expected a valid sitemap urlset');
      }

      return [...doc.getElementsByTagNameNS(namespace, 'url')].map(entry => {
        const locs = [...entry.children].filter(element =>
          element.localName === 'loc' && element.namespaceURI === namespace);
        if (locs.length !== 1) throw new Error('Expected one loc per sitemap entry');
        return locs[0].textContent.trim();
      });
    }, await response.text());

    const urls = new Set(locations);
    assert.equal(locations.length, 64, 'Sitemap URL entry count');
    assert.equal(urls.size, 64, 'Sitemap unique URL count');

    const home = locations.find(location => /^https:\/\/(?:www\.)?notchmuse\.com\/$/.test(location));
    assert(home, 'Sitemap contains the production home URL');
    return { origin: new URL(home).origin, urls };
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
    /^https:\/\/(?:[^/]+\.)?(?:googletagmanager\.com|google-analytics\.com|pvuv\.ai)\//,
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

function monitor(page) {
  const errors = [];
  page.on('pageerror', error => errors.push(`JavaScript: ${error.message}`));
  page.on('console', message => {
    if (message.type() === 'error') errors.push(`Console: ${message.text()}`);
  });
  page.on('response', response => {
    if (response.status() >= 400) errors.push(`${response.status()} ${response.url()}`);
  });
  page.on('requestfailed', request => {
    const url = request.url();
    const reason = request.failure()?.errorText;
    if (!/^https?:\/\//.test(url)) return;
    // Chromium can report an aborted navigation when it hands an attachment to the download manager.
    if (url === installerUrl && request.isNavigationRequest() && reason === 'net::ERR_ABORTED') return;
    errors.push(`${reason} ${url}`);
  });
  return errors;
}

async function checkEventSequence(page, expected) {
  if (expected.length > 0) {
    await page.waitForFunction(({ providers, names }) => providers.every(provider =>
      names.every(name => window.__toolEvents.some(event =>
        event.provider === provider && event.name === name
      ))
    ), { providers, names: expected.map(event => event.name) });
  }

  const events = await page.evaluate(() => window.__toolEvents);
  for (const provider of providers) {
    const actual = events.filter(event => event.provider === provider &&
      workflowEvents.has(event.name));
    assert.deepEqual(actual.map(event => event.name), expected.map(event => event.name),
      `${provider} workflow event sequence`);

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
  assert(scrollWidth <= viewportWidth, `Horizontal overflow (${scrollWidth}px > ${viewportWidth}px)`);
}

async function checkPage(page, base, sitemap, item) {
  const response = await page.goto(base + item.url, { waitUntil: 'networkidle' });
  assert.equal(response?.status(), 200, 'Page HTTP status');
  assert.equal(page.url(), base + item.url, 'Final page URL');
  assert.equal(await page.locator('html').getAttribute('lang'), item.lang, 'Page language');

  const canonical = `${sitemap.origin}${item.url}`;
  const en = `${sitemap.origin}/${item.route}/`;
  const zh = `${sitemap.origin}/zh/${item.route}/`;
  const metadata = await page.evaluate(() => ({
    canonicals: [...document.querySelectorAll('link[rel~="canonical"]')]
      .map(link => link.getAttribute('href')),
    alternates: [...document.querySelectorAll('link[rel~="alternate"][hreflang]')]
      .map(link => [link.getAttribute('hreflang'), link.getAttribute('href')]),
    schemas: [...document.querySelectorAll('script[type="application/ld+json"]')]
      .map(script => JSON.parse(script.textContent)),
    faqCount: document.querySelectorAll('.faq details').length,
    inlineScriptCount: document.querySelectorAll('script:not([type="application/ld+json"]):not([src])').length,
    scriptsWithoutDefer: [],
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

  assert.deepEqual(metadata.canonicals, [canonical], 'Self-referencing canonical');
  assert.deepEqual(metadata.alternates.sort(), [
    ['en', en], ['x-default', en], ['zh-Hans', zh]
  ], 'Three hreflang targets');
  assert(sitemap.urls.has(canonical), `Sitemap includes ${canonical}`);

  function schemaNodes(value) {
    if (Array.isArray(value)) return value.flatMap(schemaNodes);
    if (!value || typeof value !== 'object') return [];
    return [value, ...schemaNodes(value['@graph'])];
  }

  const schemas = schemaNodes(metadata.schemas);
  const schemasOfType = type => schemas.filter(node => [node['@type']].flat().includes(type));
  assert(schemasOfType('WebApplication').length > 0, 'WebApplication JSON-LD');
  assert(schemasOfType('BreadcrumbList').length > 0, 'BreadcrumbList JSON-LD');
  if (item.route !== 'lrc-tools') {
    const faqs = schemasOfType('FAQPage');
    assert.equal(faqs.length, 1, 'FAQPage JSON-LD count');
    assert(metadata.faqCount > 0, 'Visible FAQ section has details entries');
    assert(Array.isArray(faqs[0].mainEntity), 'FAQPage mainEntity array');
    assert.equal(faqs[0].mainEntity.length, metadata.faqCount, 'FAQ JSON-LD and DOM entry counts');
  }

  // Scripts injected at runtime (gtag, PostHog) are async by design; check the served HTML.
  const servedHtml = await response.text();
  metadata.scriptsWithoutDefer = [...servedHtml.matchAll(/<script\b([^>]*)>/gi)]
    .filter(([, attrs]) => /\bsrc=/.test(attrs) && !/\bdefer\b/.test(attrs))
    .map(([, attrs]) => attrs.match(/\bsrc="([^"]*)"/)?.[1]);
  assert.equal(metadata.inlineScriptCount, 0, 'Inline script count');
  assert.deepEqual(metadata.scriptsWithoutDefer, [], 'External scripts missing defer');

  const forbidden = metadata.hrefs.filter(({ pathname }) => {
    const normalized = pathname.replace(/%[0-9a-f]{2}/gi, part =>
      String.fromCharCode(Number.parseInt(part.slice(1), 16))
    ).replace(/\/+/g, '/').replace(/\/(?:index\.html)?$/, '').replace(/^\/zh(?=\/)/, '');
    return unpublishedPaths.includes(normalized) ||
      (item.lang === 'zh-Hans' && /^\/guides(?:\/|$)/.test(normalized));
  });
  assert.deepEqual(forbidden.map(({ href }) => href), [], 'Unpublished or disallowed guide links');

  const floating = page.locator('[data-feedback-trigger="floating"]');
  await floating.waitFor({ state: 'visible' });
  assert.equal(await floating.and(page.getByRole('button', { name: /\S/ })).count(), 1,
    'Floating feedback control has an accessible button name');
  const box = await floating.boundingBox();
  const { width, height } = page.viewportSize();
  assert(box && box.x >= width / 2 && box.y >= height / 2 &&
    box.x + box.width <= width && box.y + box.height <= height,
  'Floating feedback control fits in the lower-right of the viewport');

  await checkNoOverflow(page);
}

async function readDownload(page, button, format) {
  const [download] = await Promise.all([
    page.waitForEvent('download'),
    button.click()
  ]);
  assert(download.suggestedFilename().endsWith(`.${format}`),
    `Expected a .${format} download, got ${download.suggestedFilename()}`);
  assert.equal(await download.failure(), null, 'Browser download completed');
  return fs.readFile(await download.path());
}

function normalizeText(bytes) {
  return bytes.toString('utf8').replace(/^\uFEFF/, '').replace(/\r\n/g, '\n');
}

async function waitForOutput(page, selector, fragments) {
  await page.waitForFunction(({ selector, fragments }) => {
    const value = document.querySelector(selector)?.value ?? '';
    return fragments.every(fragment => value.includes(fragment));
  }, { selector, fragments });
  return page.locator(selector).inputValue();
}

async function waitForDisabled(page, selector) {
  await page.locator(`${selector}:disabled`).waitFor({ state: 'visible' });
}

async function checkLrcToSrt(page, item) {
  const source = [
    '[ti:Harbor Lights]',
    '[ar:Playwright Fixture]',
    '[00:01.25]旧码头留下安静的回声',
    '[00:08.10][00:24.00]Every breath is turning with the tide',
    '[00:12.40]我们在午夜寻找自己的方向'
  ].join('\n');
  const action = 'convert_lrc_to_srt';
  const events = [{ name: 'tool_success', props: { action } }];
  const download = page.locator('#lrc-download');

  await page.locator('#lrc-input').fill(source);
  const output = await waitForOutput(page, '#lrc-output', [
    '00:00:08,100 --> ', '00:00:24,000 -->', '旧码头留下安静的回声', 'Every breath is turning with the tide'
  ]);
  assert.match(output, /^00:00:08,100 --> [^\n]+\nEvery breath is turning with the tide$/m);
  assert.match(output, /^00:00:24,000 --> [^\n]+\nEvery breath is turning with the tide$/m);
  await checkEventSequence(page, events);

  assert.equal(normalizeText(await readDownload(page, download, 'srt')), output,
    'Downloaded SRT matches the converted subtitles');
  events.push({ name: 'tool_export', props: { format: 'srt' } });
  await checkEventSequence(page, events);

  await page.locator('#lrc-input').fill('Just plain text without timestamps');
  await waitForDisabled(page, '#lrc-download');
  const status = page.locator('#lrc-status');
  await status.waitFor({ state: 'visible' });
  assert.match(await status.innerText(), item.lang === 'zh-Hans'
    ? /未检测到有效的 LRC 时间戳/
    : /No valid LRC timestamps found/i);
  events.push({ name: 'tool_error', props: { action, error_code: 'invalid_lrc' } });
  await checkEventSequence(page, events);
  return events;
}

async function checkSrtToLrc(page) {
  const source = [
    '1',
    '00:00:01,200 --> 00:00:04,000',
    'The tide brings distant lights back to shore',
    '潮汐把远方的灯光带回岸边',
    '',
    '2',
    '00:00:04,500 --> 00:00:08,750',
    'Every wave remembers where it came from'
  ].join('\n');
  const title = '灯塔 · Harbor Lights';
  const artist = 'Playwright Fixture';
  const action = 'convert_srt_to_lrc';
  const events = [{ name: 'tool_success', props: { action } }];
  const download = page.locator('#srt-download');

  // Set metadata with an empty source so edits to metadata cannot record a successful conversion.
  await page.locator('#srt-clear').click();
  await page.locator('#srt-title').fill(title);
  await page.locator('#srt-artist').fill(artist);
  await page.locator('#srt-input').fill(source);
  const output = await waitForOutput(page, '#srt-output', [
    `[ti:${title}]`, `[ar:${artist}]`, '[00:01.20]', '潮汐把远方的灯光带回岸边'
  ]);
  assert.match(output, /^\[00:01\.20\]The tide brings distant lights back to shore 潮汐把远方的灯光带回岸边$/m);
  assert.match(output, /^\[00:04\.50\]Every wave remembers where it came from$/m);
  await checkEventSequence(page, events);

  assert.equal(normalizeText(await readDownload(page, download, 'lrc')), output,
    'Downloaded LRC matches the converted lyrics and metadata');
  events.push({ name: 'tool_export', props: { format: 'lrc' } });
  await checkEventSequence(page, events);

  await page.locator('#srt-input').fill('Not an SRT file');
  await waitForDisabled(page, '#srt-download');
  events.push({ name: 'tool_error', props: { action, error_code: 'invalid_srt' } });
  await checkEventSequence(page, events);
  return events;
}

async function checkLyricsToPdf(page) {
  const lyrics = [
    '海风把城市的灯光吹向远方 · The sea carries city lights away',
    '旧码头留下安静的回声 · Old piers keep every quiet echo',
    '我们在夜色里听见城市呼吸 · We hear the city breathing in the dark',
    '把明天写在温柔的纸上 · Write tomorrow on a softer page'
  ];
  const source = Array.from({ length: 64 }, (_, index) =>
    `${index + 1}. ${lyrics[index % lyrics.length]}`
  ).join('\n');
  const action = 'generate_pdf';
  const events = [{ name: 'tool_success', props: { action, line_count: 64 } }];
  const input = page.locator('#pdf-input');
  const preview = page.locator('#pdf-preview');
  const download = page.locator('#pdf-download');

  await input.fill(source);
  // The default sample may already span multiple pages. Wait for the edited input's render.
  await checkEventSequence(page, events);
  await page.waitForFunction(() =>
    Number(document.querySelector('#pdf-preview')?.dataset.pageCount) >= 2);
  const previewPageCount = Number(await preview.getAttribute('data-page-count'));
  assert.equal(await preview.locator('canvas').count(), previewPageCount,
    'Preview canvas count matches the page count');

  const bytes = await readDownload(page, download, 'pdf');
  assert.equal(bytes.subarray(0, 8).toString('ascii'), '%PDF-1.4', 'PDF binary header');
  const pdf = bytes.toString('latin1');
  assert.match(pdf, /%%EOF\s*$/, 'PDF end-of-file marker');
  const pageObjects = pdf.match(/\/Type \/Page\b/g) ?? [];
  assert(pageObjects.length >= 2, 'PDF contains at least two /Page objects');
  assert.equal(pageObjects.length, previewPageCount, 'PDF /Page object count matches the preview');
  assert.match(pdf, /\/Type \/Pages\b/, 'PDF contains a separate page tree');
  events.push({ name: 'tool_export', props: { format: 'pdf' } });
  await checkEventSequence(page, events);

  await page.locator('#pdf-clear').click();
  await waitForDisabled(page, '#pdf-download');
  assert.equal(await input.inputValue(), '', 'PDF input is cleared');
  assert.equal(await preview.getAttribute('data-page-count'), '0', 'Cleared PDF page count');
  events.push({ name: 'tool_error', props: { action, error_code: 'empty_input' } });
  await checkEventSequence(page, events);
  return events;
}

async function checkInstallerClick(context, page, events) {
  await context.route(installerUrl, route => route.fulfill({
    status: 200,
    contentType: 'application/octet-stream',
    headers: { 'Content-Disposition': 'attachment; filename="NotchMuse.dmg"' },
    body: 'Playwright installer fixture'
  }));

  const mac = page.locator(
    `[data-download-placement="${installerPlacement}"][data-platform="mac"]`
  );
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
    props: { placement: installerPlacement, platform: 'mac' }
  });
  await checkEventSequence(page, events);
}

const workflows = {
  'lrc-to-srt': checkLrcToSrt,
  'srt-to-lrc': checkSrtToLrc,
  'lyrics-to-pdf': checkLyricsToPdf
};

async function checkCase(browser, base, sitemap, item, viewport) {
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
    const page = await context.newPage();
    const errors = monitor(page);

    await checkPage(page, base, sitemap, item);
    assert.deepEqual(errors, [], 'Initial page load has no browser or resource errors');
    await checkEventSequence(page, []);

    const workflow = workflows[item.route];
    const events = workflow ? await workflow(page, item) : [];
    if (item.url === '/lrc-to-srt/' && name === 'desktop') {
      await checkInstallerClick(context, page, events);
    }

    await page.waitForLoadState('networkidle');
    await checkEventSequence(page, events);
    await checkNoOverflow(page);
    assert.deepEqual(errors, [], 'Page and workflow have no browser or resource errors');
    console.log(`PASS ${label}`);
  } catch (error) {
    throw new Error(`${label} failed`, { cause: error });
  } finally {
    await context.close();
  }
}

async function main() {
  const directory = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-lrc-batch1-'));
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
    const sitemap = await readSitemap(browser, base);

    for (const route of routes) {
      for (const { lang, prefix } of languages) {
        const item = { route, lang, url: `${prefix}/${route}/` };
        for (const viewport of viewports) {
          await checkCase(browser, base, sitemap, item, viewport);
        }
      }
    }
    console.log('PASS Issue #11 batch 1: 8 URLs, 2 viewports, 64 unique sitemap URLs');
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
