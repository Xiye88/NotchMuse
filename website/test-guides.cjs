// Local browser checks; analytics and downloads are intercepted.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');
const base = process.env.SHOWCASE_URL || 'http://127.0.0.1:8891';
const output = process.env.SHOWCASE_EVIDENCE;
const topics = [
  'spotify-lyrics-mac',
  'menu-bar-lyrics',
  'apple-music-desktop-lyrics-mac',
  'macbook-notch-lyrics',
  'lyricsx-alternative',
  'soda-music-lyrics-mac',
  'netease-cloud-music-lyrics-mac',
  'qq-music-lyrics-mac',
  'floating-lyrics-mac',
  'mac-dynamic-island-lyrics',
  'best-macbook-notch-apps',
];
const urls = ['/', '/zh/', ...topics.flatMap(slug => [`/${slug}/`, `/zh/${slug}/`])];
const sitemap = fs.readFileSync(path.join(__dirname, 'sitemap.xml'), 'utf8');
const otherPages = ['windows', 'compatible-players', 'lrc-tools', 'lrc-to-srt', 'srt-to-lrc', 'lyrics-to-pdf', 'lrc-generator', 'lyrics-to-lrc', 'lrc-editor', 'lrc-player', 'lrc-to-vtt', 'vtt-to-lrc', 'lrc-validator', 'romanized-lyrics', 'korean-lyrics-romanization', 'lrc-to-ass', 'album-collage-maker', 'lyrics-downloader', 'lyrics-card-generator', 'lyrics-translator', 'song-finder-by-lyrics']
  .flatMap(slug => ['/' + slug + '/', '/zh/' + slug + '/']);
