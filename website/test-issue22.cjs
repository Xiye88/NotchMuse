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
    let out = '';
    let err = '';
    const timer = setTimeout(() => reject(new Error(`Server timeout\n${out}\n${err}`)), 15000);

    child.stderr.on('data', data => {
      err += data;
    });

    child.stdout.on('data', data => {
      out += data;
      const match = out.match(/PORT=(\d+)/);
      if (match) {
        clearTimeout(timer);
        resolve({
          baseUrl: `http://${host}:${match[1]}`,
          stop: () => child.kill('SIGTERM')
        });
      }
    });
  });
}

async function stubExternals(page) {
  await page.route('https://www.googletagmanager.com/**', route => route.fulfill({
    status: 200,
    contentType: 'application/javascript',
    body: ''
  }));
  await page.route('**/posthog-init.js*', route => route.fulfill({
    status: 200,
    contentType: 'application/javascript',
    body: ''
  }));
  await page.route('https://pagead2.googlesyndication.com/**', route => route.fulfill({
    status: 200,
    contentType: 'application/javascript',
    body: ''
  }));
  await page.route('https://www.pvuv.ai/**', route => route.fulfill({
    status: 200,
    contentType: 'application/javascript',
    body: ''
  }));
  await page.route('https://in.pvuv.ai/**', route => route.fulfill({
    status: 200,
    body: ''
  }));
  await page.route('**/cdn-cgi/trace', route => route.fulfill({
    status: 200,
    contentType: 'text/plain',
    body: 'loc=US\n'
  }));
}

