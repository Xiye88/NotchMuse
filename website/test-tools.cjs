// Browser tools run against the local VPS server. Catalog and artwork calls are live.
const assert = require('node:assert/strict');
const fs = require('node:fs/promises');
const path = require('node:path');
require('./check-analytics-tags.cjs').checkAnalyticsTags();
const { chromium } = require('playwright');

const base = (process.env.TOOLS_BASE_URL || 'http://127.0.0.1:8898').replace(/\/$/, '');
const screenshotDir = process.env.TOOLS_SCREENSHOT_DIR;
const site = 'https://notchmuse.com';
const pillars = {
  'lyrics-downloader': 'lyrics_lab', 'lyrics-card-generator': 'music_creation',
  'lyrics-translator': 'lyrics_lab', 'song-finder-by-lyrics': 'music_discovery'
};
const slugs = Object.keys(pillars);
const pages = slugs.flatMap(slug => ['', '/zh'].map(prefix => ({
  slug, url: prefix + '/' + slug + '/', lang: prefix ? 'zh-Hans' : 'en',
  pillar: pillars[slug]
})));
const analyticsProps = new Set([
  'tool_pillar', 'tool_name', 'lang', 'device_type', 'referrer_host', 'format', 'template',
  'aspect_ratio', 'target_tool', 'placement', 'platform', 'action', 'error_code',
  'result_count', 'line_count', 'bilingual', 'has_results', 'has_synced', 'feedback_type'
]);
const requiredEvents = [
  'tool_view', 'tool_start', 'tool_success', 'tool_error', 'tool_copy',
  'tool_export', 'tool_handoff', 'tool_app_download_click'
];

