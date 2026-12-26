(() => {
  'use strict';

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
    noTiming: '没有可用时间戳，可导出双语 TXT。', failed: '翻译暂时失败，请稍后重试。',
    copied: '已复制双语歌词。', clipboard: '无法访问剪贴板，可在 TXT 预览中手动复制。',
    storage: '当前浏览器无法将歌词传给其他工具。', limit: '一张卡片最多放 6 组歌词。'
  } : {
    count: (lines, chars) => `${lines} / 120 lines · ${chars} / 4500 characters`,
    selected: count => `Select up to 6 pairs for a card · ${count} selected`,
    invalid: 'Enter up to 120 lines and 4,500 characters of lyrics.',
    file: 'Choose a .lrc or .txt file with up to 4,500 characters.',
    imported: 'Track details and available lyrics imported.', working: 'Translating line by line…', done: 'Translation ready.',
    cached: 'Loaded a saved translation.', none: 'No cultural notes for this translation. Select the option to include them and translate again.',
    noTiming: 'No timestamps available. Export bilingual TXT instead.', failed: 'Translation failed. Please try again later.',
    copied: 'Bilingual lyrics copied.', clipboard: 'Clipboard access failed. You can copy from the TXT preview.',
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
  const list = $('translation-lines');
  const edit = $('translation-edit');
  const card = $('translation-card');
  const copy = $('translation-copy');
  const saveLrc = $('translation-save-lrc');
  const saveTxt = $('translation-save-txt');
  const selected = new Set();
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
    const lines = result?.lines || [];
    const timed = keep.checked && result?.hasTimestamps;
    return {
      txt: lines.map(line => `${line.original}\n${line.translation}`).join('\n\n'),
      lrc: timed ? lines.map(({ timestamp, original, translation }) => {
        const prefix = timestamp ? timestamp + ' ' : '';
        return alternate.checked ? `${prefix}${original}\n${prefix}${translation}`
          : `${prefix}${original} / ${translation}`;
      }).join('\n') : ''
    };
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
      text.append(element('span', line.original), element('strong', line.translation));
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

  copy.addEventListener('click', async () => {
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
    tools.track('tool_copy', { format: 'txt', bilingual: true });
  });
  for (const [format, button] of [['lrc', saveLrc], ['txt', saveTxt]]) {
    button.addEventListener('click', event => {
      tools.downloadTextFile(tools.fileStem(title.value || 'notchmuse') + '-bilingual.' + format, exports()[format] + '\n');
      tools.playSound('landed', event);
      tools.track('tool_export', { format, bilingual: true });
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
})();
