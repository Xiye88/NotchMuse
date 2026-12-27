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
  const tmpDir = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-nudge-'));
  const server = await startSite(tmpDir);
  const browser = await chromium.launch({
    headless: true,
    executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH || undefined
  });

  try {
    const context = await browser.newContext({ acceptDownloads: true });
    const page = await context.newPage();
    await stubExternals(page);
    await page.addInitScript(() => {
      window.__nmEvents = [];
      window.gtag = (...args) => { if (args[0] === 'event') window.__nmEvents.push({ provider: 'gtag', name: args[1], props: args[2] }); };
      window.posthog = { capture: (name, props) => window.__nmEvents.push({ provider: 'posthog', name, props }) };
    });

    // 1. Control group: NO nudge after export, but tool_export carries exp_post_export_nudge: 'control'
    await page.goto(server.baseUrl + '/zh/lrc-to-srt/?nm_exp_nudge=control', { waitUntil: 'load' });
    await page.click('#lrc-sample');
    await Promise.all([page.waitForEvent('download'), page.click('#lrc-download')]);
    await page.waitForTimeout(600);
    assert.equal(await page.locator('.nm-export-nudge').count(), 0, 'Control group shows zero nudge');
    const ctrlEvents = await page.evaluate(() => window.__nmEvents);
    assert.ok(ctrlEvents.some(e => e.name === 'tool_export' && e.props?.exp_post_export_nudge === 'control'), 'Control tool_export tagged');

    // 2. Treatment group: shows nudge after export, tracks tool_nudge_view & tool_app_download_click, and dismisses for session
    await page.goto(server.baseUrl + '/zh/lrc-to-srt/?nm_exp_nudge=treatment', { waitUntil: 'load' });
    await page.click('#lrc-sample');
    await Promise.all([page.waitForEvent('download'), page.click('#lrc-download')]);
    await page.waitForSelector('.nm-export-nudge', { state: 'visible', timeout: 3000 });
    await page.evaluate(() => {
      document.querySelector('.nm-export-nudge a[data-download-placement="post-export-nudge"]')
        .addEventListener('click', e => e.preventDefault(), { once: true });
    });
    await page.click('.nm-export-nudge a[data-download-placement="post-export-nudge"]');
    const treatEvents = await page.evaluate(() => window.__nmEvents);
    assert.ok(treatEvents.some(e => e.name === 'tool_export' && e.props?.exp_post_export_nudge === 'treatment'), 'Treatment tool_export tagged');
    assert.ok(treatEvents.some(e => e.name === 'tool_nudge_view' && e.props?.exp_post_export_nudge === 'treatment'), 'Treatment tool_nudge_view tagged');
    assert.ok(treatEvents.some(e => e.name === 'tool_app_download_click' && e.props?.placement === 'post-export-nudge' && e.props?.exp_post_export_nudge === 'treatment'), 'Treatment nudge download click tagged');

    // Dismiss & verify it does not reappear in the same session
    await page.click('.nm-export-nudge-close');
    assert.equal(await page.locator('.nm-export-nudge').count(), 0, 'Nudge closed');
    await Promise.all([page.waitForEvent('download'), page.click('#lrc-download')]);
    await page.waitForTimeout(500);
    assert.equal(await page.locator('.nm-export-nudge').count(), 0, 'Nudge stays dismissed in session');

    // 3. Full rollout: a visit without an override replaces a stored control bucket.
    await page.evaluate(() => {
      sessionStorage.removeItem('nm_nudge_dismissed');
      localStorage.setItem('nm_ab_post_export_nudge', 'control');
    });
    await page.goto(server.baseUrl + '/zh/lrc-to-srt/', { waitUntil: 'load' });
    await page.click('#lrc-sample');
    await Promise.all([page.waitForEvent('download'), page.click('#lrc-download')]);
    await page.waitForSelector('.nm-export-nudge', { state: 'visible', timeout: 3000 });
    assert.equal(
      await page.evaluate(() => localStorage.getItem('nm_ab_post_export_nudge')),
      'treatment',
      'Full rollout replaces the stored control bucket'
    );

    console.log('PASS: Post-export App nudge (URL overrides, GA4/PostHog tagging, session dismissal, full rollout)');
  } finally {
    await browser.close();
    server.stop();
    await fs.rm(tmpDir, { recursive: true, force: true });
  }
}

main().catch(err => { console.error(err); process.exit(1); });
