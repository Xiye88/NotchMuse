(() => {
  'use strict';

  function stripWordTags(text) {
    const raw = String(text || '');
    if (!/<\d{1,3}:\d{2}[.:]\d{1,3}>/.test(raw)) return raw;
    return raw.replace(/<\d{1,3}:\d{2}[.:]\d{1,3}>/g, '')
      .replace(/[ \t]{2,}/g, ' ').trim();
  }

  function formatExports(lines, { timed = false, alternate = false, mode = 'both' } = {}) {
    const txt = lines.map(({ original, translation }) => {
      const cleanOriginal = stripWordTags(original);
      const cleanTranslation = stripWordTags(translation);
      if (mode === 'orig') return cleanOriginal;
      if (mode === 'trans') return cleanTranslation;
      return [cleanOriginal, cleanTranslation].filter(Boolean).join('\n');
    }).filter(Boolean).join(mode === 'both' ? '\n\n' : '\n');

    const lrc = timed ? lines.map(({ timestamp, original, translation }) => {
      const prefix = timestamp ? timestamp + ' ' : '';
      if (mode === 'orig') return `${prefix}${stripWordTags(original)}`;
      if (mode === 'trans') return `${prefix}${stripWordTags(translation)}`;
      const cleanOriginal = stripWordTags(original);
      const cleanTranslation = stripWordTags(translation);
      return alternate ? `${prefix}${cleanOriginal}\n${prefix}${cleanTranslation}`
        : `${prefix}${cleanOriginal} / ${cleanTranslation}`;
    }).join('\n') : '';

    return { txt, lrc };
  }

  const runtime = typeof window === 'undefined' ? globalThis : window;
  runtime.NotchMuseTranslatorExport = { stripWordTags, formatExports };
  if (typeof document === 'undefined') return;

  const tools = window.NotchMuseTools;
  const $ = id => document.getElementById(id);
  const zh = document.documentElement.lang === 'zh-Hans';
  const messages = zh ? {
    count: (lines, chars) => `${lines} / 120 行 · ${chars} / 4500 字符`,
    selected: count => `最多选 6 组制作卡片 · 已选 ${count} 组`,
    invalid: '请输入歌词，每次最多 120 行、4500 字符。',
    file: '请选择 .lrc 或 .txt 文件，歌词最多 4500 字符。',
    imported: '已导入歌曲信息和可用歌词。', working: '正在逐行翻译…', done: '翻译完成。',
    cached: '已载入缓存中的译文。', none: '当前译文没有文化注释。勾选对应选项后可重新翻译。',
    noTiming: '没有可用时间戳，可导出 TXT。', failed: '翻译暂时失败，请稍后重试。',
    copyLabel: '复制 TXT', copied: '已复制歌词。', clipboard: '无法访问剪贴板，可在 TXT 预览中手动复制。',
    storage: '当前浏览器无法将歌词传给其他工具。', limit: '一张卡片最多放 6 组歌词。'
  } : {
    count: (lines, chars) => `${lines} / 120 lines · ${chars} / 4500 characters`,
    selected: count => `Select up to 6 pairs for a card · ${count} selected`,
    invalid: 'Enter up to 120 lines and 4,500 characters of lyrics.',
    file: 'Choose a .lrc or .txt file with up to 4,500 characters.',
    imported: 'Track details and available lyrics imported.', working: 'Translating line by line…', done: 'Translation ready.',
    cached: 'Loaded a saved translation.', none: 'No cultural notes for this translation. Select the option to include them and translate again.',
    noTiming: 'No timestamps available. You can export TXT.', failed: 'Translation failed. Please try again later.',
    copyLabel: 'Copy TXT', copied: 'Lyrics copied.', clipboard: 'Clipboard access failed. You can copy from the TXT preview.',
    storage: 'This browser could not pass lyrics to the other tool.', limit: 'A card can hold up to 6 lyric pairs.'
  };
  const samples = {
    en: ['en', 'Wooden Pier', '[00:04.20] Footsteps echo down the wooden pier\n[00:08.05] Morning lifts the silver from the sea\n[00:13.80] I leave a light where you can see'],
    ja: ['ja', '街灯', '[00:05.13] 雨上がりの道をひとり歩く\n[00:09.20] 街灯が水たまりに揺れる\n[00:15.75] 君の声を思い出す'],
    zh: ['zh-Hans', '晚潮', '[00:03.20] 晚潮推开码头的影子\n[00:08.60] 灯光顺着风飘过海面\n[00:14.05] 我在岸边等你的回音']
  };

  const form = $('translator-form');
  const input = $('translator-lyrics');
  const title = $('translator-title');
  const artist = $('translator-artist');
  const target = $('translator-language');
  const keep = $('translator-timestamps');
  const notes = $('translator-notes');
  const alternate = $('translation-alternate');
  const status = $('translation-status');
  const loading = $('translation-loading');
  const empty = $('translation-empty');
  const submit = form.querySelector('[type=submit]');
  const tabs = [...document.querySelectorAll('[data-translation-tab]')];
  const modeButtons = [...document.querySelectorAll('[data-output-mode]')];
  const list = $('translation-lines');
  const edit = $('translation-edit');
  const card = $('translation-card');
  const copy = $('translation-copy');
  const saveLrc = $('translation-save-lrc');
  const saveTxt = $('translation-save-txt');
  const selected = new Set();
  let outputMode = 'both';
  let source = {};
  let controller;
  let result;
  let cooldownTimer;
  let isTranslating = false;

  function element(tag, text, className) {
    const node = document.createElement(tag);
    if (text) node.textContent = text;
    if (className) node.className = className;
    return node;
  }

  function setBusy(busy) {
    loading.hidden = !busy;
    submit.disabled = busy || cooldownTimer !== undefined;
    form.setAttribute('aria-busy', String(busy));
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

  function countInput() {
    const chars = Array.from(input.value).length;
    const lines = tools.stripLrcTimestamps(input.value).split('\n').filter(Boolean).length;
    $('translator-count').textContent = messages.count(lines, chars);
    return { chars, lines };
  }

  function exports() {
    return formatExports(result?.lines || [], {
      timed: keep.checked && result?.hasTimestamps,
      alternate: alternate.checked,
      mode: outputMode
    });
  }

  function showTab(tab) {
    tools.selectTab(tab.parentElement, tab);
    for (const item of tabs) $(item.getAttribute('aria-controls')).hidden = !result || item !== tab;
  }

  function updateSelection() {
    $('translation-selection').textContent = messages.selected(selected.size);
    card.disabled = !selected.size;
  }

  function draw() {
    const files = exports();
    alternate.closest('label').hidden = outputMode !== 'both';
    empty.hidden = !!result;
    copy.disabled = saveTxt.disabled = !files.txt;
    saveLrc.disabled = edit.hidden = !files.lrc;
    $('translation-lrc').querySelector('pre').textContent = files.lrc || messages.noTiming;
    $('translation-txt').querySelector('pre').textContent = files.txt;
    showTab(tabs.find(tab => tab.getAttribute('aria-selected') === 'true'));
    list.replaceChildren();
    const meaning = $('translation-meaning');
    meaning.replaceChildren();
    updateSelection();
    if (!result) return;

    for (const line of result.lines) {
      const row = element('li');
      const pair = element('button', '', 'lyric-line translation-pair');
      pair.type = 'button';
      pair.setAttribute('aria-pressed', String(selected.has(line.index)));
      if (keep.checked && line.timestamp) pair.append(element('time', line.timestamp));
      const text = element('span', '', 'translation-text');
      if (outputMode !== 'trans') text.append(element('span', line.original));
      if (outputMode !== 'orig') text.append(element('strong', line.translation));
      pair.append(text);
      row.append(pair);
      pair.addEventListener('click', event => {
        if (selected.has(line.index)) selected.delete(line.index);
        else if (selected.size < 6) selected.add(line.index);
        else return tools.toast(messages.limit);
        pair.setAttribute('aria-pressed', String(selected.has(line.index)));
        tools.playSound('tick', event);
        updateSelection();
      });
      list.append(row);
    }

    const { summary, mood, culturalNotes } = result.meaning;
    if (summary) meaning.append(element('p', summary));
    if (mood.length) {
      const badges = element('div', '', 'tool-badges');
      badges.append(...mood.map(label => element('span', label, 'tool-badge timed')));
      meaning.append(badges);
    }
    if (culturalNotes.length) {
      const items = element('ul');
      items.append(...culturalNotes.map(note => element('li', note)));
      meaning.append(items);
    }
    if (!meaning.childElementCount) meaning.append(element('p', messages.none, 'tool-meta'));
  }

  function invalidate() {
    controller?.abort();
    controller = null;
    isTranslating = false;
    clearCooldown();
    result = null;
    selected.clear();
    status.textContent = '';
    setBusy(false);
    countInput();
    draw();
  }

  function showSource() {
    const header = $('translator-track');
    header.replaceChildren();
    header.hidden = !source.artworkUrl;
    if (!source.artworkUrl) return;
    const art = element('span', '♪', 'tool-cover');
    const img = element('img');
    img.alt = '';
    img.addEventListener('error', () => img.remove(), { once: true });
    img.src = tools.artworkProxy(source.artworkUrl);
    art.append(img);
    header.append(art, element('span', [title.value, artist.value].filter(Boolean).join(' · '), 'tool-meta'));
  }

  form.addEventListener('submit', async event => {
    event.preventDefault();
    if (isTranslating || cooldownTimer !== undefined) return;
    const { chars, lines } = countInput();
    if (!lines || lines > 120 || chars > 4500) {
      status.textContent = messages.invalid;
      tools.track('tool_error', { action: 'translate', error_code: lines ? 'input_too_large' : 'invalid_input' });
      return;
    }
    invalidate();
    const current = controller = new AbortController();
    isTranslating = true;
    setBusy(true);
    const startedAt = performance.now();
    function updateProgress() {
      if (controller !== current) return;
      const sec = Math.floor((performance.now() - startedAt) / 1000);
      status.textContent = zh
        ? `正在翻译中，首次翻译约需 15–30 秒，请稍候…（已等待 ${sec} 秒）`
        : `Translating… First-time translation takes ~15–30 seconds (${sec}s elapsed)`;
    }
    const progressTimer = setInterval(updateProgress, 1000);
    current.signal.addEventListener('abort', () => clearInterval(progressTimer), { once: true });
    try {
      updateProgress();
      tools.track('tool_start', { action: 'translate', line_count: lines });
      const translated = await tools.post('lyrics-translate', {
        lyrics: input.value, title: title.value, artist: artist.value, duration: source.duration,
        targetLang: target.value, includeNotes: notes.checked
      }, { signal: current.signal });
      if (controller !== current) return;
      result = translated;
      status.textContent = result.cached ? messages.cached : messages.done;
      tools.track('tool_success', { action: 'translate', line_count: result.lines.length, bilingual: true });
      draw();
    } catch (error) {
      if (controller !== current) return;
      tools.setStatus(status, tools.errorMessage(error.message, messages.failed, error.detail));
      tools.track('tool_error', { action: 'translate', error_code: error.message });
      if (error.message === 'rate_limited') startCooldown();
    } finally {
      clearInterval(progressTimer);
      if (controller === current) {
        controller = null;
        isTranslating = false;
        setBusy(false);
      }
    }
  });

  window.addEventListener('pagehide', clearCooldown);

  for (const field of [input, target, notes]) field.addEventListener('input', invalidate);
  for (const field of [title, artist]) field.addEventListener('input', () => {
    source = {};
    showSource();
    invalidate();
  });
  keep.addEventListener('change', draw);
  alternate.addEventListener('change', draw);
  for (const button of modeButtons) button.addEventListener('click', event => {
    outputMode = button.dataset.outputMode;
    for (const item of modeButtons) {
      item.setAttribute('aria-pressed', String(item.dataset.outputMode === outputMode));
    }
    tools.playSound('tick', event);
    draw();
  });
  for (const tab of tabs) tab.addEventListener('click', event => {
    showTab(tab);
    tools.playSound('tick', event);
  });
  for (const chip of document.querySelectorAll('[data-translation-sample]')) {
    chip.addEventListener('click', event => {
      const [lang, name, text] = samples[chip.dataset.translationSample];
      source = {};
      title.value = name;
      artist.value = '';
      input.value = text;
      if (target.value === lang) target.value = lang === 'en' ? 'zh-Hans' : 'en';
      showSource();
      invalidate();
      tools.playSound('tick', event);
    });
  }
  $('translator-file').addEventListener('change', async event => {
    const [file] = event.target.files;
    if (!file) return;
    const previous = input.value;
    try {
      if (!/\.(?:lrc|txt)$/i.test(file.name) || file.size > 18003) throw new Error();
      const text = await file.text();
      if (Array.from(text).length > 4500) throw new Error();
      if (input.value !== previous) return;
      input.value = text;
      invalidate();
    } catch {
      status.textContent = messages.file;
    } finally {
      event.target.value = '';
    }
  });

  copy.textContent = messages.copyLabel;
  copy.addEventListener('click', async () => {
    const bilingual = outputMode === 'both';
    try {
      await navigator.clipboard.writeText(exports().txt);
    } catch {
      tools.toast(messages.clipboard);
      tools.track('tool_error', { action: 'copy', error_code: 'clipboard' });
      return;
    }
    if (window.NotchMuseTools?.showToast) {
      window.NotchMuseTools?.showToast(messages.copied);
    } else {
      tools.toast(messages.copied);
    }
    tools.track('tool_copy', { format: 'txt', bilingual });
  });
  const exportSuffix = { both: 'bilingual', orig: 'original', trans: 'translation' };
  for (const [format, button] of [['lrc', saveLrc], ['txt', saveTxt]]) {
    button.addEventListener('click', event => {
      const stem = tools.fileStem(title.value || 'notchmuse');
      tools.downloadTextFile(`${stem}-${exportSuffix[outputMode]}.${format}`, exports()[format] + '\n');
      tools.playSound('landed', event);
      tools.track('tool_export', { format, bilingual: outputMode === 'both' });
    });
  }

  function handoff(targetTool, data) {
    const saved = tools.handoff.send({
      ...source, ...data, title: title.value, artist: artist.value, targetTool, fromTool: 'lyrics_translator'
    });
    if (saved) tools.track('tool_handoff', { target_tool: targetTool, line_count: selected.size, bilingual: true });
    else {
      tools.toast(messages.storage);
      tools.track('tool_error', { action: 'handoff', error_code: 'storage' });
    }
    return saved;
  }

  card.addEventListener('click', () => {
    const pairs = result.lines.filter(line => selected.has(line.index));
    if (handoff('lyrics_card_generator', {
      bilingual: true, originalLines: pairs.map(line => line.original), translationLines: pairs.map(line => line.translation)
    })) location.assign((zh ? '/zh' : '') + '/lyrics-card-generator/');
  });
  edit.addEventListener('click', event => {
    if (!handoff('lrc_tools', { syncedLyrics: exports().lrc })) event.preventDefault();
  });

  const incoming = tools.handoff.consume('lyrics_translator');
  if (incoming && ['lyrics_downloader', 'song_finder_by_lyrics'].includes(incoming.fromTool)) {
    source = { artworkUrl: incoming.artworkUrl, album: incoming.album, duration: incoming.duration };
    title.value = incoming.title || '';
    artist.value = incoming.artist || '';
    input.value = incoming.syncedLyrics || incoming.plainLyrics || '';
    status.textContent = messages.imported;
    showSource();
  }
  countInput();

  // Issue #50: quick song-title lookup inside translator
const lookupForm = $('translator-lookup-form');
  if (lookupForm) {
    const lookupQuery = $('translator-lookup-q');
    const lookupArtist = $('translator-lookup-artist');
    const lookupStatus = $('translator-lookup-status');
    const lookupResults = $('translator-lookup-results');
    const lookupMessages = zh ? {
      enterTitle: '请输入歌名。',
      searching: '正在查找歌词…',
      noMatches: '没有找到匹配的歌曲。请核对歌名，或加上歌手名再试。',
      searchFailed: '查找暂时失败，请稍后重试。',
      choose: count => `找到 ${count} 首候选歌曲，请点选要载入的版本。`,
      loading: '正在载入歌词…',
      noLyrics: '这个版本暂无可用歌词，请试试其他候选歌曲。',
      loadFailed: '歌词载入失败，请重试或选择其他候选歌曲。',
      loaded: '歌词已载入，可点击下方的翻译按钮。',
      unknownTitle: '未知歌名',
      unknownArtist: '未知歌手',
      unknownDuration: '时长未知',
      synced: 'Synced（带时间轴）',
      plain: 'Plain（纯文本）',
      unknownFormat: 'Synced / Plain（载入后确认）'
    } : {
      enterTitle: 'Enter a song title.',
      searching: 'Searching for lyrics…',
      noMatches: 'No matching tracks found. Check the title or add an artist and try again.',
      searchFailed: 'Lyrics search failed. Please try again in a moment.',
      choose: count => `Found ${count} ${count === 1 ? 'match' : 'matches'}. Select the version you want to load.`,
      loading: 'Loading lyrics…',
      noLyrics: 'This version has no available lyrics. Try another match.',
      loadFailed: 'Could not load lyrics. Try again or select another match.',
      loaded: 'Lyrics loaded. Click the Translate button below when you’re ready.',
      unknownTitle: 'Unknown title',
      unknownArtist: 'Unknown artist',
      unknownDuration: 'Unknown duration',
      synced: 'Synced',
      plain: 'Plain',
      unknownFormat: 'Synced / Plain (check on load)'
    };
    let lookupController;
    let lookupLoadController;

    for (const field of [input, title, artist]) field.addEventListener('input', () => {
      if (!lookupController || lookupController !== lookupLoadController) return;
      const current = lookupController;
      lookupController = undefined;
      lookupLoadController = undefined;
      current.abort();
      lookupStatus.textContent = '';
    });

    function startLookup() {
      lookupController?.abort();
      lookupController = new AbortController();
      return lookupController;
    }

    function lookupDuration(duration) {
      if (duration == null || duration === '') return lookupMessages.unknownDuration;
      const seconds = Math.round(Number(duration));
      if (!Number.isFinite(seconds) || seconds <= 0) return lookupMessages.unknownDuration;
      return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, '0')}`;
    }

    async function loadLookupTrack(track) {
      const current = startLookup();
      lookupStatus.textContent = lookupMessages.loading;
      try {
        let details = track;
        let lyrics = track.syncedLyrics || track.plainLyrics;
        if (!lyrics && track.id != null) {
          lookupLoadController = current;
          const response = await tools.request('lyrics-get', { id: track.id }, { signal: current.signal });
          details = response?.track ?? response;
          lyrics = details?.syncedLyrics || details?.plainLyrics;
        }
        if (lookupController !== current) return;
        if (typeof lyrics !== 'string' || !lyrics.trim()) {
          lookupStatus.textContent = lookupMessages.noLyrics;
          return;
        }

        input.value = lyrics;
        title.value = track.trackName || details?.trackName || '';
        artist.value = track.artistName || details?.artistName || '';
        source = {
          artworkUrl: track.artworkUrl || details?.artworkUrl,
          album: track.albumName || details?.albumName,
          duration: track.duration ?? details?.duration
        };
        showSource();
        invalidate(); // Clears the previous translation and calls countInput().
        lookupStatus.textContent = lookupMessages.loaded;
        form.scrollIntoView({ behavior: 'smooth', block: 'start' });
      } catch {
        if (lookupController === current) lookupStatus.textContent = lookupMessages.loadFailed;
      } finally {
        if (lookupController === current) lookupController = undefined;
        if (lookupLoadController === current) lookupLoadController = undefined;
      }
    }

    lookupForm.addEventListener('submit', async event => {
      event.preventDefault();
      const current = startLookup();
      lookupResults.replaceChildren();
      lookupResults.hidden = true;
      const songTitle = lookupQuery.value.trim();
      const songArtist = lookupArtist.value.trim();
      if (!songTitle) {
        lookupController = undefined;
        lookupStatus.textContent = lookupMessages.enterTitle;
        lookupQuery.focus();
        return;
      }

      lookupStatus.textContent = lookupMessages.searching;
      const params = songArtist ? { q: songTitle, artist: songArtist } : { q: songTitle };
      try {
        const response = await tools.request('lyrics-search', params, { signal: current.signal });
        if (lookupController !== current) return;
        const tracks = Array.isArray(response) ? response : response?.tracks ?? response?.results;
        if (!Array.isArray(tracks)) {
          lookupStatus.textContent = lookupMessages.searchFailed;
          return;
        }
        const matches = tracks.slice(0, 5);
        if (!matches.length) {
          lookupStatus.textContent = lookupMessages.noMatches;
          return;
        }

        const candidates = document.createDocumentFragment();
        for (const track of matches) {
          const button = document.createElement('button');
          button.type = 'button';
          button.className = 'lyric-line';
          let format = lookupMessages.unknownFormat;
          if (track.syncedLyrics || track.hasSyncedLyrics === true) format = lookupMessages.synced;
          else if (track.plainLyrics || track.hasPlainLyrics === true) format = lookupMessages.plain;
          button.textContent = [
            track.trackName || lookupMessages.unknownTitle,
            track.artistName || lookupMessages.unknownArtist,
            lookupDuration(track.duration),
            format
          ].join(' · ');
          button.addEventListener('click', () => loadLookupTrack(track));
          candidates.append(button);
        }
        lookupResults.append(candidates);
        lookupResults.hidden = false;
        lookupStatus.textContent = lookupMessages.choose(matches.length);
      } catch {
        if (lookupController === current) lookupStatus.textContent = lookupMessages.searchFailed;
      } finally {
        if (lookupController === current) lookupController = undefined;
      }
    });
  }
})();