const publishedGuidePages = [
  { suffix: '/guides/', schemaType: 'CollectionPage' },
  { suffix: '/guides/how-to-see-lyrics-on-spotify-desktop/', schemaType: 'Article' },
  { suffix: '/guides/spotify-lyrics-not-showing/', schemaType: 'Article' },
  { suffix: '/guides/how-to-keep-spotify-lyrics-on-screen/', schemaType: 'Article' },
  { suffix: '/guides/spotify-taskbar-lyrics-windows/', schemaType: 'Article' },
  { suffix: '/guides/spotify-lyrics-not-syncing/', schemaType: 'Article' },
  { suffix: '/guides/spotify-menu-bar-lyrics-setup/', schemaType: 'Article' },
  { suffix: '/guides/macbook-notch-lyrics-setup/', schemaType: 'Article' },
  { suffix: '/guides/why-spotify-lyrics-are-wrong/', schemaType: 'Article' },
  { suffix: '/guides/how-to-see-lyrics-on-apple-music-mac/', schemaType: 'Article' },
  { suffix: '/guides/youtube-music-lyrics-not-showing/', schemaType: 'Article' },
  { suffix: '/guides/how-to-fix-lrc-timing/', schemaType: 'Article' },
  { suffix: '/guides/spotify-miniplayer-lyrics/', schemaType: 'Article', h1: 'Can Spotify MiniPlayer Show Lyrics?', requiredLinks: ['/guides/'] },
  { suffix: '/guides/can-you-download-spotify-lyrics/', schemaType: 'Article', h1: 'Can You Download Lyrics from Spotify?', requiredLinks: ['/guides/'] },
  { suffix: '/guides/how-to-translate-spotify-lyrics/', schemaType: 'Article', h1: 'How to Translate Spotify Lyrics on Desktop', requiredLinks: ['/guides/'] },
  { suffix: '/guides/what-are-synced-lyrics/', schemaType: 'Article', h1: 'What Are Synced Lyrics?', requiredLinks: ['/guides/'] },
  { suffix: '/guides/how-to-convert-lrc-to-srt/', schemaType: 'Article', h1: 'How to Convert an LRC File to SRT', requiredLinks: ['/guides/'] },
  { suffix: '/guides/best-lyrics-apps-for-mac/', schemaType: 'Article', h1: 'Best Lyrics Apps for Mac: A Hands-On Comparison', requiredLinks: ['/guides/'] },
  { suffix: '/guides/spotify-vs-apple-music-lyrics/', schemaType: 'Article', h1: 'Spotify vs. Apple Music Lyrics on Desktop', requiredLinks: ['/guides/'] },
  { suffix: '/guides/what-is-an-lrc-file/', schemaType: 'Article', h1: 'What Is an LRC File?', requiredLinks: ['/guides/', '/lrc-tools/', '/lrc-generator/', '/lyrics-to-lrc/', '/lrc-editor/'] },
  { suffix: '/guides/how-to-open-and-play-an-lrc-file/', schemaType: 'Article', h1: 'How to Open and Play an LRC File', requiredLinks: ['/guides/', '/lrc-player/', '/lrc-tools/', '/lrc-editor/', '/lyrics-downloader/'] },
  { suffix: '/guides/how-to-create-synced-lyrics-for-a-song/', schemaType: 'Article', h1: 'How to Create Synced Lyrics for a Song', requiredLinks: ['/guides/', '/lrc-generator/', '/lyrics-to-lrc/', '/lrc-editor/', '/lrc-player/'] },
];
const publishedGuidePaths = publishedGuidePages.map(page => page.suffix);
const batch1ProductPaths = [
  '/spotify-lyrics-mac/',
  '/zh/spotify-lyrics-mac/',
  '/windows/',
  '/floating-lyrics-mac/',
  '/menu-bar-lyrics/',
];
const batch2ProductPaths = ['/youtube-music-desktop-lyrics/'];
const sitemapPaths = [...sitemap.matchAll(/<loc>([^<]+)<\/loc>/g)].map(m => new URL(m[1]).pathname);
assert.equal(sitemapPaths.length, 93);
assert.equal(new Set(sitemapPaths).size, sitemapPaths.length, 'Unique sitemap paths');
assert.deepEqual(sitemapPaths, [
  ...urls.slice(0, 2),
  ...otherPages,
  ...urls.slice(2),
  ...publishedGuidePaths.slice(0, 5),
  ...batch2ProductPaths,
  ...publishedGuidePaths.slice(5),
  '/brandpack/',
  '/about/',
  '/privacy/',
  '/terms/',
]);
const titles = new Set();
const descriptions = new Set();
for (const suffix of urls) {
  const html = fs.readFileSync(path.join(__dirname, suffix, 'index.html'), 'utf8');
  const title = html.match(/<title>([^<]+)<\/title>/)[1];
  const description = html.match(/<meta name="description" content="([^"]+)"/)[1];
  assert(!titles.has(title), `Repeated title: ${suffix}`);
  assert(!descriptions.has(description), `Repeated description: ${suffix}`);
  titles.add(title); descriptions.add(description);
  const zh = suffix.startsWith('/zh/');
  const home = suffix === '/' || suffix === '/zh/';
  const canonical = 'https://notchmuse.com' + suffix;
  const schemaBlocks = [...html.matchAll(/<script type="application\/ld\+json">([\s\S]*?)<\/script>/g)].map(m => JSON.parse(m[1]));
  const applications = schemaBlocks.filter(item => item['@type'] === 'SoftwareApplication');
  assert.equal(applications.length, 1, `One application schema: ${suffix}`);
  assert.deepEqual(applications[0], {
    '@context': 'https://schema.org', '@type': 'SoftwareApplication', name: 'NotchMuse',
    url: canonical, inLanguage: zh ? 'zh-Hans' : 'en',
    operatingSystem: home ? ['macOS 14+ (Apple Silicon)', 'Windows 11/10'] : zh ? 'macOS 14 或更高版本' : 'macOS 14 or later',
    applicationCategory: 'MultimediaApplication',
    offers: { '@type': 'Offer', price: '0', priceCurrency: 'USD' },
    downloadUrl: home ? [
      'https://dl.notchmuse.com/latest/NotchMuse.dmg',
      'https://dl.notchmuse.com/latest/NotchMuse-Windows-Setup.exe',
    ] : 'https://dl.notchmuse.com/latest/NotchMuse.dmg',
    sameAs: 'https://github.com/Xiye88/NotchMuse',
  }, `Verified schema field whitelist: ${suffix}`);
  const breadcrumbs = schemaBlocks.filter(item => item['@type'] === 'BreadcrumbList');
  assert.equal(breadcrumbs.length, home ? 0 : 1);
  assert.equal(schemaBlocks.length, home ? 1 : 2);
  if (!home) assert.equal(breadcrumbs[0].itemListElement[1].item, canonical);
  assert(html.includes(`<html lang="${applications[0].inLanguage}">`));
  assert(html.includes(`<link rel="canonical" href="${canonical}">`));
  const englishPath = zh ? suffix.replace(/^\/zh/, '') || '/' : suffix;
  for (const [code, target] of [['en', englishPath], ['zh-Hans', '/zh' + englishPath], ['x-default', englishPath]]) {
    assert(html.includes(`<link rel="alternate" hreflang="${code}" href="https://notchmuse.com${target}">`));
  }
  if (!home) {
    assert(!html.includes('NotchMuse v0.8.0'), `No fixed old comparison baseline: ${suffix}`);
  }
  // Resolve every local link and fragment against its actual target page.
  for (const match of html.matchAll(/(?:href|src|poster|data-src)="([^"]+)"/g)) {
    const url = new URL(match[1], `https://notchmuse.com${suffix}`);
    if (url.origin !== 'https://notchmuse.com') continue;
    const target = path.join(__dirname, url.pathname, url.pathname.endsWith('/') ? 'index.html' : '');
    assert(fs.existsSync(target), `Missing target ${suffix}: ${match[1]}`);
    if (url.hash) {
      const text = fs.readFileSync(target, 'utf8');
      assert(text.includes(`id="${url.hash.slice(1)}"`), `Missing anchor ${suffix}: ${match[1]}`);
    }
  }
}
function readPage(suffix) {
  return fs.readFileSync(path.join(__dirname, suffix, 'index.html'), 'utf8');
}
function assertGuideTocAnchors(suffix, html) {
  for (const aside of html.matchAll(/<aside\b[^>]*class="[^"]*\bguide-toc\b[^"]*"[\s\S]*?<\/aside>/gi)) {
    for (const link of aside[0].matchAll(/href="#([^"]+)"/g)) {
      assert(html.includes(`id="${link[1]}"`), `Missing guide TOC anchor ${suffix}: #${link[1]}`);
    }
  }
}
function assertNoZhLinks(suffix, html) {
  for (const match of html.matchAll(/<a\b[^>]*href="\/zh\/[^"]*"[^>]*>/gi)) {
    assert(match[0].includes('id="language-toggle"'), `Unexpected EN/ZH link ${suffix}: ${match[0]}`);
  }
}

