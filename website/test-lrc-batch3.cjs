const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const fs = require('node:fs/promises');
const os = require('node:os');
const path = require('node:path');
const { chromium } = require('playwright');

const repo = path.resolve(__dirname, '..');
const host = '127.0.0.1';
const viewports = [
  { name: 'desktop', width: 1440, height: 900 },
  { name: 'mobile', width: 390, height: 844 }
];

function buildSilentWav(seconds = 2, sampleRate = 8000) {
  const numSamples = Math.floor(seconds * sampleRate);
  const dataSize = numSamples * 2;
  const buf = Buffer.alloc(44 + dataSize);
  buf.write('RIFF', 0);
  buf.writeUInt32LE(36 + dataSize, 4);
  buf.write('WAVEfmt ', 8);
  buf.writeUInt32LE(16, 16);
  buf.writeUInt16LE(1, 20);
  buf.writeUInt16LE(1, 22);
  buf.writeUInt32LE(sampleRate, 24);
  buf.writeUInt32LE(sampleRate * 2, 28);
  buf.writeUInt16LE(2, 32);
  buf.writeUInt16LE(16, 34);
  buf.write('data', 36);
  buf.writeUInt32LE(dataSize, 40);
  return buf;
}

const launchSite = `
import http.server, runpy, socketserver, sys
from pathlib import Path
site_script = Path(sys.argv[1]).resolve()
website = str(Path(sys.argv[2]).resolve())
sys.path.insert(0, str(site_script.parent))
sys.argv = [str(site_script)]
import feedback_ingest
feedback_ingest.start_delivery_worker = lambda: None
orig_bind = socketserver.TCPServer.server_bind
orig_act = socketserver.TCPServer.server_activate
orig_init = http.server.SimpleHTTPRequestHandler.__init__
def bind(s): s.server_address = ("127.0.0.1", 0); orig_bind(s)
def act(s): orig_act(s); print(f"PORT={s.server_address[1]}", flush=True)
def init(h, *a, directory=None, **kw): orig_init(h, *a, directory=website, **kw)
socketserver.TCPServer.server_bind = bind
socketserver.TCPServer.server_activate = act
http.server.SimpleHTTPRequestHandler.__init__ = init
runpy.run_path(str(site_script), run_name="__main__")
`;

function startSite(dir) {
  const child = spawn('python3', ['-B', '-u', '-c', launchSite, path.join(repo, 'scripts/vps/site_server.py'), __dirname], {
    cwd: repo,
    env: {
      ...process.env,
      NOTCHMUSE_RELEASE_DIR: __dirname,
      NOTCHMUSE_FEEDBACK_DB: path.join(dir, 'feedback.sqlite'),
      NOTCHMUSE_FEEDBACK_SYNC_DELIVERY: '1',
      NOTCHMUSE_FEEDBACK_TRANSLATE_ZH: '0',
      NO_PROXY: '127.0.0.1,localhost',
      no_proxy: '127.0.0.1,localhost'
    },
    stdio: ['ignore', 'pipe', 'pipe']
  });
  return new Promise((resolve, reject) => {
    let out = '', err = '';
    const timer = setTimeout(() => reject(new Error(`Server timeout\n${out}\n${err}`)), 15000);
    child.stderr.on('data', d => { err += d; });
    child.stdout.on('data', d => {
      out += d;
      const m = out.match(/PORT=(\d+)/);
      if (m) {
        clearTimeout(timer);
        resolve({ baseUrl: `http://${host}:${m[1]}`, stop: () => child.kill('SIGTERM') });
      }
    });
  });
}

async function stubExternals(page) {
  await page.route('https://www.googletagmanager.com/**', r => r.fulfill({ status: 200, contentType: 'application/javascript', body: '' }));
  await page.route('**/posthog-init.js*', r => r.fulfill({ status: 200, contentType: 'application/javascript', body: '' }));
  await page.route('https://pagead2.googlesyndication.com/**', r => r.fulfill({ status: 200, contentType: 'application/javascript', body: '' }));
  await page.route('https://www.pvuv.ai/**', r => r.fulfill({ status: 200, contentType: 'application/javascript', body: '' }));
  await page.route('https://in.pvuv.ai/**', r => r.fulfill({ status: 200, body: '' }));
  await page.route('https://us-assets.i.posthog.com/**', r => r.fulfill({ status: 200, contentType: 'application/javascript', body: '' }));
  await page.route('https://us.i.posthog.com/**', r => r.fulfill({ status: 200, body: '{}' }));
  await page.route('https://dl.notchmuse.com/**', r => r.fulfill({ status: 200, contentType: 'application/octet-stream', body: 'ok' }));
  await page.route('**/cdn-cgi/trace', r => r.fulfill({ status: 200, contentType: 'text/plain', body: 'loc=US\n' }));
}

