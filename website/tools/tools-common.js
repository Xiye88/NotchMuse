(() => {
  'use strict';

  const { toolPillar, toolName } = document.body.dataset;
  const lang = document.documentElement.lang === 'zh-Hans' ? 'zh-Hans' : 'en';
  const handoffKey = 'notchmuse.tool_handoff.v1';
  const handoffTTL = 15 * 60 * 1000;
  const tools = ['lyrics_downloader', 'lyrics_card_generator', 'lyrics_translator', 'song_finder_by_lyrics'];
  const pillars = ['lyrics_lab', 'music_discovery', 'music_creation'];
  const destinations = [...tools, 'lrc_tools'];
  const events = new Set([
    'tool_view', 'tool_start', 'tool_success', 'tool_error', 'tool_copy', 'tool_export',
    'tool_handoff', 'tool_app_download_click'
  ]);
  const enums = {
    format: ['lrc', 'txt', 'srt', 'png'],
    template: ['vinyl-dark', 'warm-alabaster', 'misty-sage', 'midnight-glass', 'editorial-cream', 'sunset-vinyl'],
    aspect_ratio: ['1:1', '4:5', '9:16', '16:9'],
    target_tool: destinations,
    placement: ['nav', 'lyrics-downloader-banner', 'lyrics-card-generator-banner', 'lyrics-translator-banner', 'song-finder-banner'],
    platform: ['mac', 'windows'],
    action: ['search', 'translate', 'find_song', 'cover_search', 'cover_load', 'edit', 'export', 'copy', 'handoff'],
    error_code: [
      'invalid_query', 'rate_limited', 'upstream_unavailable', 'forbidden_host', 'invalid_image',
      'image_too_large', 'invalid_input', 'input_too_large', 'budget_exceeded', 'daily_limit_reached',
      'llm_not_configured', 'llm_unavailable', 'invalid_llm_response', 'network', 'clipboard', 'no_results', 'export_failed', 'storage'
    ]
  };
  const counts = { result_count: 20, line_count: 120 };
  const pending = [];
  let referrerHost = '';
  try { referrerHost = new URL(document.referrer).hostname; } catch {}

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
    if (typeof props.bilingual === 'boolean') merged.bilingual = props.bilingual;
    if (typeof window.posthog?.capture === 'function') {
      try { window.posthog.capture(eventName, merged); } catch {}
    } else if (pending.length < 20 && document.body.hasAttribute('data-private-tool')) {
      pending.push([eventName, merged]);
    }
    try { window.gtag?.('event', eventName, merged); } catch {}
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
    throw new Error(enums.error_code.includes(data?.error) ? data.error : 'network');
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

  function errorMessage(code, fallback) {
    const messages = {
      rate_limited: ['Rate limit reached (up to 6/min or 30/hour). Please wait a moment before trying again.', '已达到免费频率上限（每分钟 6 次 / 每小时 30 次），请稍等片刻后再试。'],
      daily_limit_reached: ['Daily request limit reached. Try again tomorrow (UTC).', '已达到每日调用上限，请在 UTC 次日重试。'],
      budget_exceeded: ['Daily or monthly budget limit reached. Please try again later.', '已达到每日或每月预算上限，请稍后重试。'],
      llm_not_configured: ['The translation and song recovery engine is not configured yet.', '翻译和歌曲推测服务尚未配置。'],
      llm_unavailable: ['The language service is temporarily unavailable. Please try again.', '语言服务暂时不可用，请重试。'],
      invalid_llm_response: ['The language service returned an incomplete result. Please try again.', '语言服务返回的结果不完整，请重试。'],
      input_too_large: ['The input exceeds the size limit.', '输入超出长度限制。']
    };
    return messages[code]?.[lang === 'en' ? 0 : 1] || fallback;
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
    downloadTextFile, downloadBlob, fileStem, toast, playSound, artworkProxy, request, post, errorMessage, selectTab
  };

  if (toolPillar) {
    document.addEventListener('click', event => {
      const link = event.target.closest('a[data-download-placement]');
      if (link) track('tool_app_download_click', { placement: link.dataset.downloadPlacement, platform: link.dataset.platform });
    });
    track('tool_view');
  }
})();