for (const page of publishedGuidePages) {
  const { suffix, schemaType } = page;
  const html = readPage(suffix);
  const schemas = [...html.matchAll(/<script type="application\/ld\+json">([\s\S]*?)<\/script>/g)].map(match => JSON.parse(match[1]));
  assert.equal(schemas.filter(item => item['@type'] === 'BreadcrumbList').length, 1, `Breadcrumb schema: ${suffix}`);
  assert.equal(schemas.filter(item => item['@type'] === schemaType).length, 1, `Page schema: ${suffix}`);
  const canonical = `https://notchmuse.com${suffix}`;
  const pageSchema = schemas.find(item => item['@type'] === schemaType);
  assert.equal(pageSchema.url, canonical, `Page schema URL: ${suffix}`);
  if (schemaType === 'Article') {
    assert.equal(pageSchema.author?.name, 'NotchMuse', `Article author: ${suffix}`);
    const image = pageSchema.image;
    assert(Array.isArray(image) ? image.length > 0 : typeof image === 'string' ? image.trim().length > 0 : image && Object.keys(image).length > 0, `Article image: ${suffix}`);
    assert(pageSchema.datePublished?.trim(), `Article publication date: ${suffix}`);
    assert(pageSchema.dateModified?.trim(), `Article modification date: ${suffix}`);
    assert.equal(schemas.filter(item => item['@type'] === 'FAQPage').length, 1, `FAQ schema: ${suffix}`);
  }
  assert(html.includes(`<link rel="canonical" href="${canonical}">`), `Canonical: ${suffix}`);
  assert(html.includes(`<meta property="og:title" content="`), `OG title: ${suffix}`);
  assert(html.includes(`<meta property="og:description" content="`), `OG description: ${suffix}`);
  assert(html.includes(`<meta property="og:url" content="${canonical}">`), `OG URL: ${suffix}`);
  assertGuideTocAnchors(suffix, html);
  const guideNavLink = '<a href="/guides/" aria-current="page">';
  assert.equal(html.includes(guideNavLink), suffix === '/guides/', `Header guide navigation: ${suffix}`);
}

