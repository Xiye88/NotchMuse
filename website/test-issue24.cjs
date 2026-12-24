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
  const tmpDir = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-i24-'));
  const lrcFile = path.join(tmpDir, 'real-sample.lrc');
  const vttFile = path.join(tmpDir, 'real-sample.vtt');
  const brokenLrcFile = path.join(tmpDir, 'broken-bom.lrc');

  await fs.writeFile(lrcFile, '[ti:Harbor Test]\n[00:01.20]First line\n[00:05.00][00:12.00]Chorus line\n[00:08.50]Verse two\n', 'utf8');
  await fs.writeFile(vttFile, 'WEBVTT\n\nNOTE ignore this comment\n\n1\n00:01.200 --> 00:04.500 align:start\n<v Singer><i>Hello</i> <b>world</b></v>\n\n2\n00:00:05.000 --> 00:00:09.000\n<c.highlight>Second cue</c>\n', 'utf8');
  await fs.writeFile(brokenLrcFile, '\uFEFF[ti:Broken Test]\n[00:04.20Missing bracket\n\n\n[00:75.00]Overflow seconds\n[01:12,50]Comma decimal\n[00:18.00]Later verse\n[00:02.00]Out of order early line\n', 'utf8');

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

    const urls = [
      '/lrc-to-vtt/', '/zh/lrc-to-vtt/',
      '/vtt-to-lrc/', '/zh/vtt-to-lrc/',
      '/lrc-validator/', '/zh/lrc-validator/'
    ];

    // 1. Structural, layout, SEO, AdSense, mobile overflow & file-input audit on all 6 URLs
    for (const url of urls) {
      for (const vp of [{ width: 1440, height: 900 }, { width: 390, height: 844 }]) {
        await page.setViewportSize(vp);
        const res = await page.goto(server.baseUrl + url, { waitUntil: 'domcontentloaded' });
        assert.equal(res.status(), 200, `HTTP 200 ${url}`);
        const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
        assert.ok(overflow <= 1, `No overflow on ${url} @ ${vp.width}px (got ${overflow})`);
        assert.equal(await page.locator('input[type="file"]:not([hidden])').count(), 0, `No visible native file input on ${url}`);
        const narrow = await page.evaluate(() =>
          [...document.querySelectorAll('textarea')].filter(t => {
            const r = t.getBoundingClientRect();
            return r.width > 0 && r.width < 260;
          }).length
        );
        assert.equal(narrow, 0, `Full-width textareas on ${url} @ ${vp.width}px`);
      }
      const html = await page.content();
      assert.ok(html.includes(`href="https://notchmuse.com${url}"`), `Self-canonical on ${url}`);
      assert.ok(html.includes('ca-pub-6664956398636868'), `AdSense on ${url}`);
      assert.ok(html.includes('footer-disclaimer'), `Disclaimer on ${url}`);
      if (url.startsWith('/zh/')) {
        assert.equal(await page.locator('a[href^="/guides/"]').count(), 0, `No EN /guides/ on ${url}`);
      } else {
        assert.equal(await page.locator('header nav a[href="/guides/"]').count(), 1, `Guides nav on ${url}`);
      }
    }

    // 2. Functional test: /lrc-to-vtt/ (file import, WEBVTT output, .vtt download, error state)
    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto(server.baseUrl + '/lrc-to-vtt/', { waitUntil: 'load' });
    await page.setInputFiles('#vtt-file', lrcFile);
    await page.waitForFunction(() => document.getElementById('vtt-output').value.startsWith('WEBVTT'));
    const vttOut = await page.locator('#vtt-output').inputValue();
    assert.ok(vttOut.includes('00:00:01.200 --> 00:00:05.000'), 'LRC->VTT millisecond dot format');
    assert.ok(vttOut.includes('00:00:12.000 --> 00:00:16.000'), 'Multi-timestamp expanded & sorted');
    const [dlVtt] = await Promise.all([page.waitForEvent('download'), page.click('#vtt-download')]);
    assert.ok(dlVtt.suggestedFilename().endsWith('.vtt'), 'Downloads .vtt');
    await page.fill('#vtt-input', 'Plain text with no timestamps');
    await page.waitForFunction(() => document.getElementById('vtt-download').disabled);
    assert.equal(await page.locator('#vtt-download').isDisabled(), true, 'Disables download on invalid LRC');

    // 3. Functional test: /zh/vtt-to-lrc/ (file import strips WEBVTT/NOTE/cue#/tags, offset, handoff to /zh/lrc-player/)
    await page.goto(server.baseUrl + '/zh/vtt-to-lrc/', { waitUntil: 'load' });
    await page.setInputFiles('#v2l-file', vttFile);
    await page.waitForFunction(() => document.getElementById('v2l-output').value.includes('[00:01.20]Hello world'));
    const lrcOut = await page.locator('#v2l-output').inputValue();
    assert.ok(!lrcOut.includes('WEBVTT') && !lrcOut.includes('<i>') && !lrcOut.includes('<v'), 'Strips VTT headers & HTML tags');
    await page.fill('#v2l-offset', '1');
    await page.waitForFunction(() => document.getElementById('v2l-output').value.includes('[00:02.20]Hello world'));
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.click('#v2l-open-player')]);
    assert.ok(page.url().includes('/zh/lrc-player/'), 'Handoff navigates to /zh/lrc-player/');
    await page.waitForFunction(() => document.querySelectorAll('#lrc-stage .lrc-stage-line').length === 2);

    // 4. Functional test: /zh/lrc-validator/ (detects all 5 errors on BOM file, 1-click auto-fix -> playable in /zh/lrc-player/)
    await page.goto(server.baseUrl + '/zh/lrc-validator/', { waitUntil: 'load' });
    await page.setInputFiles('#val-file', brokenLrcFile);
    await page.waitForFunction(() => document.querySelectorAll('#val-issues .lrcval-item.is-error, #val-issues .lrcval-item.is-warning').length >= 5);
    const issueTypes = await page.locator('#val-issues').textContent();
    for (const t of ['bom_or_encoding', 'missing_bracket', 'invalid_timestamp', 'out_of_order', 'extra_blank_lines']) {
      assert.ok(issueTypes.includes(t), `Validator detects ${t}`);
    }
    await page.click('#val-autofix');
    await page.waitForFunction(() => document.getElementById('val-output').value.includes('[00:02.00]Out of order early line'));
    const fixed = await page.locator('#val-output').inputValue();
    assert.ok(!fixed.startsWith('\uFEFF'), 'Strips BOM');
    assert.ok(fixed.includes('[00:04.20]Missing bracket'), 'Fixes missing bracket');
    assert.ok(fixed.includes('[01:12.50]Comma decimal'), 'Fixes comma decimal');
    assert.ok(fixed.includes('[01:15.00]Overflow seconds'), 'Fixes >=60s overflow');
    assert.ok(fixed.indexOf('[00:02.00]') < fixed.indexOf('[00:04.20]') && fixed.indexOf('[00:04.20]') < fixed.indexOf('[01:12.50]'), 'Sorts chronologically');
    const [dlFixed] = await Promise.all([page.waitForEvent('download'), page.click('#val-download')]);
    assert.ok(dlFixed.suggestedFilename().endsWith('.lrc'), 'Downloads fixed .lrc');
    await Promise.all([page.waitForNavigation({ waitUntil: 'load' }), page.click('#val-open-player')]);
    assert.ok(page.url().includes('/zh/lrc-player/'), 'Validator handoff navigates to /zh/lrc-player/');
    await page.waitForFunction(() => document.querySelectorAll('#lrc-stage .lrc-stage-line').length === 5);

    assert.equal(pageErrors.length, 0, `Zero runtime errors: ${pageErrors.join('; ')}`);
    console.log('PASS: Issue #24 adversarial Playwright verification (6 URLs, VTT<->LRC, 5-error Validator + Auto-Fix -> LRC Player playback, desktop+390px)');
  } finally {
    await browser.close();
    server.stop();
    await fs.rm(tmpDir, { recursive: true, force: true });
  }
}

main().catch(err => { console.error(err); process.exit(1); });
