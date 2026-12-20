const assert = require('node:assert/strict');
const { spawn } = require('node:child_process');
const fs = require('node:fs/promises');
const os = require('node:os');
const path = require('node:path');
const { chromium } = require('playwright');

const repo = path.resolve(__dirname, '..');
const host = '127.0.0.1';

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
  await page.route('**/cdn-cgi/trace', r => r.fulfill({ status: 200, contentType: 'text/plain', body: 'loc=US\n' }));
}

async function main() {
  const tmpDir = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-i25-'));
  const server = await startSite(tmpDir);
  const browser = await chromium.launch({
    headless: true,
    executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH || undefined
  });

  try {
    // 1. Verify Cache-Control headers
    const homeRes = await fetch(server.baseUrl + '/');
    assert.ok(homeRes.headers.get('cache-control').includes('s-maxage=3600'), 'HTML edge cache header');
    const cssRes = await fetch(server.baseUrl + '/tools/tools-common.css?v=4');
    assert.ok(cssRes.headers.get('cache-control').includes('immutable'), 'Versioned CSS immutable cache header');
    const adsRes = await fetch(server.baseUrl + '/ads.txt');
    assert.ok(adsRes.headers.get('cache-control').includes('no-cache'), 'ads.txt stays no-cache');

    const context = await browser.newContext({ acceptDownloads: true });
    const page = await context.newPage();
    await stubExternals(page);
    const pageErrors = [];
    page.on('pageerror', e => pageErrors.push(e.message));

    // 2. Measure CLS <= 0.1 on key pages
    for (const url of ['/', '/lrc-generator/', '/zh/lyrics-card-generator/', '/zh/lyrics-downloader/']) {
      await page.setViewportSize({ width: 1440, height: 900 });
      await page.addInitScript(() => {
        window.__cls = 0;
        new PerformanceObserver(list => {
          for (const entry of list.getEntries()) {
            if (!entry.hadRecentInput) window.__cls += entry.value;
          }
        }).observe({ type: 'layout-shift', buffered: true });
      });
      await page.goto(server.baseUrl + url, { waitUntil: 'load' });
      await page.waitForTimeout(300);
      const cls = await page.evaluate(() => window.__cls);
      assert.ok(cls <= 0.1, `CLS <= 0.1 on ${url} (got ${cls})`);
    }

    // 3. Verify all 6 LRC tool pages (12 URLs)
    const tools6 = ['lrc-generator', 'lrc-to-srt', 'lyrics-to-lrc', 'lrc-editor', 'lrc-player', 'lyrics-to-pdf'];
    for (const slug of tools6) {
      for (const prefix of ['', '/zh']) {
        const url = `${prefix}/${slug}/`;
        for (const vp of [{ width: 1440, height: 900 }, { width: 390, height: 844 }]) {
          await page.setViewportSize(vp);
          const res = await page.goto(server.baseUrl + url, { waitUntil: 'domcontentloaded' });
          assert.equal(res.status(), 200, `HTTP 200 ${url}`);
          const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
          assert.ok(overflow <= 1, `No overflow on ${url} @ ${vp.width}px (got ${overflow})`);
          const visibleFiles = await page.locator('input[type="file"]:not([hidden])').count();
          assert.equal(visibleFiles, 0, `Zero visible native file inputs on ${url}`);
          const narrowTextareas = await page.evaluate(() =>
            [...document.querySelectorAll('textarea')].filter(t => {
              const r = t.getBoundingClientRect();
              return r.width > 0 && r.width < 260;
            }).length
          );
          assert.equal(narrowTextareas, 0, `All textareas full-width on ${url} @ ${vp.width}px`);
        }
        if (!prefix) {
          assert.ok(await page.locator('header nav a[href="/guides/"]').count() === 1, `Guides nav on ${url}`);
        } else {
          assert.equal(await page.locator('a[href^="/guides/"]').count(), 0, `No EN /guides/ on ${url}`);
        }
      }
    }

    // 4. Verify Lyrics Card Generator 5 UX Fixes (ZH & EN)
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto(server.baseUrl + '/zh/lyrics-card-generator/', { waitUntil: 'load' });
    assert.equal(await page.locator('input[type="file"]:not([hidden])').count(), 0, 'ZH card generator hides native file input');
    assert.ok((await page.locator('label[for="cover-file"]').textContent()).includes('选择本地图片'), 'Localized ZH upload button');

    // Preset protection & 1-click undo
    await page.fill('#card-lyrics', '我自己的原创歌词\n不要被静默清空');
    await page.click('[data-preset="bilingual"]');
    await page.waitForFunction(() => !document.getElementById('preset-undo-bar').hidden);
    await page.click('#preset-undo-btn');
    assert.equal(await page.locator('#card-lyrics').inputValue(), '我自己的原创歌词\n不要被静默清空', 'Undo restores custom lyrics');

    // 9:16 portrait switch + download share loop
    await page.click('[data-ratio="9:16"]');
    assert.equal(await page.locator('#card-dimensions').textContent(), '1080 × 1920');
    const [dl] = await Promise.all([
      page.waitForEvent('download'),
      page.click('#card-download')
    ]);
    assert.ok(dl.suggestedFilename().endsWith('.png'), 'Downloads PNG');
    await page.waitForFunction(() => !document.getElementById('card-share-bar').hidden);

    // 5. Verify 5 groups of SEO anchors & /zh/lyrics-downloader/ S/T toggle
    for (const [url, ids] of [
      ['/lrc-tools/', ['#lrc-to-txt', '#lrc-offset-shifter']],
      ['/zh/lrc-tools/', ['#lrc-to-txt', '#lrc-offset-shifter']],
      ['/lrc-player/', ['#lrc-file-viewer']],
      ['/zh/lrc-player/', ['#lrc-file-viewer']],
      ['/lrc-generator/', ['#lrc-maker-online']],
      ['/zh/lrc-generator/', ['#lrc-maker-online']]
    ]) {
      await page.goto(server.baseUrl + url, { waitUntil: 'domcontentloaded' });
      for (const id of ids) {
        assert.equal(await page.locator(id).count(), 1, `Anchor ${id} exists on ${url}`);
      }
    }

    // Verify /zh/lyrics-downloader/ Simplified <-> Traditional toggle
    await page.route('**/api/tools/lyrics-search*', r => r.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({
        ok: true,
        source: 'mock',
        results: [{
          id: 999,
          trackName: '晴天',
          artistName: '周杰倫',
          albumName: '葉惠美',
          duration: 269,
          hasSynced: true,
          syncedLyrics: '[00:01.00]故事的小黃花\n[00:05.00]從出生那年就飄著\n[00:10.00]吹著前奏望著天空',
          plainLyrics: '故事的小黃花\n從出生那年就飄著\n吹著前奏望著天空'
        }]
      })
    }));
    await page.goto(server.baseUrl + '/zh/lyrics-downloader/', { waitUntil: 'load' });
    await page.fill('#lyrics-query', '晴天 周杰伦');
    await page.click('#lyrics-search button[type="submit"]');
    await page.waitForSelector('#lyric-lines .lyric-line');
    await page.click('[data-zh-script="t2s"]');
    const simplifiedText = await page.locator('#lyric-lines').textContent();
    assert.ok(simplifiedText.includes('小黄花') && simplifiedText.includes('从出生'), `T2S converts lyrics (got: ${simplifiedText})`);

    assert.equal(pageErrors.length, 0, `Zero runtime errors: ${pageErrors.join('; ')}`);
    console.log('PASS: Issue #25 P0 adversarial audit & Playwright verification (cache, CLS<=0.1, 12 LRC pages, 5 Card UX fixes, 5 SEO hubs + ZH S/T toggle)');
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