for (const suffix of batch1ProductPaths) {
  assertGuideTocAnchors(suffix, readPage(suffix));
}

for (const suffix of batch2ProductPaths) {
  const html = readPage(suffix);
  const canonical = `https://notchmuse.com${suffix}`;
  const schemas = [...html.matchAll(/<script type="application\/ld\+json">([\s\S]*?)<\/script>/g)].map(match => JSON.parse(match[1]));
  for (const schemaType of ['BreadcrumbList', 'SoftwareApplication', 'FAQPage']) {
    assert.equal(schemas.filter(item => item['@type'] === schemaType).length, 1, `${schemaType} schema: ${suffix}`);
  }
  assert(html.includes(`<link rel="canonical" href="${canonical}">`), `Canonical: ${suffix}`);
  for (const property of ['title', 'description', 'type', 'site_name', 'image']) {
    assert(new RegExp(`<meta property="og:${property}" content="[^"]+"`).test(html), `OG ${property}: ${suffix}`);
  }
  assert(html.includes(`<meta property="og:url" content="${canonical}">`), `OG URL: ${suffix}`);
  assert(/<aside\b[^>]*class="[^"]*\bguide-toc\b[^"]*"[^>]*>[\s\S]*?<a\b[^>]*href="#[^"]+"[\s\S]*?<\/aside>/i.test(html), `Guide TOC links: ${suffix}`);
  assertGuideTocAnchors(suffix, html);
  assert(!/<a\b[^>]*href\s*=\s*["'](?:https:\/\/notchmuse\.com)?\/zh\//i.test(html), `No ZH links: ${suffix}`);
}

assert(!readPage('/guides/').includes('BATCH 1 · PUBLISHED'));
const taskbarGuide = readPage('/guides/spotify-taskbar-lyrics-windows/');
for (const term of ['Shell_TrayWnd', 'TrayNotifyWnd', 'WS_EX_TOPMOST', 'WS_EX_NOACTIVATE', 'SWP_NOACTIVATE', 'TaskbarCreated', 'Reposition()', 'EnsureTopmostAboveTaskbar()']) {
  assert(!taskbarGuide.includes(term), `Unexpected taskbar implementation detail: ${term}`);
}
const windows = readPage('/windows/');
assert(windows.includes('Win 10 &amp; recovery'));
assert(windows.includes('live Win 10'));
const llms = fs.readFileSync(path.join(__dirname, 'llms.txt'), 'utf8');
assert(llms.includes('39+'));
assert(!llms.includes('36+'));

assert(!/href="\/guides(?:\/|")/i.test(readPage('/zh/spotify-lyrics-mac/')), 'ZH product page contains guide links');
for (const suffix of [
  '/windows/',
  '/floating-lyrics-mac/',
  '/menu-bar-lyrics/',
  '/spotify-lyrics-mac/',
  ...publishedGuidePaths,
  ...batch2ProductPaths,
]) {
  assertNoZhLinks(suffix, readPage(suffix));
}
(async () => {
  const browser = await chromium.launch({ headless: true, ...(process.env.PLAYWRIGHT_EXECUTABLE_PATH ? { executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH } : { channel: 'chrome' }) });
  if (output) fs.mkdirSync(output, { recursive: true });
  try {
    for (const slug of topics) {
      const context = await browser.newContext({ reducedMotion: 'reduce', viewport: { width: 1440, height: 1000 } });
      const google = [], media = [], errors = [];
      await context.route('https://pagead2.googlesyndication.com/**', route => route.fulfill({ contentType: 'application/javascript', body: '' }));
      await context.route(/https:\/\/[^/]*(?:google-analytics|googletagmanager|analytics\.google)\.com\//, route => {
        google.push(route.request().url());
        return route.fulfill({ contentType: 'application/javascript', body: 'window.__localGATest = true;' });
      });
      await context.route(/https:\/\/www\.pvuv\.ai\/|\/t\/static\/array\.js$/, route => route.fulfill({ contentType: 'application/javascript', body: '' }));
      await context.route('**/cdn-cgi/trace', route =>
        route.fulfill({ status: 200, contentType: 'text/plain', body: 'loc=DE\n' }));
      await context.route('**/NotchMuse.dmg', route => route.fulfill({ contentType: 'application/octet-stream', headers: { 'Content-Disposition': 'attachment; filename="local-test.txt"' }, body: 'Local download routing test' }));
      const page = await context.newPage();
  await page.emulateMedia({ reducedMotion: 'reduce' });
      page.on('pageerror', error => errors.push(error.message));
      page.on('response', response => { if (response.status() >= 400) errors.push(`${response.status()} ${response.url()}`); });
      page.on('request', request => { if (/\.(webm|mp4)(\?|$)/.test(request.url())) media.push(request.url()); });
      for (const zh of [false, true]) {
        const suffix = `${zh ? '/zh' : ''}/${slug}/`;
        await page.goto(base + suffix, { waitUntil: 'networkidle' });
        assert.equal(await page.locator('h1').count(), 1);
        assert.equal(await page.locator('html').getAttribute('lang'), zh ? 'zh-Hans' : 'en');
        assert.equal(await page.locator('link[rel="canonical"]').getAttribute('href'), 'https://notchmuse.com' + suffix);
        for (const [code, target] of [['en', `/${slug}/`], ['zh-Hans', `/zh/${slug}/`], ['x-default', `/${slug}/`]]) {
          assert.equal(await page.locator(`link[hreflang="${code}"]`).getAttribute('href'), 'https://notchmuse.com' + target);
        }
        assert.equal(await page.locator('#language-toggle').getAttribute('href'), `${zh ? '' : '/zh'}/${slug}/`);
        assert.equal(await page.locator('a[data-download-placement]').count(), 3);
        assert.equal(await page.locator('.guide-related .guide-card').count(), 4);
        assert.equal(await page.locator('script[src*="analytics.js"]').count(), 1);
        assert.equal(await page.locator('.guide-figure .demo-poster').evaluate(img => img.complete && img.naturalWidth > 0), true);
        const schemas = await page.locator('head script[type="application/ld+json"]').allTextContents();
        assert.equal(schemas.map(JSON.parse).find(item => item['@type'] === 'BreadcrumbList').itemListElement[1].item, 'https://notchmuse.com' + suffix);
        assert.equal(google.length, zh ? 2 : 1, 'One analytics tag per page');
        assert.equal(await page.evaluate(() => window.dataLayer.find(item => item[0] === 'consent' && !item[2]?.region)[2].analytics_storage), 'granted');
        assert.equal(await page.evaluate(() => window.dataLayer.find(item => item[0] === 'consent' && item[2]?.region)[2].analytics_storage), 'denied');
        for (const width of [360, 768, 1440]) {
          await page.setViewportSize({ width, height: 1000 });
          await page.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
          assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `Overflow ${suffix} ${width}`);
          for (const selector of ['.site-header .brand', '#language-toggle', '.site-header [data-download-placement="nav"]']) {
            const box = await page.locator(selector).boundingBox();
            assert(box && box.x >= 0 && box.x + box.width <= width + 1, `Header clipped ${suffix} ${width}: ${selector}`);
          }
          if (output && ((!zh && width === 1440) || (zh && width === 360))) {
            await page.screenshot({ path: path.join(output, `${slug}-${zh ? 'zh-mobile' : 'en-desktop'}.png`), fullPage: true });
          }
        }
        await page.locator('.guide-content .faq summary').first().click();
        assert.equal(await page.locator('.guide-content .faq details').first().getAttribute('open'), '');
      }
      assert.deepEqual(media, [], 'Reduced motion uses posters only');
      await page.goto(base + `/${slug}/`, { waitUntil: 'networkidle' });
      await page.locator('[data-consent-reject]').waitFor({ state: 'visible' });
      await page.locator('[data-consent-reject]').click();
      await Promise.all([page.waitForEvent('download'), page.locator('[data-download-placement="hero"]').click()]);
      assert.equal(google.length, 3, 'Refusal keeps the existing cookieless tag');
      assert.equal(await page.evaluate(() => window.dataLayer.filter(item => item[0] === 'consent' && !item[2]?.region).at(-1)[2].analytics_storage), 'denied');
      await page.locator('[data-analytics-settings]').click();
      await page.locator('[data-consent-accept]').click();
      await page.waitForFunction(() => window.__localGATest);
      assert.equal(google.length, 3, 'Granting consent does not reload the tag');
      assert.equal(await page.evaluate(() => window.dataLayer.filter(item => item[0] === 'consent' && !item[2]?.region).at(-1)[2].analytics_storage), 'granted');
      await Promise.all([page.waitForEvent('download'), page.locator('[data-download-placement="hero"]').click()]);
      const events = await page.evaluate(() => (window.dataLayer || []).filter(item => item[0] === 'event' && item[1] === 'download_click').map(item => item[2]));
      assert.equal(events.length, 2, 'One download event per click in both consent states');
      assert(events.every(event => event.placement === 'hero' && event.page_language === 'en'));
      await page.locator('#language-toggle').click();
      await page.waitForURL(base + `/zh/${slug}/`);
      await page.waitForFunction(() => window.__localGATest);
      await Promise.all([page.waitForEvent('download'), page.locator('[data-download-placement="hero"]').click()]);
      assert.equal(await page.evaluate(() => [...window.dataLayer].find(item => item[0] === 'event')[2].page_language), 'zh-Hans');
      assert.deepEqual(errors, []);
      await context.close();
      console.log(`PASS: ${slug} EN/ZH, metadata, mobile/desktop, consent, downloads, language pairing`);
    }
    const noJS = await browser.newContext({ javaScriptEnabled: false });
    await noJS.route('https://www.pvuv.ai/**', route => route.fulfill({ contentType: 'application/javascript', body: '' }));
    await noJS.route('https://pagead2.googlesyndication.com/**', route => route.fulfill({ contentType: 'application/javascript', body: '' }));
    const page = await noJS.newPage();
    for (const suffix of urls) {
      await page.goto(base + suffix);
      assert(await page.locator('h1').isVisible());
      assert.equal(await page.locator('a[data-download-placement]').count(), 3);
      if (suffix === '/' || suffix === '/zh/') {
        assert.equal(await page.locator('#guides .guide-links a').count(), 13);
        assert.deepEqual(await page.locator('#online-tools a').evaluateAll(links => links.map(link => link.getAttribute('href'))),
          ['lyrics-downloader', 'lyrics-translator', 'song-finder-by-lyrics', 'lyrics-card-generator', 'lrc-tools'].map(slug => suffix + slug + '/'));
      } else assert(await page.locator('.guide-content').isVisible());
      const target = suffix.startsWith('/zh/') ? suffix.replace(/^\/zh/, '') || '/' : '/zh' + suffix;
      assert.equal(await page.locator('a#language-toggle').getAttribute('href'), target);
      await page.locator('a#language-toggle').click();
      await page.waitForURL(base + target);
      assert.equal(await page.locator('html').getAttribute('lang'), target.startsWith('/zh/') ? 'zh-Hans' : 'en');
    }
    const guideRuntimePaths = ['/windows/', ...publishedGuidePaths, ...batch2ProductPaths];
    const context = await browser.newContext({ reducedMotion: 'reduce', viewport: { width: 1440, height: 1000 } });
    await context.route('**/*', async route => {
      const requestUrl = new URL(route.request().url());
      if (requestUrl.origin === new URL(base).origin) return route.continue();
      if (route.request().resourceType() === 'document') return route.fulfill({ status: 200, contentType: 'text/html', body: '<!doctype html><html><body></body></html>' });
      if (route.request().resourceType() === 'stylesheet') return route.fulfill({ status: 200, contentType: 'text/css', body: '' });
      return route.fulfill({ status: 200, contentType: 'application/javascript', body: '' });
    });
    await context.route('**/cdn-cgi/trace', route =>
      route.fulfill({ status: 200, contentType: 'text/plain', body: 'loc=US\n' }));
    const guidePage = await context.newPage();
    const guideErrors = [];
    guidePage.on('pageerror', error => guideErrors.push(error.message));

    for (const suffix of guideRuntimePaths) {
      guideErrors.length = 0;
      const response = await guidePage.goto(base + suffix, { waitUntil: 'networkidle' });
      assert.equal(response.status(), 200, `HTTP status: ${suffix}`);
      if (suffix === '/guides/') assert(await guidePage.locator('[data-analytics-consent]').isHidden(), 'Non-EEA consent banner stays hidden on /guides/');
      assert.deepEqual(guideErrors, [], `Page errors: ${suffix}`);
      assert.equal(await guidePage.locator('h1').count(), 1, `Single h1: ${suffix}`);
      const publishedGuide = publishedGuidePages.find(page => page.suffix === suffix);
      if (publishedGuide?.h1) {
        assert.equal((await guidePage.locator('h1').textContent()).trim(), publishedGuide.h1, `Guide heading: ${suffix}`);
      }
      for (const href of publishedGuide?.requiredLinks ?? []) {
        assert(await guidePage.locator(`a[href="${href}"]`).count() > 0, `Required link ${href}: ${suffix}`);
      }
      assert(await guidePage.locator('img:not([loading="lazy"]):visible').evaluateAll(images => images.every(image => image.complete && image.naturalWidth > 0)), `Visible images: ${suffix}`);
      for (const width of [360, 1440]) {
        await guidePage.setViewportSize({ width, height: 1000 });
        await guidePage.evaluate(() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve))));
        assert(await guidePage.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `Overflow: ${suffix} ${width}`);
        if (output && suffix === '/guides/' && width === 1440) await guidePage.screenshot({ path: path.join(output, 'guides-hub-desktop.png'), fullPage: true });
        if (output && suffix === '/guides/' && width === 360) await guidePage.screenshot({ path: path.join(output, 'guides-hub-mobile.png'), fullPage: true });
        if (output && suffix === '/guides/how-to-see-lyrics-on-spotify-desktop/' && width === 1440) await guidePage.screenshot({ path: path.join(output, 'guide-spotify-desktop.png'), fullPage: true });
        if (output && suffix === '/windows/' && width === 1440) await guidePage.screenshot({ path: path.join(output, 'windows-desktop.png'), fullPage: true });
        if (output && suffix === '/guides/spotify-taskbar-lyrics-windows/' && width === 1440) await guidePage.screenshot({ path: path.join(output, 'guide-windows-taskbar-desktop.png'), fullPage: true });
      }
    }

    await guidePage.goto(base + '/guides/', { waitUntil: 'networkidle' });
    const filterCounts = { all: 21, spotify: 11, other: 2, tools: 6, comparisons: 2 };
    const filterLabels = { all: 'All', spotify: 'Spotify', other: 'Other players', tools: 'Lyrics tools', comparisons: 'Comparisons' };
    assert.equal(await guidePage.locator('#guide-count-status').textContent(), 'Showing 21 of 21 published guides');
    for (const [filter, count] of Object.entries(filterCounts)) {
      const chip = guidePage.locator(`[data-guide-filter="${filter}"]`);
      assert.equal(await chip.textContent(), `${filterLabels[filter]} (${count})`);
      await chip.click();
      assert.equal(await guidePage.locator('[data-guide-card]:visible').count(), count, `Visible guide cards: ${filter}`);
      assert.equal(await guidePage.locator('.bencho-count').textContent(), String(count), `Displayed guide count: ${filter}`);
      assert(await guidePage.locator('[data-guide-empty-state]').isHidden(), `Empty state hidden: ${filter}`);
    }
    await context.close();
    console.log('PASS: Published guides & product pages');
    await noJS.close();
    console.log('PASS: ' + urls.length + ' pages readable with JavaScript disabled; metadata, download links, internal links, schemas and sitemap valid');
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
