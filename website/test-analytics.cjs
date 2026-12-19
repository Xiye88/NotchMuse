// Local integration tests: Google requests are intercepted; no live GA data is sent.
const assert = require('node:assert/strict');
require('./check-analytics-tags.cjs').checkAnalyticsTags();
const { chromium } = require('playwright');
const url = (process.env.SHOWCASE_URL || 'http://127.0.0.1:8874').replace(/\/$/, '');
const launch = process.env.PLAYWRIGHT_EXECUTABLE_PATH ? { executablePath: process.env.PLAYWRIGHT_EXECUTABLE_PATH } : {};
const key = 'notchmuse.analytics-consent';
const mirror = 'https://dl.notchmuse.com/latest/';
const installer = 'NotchMuse-Windows-Setup.exe';
const portableZip = 'NotchMuse-Windows-win-x64-portable.zip';
const consentState = page => page.evaluate(() =>
  window.dataLayer.filter(item => item[0] === 'consent' && !item[2]?.region).at(-1)[2].analytics_storage);
const adConsentState = page => page.evaluate(() =>
  window.dataLayer.filter(item => item[0] === 'consent' && !item[2]?.region).at(-1)[2].ad_storage);
async function regionalConsentEntry(page) {
  const entry = await page.evaluate(() =>
    window.dataLayer.find(item => item[0] === 'consent' && item[1] === 'default' && Array.isArray(item[2]?.region))?.[2]);
  assert(entry, 'Regional consent default exists');
  for (const region of ['DE', 'FR', 'GB']) assert(entry.region.includes(region), `Regional default includes ${region}`);
  assert.equal(entry.ad_storage, 'denied');
  return entry.analytics_storage;
}
async function interceptAnalytics(context, onGoogleRequest = () => {}, geoLoc = 'DE') {
  await context.route('https://pagead2.googlesyndication.com/**', route => route.fulfill({ contentType: 'application/javascript', body: '' }));
  await context.route(/https:\/\/[^/]*(?:google-analytics|googletagmanager|analytics\.google)\.com\//, route => {
    onGoogleRequest();
    return route.fulfill({ contentType: 'application/javascript', body: 'window.__gaTestLoaded = true;' });
  });
  await context.route(/https:\/\/www\.pvuv\.ai\/|\/t\/static\/array\.js$/, route =>
    route.fulfill({ contentType: 'application/javascript', body: '' }));
  await context.route('**/cdn-cgi/trace', route =>
    route.fulfill({ status: 200, contentType: 'text/plain', body: `loc=${geoLoc}\n` }));
}