async function interceptAnalytics(context) {
  await context.route(/https:\/\/(?:www\.googletagmanager\.com|www\.pvuv\.ai)\//, route =>
    route.fulfill({ contentType: 'application/javascript', body: '' }));
  await context.route('**/t/static/array.js', route => route.fulfill({
    contentType: 'application/javascript',
    body: 'window.posthog = { init(key, options) { window.__posthogOptions = options; }, capture(name, props) { window.__capture("posthog", name, props); } };'
  }));
  await context.addInitScript(() => {
    window.__toolEvents = [];
    window.__capture = (provider, name, props) => {
      if (name.startsWith('tool_')) window.__toolEvents.push({ provider, name, props: structuredClone(props) });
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

function monitor(page) {
  const errors = [];
  page.on('pageerror', error => errors.push(error.message));
  page.on('console', message => {
    if (message.type() === 'error') errors.push(message.text());
  });
  page.on('response', response => {
    if (response.url().startsWith(base + '/') && response.status() >= 400) {
      errors.push(response.status() + ' ' + new URL(response.url()).pathname);
    }
  });
  page.on('requestfailed', request => {
    if (request.url().startsWith(base + '/')) {
      errors.push(request.failure()?.errorText + ' ' + new URL(request.url()).pathname);
    }
  });
  return errors;
}

async function observedEvents(page, expected, device) {
  await page.waitForFunction(() => ['posthog', 'gtag'].every(provider =>
    window.__toolEvents.some(event => event.provider === provider && event.name === 'tool_view')));
  const events = await page.evaluate(() => window.__toolEvents);
  const options = await page.evaluate(() => window.__posthogOptions);
  assert.equal(options.autocapture, false);
  assert.equal(options.disable_session_recording, true);
  for (const { props } of events) {
    assert.equal(props.tool_pillar, expected.pillar);
    assert.equal(props.tool_name, expected.slug.replaceAll('-', '_'));
    assert.equal(props.lang, expected.lang);
    assert.equal(props.device_type, device);
    assert.equal(typeof props.referrer_host, 'string');
    assert(Object.keys(props).every(key => analyticsProps.has(key)));
  }
  return events;
}

async function checkPages(browser) {
  const context = await browser.newContext({ reducedMotion: 'reduce' });
  await interceptAnalytics(context);
  const sitemap = await context.request.get(base + '/sitemap.xml');
  assert.equal(sitemap.status(), 200);
  const locs = new Set([...(await sitemap.text()).matchAll(/<loc>([^<]+)<\/loc>/g)].map(match => match[1]));
  const titles = new Set();
  const descriptions = new Set();

  for (const item of pages) {
    for (const [device, width, height] of [['desktop', 1440, 900], ['mobile', 390, 844]]) {
      const page = await context.newPage();
      await page.setViewportSize({ width, height });
      const errors = monitor(page);
      const apiRequests = [];
      page.on('request', request => {
        if (new URL(request.url()).pathname.startsWith('/api/tools/')) apiRequests.push(request.url());
      });
      const response = await page.goto(base + item.url, { waitUntil: 'networkidle' });
      assert.equal(response.status(), 200);
      assert.equal(response.headers()['cache-control'], 'no-cache, max-age=0, must-revalidate');
      assert.equal(response.headers()['content-security-policy'], "script-src 'self' https://www.googletagmanager.com https://www.pvuv.ai");
      for (const src of ['/analytics.js', '/posthog-init.js']) {
        assert.equal(await page.locator(`script:is([src="${src}"], [src^="${src}?"])`).count(), 1, item.url + ' ' + src);
      }
      assert.equal(await page.locator('script[src="https://www.pvuv.ai/f.js"][data-site="f9FFRntt"][data-api="https://in.pvuv.ai"]').count(),
        1, item.url + ' PVUV');
      assert.deepEqual(apiRequests, [], 'Initial pages make no catalog calls');
      assert.equal(await page.locator('html').getAttribute('lang'), item.lang);
      assert.equal(await page.locator('h1:visible').count(), 1);
      assert.equal(await page.locator('meta[name=robots][content*=noindex]').count(), 0);
      const title = await page.title();
      const description = await page.locator('meta[name=description]').getAttribute('content');
      assert(title && description);
      if (device === 'desktop') {
        assert(!titles.has(title) && !descriptions.has(description), 'Each page has distinct metadata');
        titles.add(title);
        descriptions.add(description);
      }
      const canonical = site + item.url;
      assert(locs.has(canonical), 'Canonical appears in the sitemap');
      assert.equal(await page.locator('link[rel=canonical]').getAttribute('href'), canonical);
      assert.equal(await page.locator('link[hreflang]').count(), 3);
      for (const [lang, prefix] of [['en', ''], ['zh-Hans', '/zh'], ['x-default', '']]) {
        assert.equal(await page.locator('link[hreflang="' + lang + '"]').getAttribute('href'),
          site + prefix + '/' + item.slug + '/');
      }
      assert.equal(await page.locator('meta[property="og:url"]').getAttribute('content'), canonical);
      assert.equal(await page.locator('meta[name="twitter:title"]').getAttribute('content'), title);
      const schemas = (await page.locator('script[type="application/ld+json"]').allTextContents()).map(JSON.parse);
      assert.deepEqual(schemas.map(schema => schema['@type']).sort(), ['BreadcrumbList', 'FAQPage', 'WebApplication']);
      assert.equal(schemas.find(schema => schema['@type'] === 'WebApplication').url, canonical);
      assert.equal(schemas.find(schema => schema['@type'] === 'BreadcrumbList').itemListElement.at(-1).item, canonical);
      assert.equal(schemas.find(schema => schema['@type'] === 'FAQPage').mainEntity.length, await page.locator('.faq details').count());
      assert.equal(await page.locator('script:not([type="application/ld+json"]):not([src])').count(), 0);
      const deferred = await page.evaluate(html =>
        !new DOMParser().parseFromString(html, 'text/html').querySelector('script[src]:not([defer])'), await response.text());
      assert(deferred, 'External scripts in the page source are deferred');
      assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), 'No horizontal overflow at ' + width);
      if (item.slug === 'lyrics-downloader') {
        assert.equal(await page.locator('[data-song]:visible').count(), 4);
        assert((await page.locator('#lyrics-query').boundingBox()).y < height);
        assert((await page.locator('#lyrics-empty').boundingBox()).y < height);
      } else if (item.slug === 'lyrics-card-generator') {
        assert((await page.locator('#card-canvas').boundingBox()).y < height);
        assert((await page.locator('#card-title').boundingBox()).y < height);
        assert(await page.locator('#card-canvas').evaluate(canvas => canvas.width > 100));
      } else {
        const translator = item.slug === 'lyrics-translator';
        const field = translator ? '#translator-lyrics' : '#finder-snippet';
        assert((await page.locator(field).boundingBox()).y < height);
        assert.equal(await page.locator(translator ? '[data-translation-sample]' : '[data-finder-sample]').count(), translator ? 3 : 4);
        assert.equal(await page.locator(translator ? '#translator-language option' : '#finder-language option').count(), translator ? 12 : 7);
      }
      const prefix = item.lang === 'en' ? '' : '/zh';
      for (const slug of slugs) {
        assert.equal(await page.locator(`.site-footer a[href="${prefix}/${slug}/"]`).count(), 1);
      }
      await observedEvents(page, item, device);
      assert.deepEqual(errors, []);
      if (screenshotDir && (device === 'desktop' || item.lang === 'en')) {
        const type = { 'lyrics-downloader': 'downloader', 'lyrics-card-generator': 'card',
          'lyrics-translator': 'translator', 'song-finder-by-lyrics': 'song-finder' }[item.slug];
        const language = item.lang === 'en' ? 'en' : 'zh';
        await page.screenshot({ path: path.join(screenshotDir, type + '-' + language + '-' + device + '.png') });
      }
      await page.close();
    }
    console.log('PASS: ' + item.url + ' metadata, CSP, initial workspace, desktop and mobile');
  }
  await context.close();
}

async function download(page, selector) {
  const [file] = await Promise.all([page.waitForEvent('download'), page.locator(selector).click()]);
  assert.equal(await file.failure(), null);
  const bytes = await fs.readFile(await file.path());
  return { name: file.suggestedFilename(), bytes };
}

function checkPng(file, width, height) {
  assert(file.name.endsWith('.png'));
  assert.deepEqual([...file.bytes.subarray(0, 8)], [137, 80, 78, 71, 13, 10, 26, 10]);
  assert.equal(file.bytes.toString('ascii', 12, 16), 'IHDR');
  assert.equal(file.bytes.readUInt32BE(16), width);
  assert.equal(file.bytes.readUInt32BE(20), height);
}

async function workflow(browser) {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, reducedMotion: 'reduce' });
  await interceptAnalytics(context);
  await context.grantPermissions(['clipboard-read', 'clipboard-write']);
  await context.route('https://dl.notchmuse.com/latest/NotchMuse-Windows-Setup.exe', route =>
    route.fulfill({ headers: { 'Content-Disposition': 'attachment; filename="test-app.exe"' }, body: 'download URL check' }));
  const page = await context.newPage();
  const errors = monitor(page);
  await page.goto(base + '/lyrics-downloader/');
  await page.locator('#lyrics-query').fill('Yellow Coldplay');
  const [search] = await Promise.all([
    page.waitForResponse(response => response.url().includes('/api/tools/lyrics-search?')),
    page.locator('#lyrics-search button[type=submit]').click()
  ]);
  assert.equal(search.status(), 200);
  assert.equal(search.headers()['cache-control'], 'no-store');
  const searchData = await search.json();
  assert.equal(searchData.source, 'LRCLIB + iTunes');
  assert(searchData.results.length <= 20 && searchData.results.some(result =>
    /yellow/i.test(result.trackName) && /coldplay/i.test(result.artistName) && result.hasSynced));
  await page.locator('.lyric-line').first().waitFor();
  assert.match(await page.locator('#track-header h3').textContent(), /yellow/i);
  const trackTitle = await page.locator('#track-header h3').textContent();
  await page.locator('[data-format=txt]').click();
  assert.equal(await page.locator('[data-format=txt]').getAttribute('aria-selected'), 'true');
  assert.equal(await page.locator('.lyric-line time').count(), 0);
  await page.locator('#lyrics-copy').click();
  await page.waitForFunction(() => window.__toolEvents.some(event => event.name === 'tool_copy'));
  assert((await page.evaluate(() => navigator.clipboard.readText())).trim());

  // Force a clipboard failure without blocking any of the live backend requests.
  await page.evaluate(() => { navigator.clipboard.writeText = () => Promise.reject(new Error('test denied')); });
  await page.locator('#lyrics-copy').click();
  await page.waitForFunction(() => window.__toolEvents.some(event => event.name === 'tool_error' && event.props.error_code === 'clipboard'));
  await page.evaluate(() => { delete navigator.clipboard.writeText; });

  await page.locator('[data-format=srt]').click();
  assert.match(await page.locator('#lyrics-raw').textContent(), /\d{2}:\d{2}:\d{2},\d{3} --> /);
  const srt = await download(page, '[data-export=srt]');
  assert(srt.name.endsWith('.srt'));
  assert.match(srt.bytes.toString(), /^1\n\d{2}:\d{2}:\d{2},\d{3} --> /);
  const txt = await download(page, '[data-export=txt]');
  assert(txt.name.endsWith('.txt') && txt.bytes.length > 30);
  assert(!/^\[\d+:\d{2}/m.test(txt.bytes.toString()));
  await page.locator('[data-format=lrc]').click();
  assert(await page.locator('.lyric-line time').count() > 1);
  const lrc = await download(page, '[data-export=lrc]');
  assert(lrc.name.endsWith('.lrc'));
  assert.match(lrc.bytes.toString(), /^\[\d+:\d{2}(?:[.:]\d+)?\]/m);

  const firstLines = page.locator('.lyric-line > span');
  const selected = (await firstLines.allTextContents()).slice(0, 2);
  await page.locator('.lyric-line').nth(0).click();
  await page.locator('.lyric-line').nth(1).click();
  assert.equal(await page.locator('.lyric-line[aria-pressed=true]').count(), 2);

  const app = await download(page, '[data-download-placement="lyrics-downloader-banner"][data-platform="windows"]');
  assert.equal(app.name, 'test-app.exe');
  // A direct call with private fields tests the allowlist as well as the normal UI paths.
  await page.evaluate(text => {
    window.NotchMuseTools.track('tool_success', { result_count: 2, format: text, query: text, title: text, lyrics: text, image: text });
  }, 'PRIVATE_TEST_PAYLOAD');
  await page.waitForLoadState('networkidle');
  // Preserve the source page's analytics across the handoff navigation.
  await page.evaluate(() => {
    document.getElementById('make-card').addEventListener('click', () => {
      sessionStorage.setItem('notchmuse.test.events', JSON.stringify(window.__toolEvents));
    }, { once: true });
  });
  await Promise.all([page.waitForURL(base + '/lyrics-card-generator/'), page.locator('#make-card').click()]);
  assert(await page.locator('#card-import').isVisible());
  assert.equal(await page.locator('#card-title').inputValue(), trackTitle);
  assert.match(await page.locator('#card-artist').inputValue(), /coldplay/i);
  assert.equal(await page.locator('#card-lyrics').inputValue(), selected.join('\n'));
  assert.equal(await page.evaluate(() => sessionStorage.getItem('notchmuse.tool_handoff.v1')), null);
  const sourceEvents = await page.evaluate(() => JSON.parse(sessionStorage.getItem('notchmuse.test.events')));
  assert.deepEqual(new Set(sourceEvents.map(event => event.name)), new Set(requiredEvents));

  for (const template of ['vinyl-dark', 'warm-alabaster', 'misty-sage', 'midnight-glass', 'editorial-cream', 'sunset-vinyl']) {
    const button = page.locator('[data-template=' + template + ']');
    await button.click();
    assert.equal(await button.getAttribute('aria-pressed'), 'true');
  }
  await page.locator('[data-mode=bilingual]').click();
  assert(await page.locator('#card-translation').isVisible());
  await page.locator('#card-translation').fill('只用于本地测试的译文\n测试第二行');
  await page.locator('#cover-query').fill('Yellow Coldplay');
  const [coverSearch] = await Promise.all([
    page.waitForResponse(response => response.url().includes('/api/tools/artwork-search?')),
    page.locator('#cover-search button[type=submit]').click()
  ]);
  assert.equal(coverSearch.status(), 200);
  const firstCover = page.locator('#cover-picker button').first();
  const image = firstCover.locator('img');
  await image.waitFor();
  await page.waitForFunction(() => document.querySelector('#cover-picker img')?.naturalWidth > 0);
  const proxyURL = await image.getAttribute('src');
  assert(proxyURL.startsWith('/api/tools/artwork-img?url='));
  const proxyResponse = await context.request.get(base + proxyURL);
  assert.equal(proxyResponse.status(), 200);
  assert.equal(proxyResponse.headers()['cache-control'], 'public, max-age=86400');
  assert.equal(proxyResponse.headers()['access-control-allow-origin'], '*');
  assert.match(proxyResponse.headers()['content-type'], /^image\//);
  await firstCover.click();
  await page.waitForFunction(() => document.querySelector('#cover-picker button')?.getAttribute('aria-pressed') === 'true');
  await page.locator('[data-template=midnight-glass]').click();
  assert(await page.locator('#card-canvas').evaluate(canvas => canvas.toDataURL('image/png').startsWith('data:image/png;base64,')));

  let png;
  for (const [ratio, width, height] of [['1:1', 1080, 1080], ['4:5', 1080, 1350], ['9:16', 1080, 1920], ['16:9', 1920, 1080]]) {
    const button = page.locator('[data-ratio="' + ratio + '"]');
    await button.click();
    assert.equal(await button.getAttribute('aria-selected'), 'true');
    assert.equal(await page.locator('#card-dimensions').textContent(), width + ' × ' + height);
    png = await download(page, '#card-download');
    checkPng(png, width, height);
  }
  await page.locator('#card-copy').click();
  await page.waitForFunction(() => window.__toolEvents.some(event => event.name === 'tool_copy' && event.props.format === 'png'));
  assert(await page.evaluate(async () => (await navigator.clipboard.read()).some(item => item.types.includes('image/png'))));
  const apiAfterUpload = [];
  page.on('request', request => {
    if (new URL(request.url()).pathname.startsWith('/api/tools/')) apiAfterUpload.push(request.url());
  });
  await page.locator('#cover-clear').click();
  await page.locator('#cover-file').setInputFiles({ name: 'local-cover.png', mimeType: 'image/png', buffer: png.bytes });
  await page.waitForFunction(() => document.querySelector('#cover-status').textContent === 'Cover applied.');
  assert.deepEqual(apiAfterUpload, [], 'Local upload never calls the backend');
  checkPng(await download(page, '#card-download'), 1920, 1080);
  const cardEvents = await observedEvents(page, pages[2], 'desktop');

  await Promise.all([page.waitForURL(base + '/lyrics-downloader/'), page.locator('#find-lyrics').click()]);
  assert.match(await page.locator('#lyrics-query').inputValue(), /yellow.*coldplay/i);
  await page.locator('#lyrics-query').fill('Yellow');
  await page.locator('#lyrics-artist').fill('Coldplay');
  await page.locator('#lyrics-search button[type=submit]').click();
  await page.locator('.lyric-line').first().waitFor();
  await page.waitForLoadState('networkidle');
  await Promise.all([page.waitForURL(base + '/lrc-tools/'), page.locator('#edit-lrc').click()]);
  assert.equal(await page.locator('#lrc2srt-input').inputValue(), lrc.bytes.toString().replace(/\r\n?/g, '\n'));
  assert.match(await page.locator('#lrc2srt-output').inputValue(), /^1\n\d{2}:\d{2}:\d{2},\d{3} --> /);
  assert.match(await page.locator('#lrc2srt-stats').textContent(), /Imported from Lyrics Downloader/);
  assert.equal(await page.locator('#shift-input').inputValue(), await page.locator('#lrc2srt-input').inputValue());
  assert.equal(await page.evaluate(() => sessionStorage.getItem('notchmuse.tool_handoff.v1')), null);

  for (const provider of ['posthog', 'gtag']) {
    const received = sourceEvents.filter(event => event.provider === provider);
    assert.deepEqual(new Set(received.map(event => event.name)), new Set(requiredEvents));
    for (const { props } of received) {
      assert.equal(props.tool_pillar, 'lyrics_lab');
      assert.equal(props.tool_name, 'lyrics_downloader');
      assert.equal(props.device_type, 'desktop');
      assert.equal(props.lang, 'en');
      assert(Object.keys(props).every(key => analyticsProps.has(key)));
    }
  }
  const analytics = JSON.stringify([...sourceEvents, ...cardEvents]);
  for (const value of ['Yellow Coldplay', trackTitle, ...selected, '只用于本地测试的译文', 'PRIVATE_TEST_PAYLOAD', 'local-cover.png']) {
    assert(!analytics.includes(value), 'Private content omitted from analytics');
  }
  assert.deepEqual(errors, []);
  await context.close();
  console.log('PASS: live lyrics and artwork, LRC/TXT/SRT files, four exact PNG sizes, clipboard, handoffs and private analytics');
  return searchData.results.find(track => track.hasSynced).id;
}

async function submitTool(page, selector, endpoint) {
  const [response] = await Promise.all([
    page.waitForResponse(item => new URL(item.url()).pathname === '/api/tools/' + endpoint &&
      item.request().method() === 'POST', { timeout: 90000 }),
    page.locator(selector).click()
  ]);
  const data = await response.json();
  assert.equal(response.status(), 200, JSON.stringify(data));
  assert.equal(response.headers()['cache-control'], 'no-store');
  return data;
}

async function checkRateLimitGuidance(browser) {
  const context = await browser.newContext();
  await interceptAnalytics(context);
  const page = await context.newPage();
  const email = 'support@notchmuse.com';
  const limits = { perMin: 2, perHour: 12, perDay: 25 };
  const cases = [
    ['/lyrics-translator/', 'lyrics-translate', 'translator', 'lyrics', 'translation', 'rate_limited', 'per_min',
      /2\/min, 12\/hour, and 25\/day.*wait 1 minute or come back in 1 hour.*whitelist/],
    ['/song-finder-by-lyrics/', 'song-finder', 'finder', 'snippet', 'finder', 'rate_limited', 'per_hour',
      /Hourly free limit reached.*come back in 1 hour.*whitelist/],
    ['/zh/lyrics-translator/', 'lyrics-translate', 'translator', 'lyrics', 'translation', 'rate_limited', 'per_day',
      /今日免费调用上限.*每天 25 次.*明天.*白名单/],
    ['/zh/song-finder-by-lyrics/', 'song-finder', 'finder', 'snippet', 'finder', 'daily_limit_reached', 'global_day',
      /全站免费调用额度已达上限.*UTC 次日.*白名单/]
  ];
  for (const [url, endpoint, form, input, statusId, error, window, expected] of cases) {
    await page.route('**/api/tools/' + endpoint, route => route.fulfill({
      status: 429, json: { ok: false, error, detail: { window, limits, contactEmail: email } }
    }), { times: 1 });
    await page.goto(base + url);
    await page.locator(`#${form}-${input}`).fill('A line of lyrics for the rate-limit test');
    await page.locator(`#${form}-form [type=submit]`).click();
    const status = page.locator(`#${statusId}-status`);
    const link = status.locator(`a[href="mailto:${email}"]`);
    await link.waitFor();
    assert.equal(await link.textContent(), email);
    assert.match(await status.textContent(), expected);
  }
  await context.close();
  console.log('PASS: both LLM tools show bilingual 429 guidance with a support email link');
}

async function phaseTwoWorkflow(browser) {
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, reducedMotion: 'reduce' });
  await interceptAnalytics(context);
  await context.grantPermissions(['clipboard-read', 'clipboard-write']);
  const page = await context.newPage();
  const errors = monitor(page);
  const messages = [];
  const privateLine = 'PhaseTwoPrivateLyric — pale lantern on the river';
  const privateSnippet = 'PhaseTwoPrivateSnippet inaccurately remembered';
  const emptySnippet = 'PhaseTwoPrivateEmpty discard all fabricated matches';
  const lrcText = `[00:01.27] ${privateLine}\n[00:09.40][00:19.65] The river keeps its own time`;

  await page.goto(base + '/lyrics-translator/');
  await page.locator('#translator-file').setInputFiles({
    name: 'phase-two-private.lrc', mimeType: 'text/plain', buffer: Buffer.from(lrcText)
  });
  await page.waitForFunction(() => document.querySelector('#translator-count').textContent.startsWith('2 /'));
  await page.locator('#translator-title').fill('PhaseTwoPrivateTitle');
  await page.locator('#translator-artist').fill('PhaseTwoPrivateArtist');
  await page.locator('#translator-language').selectOption('ja');
  await page.locator('#translator-notes').check();
  const first = await submitTool(page, '#translator-form [type=submit]', 'lyrics-translate');
  assert.equal(first.cached, false);
  assert.deepEqual(first.lines.map(line => line.timestamp), ['[00:01.27]', '[00:09.40][00:19.65]']);
  await page.locator('#translation-lines li').first().waitFor();
  assert.equal(await page.locator('#translation-lines time').first().textContent(), '[00:01.27]');
  assert.equal(await page.locator('#translation-lines li').count(), 2);
  await page.locator('#translation-tab-pairs').press('ArrowRight');
  assert(await page.locator('#translation-lrc').isVisible());
  assert.match(await page.locator('#translation-lrc pre').textContent(), /^\[00:01\.27\].+ \/ 訳文 1/m);
  await page.locator('#translation-alternate').check();
  assert.match(await page.locator('#translation-lrc pre').textContent(), /\n\[00:01\.27\] 訳文 1/);
  await page.locator('#translation-tab-txt').click();
  assert(await page.locator('#translation-txt').isVisible());
  assert(!(await page.locator('#translation-txt pre').textContent()).includes('[00:01.27]'));
  await page.locator('#translation-tab-meaning').click();
  assert(await page.locator('#translation-meaning').isVisible());
  assert.match(await page.locator('#translation-meaning').textContent(), /穏やか.*音の反復/);
  await page.locator('#translation-copy').click();
  await page.waitForFunction(() => window.__toolEvents.some(event => event.name === 'tool_copy'));
  assert.match(await page.evaluate(() => navigator.clipboard.readText()), /PhaseTwoPrivateLyric.+\n訳文 1/);

  const lrc = await download(page, '#translation-save-lrc');
  assert(lrc.name.endsWith('.lrc'));
  assert(lrc.bytes.toString().includes('[00:09.40][00:19.65] 訳文 2'));
  const txt = await download(page, '#translation-save-txt');
  assert(txt.name.endsWith('.txt'));
  assert(!txt.bytes.toString().includes('[00:'));
  await page.locator('#translator-timestamps').uncheck();
  assert(await page.locator('#translation-save-lrc').isDisabled());
  await page.locator('#translator-timestamps').check();

  const repeated = await submitTool(page, '#translator-form [type=submit]', 'lyrics-translate');
  assert.equal(repeated.cached, true);
  await page.locator('#translation-tab-pairs').click();
  await page.locator('#translation-lines button').nth(1).click();
  assert.equal(await page.locator('#translation-lines button[aria-pressed=true]').count(), 1);
  const translatorPage = pages.find(item => item.url === '/lyrics-translator/');
  messages.push(...await observedEvents(page, translatorPage, 'desktop'));
  await Promise.all([page.waitForURL(base + '/lyrics-card-generator/'), page.locator('#translation-card').click()]);
  assert.equal(await page.locator('[data-mode=bilingual]').getAttribute('aria-selected'), 'true');
  assert.equal(await page.locator('#card-lyrics').inputValue(), 'The river keeps its own time');
  assert.equal(await page.locator('#card-translation').inputValue(), '訳文 2');
  assert.equal(await page.locator('#card-title').inputValue(), 'PhaseTwoPrivateTitle');
  assert.equal(await page.evaluate(() => sessionStorage.getItem('notchmuse.tool_handoff.v1')), null);

  await page.goto(base + '/lyrics-translator/');
  await page.locator('#translator-lyrics').fill(lrcText);
  await page.locator('#translator-language').selectOption('ja');
  await submitTool(page, '#translator-form [type=submit]', 'lyrics-translate');
  await Promise.all([page.waitForURL(base + '/lrc-tools/'), page.locator('#translation-edit').click()]);
  assert.match(await page.locator('#shift-input').inputValue(), /\[00:01\.27\] .* \/ 訳文 1/);

  await page.goto(base + '/song-finder-by-lyrics/');
  const catalog = await submitTool(page, '[data-finder-sample=exact]', 'song-finder');
  assert.equal(catalog.usedLlm, false);
  assert.equal(catalog.provider, 'catalog');
  const selectedTrack = catalog.results.find(result => /^the beatles$/i.test(result.artist));
  assert(selectedTrack?.lrclibId);
  const beatles = page.locator(`.song-result[data-lyric-id="${selectedTrack.lrclibId}"]`);
  await beatles.waitFor();
  assert.match(await beatles.textContent(), /Verified Lyrics Match · 100%/);
  assert.match(await beatles.locator('mark').textContent(), /here comes the sun/i);
  for (const [label, origin] of [['Apple Music', 'https://music.apple.com/'], ['Spotify', 'https://open.spotify.com/'],
    ['YouTube Music', 'https://music.youtube.com/']]) {
    assert((await beatles.getByRole('link', { name: label }).getAttribute('href')).startsWith(origin));
  }
  assert((await beatles.locator('img').getAttribute('src')).startsWith('/api/tools/artwork-img?url='));
  await Promise.all([page.waitForURL(base + '/lyrics-downloader/'), beatles.locator('[data-finder-action=lyrics_downloader]').click()]);
  await page.locator('.lyric-line').first().waitFor();
  assert.match(await page.locator('#lyrics-query').inputValue(), /here comes the sun.*beatles/i);
  assert.match(await page.locator('#track-header h3').textContent(), /here comes the sun/i);
  await Promise.all([page.waitForURL(base + '/lyrics-translator/'), page.locator('#translate-lyrics').click()]);
  assert.match(await page.locator('#translator-lyrics').inputValue(), /\[\d+:/);
  assert.match(await page.locator('#translator-artist').inputValue(), /beatles/i);

  await page.goto(base + '/song-finder-by-lyrics/');
  await page.locator('#finder-snippet').fill(privateSnippet);
  const recovered = await submitTool(page, '#finder-form [type=submit]', 'song-finder');
  assert.equal(recovered.usedLlm, true);
  assert.equal(recovered.results.length, 1);
  assert.equal(recovered.results[0].title.toLowerCase(), 'yellow');
  assert.equal(recovered.results[0].verification, 'catalog_verified');
  const yellow = page.locator('.song-result').filter({ hasText: 'Coldplay' });
  assert.match(await yellow.textContent(), /Catalog Verified/);
  assert.equal(await page.getByText('Fabricated Fixture Anthem', { exact: true }).count(), 0);
  const finderPage = pages.find(item => item.url === '/song-finder-by-lyrics/');
  messages.push(...await observedEvents(page, finderPage, 'desktop'));
  await Promise.all([page.waitForURL(base + '/lyrics-translator/'), yellow.locator('[data-finder-action=lyrics_translator]').click()]);
  assert.match(await page.locator('#translator-title').inputValue(), /yellow/i);
  assert.match(await page.locator('#translator-lyrics').inputValue(), /look at the stars/i);
  assert.match(await page.locator('#translation-status').textContent(), /imported/i);
  assert(await page.locator('#translator-track img').isVisible());

  await page.goto(base + '/song-finder-by-lyrics/');
  await page.locator('#finder-snippet').fill(privateSnippet);
  const cached = await submitTool(page, '#finder-form [type=submit]', 'song-finder');
  assert(cached.cached && !cached.usedLlm);
  await Promise.all([page.waitForURL(base + '/lyrics-card-generator/'), yellow.locator('[data-finder-action=lyrics_card_generator]').click()]);
  assert.match(await page.locator('#card-title').inputValue(), /yellow/i);
  assert.match(await page.locator('#card-lyrics').inputValue(), /look at the stars/i);

  await page.goto(base + '/song-finder-by-lyrics/');
  await page.locator('#finder-snippet').fill(emptySnippet);
  const empty = await submitTool(page, '#finder-form [type=submit]', 'song-finder');
  assert(empty.usedLlm && empty.honestEmpty);
  assert.deepEqual(empty.results, []);
  assert.match(await page.locator('#finder-status').textContent(), /couldn’t verify a matching song/);
  messages.push(...await observedEvents(page, finderPage, 'desktop'));

  const telemetry = JSON.stringify(messages);
  for (const marker of [privateLine, privateSnippet, emptySnippet, 'PhaseTwoPrivateTitle', 'PhaseTwoPrivateArtist',
    'phase-two-private.lrc', '訳文 1', 'Fabricated Fixture Anthem', 'The Beatles', 'Coldplay']) {
    assert(!telemetry.includes(marker), 'Private request and result content omitted from analytics');
  }
  assert.deepEqual(errors, []);
  await context.close();
  console.log('PASS: translator tabs, lossless timings, clipboard, LRC/TXT files, bilingual card and timing handoffs');
  console.log('PASS: live Layer 1 lyrics/artwork/links, mock LLM recovery and verification, honest empty, three finder handoffs and private telemetry');
}

async function checkAPI(browser, id) {
  const context = await browser.newContext({ extraHTTPHeaders: { 'CF-Connecting-IP': '192.0.2.71' } });
  const api = context.request;
  const endpoint = base + '/api/tools/';
  for (const url of [
    'https://example.com/a.png', 'http://is1-ssl.mzstatic.com/a.png',
    'https://is1-ssl.mzstatic.com.example.com/a.png', 'https://is1-ssl.mzstatic.com@example.com/a.png'
  ]) {
    const response = await api.get(endpoint + 'artwork-img', { params: { url } });
    assert.equal(response.status(), 403);
    assert.deepEqual(await response.json(), { ok: false, error: 'forbidden_host' });
    assert.equal(response.headers()['cache-control'], 'no-store');
  }
  const lyrics = await api.get(endpoint + 'lyrics-get', { params: { id } });
  assert.equal(lyrics.status(), 200);
  assert.equal(lyrics.headers()['cache-control'], 'no-store');
  const { track } = await lyrics.json();
  assert.equal(track.id, id);
  assert(track.hasSynced && track.syncedLyrics);

  // Use an independent client key and a request that never contacts an upstream.
  const probe = () => api.get(endpoint + 'lyrics-get?id=invalid', { headers: { 'CF-Connecting-IP': '192.0.2.72' } });
  const responses = await Promise.all(Array.from({ length: 31 }, probe));
  assert.equal(responses.filter(response => response.status() === 400).length, 30);
  assert.deepEqual(await responses.find(response => response.status() === 429)?.json(), { ok: false, error: 'rate_limited' });
  assert.equal((await api.get(endpoint + 'lyrics-get?id=invalid')).status(), 400, 'Rate limit is isolated per client');
  await context.close();
  console.log('PASS: artwork allowlist, lyrics by ID, cache headers and concurrent per-IP rate limiting');
}

async function checkNoJS(browser) {
  const context = await browser.newContext({ javaScriptEnabled: false, viewport: { width: 390, height: 844 } });
  for (const { url, slug, lang } of pages) {
    const page = await context.newPage();
    assert.equal((await page.goto(base + url)).status(), 200);
    assert(await page.locator('h1').isVisible());
    assert(await page.locator('noscript .tool-nojs').isVisible());
    assert(await page.locator('.guide-section table').isVisible());
    assert(await page.locator('.tool-banner a[data-platform=mac]').isVisible());
    if (slug === 'lyrics-card-generator') assert(await page.locator('#card-fallback').isVisible());
    const faq = page.locator('.faq details').first();
    await faq.locator('summary').click();
    assert.equal(await faq.getAttribute('open'), '');
    const next = (lang === 'en' ? '/zh/' : '/') + slug + '/';
    await Promise.all([page.waitForURL(base + next), page.locator('#language-toggle').click()]);
    await page.close();
  }
  await context.close();
  console.log('PASS: all eight tool pages remain readable with JavaScript disabled');
}

(async () => {
  if (screenshotDir) await fs.mkdir(screenshotDir, { recursive: true });
  const browser = await chromium.launch({ headless: true,
    ...(process.env.PLAYWRIGHT_EXECUTABLE_PATH ? { executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH } : { channel: 'chrome' })
  });
  try {
    await checkPages(browser);
    await checkNoJS(browser);
    await checkRateLimitGuidance(browser);
    await phaseTwoWorkflow(browser);
    await checkAPI(browser, await workflow(browser));
  } finally {
    await browser.close();
  }
})().catch(error => { console.error(error); process.exitCode = 1; });
