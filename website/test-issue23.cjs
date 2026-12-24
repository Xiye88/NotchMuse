const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const http = require('node:http');
const os = require('node:os');
const path = require('node:path');
const { chromium } = require('playwright');

const host = '127.0.0.1';
const port = 18823;

function startSite() {
  const contentTypes = {
    '.html': 'text/html; charset=utf-8',
    '.css': 'text/css; charset=utf-8',
    '.js': 'application/javascript; charset=utf-8',
    '.mjs': 'application/javascript; charset=utf-8',
    '.json': 'application/json; charset=utf-8',
    '.webmanifest': 'application/manifest+json',
    '.svg': 'image/svg+xml',
    '.png': 'image/png',
    '.jpg': 'image/jpeg',
    '.jpeg': 'image/jpeg',
    '.webp': 'image/webp',
    '.avif': 'image/avif',
    '.ico': 'image/x-icon',
    '.woff': 'font/woff',
    '.woff2': 'font/woff2',
    '.ttf': 'font/ttf',
    '.wasm': 'application/wasm',
    '.lrc': 'text/plain; charset=utf-8',
    '.ass': 'text/plain; charset=utf-8'
  };

  const server = http.createServer(async (request, response) => {
    let pathname;
    try {
      pathname = decodeURIComponent(new URL(request.url, `http://${host}:${port}`).pathname);
    } catch {
      response.writeHead(400).end();
      return;
    }

    if (pathname === '/t' || pathname.startsWith('/t/')) {
      request.resume();
      response.writeHead(200, { 'Content-Type': 'application/json' }).end('{}');
      return;
    }

    if (request.method !== 'GET' && request.method !== 'HEAD') {
      response.writeHead(405).end();
      return;
    }

    let filename = path.resolve(__dirname, `.${pathname}`);
    if (filename !== __dirname && !filename.startsWith(__dirname + path.sep)) {
      response.writeHead(403).end();
      return;
    }

    try {
      const stat = await fs.stat(filename);
      if (stat.isDirectory()) {
        filename = path.join(filename, 'index.html');
      }

      const data = await fs.readFile(filename);
      response.writeHead(200, {
        'Content-Type': contentTypes[path.extname(filename).toLowerCase()] || 'application/octet-stream',
        'Content-Length': data.length
      });
      response.end(request.method === 'HEAD' ? undefined : data);
    } catch (error) {
      const missing = error.code === 'ENOENT' || error.code === 'ENOTDIR';
      response.writeHead(missing ? 404 : 500).end();
    }
  });

  return new Promise((resolve, reject) => {
    server.once('error', reject);
    server.listen(port, host, () => {
      resolve({
        baseUrl: `http://${host}:${port}`,
        stop: () => new Promise((done, fail) => {
          server.close(error => error ? fail(error) : done());
          server.closeIdleConnections?.();
        })
      });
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

async function checkStaticPage(page, html, url) {
  const english = url.replace(/^\/zh\//, '/');
  const origin = 'https://notchmuse.com';
  const metadata = await page.evaluate(source => {
    const doc = new DOMParser().parseFromString(source, 'text/html');
    const headings = [...doc.querySelectorAll('h1')];
    const faqItems = doc.querySelectorAll(
      'details, .faq-item, [class*="faq-item" i], [class*="faq-question" i], [class*="faq" i] > dt, [class*="faq" i] > h3'
    );

    return {
      canonical: [...doc.querySelectorAll('link[rel~="canonical"]')].map(link => link.getAttribute('href')),
      alternates: [...doc.querySelectorAll('link[rel~="alternate"][hreflang]')].map(link => [
        link.getAttribute('hreflang'),
        link.getAttribute('href')
      ]),
      adsense: [...doc.querySelectorAll('script[src]')].some(script => {
        const src = new URL(script.getAttribute('src'), 'https://notchmuse.com');
        return src.hostname === 'pagead2.googlesyndication.com' &&
          src.pathname.endsWith('/adsbygoogle.js') &&
          (src.searchParams.get('client') === 'ca-pub-6664956398636868' ||
            script.getAttribute('data-ad-client') === 'ca-pub-6664956398636868');
      }),
      footerLinks: [...doc.querySelectorAll('footer a[href], .site-footer a[href]')].map(link => link.getAttribute('href')),
      disclaimer: Boolean(doc.querySelector('.footer-disclaimer')),
      jsonLd: [...doc.querySelectorAll('script[type="application/ld+json"]')].map(script => script.textContent),
      headings: headings.map(heading => heading.textContent.trim()),
      faqCount: [...faqItems].filter(item => item.textContent.trim()).length,
      guideLinks: [...doc.querySelectorAll('a[href]')].filter(link => {
        const target = new URL(link.getAttribute('href'), 'https://notchmuse.com');
        return target.pathname.startsWith('/guides/');
      }).length
    };
  }, html);

  assert.deepEqual(metadata.canonical, [origin + url], `Self-canonical on ${url}`);
  for (const [language, target] of [
    ['en', english],
    ['zh-Hans', `/zh${english}`],
    ['x-default', english]
  ]) {
    const links = metadata.alternates.filter(([lang]) => lang === language);
    assert.deepEqual(links, [[language, origin + target]], `${language} hreflang on ${url}`);
  }

  assert.ok(metadata.adsense, `AdSense publisher tag on ${url}`);
  for (const target of ['/about/', '/privacy/', '/terms/']) {
    assert.ok(metadata.footerLinks.includes(target), `${target} footer link on ${url}`);
  }
  assert.ok(metadata.disclaimer, `Footer disclaimer on ${url}`);

  assert.ok(metadata.jsonLd.length >= 2, `At least two JSON-LD blocks on ${url}`);
  const schemaTypes = new Set();
  for (const block of metadata.jsonLd) {
    JSON.parse(block, (key, value) => {
      if (key === '@type') {
        for (const type of [value].flat()) {
          schemaTypes.add(type);
        }
      }
      return value;
    });
  }
  assert.ok(schemaTypes.has('FAQPage'), `FAQPage JSON-LD on ${url}`);
  assert.ok(schemaTypes.has('BreadcrumbList'), `BreadcrumbList JSON-LD on ${url}`);
  assert.equal(metadata.headings.length, 1, `One static H1 on ${url}`);
  assert.ok(metadata.headings[0], `Static H1 has text on ${url}`);
  assert.ok(metadata.faqCount >= 2, `Static FAQ items on ${url}`);

  if (url.startsWith('/zh/')) {
    assert.equal(metadata.guideLinks, 0, `No static /guides/ links on ${url}`);
  }

  if (url.includes('album-collage-maker')) {
    assert.doesNotMatch(html, /Spotify\s+Wrapped|Music\s+Recap/i, `No excluded phrases in source on ${url}`);
  }
}

async function checkDownload(page, selector, extension) {
  const [download] = await Promise.all([
    page.waitForEvent('download'),
    page.click(selector)
  ]);
  assert.ok(download.suggestedFilename().endsWith(extension), `Download filename ends with ${extension}`);
  assert.equal(await download.failure(), null, `${extension} download succeeds`);
  const file = await download.path();
  assert.ok((await fs.stat(file)).size > 0, `${extension} download contains data`);
}

async function checkGrid(page, size, width) {
  await page.waitForFunction(({ size, width }) => {
    const board = document.getElementById('ac-board');
    const canvas = document.getElementById('ac-canvas');
    return board.children.length === size * size && canvas.width === width;
  }, { size, width });

  assert.equal(await page.locator('#ac-board > *').count(), size * size, `${size}×${size} tile count`);
  const canvas = page.locator('#ac-canvas');
  assert.equal(await canvas.evaluate(element => element.width), width, `${size}×${size} canvas width`);

  await page.waitForFunction(() => {
    const canvas = document.getElementById('ac-canvas');
    const context = canvas.getContext('2d');
    const pixels = context.getImageData(0, 0, canvas.width, canvas.height).data;
    const colors = new Uint32Array(pixels.buffer);
    return colors.some(color => color !== colors[0]);
  });
}

async function main() {
  const tmpDir = await fs.mkdtemp(path.join(os.tmpdir(), 'notchmuse-i23-'));
  const lrcFile = path.join(tmpDir, 'sample.lrc');
  const assFile = path.join(tmpDir, 'sample.ass');
  const pngFiles = [path.join(tmpDir, 'red.png'), path.join(tmpDir, 'blue.png')];
  let server;
  let browser;

  try {
    await fs.writeFile(lrcFile, '[00:05.00]Hello, world\n[00:10.50]Second line', 'utf8');
    await fs.writeFile(assFile, [
      '[Script Info]',
      'ScriptType: v4.00+',
      '',
      '[Events]',
      'Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text',
      String.raw`Dialogue: 0,0:01:05.25,0:01:10.00,Default,,0,0,0,,{\pos(960,980)}Wait, don't go\NStay here`
    ].join('\n'), 'utf8');

    server = await startSite();
    browser = await chromium.launch({
      headless: true,
      executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH || undefined
    });

    const context = await browser.newContext({ acceptDownloads: true });
    const page = await context.newPage();
    await stubExternals(page);

    const pageErrors = [];
    page.on('pageerror', error => pageErrors.push(`${page.url()} ${error.message}`));
    page.on('console', message => {
      if (message.type() === 'error') {
        pageErrors.push(`${page.url()} ${message.text()}`);
      }
    });

    const urls = [
      '/lrc-to-ass/',
      '/zh/lrc-to-ass/',
      '/album-collage-maker/',
      '/zh/album-collage-maker/'
    ];

    for (const url of urls) {
      for (const viewport of [
        { width: 1440, height: 900 },
        { width: 390, height: 844 }
      ]) {
        await page.setViewportSize(viewport);
        const response = await page.goto(server.baseUrl + url, { waitUntil: 'load' });
        assert.equal(response.status(), 200, `HTTP 200 ${url}`);
        assert.equal(new URL(page.url()).pathname, url, `Expected route ${url}`);

        if (viewport.width === 1440) {
          await checkStaticPage(page, await response.text(), url);
        }

        await page.evaluate(() => document.fonts.ready.then(() => undefined));
        assert.ok(
          await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1),
          `No horizontal overflow on ${url} at ${viewport.width}px`
        );

        const fileInputs = page.locator('input[type="file"]');
        assert.ok(await fileInputs.count() >= 1, `File input exists on ${url}`);
        const visibleInputs = await fileInputs.evaluateAll(inputs => inputs.filter(input => {
          const style = getComputedStyle(input);
          const rect = input.getBoundingClientRect();
          return !input.hidden &&
            rect.width > 2 &&
            rect.height > 2 &&
            style.opacity !== '0' &&
            style.visibility !== 'hidden' &&
            style.display !== 'none';
        }).length);
        assert.equal(visibleInputs, 0, `Native file inputs hidden on ${url} at ${viewport.width}px`);

        if (url.startsWith('/zh/')) {
          const guides = await page.locator('a[href]').evaluateAll(links =>
            links.filter(link => new URL(link.href, document.baseURI).pathname.startsWith('/guides/')).length
          );
          assert.equal(guides, 0, `No rendered /guides/ links on ${url}`);
        }

        if (url.includes('album-collage-maker')) {
          assert.doesNotMatch(await page.content(), /Spotify\s+Wrapped|Music\s+Recap/i, `No excluded phrases on ${url}`);
          assert.doesNotMatch(await page.locator('body').innerText(), /Spotify\s+Wrapped|Music\s+Recap/i);
        }
      }
    }

    await page.setViewportSize({ width: 1440, height: 900 });
    await page.goto(server.baseUrl + '/lrc-to-ass/', { waitUntil: 'load' });

    const output = page.locator('#ass-output');
    await page.waitForFunction(() => document.getElementById('ass-output').value.includes('Dialogue: 0,'));
    const initialAss = await output.inputValue();
    for (const marker of ['[Script Info]', '[V4+ Styles]', 'Style: Default,', '[Events]', 'Dialogue: 0,']) {
      assert.ok(initialAss.includes(marker), `Initial LRC → ASS output includes ${marker}`);
    }

    await page.setInputFiles('#ass-file', lrcFile);
    const expectedDialogue = 'Dialogue: 0,0:00:05.00,0:00:10.50,Default,,0,0,0,,Hello, world';
    await page.waitForFunction(text => document.getElementById('ass-output').value.includes(text), expectedDialogue);
    assert.ok((await output.inputValue()).includes(expectedDialogue), 'LRC interval and comma survive ASS conversion');
    await checkDownload(page, '#ass-download:visible, #ass-download-ass:visible', '.ass');

    await page.click('#ass-mode-ass2lrc');
    await page.setInputFiles('#ass-file', assFile);
    const expectedLyric = "[01:05.25]Wait, don't go Stay here";
    await page.waitForFunction(text => document.getElementById('ass-output').value.includes(text), expectedLyric);
    assert.ok((await output.inputValue()).includes(expectedLyric), 'ASS overrides stripped, comma preserved and line break flattened');
    await checkDownload(page, '#ass-download:visible, #ass-download-lrc:visible', '.lrc');

    await Promise.all([
      page.waitForURL(server.baseUrl + '/lrc-player/', { waitUntil: 'load' }),
      page.click('#ass-open-player')
    ]);
    assert.equal(new URL(page.url()).pathname, '/lrc-player/', 'Player handoff navigates to /lrc-player/');
    const stageLines = page.locator('#lrc-stage .lrc-stage-line');
    await stageLines.first().waitFor({ state: 'attached' });
    assert.ok(await stageLines.count() >= 1, 'Player loads synced lines');
    await page.waitForFunction(() => [...document.querySelectorAll('#lrc-stage .lrc-stage-line')]
      .some(line => line.textContent.includes("Wait, don't go Stay here")));

    await page.goto(server.baseUrl + '/zh/album-collage-maker/', { waitUntil: 'load' });
    await checkGrid(page, 3, 1200);
    await page.click('#ac-grid-4');
    await checkGrid(page, 4, 1600);
    await page.click('#ac-grid-5');
    await checkGrid(page, 5, 1500);
    await page.click('#ac-grid-3');
    await checkGrid(page, 3, 1200);

    const colors = ['#fa1743', '#165bfa'];
    for (const [index, color] of colors.entries()) {
      const png = await page.evaluate(fill => {
        const canvas = document.createElement('canvas');
        canvas.width = 128;
        canvas.height = 128;
        const context = canvas.getContext('2d');
        context.fillStyle = fill;
        context.fillRect(0, 0, canvas.width, canvas.height);
        return canvas.toDataURL('image/png').split(',')[1];
      }, color);
      await fs.writeFile(pngFiles[index], Buffer.from(png, 'base64'));
    }

    const tiles = page.locator('#ac-board > *');
    const firstTile = tiles.nth(0);
    const secondTile = tiles.nth(1);
    const beforeUpload = await tiles.evaluateAll(elements => elements.slice(0, 2).map(tile => tile.outerHTML));
    await page.setInputFiles('#ac-file', pngFiles);

    const checkImageOrder = async expected => {
      await page.waitForFunction(order => {
        const canvas = document.getElementById('ac-canvas');
        const context = canvas.getContext('2d');
        const tileWidth = canvas.width / 3;
        return order.every((color, index) => {
          const [red, green, blue, alpha] = context.getImageData(
            Math.floor((index + 0.5) * tileWidth),
            Math.floor(tileWidth * 0.45),
            1,
            1
          ).data;
          return alpha > 0 && (color === 'red'
            ? red > green + 70 && red > blue + 70
            : blue > red + 70 && blue > green + 70);
        });
      }, expected);
    };

    await checkImageOrder(['red', 'blue']);
    assert.equal(await tiles.count(), 9, 'Two PNG uploads preserve the 3×3 grid');
    for (const [index, tile] of [firstTile, secondTile].entries()) {
      assert.notEqual(await tile.evaluate(element => element.outerHTML), beforeUpload[index], `Upload updates tile ${index}`);
      assert.equal(await tile.getAttribute('draggable'), 'true', `Tile ${index} is draggable`);
    }

    await firstTile.dragTo(secondTile);
    await checkImageOrder(['blue', 'red']);
    assert.equal(await tiles.count(), 9, 'Reordering preserves all nine tiles');

    for (const selector of ['#ac-show-titles', '#ac-show-watermark']) {
      const toggle = page.locator(selector);
      await toggle.uncheck();
      assert.equal(await toggle.isChecked(), false, `${selector} toggles off`);
      await toggle.check();
      assert.equal(await toggle.isChecked(), true, `${selector} toggles on`);
    }

    const shareHint = page.locator('#ac-share-hint');
    assert.equal(await shareHint.isVisible(), false, 'Share hint is hidden before download');
    await checkDownload(page, '#ac-download-png', '.png');
    await shareHint.waitFor({ state: 'visible' });
    assert.equal(await shareHint.evaluate(element => element.hidden), false, 'Download reveals share hint');
    assert.ok(
      await shareHint.locator('a[href="/zh/lyrics-card-generator/"]').count() >= 1,
      'Share hint links to the Chinese lyrics card generator'
    );

    await context.close();
    assert.equal(pageErrors.length, 0, `Zero runtime and console errors: ${pageErrors.join('; ')}`);
    console.log('PASS: Issue #23 adversarial Playwright verification (4 URLs, LRC ↔ ASS, downloads + player handoff, collage grids, PNG uploads, drag-and-drop + sharing, desktop+390px)');
  } finally {
    try {
      await browser?.close();
    } finally {
      try {
        await server?.stop();
      } finally {
        await fs.rm(tmpDir, { recursive: true, force: true });
      }
    }
  }
}

main().catch(error => {
  console.error(error);
  process.exit(1);
});
