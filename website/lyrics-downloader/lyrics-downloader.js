(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  const $ = id => document.getElementById(id);
  const zh = document.documentElement.lang === 'zh-Hans';
  const messages = zh ? {
    searching: '正在查找歌词版本…', found: n => '找到 ' + n + ' 个版本。',
    empty: '没有找到歌词。试试完整的歌曲名和歌手名。',
    invalid: '请输入歌曲名或歌手名。', error: '暂时无法搜索。请稍后重试。',
    limited: '搜索过于频繁。请稍等一分钟再试。',
    instrumental: '这个版本是纯音乐。', unavailable: '这个版本没有可导出的歌词。',
    selected: n => '最多选 6 行制作卡片 · 已选 ' + n + ' 行',
    limit: '一张卡片最多放 6 行。', copied: '已复制歌词。',
    copyError: '浏览器未能访问剪贴板，可切换到原始文本手动复制。',
    exported: format => '已下载 .' + format, handoffError: '当前浏览器无法传递歌词。',
    synced: '同步 .lrc', plain: '纯文本 .txt', instrumentalBadge: '纯音乐',
    catalog: 'LRCLIB 开放歌词库', cnCatalog: '补充中文歌词源', apple: 'Apple Music ↗'
  } : {
    searching: 'Finding versions…', found: n => n + (n === 1 ? ' version found.' : ' versions found.'),
    empty: 'No lyrics found. Try the full song title and artist.',
    invalid: 'Enter a song title or artist.', error: 'Search is temporarily unavailable. Try again shortly.',
    limited: 'Too many requests. Wait a minute and try again.',
    instrumental: 'This version is instrumental.', unavailable: 'This version has no exportable lyrics.',
    selected: n => 'Select up to 6 lines for a card · ' + n + ' selected',
    limit: 'A card can hold up to 6 lines.', copied: 'Lyrics copied.',
    copyError: 'Clipboard access failed. Open Raw text to copy manually.',
    exported: format => 'Downloaded .' + format, handoffError: 'This browser could not pass lyrics to the other tool.',
    synced: 'Synced .lrc', plain: 'Plain .txt', instrumentalBadge: 'Instrumental',
    catalog: 'LRCLIB open lyrics catalog', cnCatalog: 'Extended CJK lyrics', apple: 'Apple Music ↗'
  };

  const form = $('lyrics-search');
  const query = $('lyrics-query');
  const artist = $('lyrics-artist');
  const results = $('lyrics-results');
  const status = $('lyrics-status');
  const loading = $('lyrics-loading');
  const trackPanel = $('lyrics-selected-track');
  const list = $('lyric-lines');
  const raw = $('lyrics-raw');
  const rawToggle = $('lyrics-raw-toggle');
  const selection = $('lyrics-selection');
  const copy = $('lyrics-copy');
  const tabs = [...document.querySelectorAll('[data-format]')];
  const exportButtons = [...document.querySelectorAll('[data-export]')];
  let activeTrack;
  let lyrics = {};
  let lyricLines = [];
  let format = 'lrc';
  let showRaw = false;
  let controller;
  const selected = new Set();
  const thumbnailObserver = new IntersectionObserver(entries => {
    for (const { target, isIntersecting } of entries) {
      if (!isIntersecting) continue;
      target.src = target.dataset.src;
      thumbnailObserver.unobserve(target);
    }
  }, { root: results });

  function node(tag, className, text) {
    const element = document.createElement(tag);
    if (className) element.className = className;
    if (text) element.textContent = text;
    return element;
  }

  function cover(track, eager = false) {
    const art = node('span', 'tool-cover', Array.from(track.trackName || '♪').slice(0, 1).join('').toUpperCase());
    art.setAttribute('aria-hidden', 'true');
    if (track.artworkUrl) {
      const image = node('img');
      image.alt = '';
      image.addEventListener('error', () => image.remove(), { once: true });
      art.append(image);
      const src = tools.artworkProxy(track.artworkUrl);
      if (eager) image.src = src;
      else {
        image.dataset.src = src;
        thumbnailObserver.observe(image);
      }
    }
    return art;
  }

  function tags(track) {
    const badges = node('span', 'tool-badges');
    if (Number.isFinite(track.duration) && track.duration > 0) {
      badges.append(node('span', 'tool-badge', tools.formatDuration(track.duration)));
    }
    if (track.hasSynced) badges.append(node('span', 'tool-badge timed', messages.synced));
    if (track.hasPlain || track.hasSynced) badges.append(node('span', 'tool-badge', messages.plain));
    if (track.instrumental) badges.append(node('span', 'tool-badge', messages.instrumentalBadge));
    return badges;
  }

  function externalBadge(label, href) {
    const link = node('a', 'tool-badge', label);
    link.href = href;
    link.target = '_blank';
    link.rel = 'noopener noreferrer';
    return link;
  }

  function renderHeader(track) {
    const header = $('track-header');
    const text = node('div');
    const badges = node('div', 'tool-badges');
    if (track.source && track.source !== 'lrclib') {
      badges.append(node('span', 'tool-badge', messages.cnCatalog));
    } else {
      badges.append(externalBadge(messages.catalog, 'https://lrclib.net/'));
    }
    if (/^https:\/\/(?:music|itunes)\.apple\.com\//i.test(track.appleMusicUrl || '')) {
      badges.append(externalBadge(messages.apple, track.appleMusicUrl));
    }
    text.append(node('h3', '', track.trackName), node('p', 'tool-meta', [track.artistName, track.albumName].filter(Boolean).join(' · ')), badges);
    header.replaceChildren(cover(track, true), text);
  }

  function updateSelection() {
    selection.textContent = lyricLines.length ? messages.selected(selected.size) : '';
  }

  function drawLyrics() {
    const value = lyrics[format] || '';
    raw.hidden = !showRaw || !value;
    raw.textContent = showRaw ? value : '';
    rawToggle.setAttribute('aria-pressed', String(showRaw));
    rawToggle.disabled = !value;
    copy.disabled = !value;
    for (const button of exportButtons) button.disabled = !lyrics[button.dataset.export];

    list.hidden = showRaw || !lyricLines.length;
    list.replaceChildren();
    if (list.hidden) return updateSelection();
    const fragment = document.createDocumentFragment();
    for (const [index, line] of lyricLines.entries()) {
      const item = node('li');
      const button = node('button', 'lyric-line');
      button.type = 'button';
      button.setAttribute('aria-pressed', String(selected.has(index)));
      if (line.timeMs != null && format !== 'txt') {
        const time = node('time', '', tools.formatDuration(line.timeMs / 1000));
        time.dateTime = 'PT' + line.timeMs / 1000 + 'S';
        button.append(time);
      }
      button.append(node('span', '', line.text));
      button.addEventListener('click', event => {
        if (selected.has(index)) selected.delete(index);
        else if (selected.size < 6) selected.add(index);
        else {
          tools.playSound('bump', event);
          return tools.toast(messages.limit);
        }
        button.setAttribute('aria-pressed', String(selected.has(index)));
        tools.playSound('tick', event);
        updateSelection();
      });
      item.append(button);
      fragment.append(item);
    }
    list.append(fragment);
    updateSelection();
  }

  function setFormat(next) {
    format = next;
    const tab = tabs.find(button => button.dataset.format === next);
    tools.selectTab(tab.parentElement, tab);
    drawLyrics();
  }

  function choose(track, button) {
    activeTrack = track;
    for (const row of results.querySelectorAll('.track-choice')) row.setAttribute('aria-pressed', String(row === button));
    selected.clear();
    showRaw = false;
    const synced = track.syncedLyrics || '';
    const plain = track.plainLyrics || tools.stripLrcTimestamps(synced);
    const timed = tools.parseLrc(synced);
    const plainLines = plain.split(/\r?\n/).map(text => text.trim()).filter(Boolean);
    lyricLines = timed.length ? timed : plainLines.map(text => ({ text }));
    lyrics = { lrc: timed.length ? synced : '', txt: plain, srt: timed.length ? tools.lrcToSrt(synced, track.duration) : '' };
    for (const tab of tabs) tab.disabled = !lyrics[tab.dataset.format];
    for (const link of [$('make-card'), $('translate-lyrics'), $('edit-lrc')]) link.hidden = !lyricLines.length;
    $('track-status').textContent = lyricLines.length ? '' : track.instrumental ? messages.instrumental : messages.unavailable;
    $('lyrics-empty').hidden = true;
    trackPanel.hidden = false;
    renderHeader(track);
    setFormat(lyrics.lrc ? 'lrc' : 'txt');
  }

  function showResults(tracks) {
    const rows = tracks.map(track => {
      const item = node('li');
      const button = node('button', 'track-choice');
      const label = node('span', 'track-label');
      button.type = 'button';
      button.setAttribute('aria-pressed', 'false');
      label.append(
        node('strong', '', track.trackName),
        node('span', 'tool-meta', [track.artistName, track.albumName].filter(Boolean).join(' · ')),
        tags(track)
      );
      button.append(cover(track), label);
      button.addEventListener('click', event => {
        if (activeTrack === track) return;
        tools.playSound('step', event);
        choose(track, button);
        const rect = trackPanel.getBoundingClientRect();
        if (rect.top < 0 || rect.top > window.innerHeight * 0.72) {
          trackPanel.scrollIntoView({
            behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth',
            block: 'nearest'
          });
        }
      });
      item.append(button);
      return item;
    });
    results.replaceChildren(...rows);
    results.hidden = !tracks.length;
    if (!tracks.length) return;
    const firstSynced = tracks.findIndex(track => track.hasSynced && !track.instrumental);
    const firstPlayable = tracks.findIndex(track => (track.hasPlain || track.hasSynced) && !track.instrumental);
    const best = firstSynced >= 0 ? firstSynced : firstPlayable >= 0 ? firstPlayable : 0;
    choose(tracks[best], rows[best].firstElementChild);
  }

  async function search(params, event) {
    tools.playSound('step', event);
    tools.track('tool_start', { action: 'search' });
    controller?.abort();
    const current = controller = new AbortController();
    status.textContent = messages.searching;
    loading.hidden = false;
    results.hidden = true;
    form.querySelector('button[type="submit"]')?.setAttribute('aria-busy', 'true');
    thumbnailObserver.disconnect();
    results.replaceChildren();
    activeTrack = undefined;
    trackPanel.hidden = true;
    $('lyrics-empty').hidden = false;
    window.NotchMuseFeedback?.hideInline?.();
    try {
      const data = await tools.request('lyrics-search', params, { signal: current.signal });
      if (current !== controller) return;
      showResults(data.results);
      status.textContent = data.results.length ? messages.found(data.results.length) : messages.empty;
      if (data.results.length > 0) {
        tools.track('tool_success', {
          action: 'search',
          result_count: data.results.length,
          has_results: true,
          has_synced: data.results.some(track => Boolean(track.hasSynced))
        });
        window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      } else {
        tools.track('tool_no_results', {
          action: 'search',
          result_count: 0,
          has_results: false,
          has_synced: false
        });
        window.NotchMuseFeedback?.showInline?.({ searchState: 'no_results' });
      }
    } catch (error) {
      if (current !== controller) return;
      status.textContent = error.message === 'rate_limited' ? messages.limited
        : error.message === 'invalid_query' ? messages.invalid : messages.error;
      tools.track('tool_error', { action: 'search', error_code: error.message });
      window.NotchMuseFeedback?.showInline?.({ searchState: 'no_results' });
    } finally {
      if (current === controller) {
        loading.hidden = true;
        form.querySelector('button[type="submit"]')?.setAttribute('aria-busy', 'false');
      }
    }
  }

  form.addEventListener('submit', event => {
    event.preventDefault();
    const q = query.value.trim();
    const filter = artist.value.trim();
    if (q) search(filter ? { q, artist: filter } : { q }, event);
    else if (filter) search({ q: filter }, event);
    else {
      status.textContent = messages.invalid;
      query.focus();
    }
  });

  for (const button of document.querySelectorAll('[data-song]')) {
    button.addEventListener('click', event => {
      query.value = button.dataset.song;
      artist.value = button.dataset.artist;
      search({ track: query.value, artist: artist.value }, event);
    });
  }

  for (const tab of tabs) {
    tab.addEventListener('click', event => {
      tools.playSound('tick', event);
      showRaw = tab.dataset.format === 'srt';
      setFormat(tab.dataset.format);
    });
  }
  rawToggle.addEventListener('click', event => {
    showRaw = !showRaw;
    tools.playSound('tick', event);
    drawLyrics();
  });

  copy.addEventListener('click', async event => {
    const currentFormat = format;
    try {
      await navigator.clipboard.writeText(lyrics[currentFormat]);
      tools.playSound('landed', event);
      tools.toast(messages.copied);
      tools.track('tool_copy', { format: currentFormat });
    } catch {
      tools.toast(messages.copyError);
      tools.track('tool_error', { action: 'copy', error_code: 'clipboard' });
    }
  });

  for (const button of exportButtons) {
    button.addEventListener('click', event => {
      const extension = button.dataset.export;
      const filename = tools.fileStem([activeTrack.trackName, activeTrack.artistName].filter(Boolean).join(' - '));
      tools.downloadTextFile(filename + '.' + extension, lyrics[extension]);
      tools.playSound('landed', event);
      tools.toast(messages.exported(extension));
      tools.track('tool_export', { format: extension });
    });
  }

  for (const [id, targetTool] of [['make-card', 'lyrics_card_generator'], ['translate-lyrics', 'lyrics_translator'], ['edit-lrc', 'lrc_editor'], ['play-lrc', 'lrc_player']]) {
    const link = $(id);
    if (!link) continue;
    link.addEventListener('click', event => {
      const selectedLines = [...selected].sort((a, b) => a - b).map(index => lyricLines[index].text);
      const saved = tools.handoff.send({
        title: activeTrack.trackName, artist: activeTrack.artistName, album: activeTrack.albumName,
        artworkUrl: activeTrack.artworkUrl, duration: activeTrack.duration, syncedLyrics: lyrics.lrc, plainLyrics: lyrics.txt, selectedLines,
        fromTool: 'lyrics_downloader', targetTool
      });
      if (!saved) {
        event.preventDefault();
        tools.toast(messages.handoffError);
        tools.track('tool_error', { action: 'handoff', error_code: 'storage' });
        return;
      }
      tools.track('tool_handoff', { target_tool: targetTool, line_count: selectedLines.length });
    });
  }

  const incoming = tools.handoff.consume('lyrics_downloader');
  if (incoming?.fromTool === 'lyrics_card_generator' || incoming?.fromTool === 'song_finder_by_lyrics') {
    query.value = [incoming.title, incoming.artist].filter(Boolean).join(' ').slice(0, 200);
  }
  if (incoming?.fromTool === 'song_finder_by_lyrics' && incoming.title) {
    const params = { track: incoming.title, artist: incoming.artist || '' };
    if (!incoming.lrclibId) {
      search(params);
    } else {
      const current = controller = new AbortController();
      status.textContent = messages.searching;
      loading.hidden = false;
      tools.track('tool_start', { action: 'search' });
      tools.request('lyrics-get', { id: incoming.lrclibId }, { signal: current.signal }).then(({ track }) => {
        if (current !== controller) return;
        showResults([{ ...track, artworkUrl: incoming.artworkUrl || track.artworkUrl }]);
        status.textContent = messages.found(1);
        tools.track('tool_success', {
          action: 'search',
          result_count: 1,
          has_results: true,
          has_synced: Boolean(track.hasSynced)
        });
        window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      }).catch(() => {
        if (current === controller) search(params);
      }).finally(() => {
        if (current === controller) loading.hidden = true;
      });
    }
  }

  if (!incoming) {
    const params = new URLSearchParams(window.location.search);
    const q = (params.get('q') || '').trim().slice(0, 200);
    const track = (params.get('track') || '').trim().slice(0, 200);
    const artistName = (params.get('artist') || '').trim().slice(0, 200);
    if (q || track || artistName) {
      query.value = q || track;
      artist.value = artistName;
      search(q ? { q, ...(artistName ? { artist: artistName } : {}) }
        : track ? { track, ...(artistName ? { artist: artistName } : {}) }
        : { q: artistName });
    }
  }
})();