async function main() {
  const tmpDir = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-b3-'));
  const wavPath = path.join(tmpDir, 'sample-2s.wav');
  await fs.writeFile(wavPath, buildSilentWav(2));
  const server = await startSite(tmpDir);
  const browser = await chromium.launch({
    headless: true,
    executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH || undefined
  });

  try {
    const context = await browser.newContext({ acceptDownloads: true });
    const page = await context.newPage();
    await stubExternals(page);

    const pageErrors = [];
    page.on('pageerror', e => pageErrors.push(e.message));

    // 1. Test EN & ZH LRC Player full workflow + error states + separated events
    for (const { url, isZh } of [{ url: '/lrc-player/', isZh: false }, { url: '/zh/lrc-player/', isZh: true }]) {
      const events = [];
      await page.addInitScript(() => {
        window.__nmEvents = [];
        window.gtag = (...args) => { if (args[0] === 'event') window.__nmEvents.push({ provider: 'gtag', name: args[1], props: args[2] }); };
        window.posthog = { capture: (name, props) => window.__nmEvents.push({ provider: 'posthog', name, props }) };
      });
      await page.setViewportSize(viewports[0]);
      const res = await page.goto(server.baseUrl + url, { waitUntil: 'domcontentloaded' });
      assert.equal(res.status(), 200, `HTTP 200 for ${url}`);
      await page.waitForSelector('#lrc-player-input');
      assert.ok(await page.locator('.nm-feedback-fab').count() >= 1, `Feedback FAB present on ${url}`);
      assert.ok(await page.locator('footer .footer-disclaimer').count() >= 1, `Footer disclaimer on ${url}`);
      if (isZh) {
        const enGuides = await page.locator('a[href^="/guides/"]').count();
        assert.equal(enGuides, 0, 'No English /guides/ links on ZH lrc-player');
      }

      // Error state 1: invalid LRC without timestamps
      await page.fill('#lrc-player-input', 'Just plain lyrics without timestamps\nSecond line');
      await page.waitForFunction(() => !document.getElementById('lrc-player-error').hidden);
      assert.equal(await page.locator('#lrc-player-export').isDisabled(), true, 'Export disabled on invalid LRC');

      // Load valid LRC matching 2s WAV
      const validLrc = '[ti:Harbor Test]\n[ar:NotchMuse]\n[00:00.20]First line\n[00:00.80]Second line\n[00:01.40]Third line';
      await page.fill('#lrc-player-input', validLrc);
      await page.waitForFunction(() => document.querySelectorAll('#lrc-stage .lrc-stage-line').length === 3);
      assert.equal(await page.locator('#lrc-player-error').isHidden(), true, 'Error hidden on valid LRC');

      // Error state 2: click line without audio -> no_audio error
      await page.locator('#lrc-stage .lrc-stage-line').nth(1).click();
      await page.waitForFunction(() => !document.getElementById('lrc-player-error').hidden);

      // Load real 2s WAV audio
      await page.setInputFiles('#lrc-audio-file', wavPath);
      await page.waitForFunction(() => {
        const a = document.getElementById('lrc-player-audio');
        return a && a.readyState >= 1 && Number.isFinite(a.duration) && a.duration > 1.5;
      });

      // Click second line -> seeks to ~0.8s and highlights line 1
      await page.locator('#lrc-stage .lrc-stage-line').nth(1).click();
      await page.waitForFunction(() => {
        const a = document.getElementById('lrc-player-audio');
        const active = document.querySelector('#lrc-stage .lrc-stage-line.is-active');
        return a.currentTime >= 0.7 && active && active.dataset.index === '1';
      });

      // Apply +200ms offset and export .lrc
      await page.click('#lrc-offset-plus-200');
      assert.equal((await page.locator('#lrc-offset-value').textContent()).trim(), '+200 ms');
      const [download] = await Promise.all([
        page.waitForEvent('download'),
        page.click('#lrc-player-export')
      ]);
      const dlPath = await download.path();
      const exported = await fs.readFile(dlPath, 'utf8');
      assert.ok(exported.includes('[ti:Harbor Test]'), 'Export keeps [ti:] metadata');
      assert.ok(exported.includes('[00:01.00]Second line'), 'Export applies +200ms offset');

      // Mismatch warning state: LRC extending to 00:40.00 against 2s audio
      await page.fill('#lrc-player-input', '[00:00.50]Intro\n[00:40.00]Way past audio duration');
      await page.waitForFunction(() => !document.getElementById('lrc-player-mismatch').hidden);

      // Click App installer banner (prevent navigation, verify separated tool_app_download_click)
      await page.evaluate(() => {
        document.querySelector('a[data-download-placement="lrc-player-banner"][data-platform="mac"]')
          .addEventListener('click', e => e.preventDefault(), { once: true });
      });
      await page.click('a[data-download-placement="lrc-player-banner"][data-platform="mac"]');
      const captured = await page.evaluate(() => window.__nmEvents);
      assert.ok(captured.some(e => e.name === 'tool_success' && e.props?.action === 'play_lrc'), `tool_success on ${url}`);
      assert.ok(captured.some(e => e.name === 'tool_export' && e.props?.format === 'lrc'), `tool_export on ${url}`);
      assert.ok(captured.some(e => e.name === 'tool_app_download_click' && e.props?.placement === 'lrc-player-banner'), `tool_app_download_click on ${url}`);

      // Mobile overflow check
      await page.setViewportSize(viewports[1]);
      const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
      assert.ok(overflow <= 1, `No mobile horizontal overflow on ${url} (got ${overflow})`);
    }

    // 2. Test 2 new English Guides + updated hubs & lyrics-downloader
    const checkPages = [
      '/guides/how-to-open-and-play-an-lrc-file/',
      '/guides/how-to-create-synced-lyrics-for-a-song/',
      '/guides/',
      '/lrc-tools/',
      '/zh/lrc-tools/',
      '/lyrics-downloader/',
      '/zh/lyrics-downloader/'
    ];
    for (const url of checkPages) {
      for (const vp of viewports) {
        await page.setViewportSize(vp);
        const res = await page.goto(server.baseUrl + url, { waitUntil: 'domcontentloaded' });
        assert.equal(res.status(), 200, `HTTP 200 for ${url}`);
        const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
        assert.ok(overflow <= 1, `Zero overflow on ${url} @ ${vp.name} (got ${overflow})`);
      }
      const html = await page.content();
      assert.ok(html.includes('ca-pub-6664956398636868'), `AdSense present on ${url}`);
      assert.ok(html.includes('footer-disclaimer'), `Disclaimer present on ${url}`);
      if (url.startsWith('/zh/')) {
        assert.equal(await page.locator('a[href^="/guides/"]').count(), 0, `No EN /guides/ on ${url}`);
      }
    }

    // Verify Lyrics Downloader keeps AdSense copyright compliance (no Queen/Coldplay/Weeknd presets) & has LRC Player/Editor links
    await page.goto(server.baseUrl + '/lyrics-downloader/', { waitUntil: 'domcontentloaded' });
    const dlText = await page.textContent('body');
    for (const banned of ['Bohemian Rhapsody', 'Blinding Lights', 'YOASOBI']) {
      assert.ok(!dlText.includes(banned), `Banned commercial preset found: ${banned}`);
    }
    assert.ok(await page.locator('a[href="/lrc-player/"]').count() >= 2, 'EN lyrics-downloader links to /lrc-player/');
    assert.ok(await page.locator('a[href="/lrc-editor/"]').count() >= 2, 'EN lyrics-downloader links to /lrc-editor/');

    assert.equal(pageErrors.length, 0, `Zero runtime page errors: ${pageErrors.join('; ')}`);
    console.log('PASS: Issue #11 Batch 3 Playwright verification (LRC Player EN/ZH, 2 Guides, Hubs, Downloader, 3-way events, desktop+390px)');
  } finally {
    await browser.close();
    server.stop();
    await fs.rm(tmpDir, { recursive: true, force: true });
  }
}

main().catch(err => {
  console.error(err);
  process.exit(1);
});