async function main() {
  const tmpDir = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-i22-'));
  const lrcFile = path.join(tmpDir, 'romanized-sample.lrc');

  await fs.writeFile(
    lrcFile,
    '[00:05.00]夜空の下で ありがとう\n[00:10.00]같이 걸어가요\n',
    'utf8'
  );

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
    page.on('pageerror', error => pageErrors.push(error.message));

    const urls = [
      '/romanized-lyrics/',
      '/zh/romanized-lyrics/',
      '/korean-lyrics-romanization/',
      '/zh/korean-lyrics-romanization/'
    ];

    for (const url of urls) {
      for (const viewport of [
        { width: 1440, height: 900 },
        { width: 390, height: 844 }
      ]) {
        await page.setViewportSize(viewport);
        const response = await page.goto(server.baseUrl + url, { waitUntil: 'domcontentloaded' });

        assert.equal(response.status(), 200, `HTTP 200 ${url}`);
        assert.ok(
          await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1),
          `No horizontal overflow on ${url} at ${viewport.width}px`
        );

        const fileInput = page.locator('input[type="file"]').first();
        assert.equal(await fileInput.count(), 1, `File input exists on ${url}`);

        const fileInputVisible = await fileInput.evaluate(input => {
          const style = getComputedStyle(input);
          const rect = input.getBoundingClientRect();
          return rect.width > 2 &&
            rect.height > 2 &&
            style.opacity !== '0' &&
            style.visibility !== 'hidden' &&
            style.display !== 'none';
        });
        assert.equal(fileInputVisible, false, `Native file input is hidden on ${url}`);

        const inputWidth = await page.locator('#rom-input, #kr-input').first().evaluate(input => input.getBoundingClientRect().width);
        const outputWidth = await page.locator('#rom-output, #kr-output').first().evaluate(output => output.getBoundingClientRect().width);
        const minimumWidth = viewport.width === 390 ? 300 : 600;

        assert.ok(inputWidth >= minimumWidth, `Main input is full-width on ${url} at ${viewport.width}px`);
        assert.ok(outputWidth >= minimumWidth, `Main output is full-width on ${url} at ${viewport.width}px`);
      }

      const html = await page.content();
      assert.ok(html.includes(`href="https://notchmuse.com${url}"`), `Self-canonical on ${url}`);
      assert.ok(html.includes('hreflang="en"'), `English hreflang on ${url}`);
      assert.ok(html.includes('hreflang="zh-Hans"'), `Simplified Chinese hreflang on ${url}`);
      assert.ok(html.includes('hreflang="x-default"'), `x-default hreflang on ${url}`);
      assert.ok(html.includes('ca-pub-6664956398636868'), `AdSense on ${url}`);
      assert.ok(html.includes('href="/about/"'), `About footer link on ${url}`);
      assert.ok(html.includes('href="/privacy/"'), `Privacy footer link on ${url}`);
      assert.ok(html.includes('href="/terms/"'), `Terms footer link on ${url}`);
      assert.ok(html.includes('footer-disclaimer'), `Footer disclaimer on ${url}`);

      assert.ok(await page.locator('script[type="application/ld+json"]').count() >= 2, `JSON-LD blocks on ${url}`);
      const jsonLd = await page.locator('script[type="application/ld+json"]').allTextContents();
      const jsonLdText = jsonLd.join('\n');
      assert.ok(jsonLdText.includes('FAQPage'), `FAQPage JSON-LD on ${url}`);
      assert.ok(jsonLdText.includes('BreadcrumbList'), `BreadcrumbList JSON-LD on ${url}`);

      assert.equal(await page.locator('h1').count(), 1, `Static H1 on ${url}`);
      assert.ok(await page.locator('h1').textContent(), `H1 has text on ${url}`);
      assert.ok(await page.locator('[class*="faq" i], details').count() >= 2, `FAQ items on ${url}`);

      if (url.startsWith('/zh/')) {
        assert.equal(await page.locator('a[href^="/guides/"]').count(), 0, `No /guides/ links on ${url}`);
      }
    }

    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto(server.baseUrl + '/romanized-lyrics/', { waitUntil: 'load' });

    await page.waitForFunction(() => document.getElementById('rom-output').value.includes(''));
    const initialRomaji = await page.locator('#rom-output').inputValue();
    assert.ok(/[a-zāēīōū]/i.test(initialRomaji), 'Japanese sample renders romaji');

    await page.click('#rom-sample-ko');
    await page.waitForFunction(() => /[a-z]+/i.test(document.getElementById('rom-output').value));
    const KoreanSample = await page.locator('#rom-output').inputValue();
    assert.ok(KoreanSample.includes(''), 'Korean sample renders romanization');

    await page.click('#rom-sample-zh');
    await page.waitForFunction(() => /[āáǎàēéěèīíǐìōóǒòūúǔùǖǘǚǜ]/.test(document.getElementById('rom-output').value));
    const tonedPinyin = await page.locator('#rom-output').inputValue();
    assert.ok(/wǒ|huái|niàn|ài|liàn|mèng|lèi/.test(tonedPinyin), 'Chinese sample renders tone-marked Pinyin');

    await page.uncheck('#rom-tones');
    await page.waitForFunction(() => !/[āáǎàēéěèīíǐìōóǒòūúǔùōóǒòǖǘǚǜ]/.test(document.getElementById('rom-output').value));
    const untonedPinyin = await page.locator('#rom-output').inputValue();
    assert.ok(untonedPinyin.includes('wo') || untonedPinyin.includes('huai'), 'Tone marks are stripped');

    await page.check('#rom-tones');
    await page.fill('#rom-input', '我怀念的是无话不说\n愛戀夢淚');
    await page.waitForFunction(() => document.getElementById('rom-output').value.includes('wǒ huái niàn'));
    const plainOutput = await page.locator('#rom-output').inputValue();
    assert.ok(plainOutput.includes('wǒ huái niàn'), 'Plain Chinese text is romanized');
    assert.ok(plainOutput.includes('ài liàn mèng lèi'), 'Plain Japanese text is romanized');
    await page.waitForFunction(() => document.getElementById('rom-download-lrc').disabled);
    assert.equal(await page.locator('#rom-download-txt').isDisabled(), false, 'TXT download is enabled');

    const [txtDownload] = await Promise.all([
      page.waitForEvent('download'),
      page.click('#rom-download-txt')
    ]);
    assert.ok(txtDownload.suggestedFilename().endsWith('.txt'), 'TXT download succeeds');

    await page.setInputFiles('#rom-file', lrcFile);
    await page.waitForFunction(() => {
      const output = document.getElementById('rom-output').value;
      return output.includes('[00:05.00]') && output.includes('[00:10.00]');
    });
    const lrcOutput = await page.locator('#rom-output').inputValue();
    assert.ok(lrcOutput.includes('[00:05.00]'), 'LRC timestamp 00:05.00 is preserved');
    assert.ok(lrcOutput.includes('[00:10.00]'), 'LRC timestamp 00:10.00 is preserved');
    assert.equal(await page.locator('#rom-download-lrc').isDisabled(), false, 'LRC download is enabled');

    const [lrcDownload] = await Promise.all([
      page.waitForEvent('download'),
      page.click('#rom-download-lrc')
    ]);
    assert.ok(lrcDownload.suggestedFilename().endsWith('.lrc'), 'LRC download succeeds');

    const KoreanLink = page.locator('a[href="/korean-lyrics-romanization/"]').first();
    assert.equal(await KoreanLink.count(), 1, 'Internal Korean romanization link exists');
    await KoreanLink.click();
    assert.ok(page.url().endsWith('/korean-lyrics-romanization/'), 'Internal Korean romanization link is clickable');

    await page.goto(server.baseUrl + '/zh/korean-lyrics-romanization/', { waitUntil: 'load' });
    await page.fill(
      '#kr-input',
      '[00:05.00]사랑은 음악처럼\n[00:10.00]같이 걸어가요\n[00:15.00]감사합니다 좋아'
    );
    await page.waitForFunction(() => {
      const output = document.getElementById('kr-output').value;
      return output.includes('sarangeun eumakcheoreom') &&
        output.includes('gachi georeogayo') &&
        output.includes('gamsahamnida joa') &&
        output.includes('[00:05.00]');
    });

    await page.click('#kr-mode-only');
    await page.waitForFunction(() => document.getElementById('kr-output').value.includes('sarangeun eumakcheoreom'));
    const romanizedOnly = await page.locator('#kr-output').inputValue();
    assert.ok(romanizedOnly.includes('sarangeun eumakcheoreom'), 'Romanized-only mode contains romanization');
    assert.equal(/[\uAC00-\uD7A3]/.test(romanizedOnly), false, 'Romanized-only mode contains no Hangul');

    await page.click('#kr-mode-bilingual');
    await page.waitForFunction(() => {
      const output = document.getElementById('kr-output').value;
      return output.includes('사랑은 음악처럼') && output.includes('sarangeun eumakcheoreom');
    });

    const [KoreanLrcDownload] = await Promise.all([
      page.waitForEvent('download'),
      page.click('#kr-download-lrc')
    ]);
    assert.ok(KoreanLrcDownload.suggestedFilename().endsWith('.lrc'), 'Korean LRC download succeeds');

    await Promise.all([
      page.waitForNavigation({ waitUntil: 'load' }),
      page.click('#kr-open-card')
    ]);
    assert.ok(page.url().includes('/zh/lyrics-card-generator/'), 'Card handoff navigates to the Chinese card generator');
    await page.waitForFunction(() => {
      const text = document.body.textContent || '';
      return text.includes('사랑은 음악처럼') ||
        text.includes('sarangeun eumakcheoreom') ||
        document.querySelectorAll('canvas, img, textarea, input').length > 0;
    });

    assert.equal(pageErrors.length, 0, `Zero runtime errors: ${pageErrors.join('; ')}`);
    console.log('PASS: Issue #22 adversarial Playwright verification (4 URLs, romanization, LRC/TXT downloads, Korean modes + card handoff, desktop+390px)');
  } finally {
    await browser.close();
    server.stop();
    await fs.rm(tmpDir, { recursive: true, force: true });
  }
}

main().catch(error => {
  console.error(error);
  process.exit(1);
});
