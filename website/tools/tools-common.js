(() => {
  'use strict';

  const { toolPillar, toolName } = document.body.dataset;
  const lang = document.documentElement.lang === 'zh-Hans' ? 'zh-Hans' : 'en';
  const supportEmail = 'support@notchmuse.com';
  const handoffKey = 'notchmuse.tool_handoff.v1';
  const handoffTTL = 15 * 60 * 1000;
  const nudgeVariantKey = 'nm_ab_post_export_nudge';
  const nudgeDismissedKey = 'nm_nudge_dismissed';
  const tools = [
    'lyrics_downloader', 'lyrics_card_generator', 'lyrics_translator', 'song_finder_by_lyrics',
    'lrc_tools', 'lrc_to_srt', 'srt_to_lrc', 'lyrics_to_pdf',
    'lrc_generator', 'lyrics_to_lrc', 'lrc_editor', 'lrc_player',
    'lrc_to_vtt', 'vtt_to_lrc', 'lrc_validator',
    'romanized_lyrics', 'korean_lyrics_romanization',
    'lrc_to_ass', 'album_collage_maker'
  ];
  const pillars = ['lyrics_lab', 'music_discovery', 'music_creation'];
  const destinations = [...tools];
  const events = new Set([
    'tool_view', 'tool_start', 'tool_success', 'tool_no_results', 'tool_error', 'tool_copy', 'tool_export',
    'tool_nudge_view', 'tool_handoff', 'tool_app_download_click', 'tool_feedback_open', 'tool_feedback_submit'
  ]);
  const enums = {
    format: ['lrc', 'txt', 'srt', 'vtt', 'ass', 'png', 'pdf'],
    template: ['vinyl-dark', 'warm-alabaster', 'misty-sage', 'midnight-glass', 'editorial-cream', 'sunset-vinyl'],
    aspect_ratio: ['1:1', '4:5', '9:16', '16:9'],
    target_tool: destinations,
    placement: [
      'nav', 'lyrics-downloader-banner', 'lyrics-card-generator-banner', 'lyrics-translator-banner', 'song-finder-banner',
      'lrc-tools-banner', 'lrc-to-srt-banner', 'srt-to-lrc-banner', 'lyrics-to-pdf-banner',
      'lrc-generator-banner', 'lyrics-to-lrc-banner', 'lrc-editor-banner', 'lrc-player-banner',
      'lrc-to-vtt-banner', 'vtt-to-lrc-banner', 'lrc-validator-banner',
      'romanized-lyrics-banner', 'korean-lyrics-romanization-banner',
      'lrc-to-ass-banner', 'album-collage-maker-banner',
      'floating', 'results_inline', 'post-export-nudge'
    ],
    platform: ['mac', 'windows'],
    exp_post_export_nudge: ['control', 'treatment'],
    action: [
      'search', 'translate', 'find_song', 'cover_search', 'cover_load', 'edit', 'export', 'copy', 'handoff',
      'convert_lrc_to_srt', 'convert_srt_to_lrc', 'shift_lrc', 'strip_timestamps', 'generate_pdf',
      'generate_lrc', 'tap_sync', 'estimate_lrc', 'edit_lrc', 'sort_lrc', 'clean_lrc', 'play_lrc', 'seek_lrc',
      'convert_lrc_to_vtt', 'convert_vtt_to_lrc', 'validate_lrc', 'autofix_lrc',
      'romanize_lyrics', 'romanize_korean',
      'convert_lrc_to_ass', 'convert_ass_to_lrc', 'generate_collage'
    ],
    feedback_type: ['feature_request', 'missing_lyrics', 'wrong_lyrics_match', 'download_format', 'download_failed', 'view_only', 'positive'],
    error_code: [
      'invalid_query', 'rate_limited', 'upstream_unavailable', 'forbidden_host', 'invalid_image',
      'image_too_large', 'invalid_input', 'input_too_large', 'budget_exceeded', 'daily_limit_reached',
      'llm_not_configured', 'llm_unavailable', 'invalid_llm_response', 'network', 'clipboard', 'no_results', 'export_failed', 'storage',
      'invalid_feedback', 'forbidden_origin', 'feedback_unavailable', 'invalid_lrc', 'invalid_srt', 'empty_input', 'pdf_failed',
      'no_audio', 'audio_load_failed', 'no_timed_lines', 'invalid_interval', 'invalid_timestamp', 'lrc_audio_mismatch', 'invalid_vtt', 'invalid_ass'
    ]
  };
  const counts = { result_count: 20, line_count: 2000 };
  const pending = [];
  let referrerHost = '';
  let nudgeVariant;
  let nudgeShown = false;
  let nudgeShowTimer = null;

  try { referrerHost = new URL(document.referrer).hostname; } catch {}

  function readNudgeVariant() {
    const urlVariant = new URLSearchParams(window.location.search).get('nm_exp_nudge');
    if (urlVariant === 'control' || urlVariant === 'treatment') return urlVariant;

    try {
      const storedVariant = localStorage.getItem(nudgeVariantKey);
      if (storedVariant === 'control' || storedVariant === 'treatment') return storedVariant;

      const generatedVariant = Math.random() < 0.5 ? 'control' : 'treatment';
      localStorage.setItem(nudgeVariantKey, generatedVariant);
      return generatedVariant;
    } catch {
      return Math.random() < 0.5 ? 'control' : 'treatment';
    }
  }

  nudgeVariant = readNudgeVariant();

  function sessionNudgeDismissed() {
    try {
      return sessionStorage.getItem(nudgeDismissedKey) === '1';
    } catch {
      return false;
    }
  }

  function dismissNudgeForSession() {
    try { sessionStorage.setItem(nudgeDismissedKey, '1'); } catch {}
  }

  function addNudgeStyles() {
    if (document.getElementById('nm-export-nudge-styles')) return;

    const style = document.createElement('style');
    style.id = 'nm-export-nudge-styles';
    style.textContent = `
      .nm-export-nudge {
        position: fixed;
        left: 20px;
        bottom: 20px;
        z-index: 45;
        width: min(390px, calc(100vw - 40px));
        box-sizing: border-box;
        padding: 16px 44px 16px 18px;
        color: #f8f5ef;
        background: rgba(27, 27, 31, 0.96);
        border: 1px solid rgba(255, 255, 255, 0.14);
        border-radius: 14px;
        box-shadow: 0 14px 38px rgba(0, 0, 0, 0.24);
        font: inherit;
        line-height: 1.45;
        animation: nm-export-nudge-in 180ms ease-out;
      }

      .nm-export-nudge-title {
        margin: 0 0 5px;
        color: inherit;
        font-size: 15px;
        font-weight: 650;
      }

      .nm-export-nudge-copy {
        margin: 0 0 12px;
        color: rgba(248, 245, 239, 0.78);
        font-size: 13px;
      }

      .nm-export-nudge-actions {
        display: flex;
        align-items: center;
        gap: 12px;
        flex-wrap: wrap;
      }

      .nm-export-nudge-primary,
      .nm-export-nudge-secondary {
        display: inline-flex;
        align-items: center;
        min-height: 32px;
        box-sizing: border-box;
        border-radius: 8px;
        font-size: 13px;
        text-decoration: none;
        transition: opacity 140ms ease, background 140ms ease;
      }

      .nm-export-nudge-primary {
        padding: 0 12px;
        color: #1e1e22;
        background: #f4d38a;
        font-weight: 650;
      }

      .nm-export-nudge-secondary {
        color: rgba(248, 245, 239, 0.78);
      }

      .nm-export-nudge-primary:hover,
      .nm-export-nudge-secondary:hover {
        opacity: 0.82;
      }

      .nm-export-nudge-close {
        position: absolute;
        top: 8px;
        right: 9px;
        width: 28px;
        height: 28px;
        padding: 0;
        border: 0;
        border-radius: 50%;
        color: rgba(248, 245, 239, 0.72);
        background: transparent;
        font: inherit;
        font-size: 20px;
        line-height: 28px;
        cursor: pointer;
      }

      .nm-export-nudge-close:hover {
        color: #fff;
        background: rgba(255, 255, 255, 0.1);
      }

      @keyframes nm-export-nudge-in {
        from {
          opacity: 0;
          transform: translateY(8px);
        }
        to {
          opacity: 1;
          transform: translateY(0);
        }
      }

      @media (max-width: 599px) {
        .nm-export-nudge {
          left: 12px;
          right: 12px;
          bottom: 72px;
          width: auto;
        }
      }
    `;
    document.head.append(style);
  }

  function showPostExportNudge(format) {
    if (nudgeVariant !== 'treatment' || !toolPillar || nudgeShown || sessionNudgeDismissed()) return;

    nudgeShown = true;
    addNudgeStyles();

    const isWindows = /Win/i.test(navigator.platform || navigator.userAgent);
    const downloads = isWindows
      ? {
          primary: {
            href: 'https://dl.notchmuse.com/latest/NotchMuse-Windows-win-x64-portable.zip',
            platform: 'windows',
            zh: '免费下载 Win .zip',
            en: 'Free Win .zip'
          },
          secondary: {
            href: 'https://dl.notchmuse.com/latest/NotchMuse.dmg',
            platform: 'mac',
            zh: 'Mac 版',
            en: 'Mac'
          }
        }
      : {
          primary: {
            href: 'https://dl.notchmuse.com/latest/NotchMuse.dmg',
            platform: 'mac',
            zh: '免费下载 Mac 版',
            en: 'Free Mac app'
          },
          secondary: {
            href: 'https://dl.notchmuse.com/latest/NotchMuse-Windows-win-x64-portable.zip',
            platform: 'windows',
            zh: 'Windows 版',
            en: 'Windows'
          }
        };

    const nudge = document.createElement('div');
    nudge.className = 'nm-export-nudge';
    nudge.setAttribute('role', 'status');
    nudge.setAttribute('aria-live', 'polite');

    const title = document.createElement('p');
    title.className = 'nm-export-nudge-title';
    title.textContent = lang === 'zh-Hans'
      ? '已导出文件 ✨ 想听歌时自动看同步歌词？'
      : 'File exported ✨ Want live synced lyrics while you listen?';

    const copy = document.createElement('p');
    copy.className = 'nm-export-nudge-copy';
    copy.textContent = lang === 'zh-Hans'
      ? 'NotchMuse 免费支持 39+ 播放器，刘海/任务栏/悬浮实时显示。'
      : 'NotchMuse works free across 39+ players on Mac & Windows.';

    const actions = document.createElement('div');
    actions.className = 'nm-export-nudge-actions';

    const primary = document.createElement('a');
    primary.className = 'nm-export-nudge-primary';
    primary.href = downloads.primary.href;
    primary.target = '_blank';
    primary.rel = 'noopener';
    primary.textContent = downloads.primary[lang === 'zh-Hans' ? 'zh' : 'en'];
    primary.dataset.downloadPlacement = 'post-export-nudge';
    primary.dataset.platform = downloads.primary.platform;

    const secondary = document.createElement('a');
    secondary.className = 'nm-export-nudge-secondary';
    secondary.href = downloads.secondary.href;
    secondary.target = '_blank';
    secondary.rel = 'noopener';
    secondary.textContent = downloads.secondary[lang === 'zh-Hans' ? 'zh' : 'en'];
    secondary.dataset.downloadPlacement = 'post-export-nudge';
    secondary.dataset.platform = downloads.secondary.platform;

    const close = document.createElement('button');
    close.className = 'nm-export-nudge-close';
    close.type = 'button';
    close.setAttribute('aria-label', lang === 'zh-Hans' ? '关闭' : 'Close');
    close.textContent = '×';
    close.addEventListener('click', () => {
      dismissNudgeForSession();
      nudge.remove();
    });

    actions.append(primary, secondary);
    nudge.append(title, copy, actions, close);
    document.body.append(nudge);

    track('tool_nudge_view', { placement: 'post-export-nudge', format });
  }

  function schedulePostExportNudge(format) {
    if (nudgeVariant !== 'treatment' || !toolPillar || nudgeShown || sessionNudgeDismissed()) return;
    if (nudgeShowTimer) return;

    nudgeShowTimer = setTimeout(() => {
      nudgeShowTimer = null;
      showPostExportNudge(format);
    }, 350);
  }

  function track(eventName, props = {}) {
    if (!pillars.includes(toolPillar) || !tools.includes(toolName) || !events.has(eventName)) return;

    const merged = {
      tool_pillar: toolPillar, tool_name: toolName, lang,
      device_type: matchMedia('(max-width: 599px)').matches ? 'mobile'
        : matchMedia('(max-width: 1023px)').matches ? 'tablet' : 'desktop',
      referrer_host: referrerHost
    };

    for (const [key, values] of Object.entries(enums)) {
      if (values.includes(props[key])) merged[key] = props[key];
    }

    for (const [key, max] of Object.entries(counts)) {
      if (Number.isInteger(props[key]) && props[key] >= 0 && props[key] <= max) merged[key] = props[key];
    }

    for (const key of ['bilingual', 'has_results', 'has_synced']) {
      if (typeof props[key] === 'boolean') merged[key] = props[key];
    }

    if (eventName === 'tool_export' || eventName === 'tool_app_download_click' || eventName === 'tool_nudge_view') {
      merged.exp_post_export_nudge = nudgeVariant;
    }

    if (typeof window.posthog?.capture === 'function') {
      try { window.posthog.capture(eventName, merged); } catch {}
    } else if (pending.length < 20 && document.body.hasAttribute('data-private-tool')) {
      pending.push([eventName, merged]);
    }

    try { window.gtag?.('event', eventName, merged); } catch {}

    if (eventName === 'tool_export') schedulePostExportNudge(props.format);
  }

  window.addEventListener('notchmuse:posthog-ready', () => {
    for (const [eventName, props] of pending.splice(0)) {
      try { window.posthog?.capture(eventName, props); } catch {}
    }
  });

  const handoff = {
    send(payload) {
      if (!destinations.includes(payload.targetTool) || !destinations.includes(payload.fromTool)) return false;
      const transfer = { fromTool: payload.fromTool, targetTool: payload.targetTool };
      for (const key of ['title', 'artist', 'album', 'artworkUrl', 'syncedLyrics', 'plainLyrics']) {
        if (typeof payload[key] === 'string') transfer[key] = payload[key].slice(0, 65536);
      }
      for (const key of ['selectedLines', 'bilingualLines', 'originalLines', 'translationLines']) {
        if (Array.isArray(payload[key])) {
          transfer[key] = payload[key].slice(0, 6).map(line => typeof line === 'string' ? line.slice(0, 4000) : '');
        }
      }
      if (typeof payload.bilingual === 'boolean') transfer.bilingual = payload.bilingual;
      if (Number.isSafeInteger(payload.lrclibId) && payload.lrclibId > 0) transfer.lrclibId = payload.lrclibId;
      if (Number.isFinite(payload.duration) && payload.duration >= 0) transfer.duration = payload.duration;
      try {
        sessionStorage.setItem(handoffKey, JSON.stringify({ ...transfer, expiresAt: Date.now() + handoffTTL }));
        return true;
      } catch { return false; }
    },
    consume(expectedTarget) {
      try {
        const transfer = JSON.parse(sessionStorage.getItem(handoffKey));
        if (!transfer) return null;
        if (!(transfer.expiresAt > Date.now())) {
          sessionStorage.removeItem(handoffKey);
          return null;
        }
        if (expectedTarget && transfer.targetTool !== expectedTarget) return null;
        sessionStorage.removeItem(handoffKey);
        return transfer;
      } catch { return null; }
    }
  };

  const timestamps = /\[(\d{1,3}):(\d{2})(?:[.:](\d{1,3}))?\]/g;
  const wordTimestamps = /<\d{1,3}:\d{2}(?:[.:]\d{1,3})?>/g;
  const metadata = /^\s*\[[a-z]+:[^\]]*\]\s*$/i;
  const linesOf = text => (text || '').replace(/\r\n?/g, '\n').split('\n');
  const cleanLine = line => line.replace(timestamps, '').replace(wordTimestamps, '').trim();
  const pad = (value, length = 2) => String(value).padStart(length, '0');

  function parseLrc(text) {
    const lines = [];
    for (const row of linesOf(text)) {
      const lyric = cleanLine(row);
      if (!lyric || metadata.test(row)) continue;
      for (const [, minutes, seconds, fraction = ''] of row.matchAll(timestamps)) {
        const timeMs = (+minutes * 60 + +seconds) * 1000 + +fraction.padEnd(3, '0');
        lines.push({ timeMs, text: lyric });
      }
    }
    return lines.sort((a, b) => a.timeMs - b.timeMs);
  }

  function formatDuration(seconds) {
    const whole = Math.max(0, Math.floor(Number(seconds) || 0));
    return `${Math.floor(whole / 60)}:${pad(whole % 60)}`;
  }

  function srtTime(ms) {
    return `${pad(Math.floor(ms / 3600000))}:${pad(Math.floor(ms / 60000) % 60)}:${pad(Math.floor(ms / 1000) % 60)},${pad(ms % 1000, 3)}`;
  }

  function lrcToSrt(text, duration) {
    const entries = parseLrc(text);
    return entries.map((line, i) => {
      const start = line.timeMs;
      const trackEnd = Math.round(Number(duration) * 1000);
      const end = entries[i + 1]?.timeMs ?? (trackEnd > start ? Math.min(trackEnd, start + 4000) : start + 4000);
      return `${i + 1}\n${srtTime(start)} --> ${srtTime(Math.max(start + 200, end))}\n${line.text}\n`;
    }).join('\n');
  }

  function stripLrcTimestamps(text) {
    return linesOf(text).filter(line => !metadata.test(line)).map(cleanLine).filter(Boolean).join('\n');
  }

  function fileStem(text) {
    return text.replace(/[<>:"/\\|?*\u0000-\u001f]/g, ' ').trim().slice(0, 120).replace(/[. ]+$/, '') || 'notchmuse';
  }

  function downloadBlob(filename, blob) {
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  function downloadTextFile(filename, text) {
    downloadBlob(filename, new Blob([text], { type: 'text/plain;charset=utf-8' }));
  }

  let toastTimer;
  let floatingToast;

  function showToast(message) {
    if (!floatingToast) {
      floatingToast = document.createElement('div');
      floatingToast.className = 'nm-toast';
      floatingToast.setAttribute('role', 'status');
      floatingToast.setAttribute('aria-live', 'polite');
      floatingToast.style.cssText = 'position:fixed;bottom:24px;left:50%;transform:translateX(-50%);z-index:1000;width:max-content;max-width:calc(100vw - 32px);box-sizing:border-box;padding:10px 16px;border-radius:12px;background:#1b1b1f;color:#fff;text-align:center;pointer-events:none';
      document.body.append(floatingToast);
    }
    clearTimeout(toastTimer);
    floatingToast.textContent = message;
    floatingToast.hidden = false;
    floatingToast.classList.add('is-visible');
    toastTimer = setTimeout(() => {
      floatingToast.classList.remove('is-visible');
      floatingToast.hidden = true;
    }, 2400);
  }

  function toast(text) {
    let stack = document.querySelector('.tool-toasts');
    if (!stack) {
      stack = document.createElement('div');
      stack.className = 'tool-toasts bencho-toast-stack';
      stack.setAttribute('role', 'status');
      document.body.append(stack);
    }
    while (stack.childElementCount >= 3) stack.firstElementChild.remove();
    const pill = document.createElement('div');
    pill.className = 'bencho-toast';
    pill.textContent = text;
    stack.append(pill);
    setTimeout(() => {
      pill.classList.add('is-leaving');
      setTimeout(() => pill.remove(), 190);
    }, 3000);
  }

  const playSound = (name, event) => (window.NotchMuseUX || window.benchoUX)?.play?.(name, event);
  const artworkProxy = url => '/api/tools/artwork-img?' + new URLSearchParams({ url });

  async function fetchJSON(url, options) {
    let data;
    try {
      const response = await fetch(url, options);
      data = await response.json();
      if (response.ok && data.ok) return data;
    } catch (error) {
      if (error.name === 'AbortError') throw error;
    }
    const err = new Error(enums.error_code.includes(data?.error) ? data.error : 'network');
    err.detail = data?.detail || null;
    throw err;
  }

  function request(endpoint, params, options) {
    return fetchJSON(`/api/tools/${endpoint}?${new URLSearchParams(params)}`, options);
  }

  function post(endpoint, data, { signal } = {}) {
    return fetchJSON(`/api/tools/${endpoint}`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data), signal
    });
  }

  function errorMessage(code, fallback, detail) {
    const email = detail?.contactEmail || supportEmail;
    if (code === 'rate_limited') {
      const perMin = detail?.limits?.perMin ?? 8;
      const perHour = detail?.limits?.perHour ?? 60;
      const perDay = detail?.limits?.perDay ?? 150;
      const win = detail?.window;
      if (lang === 'en') {
        const rules = `rules: up to ${perMin}/min, ${perHour}/hour, and ${perDay}/day per IP; cached songs do not count`;
        const contact = `If you are a real user with higher demand, email ${email} with your use case and we can add you to our whitelist.`;
        if (win === 'per_min') return `Free rate limit reached (${rules}). Please wait 1 minute or come back in 1 hour to continue. ${contact}`;
        if (win === 'per_day') return `Daily free limit reached (${rules}). Please try again tomorrow. ${contact}`;
        return `Hourly free limit reached (${rules}). Please come back in 1 hour to continue. ${contact}`;
      }
      const rules = `规则：单 IP 每分钟 ${perMin} 次、每小时 ${perHour} 次、每天 ${perDay} 次`;
      const contact = `如你是真实高频用户、有更多需求，欢迎发邮件至 ${email} 说明使用场景，我们可以为你单独添加白名单。`;
      if (win === 'per_min') return `已达到免费频率上限（${rules}，相同歌词命中缓存不计次）。请稍等 1 分钟后再试，或过 1 小时后再来继续；${contact}`;
      if (win === 'per_day') return `已达到今日免费调用上限（${rules}，命中缓存不计次）。请明天再来继续尝试；${contact}`;
      return `已达到本小时免费调用上限（${rules}，相同歌词命中缓存不计次）。请过 1 小时后再来继续尝试；${contact}`;
    }
    const messages = {
      daily_limit_reached: [
        `Global daily request limit reached. Please try again tomorrow (UTC), or email ${email} if you need higher access.`,
        `今日全站免费调用额度已达上限，请在明天（UTC 次日）重试；如有高频需求，可发邮件至 ${email} 联系我们申请白名单。`
      ],
      budget_exceeded: ['Daily or monthly budget limit reached. Please try again later.', '已达到每日或每月预算上限，请稍后重试。'],
      llm_not_configured: ['The translation and song recovery engine is not configured yet.', '翻译和歌曲推测服务尚未配置。'],
      llm_unavailable: ['The language service is temporarily unavailable. Please try again.', '语言服务暂时不可用，请重试。'],
      invalid_llm_response: ['The language service returned an incomplete result. Please try again.', '语言服务返回的结果不完整，请重试。'],
      input_too_large: ['The input exceeds the size limit.', '输入超出长度限制。']
    };
    return messages[code]?.[lang === 'en' ? 0 : 1] || fallback;
  }

  function setStatus(node, text) {
    node.replaceChildren();
    for (const [index, chunk] of text.split(supportEmail).entries()) {
      if (index) {
        const link = document.createElement('a');
        link.href = `mailto:${supportEmail}`;
        link.textContent = supportEmail;
        link.style.textDecoration = 'underline';
        node.append(link);
      }
      if (chunk) node.append(document.createTextNode(chunk));
    }
  }

  // Bencho positions the pill from aria-selected. Keep the same state for keyboard and pointer.
  for (const group of document.querySelectorAll('[data-tool-tabs]')) {
    group.addEventListener('keydown', event => {
      const tabs = [...group.querySelectorAll('button:not(:disabled)')];
      const index = tabs.indexOf(event.target);
      if (index < 0) return;
      const next = {
        ArrowRight: tabs[(index + 1) % tabs.length], ArrowLeft: tabs[(index + tabs.length - 1) % tabs.length],
        Home: tabs[0], End: tabs.at(-1)
      }[event.key];
      if (!next) return;
      event.preventDefault();
      next.click();
      next.focus();
      playSound('tick', event);
    });
  }

  function selectTab(group, selected) {
    for (const button of group.querySelectorAll('button')) {
      button.setAttribute('aria-selected', String(button === selected));
      button.tabIndex = button === selected ? 0 : -1;
    }
  }

  window.NotchMuseTools = {
    track, handoff, parseLrc, lrcToSrt, stripLrcTimestamps, formatDuration,
    downloadTextFile, downloadBlob, fileStem, toast, showToast, playSound, artworkProxy, request, post, errorMessage, setStatus, selectTab,
    formatDuration, lrcToSrt, stripLrcTimestamps,
    lrcToSrt: lrcToSrt, artworkProxy: artworkProxy, selectTab: selectTab
  };

  if (toolPillar) {
    document.addEventListener('click', event => {
      const link = event.target.closest('a[data-download-placement]');
      if (link) track('tool_app_download_click', { placement: link.dataset.downloadPlacement, platform: link.dataset.platform });
    });
    track('tool_view');
  }
})();
