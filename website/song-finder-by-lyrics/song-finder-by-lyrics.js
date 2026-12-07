(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  const $ = id => document.getElementById(id);
  const zh = document.documentElement.lang === 'zh-Hans';
  const prefix = zh ? '/zh' : '';
  const messages = zh ? {
    count: n => `${n} / 300 字符`, searching: '正在检索曲库并核实歌词…',
    badInput: '请输入 6 至 300 个字符的歌词片段。', failed: '暂时无法找歌，请稍后重试。',
    empty: '未能在曲库中核实匹配的歌曲。可以再加一句记得的歌词，或检查关键词。我们只显示经过核实的结果。',
    found: n => `已核实 ${n} 首候选歌曲。`, verified: n => `已验证歌词匹配 · ${n}%`, catalog: '曲库已核实',
    full: '获取完整歌词 →', translate: '翻译歌词 →', card: '制作歌词卡片 →',
    storage: '当前浏览器无法将歌词传给其他工具。', fetching: '正在加载可用歌词…'
  } : {
    count: n => `${n} / 300 characters`, searching: 'Searching catalogs and checking lyric matches…',
    badInput: 'Enter a lyric snippet of 6 to 300 characters.', failed: 'Song search is temporarily unavailable. Try again later.',
    empty: 'We couldn’t verify a matching song in our catalogs. Try adding another memorable line or checking key words. We never invent song matches.',
    found: n => n === 1 ? '1 verified candidate.' : `${n} verified candidates.`,
    verified: n => `Verified Lyrics Match · ${n}%`, catalog: 'Catalog Verified',
    full: 'Get Full Lyrics →', translate: 'Translate Lyrics →', card: 'Make Lyrics Card →',
    storage: 'This browser could not pass lyrics to the other tool.', fetching: 'Loading available lyrics…'
  };
  const samples = {
    exact: ['Here comes the sun', 'en'],
    typo: ['Here coms the sun', 'en'],
    zh: ['夜空中最亮的星', 'zh'],
    ja: ['沈むように溶けてゆくように', 'ja']
  };
  const destinations = [
    ['lyrics_downloader', '/lyrics-downloader/', messages.full],
    ['lyrics_translator', '/lyrics-translator/', messages.translate],
    ['lyrics_card_generator', '/lyrics-card-generator/', messages.card]
  ];
  const form = $('finder-form');
  const input = $('finder-snippet');
  const language = $('finder-language');
  const status = $('finder-status');
  const results = $('finder-results');
  const initial = $('finder-empty');
  const loading = $('finder-loading');
  const submit = form.querySelector('[type=submit]');
  let controller;
  let transferring = false;
  let cooldownTimer;

  function element(tag, text, className) {
    const node = document.createElement(tag);
    if (text) node.textContent = text;
    if (className) node.className = className;
    return node;
  }

  function count() {
    $('finder-count').textContent = messages.count(Array.from(input.value).length);
  }

  function setBusy(busy) {
    loading.hidden = !busy;
    submit.disabled = busy || cooldownTimer !== undefined;
  }

  function clearCooldown() {
    if (cooldownTimer === undefined) return;
    clearTimeout(cooldownTimer);
    cooldownTimer = undefined;
  }

  function startCooldown() {
    clearCooldown();
    const timer = setTimeout(() => {
      if (cooldownTimer !== timer) return;
      cooldownTimer = undefined;
      setBusy(false);
    }, 10000);
    cooldownTimer = timer;
  }

  async function send(event, item, targetTool) {
    event.preventDefault();
    if (transferring) return;
    const link = event.currentTarget;
    const url = link.href;
    const payload = {
      fromTool: 'song_finder_by_lyrics', targetTool, title: item.title, artist: item.artist,
      album: item.album, artworkUrl: item.artworkUrl, duration: item.duration, lrclibId: item.lrclibId,
      plainLyrics: item.excerpt
    };
    transferring = true;
    const previousStatus = status.textContent;
    if (item.lrclibId && targetTool !== 'lyrics_downloader') {
      status.textContent = messages.fetching;
      link.setAttribute('aria-busy', 'true');
      try {
        const { track } = await tools.request('lyrics-get', { id: item.lrclibId });
        payload.syncedLyrics = track.syncedLyrics;
        payload.plainLyrics = track.plainLyrics || item.excerpt;
      } catch {
        // The verified excerpt and track details are still usable.
      } finally {
        link.removeAttribute('aria-busy');
        status.textContent = previousStatus;
      }
    }
    if (tools.handoff.send(payload)) {
      tools.track('tool_handoff', { target_tool: targetTool });
      location.assign(url);
    } else {
      tools.toast(messages.storage);
      tools.track('tool_error', { action: 'handoff', error_code: 'storage' });
    }
    transferring = false;
  }

  function renderTrack(item) {
    const card = element('article', '', 'song-result');
    if (item.lrclibId) card.dataset.lyricId = String(item.lrclibId);
    const header = element('div', '', 'track-header');
    const cover = element('span', Array.from(item.title)[0] || '♪', 'tool-cover');
    cover.setAttribute('aria-hidden', 'true');
    if (item.artworkUrl) {
      const image = element('img');
      image.alt = '';
      image.addEventListener('error', () => image.remove(), { once: true });
      image.src = tools.artworkProxy(item.artworkUrl);
      cover.append(image);
    }
    const details = element('div');
    const duration = item.duration ? tools.formatDuration(item.duration) : '';
    const verified = item.verification === 'verified_lyrics';
    details.append(
      element('h3', item.title),
      element('p', [item.artist, item.album, duration].filter(Boolean).join(' · '), 'tool-meta'),
      element('span', verified ? messages.verified(Math.round(item.confidence * 100)) : messages.catalog,
        verified ? 'tool-badge timed' : 'tool-badge')
    );
    header.append(cover, details);
    card.append(header);

    if (item.excerpt) {
      // Python returns code-point offsets, so keep them intact for astral characters.
      const chars = Array.from(item.excerpt);
      const excerpt = element('blockquote');
      excerpt.append(chars.slice(0, item.matchStart).join(''),
        element('mark', chars.slice(item.matchStart, item.matchEnd).join('')),
        chars.slice(item.matchEnd).join(''));
      card.append(excerpt);
    }
    const platforms = element('div', '', 'tool-actions');
    for (const [name, value, origin] of [
      ['Apple Music', item.appleMusicUrl, 'https://music.apple.com/'],
      ['Spotify', item.spotifySearchUrl, 'https://open.spotify.com/'],
      ['YouTube Music', item.youtubeMusicSearchUrl, 'https://music.youtube.com/']
    ]) {
      if (!value?.startsWith(origin)) continue;
      const link = element('a', name, 'tool-badge');
      link.href = value;
      link.target = '_blank';
      link.rel = 'noopener noreferrer';
      platforms.append(link);
    }
    const actions = element('div', '', 'tool-actions');
    for (const [tool, path, label] of destinations) {
      const link = element('a', label, 'button button-small button-quiet');
      link.href = prefix + path;
      link.dataset.finderAction = tool;
      link.addEventListener('click', event => send(event, item, tool));
      actions.append(link);
    }
    card.append(platforms, actions);
    return card;
  }

  async function search(event) {
    const snippet = input.value.trim();
    if (Array.from(snippet).length < 6) {
      status.textContent = messages.badInput;
      tools.track('tool_error', { action: 'find_song', error_code: 'invalid_input' });
      return;
    }
    controller?.abort();
    const current = controller = new AbortController();
    status.textContent = messages.searching;
    setBusy(true);
    results.replaceChildren();
    results.hidden = initial.hidden = true;
    tools.track('tool_start', { action: 'find_song' });
    try {
      const data = await tools.post('song-finder', { snippet, langHint: language.value }, { signal: current.signal });
      if (controller !== current) return;
      status.textContent = data.honestEmpty ? messages.empty : messages.found(data.results.length);
      results.hidden = !data.results.length;
      results.append(...data.results.map(renderTrack));
      tools.track('tool_success', { action: 'find_song', result_count: data.results.length });
      if (data.results.length) tools.playSound('landed', event);
    } catch (error) {
      if (controller !== current) return;
      if (error.message === 'invalid_input') status.textContent = messages.badInput;
      else tools.setStatus(status, tools.errorMessage(error.message, messages.failed, error.detail));
      tools.track('tool_error', { action: 'find_song', error_code: error.message });
      if (error.message === 'rate_limited') startCooldown();
    } finally {
      if (controller === current) {
        setBusy(false);
      }
    }
  }

  form.addEventListener('submit', event => { event.preventDefault(); search(event); });
  input.addEventListener('input', () => {
    clearCooldown();
    if (loading.hidden) setBusy(false);
    count();
  });
  window.addEventListener('pagehide', clearCooldown);
  for (const chip of document.querySelectorAll('[data-finder-sample]')) {
    chip.addEventListener('click', event => {
      [input.value, language.value] = samples[chip.dataset.finderSample];
      count();
      tools.playSound('tick', event);
      search(event);
    });
  }
})();