(async () => {
  const browser = await chromium.launch({ headless: true, ...launch });
  try {
    const assetContext = await browser.newContext({ reducedMotion: 'reduce' });
    await interceptAnalytics(assetContext);
    const assetPage = await assetContext.newPage();
    await assetPage.goto(url);
    const assets = ['NotchMuse.dmg', installer, portableZip, 'NotchMuse-Windows-win-x64-portable.exe'];
    for (const [prefix, version] of [
      [mirror, await assetPage.locator('body').getAttribute('data-download-version')],
      ['https://github.com/Xiye88/NotchMuse/releases/latest/download/', await assetPage.locator('body').getAttribute('data-download-version')],
      ['https://github.com/Xiye88/NotchMuse/releases/download/v0.8.5/', '0.8.5'],
    ]) {
      for (const asset of assets) {
        const href = prefix + asset;
        const events = await assetPage.evaluate(href => {
          const link = document.createElement('a');
          link.href = href;
          link.dataset.downloadPlacement = 'hero';
          link.addEventListener('click', event => event.preventDefault());
          document.body.append(link);
          const eventOffset = window.dataLayer.length;
          link.click();
          link.remove();
          return window.dataLayer.slice(eventOffset).map(item => [item[1], item[2]]);
        }, href);
        assert.deepEqual(events, [['download_click', { app_version: version, placement: 'hero', page_language: 'en' }]], href);
      }
    }
    await assetContext.close();
    console.log('PASS: four download filenames tracked on the mirror and both GitHub release URL formats');

    for (const [suffix, language] of [['/', 'en'], ['/zh/', 'zh-Hans']]) {
      const context = await browser.newContext();
      let googleRequests = 0;
      let downloads = 0;
      await interceptAnalytics(context, () => { googleRequests++; });
      await context.route(mirror + 'NotchMuse.dmg', route => {
        downloads++;
        return route.fulfill({ contentType: 'application/octet-stream', headers: { 'Content-Disposition': 'attachment; filename="test-not-a-real-dmg.txt"' }, body: 'download navigation test' });
      });
      await context.addInitScript(() => localStorage.setItem('notchmuse-language', 'zh-Hans'));
      const analyticsCookie = { name: '_ga', value: 'test', url: url + '/' };
      await context.addCookies([analyticsCookie]);
      const page = await context.newPage();
      const errors = [];
      page.on('pageerror', error => errors.push(error.message));
      const configs = () => page.evaluate(() => (window.dataLayer || []).filter(item => item[0] === 'config').length);
      const events = () => page.evaluate(() => (window.dataLayer || []).filter(item => item[0] === 'event').map(item => ({ name: item[1], params: item[2] })));
      const expectedEvent = placement => ({ name: 'download_click', params: { app_version: '0.9.1', placement, page_language: language } });
      const download = placement => Promise.all([
        page.waitForEvent('download'), page.locator(`[data-download-placement="${placement}"]`).click(),
      ]);
      await page.goto(url + suffix, { waitUntil: 'networkidle' });
      await page.locator('[data-analytics-consent]').waitFor({ state: 'visible' });
      assert.equal(await page.locator('html').getAttribute('lang'), language, 'Legacy language storage cannot change the URL language');
      assert.equal(googleRequests, 1);
      assert.equal(await configs(), 1);
      assert.equal(await consentState(page), 'granted');
      assert.equal(await adConsentState(page), 'granted');
      assert.equal(await regionalConsentEntry(page), 'denied');
      assert((await context.cookies()).some(cookie => cookie.name === '_ga'), 'Initial load preserves the analytics cookie');
      await download('hero');
      assert.deepEqual(await events(), [expectedEvent('hero')]);
      await page.locator('[data-consent-reject]').click();
      assert(!(await context.cookies()).some(cookie => cookie.name.startsWith('_ga')), 'Refusal immediately clears analytics cookies');
      await context.addCookies([analyticsCookie]);
      await page.reload({ waitUntil: 'networkidle' });
      assert.equal(googleRequests, 2, 'One cookieless tag per page after refusal');
      assert.equal(await consentState(page), 'denied');
      assert.equal(await page.evaluate(k => localStorage.getItem(k), key), 'denied');
      assert(!(await context.cookies()).some(cookie => cookie.name.startsWith('_ga')), 'Saved refusal clears analytics cookies on reload');
      await download('nav');
      assert.deepEqual(await events(), [expectedEvent('nav')]);
      await page.locator('.site-footer [data-analytics-settings]').click();
      await page.locator('[data-consent-accept]').click();
      await page.waitForFunction(() => window.__gaTestLoaded);
      assert.equal(googleRequests, 2);
      assert.equal(await configs(), 1);
      assert.equal(await consentState(page), 'granted');
      await page.addScriptTag({ url: url + '/analytics.js' });
      await page.locator('.site-footer [data-analytics-settings]').click();
      await page.locator('[data-consent-accept]').click();
      assert.equal(googleRequests, 2, 'Repeated consent and duplicate script do not reload the tag');
      assert.equal(await configs(), 1);
      for (const placement of ['nav', 'hero', 'footer']) await download(placement);
      assert.deepEqual(await events(), ['nav', 'nav', 'hero', 'footer'].map(expectedEvent));
      assert.equal(downloads, 5, 'Consent never prevents the native download action');
      await page.locator('.site-header a[href="#faq"]').click();
      assert.equal((await events()).length, 4, 'Ordinary navigation does not send download events');
      await page.reload({ waitUntil: 'networkidle' });
      assert.equal(googleRequests, 3, 'Saved consent initializes once on the next page');
      assert.equal(await configs(), 1);
      assert.equal(await consentState(page), 'granted');
      await page.evaluate(() => { document.cookie = '_ga=test; Path=/'; document.cookie = '_ga_JDBTS8BRKT=test; Path=/'; document.cookie = 'unrelated=keep; Path=/'; });
      await page.locator('.site-footer [data-analytics-settings]').click();
      await page.locator('[data-consent-reject]').click();
      assert.equal(googleRequests, 3, 'Withdrawal retains the existing cookieless tag');
      assert.equal(await configs(), 1);
      assert.equal(await consentState(page), 'denied');
      assert.equal(await page.evaluate(k => localStorage.getItem(k), key), 'denied');
      const cookies = await context.cookies();
      assert(!cookies.some(cookie => cookie.name.startsWith('_ga')));
      assert(cookies.some(cookie => cookie.name === 'unrelated'));
      await download('footer');
      assert.deepEqual(await events(), [expectedEvent('footer')]);
      await page.locator('#language-toggle').click();
      await page.waitForLoadState('networkidle');
      assert.equal(await page.locator('html').getAttribute('lang'), language === 'en' ? 'zh-Hans' : 'en');
      assert.equal(googleRequests, 4);
      assert.equal(await consentState(page), 'denied', 'Refusal persists across both language URLs');
      assert.deepEqual(errors, []);
      console.log(`PASS: ${language} regional consent defaults, exact mirror download events, cookie withdrawal, static language links`);
      await context.close();
    }

    for (const suffix of ['/', '/zh/']) {
      const context = await browser.newContext();
      await interceptAnalytics(context, undefined, 'US');
      await context.addCookies(['_ga', '_ga_JDBTS8BRKT'].map(name => ({ name, value: 'test', url: url + '/' })));
      const page = await context.newPage();
      const banner = page.locator('[data-analytics-consent]');
      const settings = page.locator('.site-footer [data-analytics-settings]');
      const close = page.locator('[data-consent-close]');

      await page.goto(url + suffix, { waitUntil: 'networkidle' });
      assert.equal(await banner.isVisible(), false);
      assert.equal(await consentState(page), 'granted');
      assert.equal(await adConsentState(page), 'granted');
      assert.equal(await regionalConsentEntry(page), 'denied');

      await settings.click();
      assert.equal(await banner.isVisible(), true);
      assert.equal(await close.isVisible(), true);
      await close.click();
      assert.equal(await banner.isVisible(), false);
      assert.equal(await consentState(page), 'granted');

      await settings.click();
      await page.locator('[data-consent-reject]').click();
      assert.equal(await consentState(page), 'denied');
      assert(!(await context.cookies()).some(cookie => cookie.name.startsWith('_ga')));
      assert.equal(await banner.isVisible(), false);
      await page.reload({ waitUntil: 'networkidle' });
      assert.equal(await consentState(page), 'denied');
      assert.equal(await banner.isVisible(), false);
      await context.close();
      console.log(`PASS: ${suffix} non-EEA banner stays hidden, Settings can be dismissed, and refusal persists`);
    }

    const blocked = await browser.newContext();
    await interceptAnalytics(blocked);
    await blocked.addInitScript(() => {
      Storage.prototype.getItem = () => { throw Error('blocked storage'); };
      Storage.prototype.setItem = () => { throw Error('blocked storage'); };
    });
    const blockedPage = await blocked.newPage();
    await blockedPage.goto(url);
    await blockedPage.locator('[data-analytics-consent]').waitFor({ state: 'visible' });
    await blockedPage.locator('[data-consent-reject]').click();
    await blockedPage.locator('.site-footer [data-analytics-settings]').click();
    await blockedPage.locator('[data-consent-accept]').click();
    await blockedPage.waitForFunction(() => window.__gaTestLoaded);
    assert.equal(await blockedPage.evaluate(() => window.dataLayer.filter(item => item[0] === 'config').length), 1);
    assert.equal(await consentState(blockedPage), 'granted');
    await blockedPage.locator('.site-footer [data-analytics-settings]').click();
    await blockedPage.locator('[data-consent-reject]').click();
    assert.equal(await consentState(blockedPage), 'denied');
    await blockedPage.reload();
    await blockedPage.locator('[data-analytics-consent]').waitFor({ state: 'visible' });
    assert.equal(await blockedPage.locator('[data-analytics-consent]').isVisible(), true, 'Unavailable storage resets to no consent after withdrawal reload');
    assert.equal(await consentState(blockedPage), 'granted');
    await blocked.close();

    const shared = await browser.newContext();
    let sharedRequests = 0;
    await interceptAnalytics(shared, () => { sharedRequests++; });
    const firstTab = await shared.newPage();
    const secondTab = await shared.newPage();
    await firstTab.goto(url);
    await secondTab.goto(url + '/zh/');
    assert.equal(sharedRequests, 2);
    await firstTab.locator('[data-consent-accept]').click();
    assert.equal(await consentState(firstTab), 'granted');
    await secondTab.waitForFunction(() => window.dataLayer.filter(item => item[0] === 'consent' && item[1] === 'update').at(-1)?.[2].analytics_storage === 'granted');
    assert.equal(await consentState(secondTab), 'granted');
    assert.equal(sharedRequests, 2, 'Cross-tab consent keeps each existing tag');
    await secondTab.evaluate(() => { document.cookie = '_ga=cross-tab; Path=/'; document.cookie = '_ga_JDBTS8BRKT=cross-tab; Path=/'; });
    await firstTab.locator('.site-footer [data-analytics-settings]').click();
    await firstTab.locator('[data-consent-reject]').click();
    await secondTab.waitForFunction(() => window.dataLayer.filter(item => item[0] === 'consent' && item[1] === 'update').at(-1)?.[2].analytics_storage === 'denied');
    assert.equal(sharedRequests, 2, 'Cross-tab withdrawal keeps each existing tag');
    for (const tab of [firstTab, secondTab]) {
      assert.equal(await tab.evaluate(k => localStorage.getItem(k), key), 'denied');
      assert.equal(await consentState(tab), 'denied');
    }
    assert(!(await shared.cookies()).some(cookie => cookie.name.startsWith('_ga')));
    await shared.close();
    console.log('PASS: cross-tab consent and withdrawal update both pages; blocked storage restores the global consent default on reload');
    const windows = await browser.newContext({ reducedMotion: 'reduce' });
    await interceptAnalytics(windows);
    for (const asset of [installer, portableZip]) {
      await windows.route(mirror + asset, route =>
        route.fulfill({ headers: { 'Content-Disposition': 'attachment; filename="test-download.txt"' }, body: 'download navigation test' }));
    }
    const windowsPage = await windows.newPage();
    for (const [suffix, language] of [['/windows/', 'en'], ['/zh/windows/', 'zh-Hans']]) {
      await windowsPage.goto(url + suffix);
      const cardActions = windowsPage.locator('.win-download-card .actions');
      const primary = cardActions.locator('[data-download-placement="hero"]:not(.button-quiet)');
      const secondary = cardActions.locator('.button-quiet');
      for (const placement of ['nav', 'footer']) {
        assert.equal(await windowsPage.locator(`[data-download-placement="${placement}"]`).getAttribute('href'), mirror + installer);
      }
      for (const [link, asset] of [[primary, portableZip], [secondary, installer]]) {
        assert.equal(await link.getAttribute('href', { timeout: 5000 }), mirror + asset);
        await Promise.all([windowsPage.waitForEvent('download'), link.click()]);
      }
      const events = await windowsPage.evaluate(() =>
        window.dataLayer.filter(item => item[0] === 'event').map(item => [item[1], item[2]]));
      const expectedEvent = ['download_click', { app_version: '0.9.1', placement: 'hero', page_language: language }];
      assert.deepEqual(events, [expectedEvent, expectedEvent]);
    }
    await windows.close();
    console.log('PASS: both Windows pages download and track the installer and portable ZIP');
    const noJs = await browser.newContext({ javaScriptEnabled: false });
    for (const [suffix, expected] of [['/', 'Synced Desktop Lyrics for Mac and Windows'], ['/zh/', 'Mac 与 Windows 同步桌面歌词']]) {
      const page = await noJs.newPage();
      const response = await page.goto(url + suffix);
      assert.equal(response.status(), 200);
      assert.equal(await page.locator('h1').innerText(), expected);
      assert.equal(await page.locator('.faq details').count(), 7);
      assert(await page.locator('#language-toggle').getAttribute('href'));
      await page.close();
    }
    await noJs.close();
    console.log('PASS: blocked storage consent works; JavaScript-disabled bilingual H1/FAQ/links remain readable');
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
