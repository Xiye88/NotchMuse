(() => {
  if (window.notchMuseAnalyticsInitialized) return;
  window.notchMuseAnalyticsInitialized = true;
  const measurementId = 'G-JDBTS8BRKT';
  const storageKey = 'notchmuse.analytics-consent';
  const eeaRegions = ['AT', 'BE', 'BG', 'CH', 'CY', 'CZ', 'DE', 'DK', 'EE', 'ES', 'FI', 'FR', 'GB', 'GR', 'HR', 'HU', 'IE', 'IS', 'IT', 'LI', 'LT', 'LU', 'LV', 'MT', 'NL', 'NO', 'PL', 'PT', 'RO', 'SE', 'SI', 'SK'];
  const geoStorageKey = 'notchmuse.geo-region';
  const eeaRegionSet = new Set(eeaRegions);
  const banner = document.querySelector('[data-analytics-consent]');
  const close = document.querySelector('[data-consent-close]');
  const chinese = document.documentElement.lang === 'zh-Hans';
  let choice;
  let started = false;
  let settingsTrigger;
  let requiresBanner = false;
  let bannerOpenedManually = false;
  try { choice = localStorage.getItem(storageKey); } catch {}
  if (!['granted', 'denied'].includes(choice)) choice = null;

  const update = () => {
    const status = chinese
      ? { granted: '当前选择：已同意统计。', denied: '当前选择：已拒绝统计。', unknown: '当前选择：默认启用基础访问统计（非欧洲地区），可随时拒绝。' }
      : { granted: 'Current choice: analytics allowed.', denied: 'Current choice: analytics rejected.', unknown: 'Current choice: default analytics active outside EEA/UK; opt out anytime.' };
    document.querySelectorAll('[data-analytics-status]').forEach(element => {
      element.textContent = status[choice || 'unknown'];
    });
    if (banner) banner.hidden = !(bannerOpenedManually || (choice === null && requiresBanner));
    if (close) close.hidden = choice === null && requiresBanner;
  };

  const detectGeo = () => {
    let cachedGeo = null;
    try { cachedGeo = sessionStorage.getItem(geoStorageKey); } catch {}
    if (cachedGeo === 'eea') {
      requiresBanner = true;
      return;
    }
    if (cachedGeo === 'other') {
      requiresBanner = false;
      return;
    }
    if (!banner || choice !== null || typeof window.fetch !== 'function') return;
    window.fetch('/cdn-cgi/trace', { cache: 'no-store' })
      .then(response => (response.ok ? response.text() : ''))
      .then(text => {
        const match = text.match(/^loc=([A-Z]{2})$/m);
        if (!match) return;
        requiresBanner = eeaRegionSet.has(match[1]);
        try { sessionStorage.setItem(geoStorageKey, requiresBanner ? 'eea' : 'other'); } catch {}
        update();
      })
      .catch(() => {});
  };

  const applyConsent = next => {
    if (typeof window.gtag !== 'function') return;
    if (next === 'granted') {
      window.gtag('consent', 'update', {
        analytics_storage: 'granted',
        ad_storage: 'granted',
        ad_user_data: 'granted',
        ad_personalization: 'granted',
      });
    } else {
      window.gtag('consent', 'update', {
        analytics_storage: 'denied',
        ad_storage: 'denied',
        ad_user_data: 'denied',
        ad_personalization: 'denied',
      });
    }
  };

  const load = () => {
    if (started) return;
    started = true;
    window.dataLayer = window.dataLayer || [];
    window.gtag = function () { window.dataLayer.push(arguments); };
    window.gtag('consent', 'default', {
      analytics_storage: 'granted',
      ad_storage: 'granted',
      ad_user_data: 'granted',
      ad_personalization: 'granted',
    });
    window.gtag('consent', 'default', {
      analytics_storage: 'denied',
      ad_storage: 'denied',
      ad_user_data: 'denied',
      ad_personalization: 'denied',
      region: eeaRegions,
    });
    if (choice === 'granted') {
      window.gtag('consent', 'update', {
        analytics_storage: 'granted',
        ad_storage: 'granted',
        ad_user_data: 'granted',
        ad_personalization: 'granted',
      });
    } else if (choice === 'denied') {
      window.gtag('consent', 'update', {
        analytics_storage: 'denied',
        ad_storage: 'denied',
        ad_user_data: 'denied',
        ad_personalization: 'denied',
      });
    }
    window.gtag('js', new Date());
    window.gtag('config', measurementId);
    const tag = document.createElement('script');
    tag.async = true;
    tag.src = `https://www.googletagmanager.com/gtag/js?id=${measurementId}`;
    document.head.appendChild(tag);
  };

  const clearAnalyticsCookies = () => {
    const domains = new Set(['', location.hostname, `.${location.hostname}`]);
    if (location.hostname.endsWith('.notchmuse.com')) domains.add('.notchmuse.com');
    document.cookie.split(';').forEach(cookie => {
      const name = cookie.split('=')[0].trim();
      if (!/^(_ga(?:_|$)|_gid$|_gat(?:_|$))/.test(name)) return;
      domains.forEach(domain => {
        document.cookie = `${name}=; Max-Age=0; Path=/;${domain ? ` Domain=${domain};` : ''}`;
      });
    });
  };

  const choose = next => {
    choice = next;
    try { localStorage.setItem(storageKey, choice); } catch {}
    load();
    applyConsent(choice);
    if (choice === 'denied') clearAnalyticsCookies();
    bannerOpenedManually = false;
    update();
    settingsTrigger?.focus();
  };

  document.querySelector('[data-consent-accept]')?.addEventListener('click', () => choose('granted'));
  document.querySelector('[data-consent-reject]')?.addEventListener('click', () => choose('denied'));
  document.querySelectorAll('[data-analytics-settings]').forEach(button => {
    button.hidden = false;
    button.addEventListener('click', () => {
      settingsTrigger = button;
      bannerOpenedManually = true;
      update();
      document.querySelector('[data-consent-reject]')?.focus();
    });
  });
  close?.addEventListener('click', () => {
    bannerOpenedManually = false;
    update();
    settingsTrigger?.focus();
  });
  window.addEventListener('storage', event => {
    if (event.key === storageKey && event.newValue !== choice) {
      choose(event.newValue === 'granted' ? 'granted' : 'denied');
    }
  });
  document.addEventListener('click', event => {
    if (typeof window.gtag !== 'function') return;
    const link = event.target.closest('a[data-download-placement]');
    if (!link || !['nav', 'hero', 'footer'].includes(link.dataset.downloadPlacement)) return;
    const url = new URL(link.href);
    const release = url.origin === 'https://github.com' &&
      url.pathname.match(/^\/Xiye88\/NotchMuse\/releases\/(?:download\/v([^/]+)|latest\/download)\/(?:NotchMuse\.dmg|NotchMuse-Windows-Setup\.exe|NotchMuse-Windows-win-x64-portable\.(?:zip|exe))$/);
    const mirror = url.origin === 'https://dl.notchmuse.com' &&
      /^\/latest\/(?:NotchMuse\.dmg|NotchMuse-Windows-Setup\.exe|NotchMuse-Windows-win-x64-portable\.(?:zip|exe))$/.test(url.pathname);
    if (!release && !mirror) return;
    const version = (release && release[1]) || document.body.dataset.downloadVersion;
    if (!version && !mirror) return;
    window.gtag('event', 'download_click', {
      ...(version ? { app_version: version } : {}),
      placement: link.dataset.downloadPlacement,
      page_language: document.documentElement.lang,
    });
  });
  load();
  if (choice === 'denied') clearAnalyticsCookies();
  detectGeo();
  update();
})();
