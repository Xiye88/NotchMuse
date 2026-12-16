(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  // Shared allowlists in tools-common.js must include lrc_generator and lrc_editor
  // in tools, generate_lrc in enums.action, and no_audio, audio_load_failed,
  // and no_timed_lines in enums.error_code. The supplied version rejects this
  // tool's analytics and editor handoff until those entries are added.

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(`lrcgen-${id}`);
  const audioDrop = $('audio-drop');
  const audioFile = $('audio-file');
  const audio = $('audio');
  const audioName = $('audio-name');
  const playButton = $('play-btn');
  const backButton = $('back-btn');
  const forwardButton = $('fwd-btn');
  const rate = $('rate');
  const clock = $('clock');
  const titleInput = $('title');
  const artistInput = $('artist');
  const albumInput = $('album');
  const lyricsFile = $('lyrics-file');
  const input = $('lyrics-input');
  const stampButton = $('stamp-btn');
  const undoButton = $('undo-btn');
  const resetButton = $('reset-stamps-btn');
  const lineList = $('line-list');
  const output = $('output');
  const copyButton = $('copy');
  const downloadButton = $('download');
  const editorButton = $('to-editor');
  const status = $('stats');

  if (!audio || !input || !lineList || !output || !status) return;

  const sample = isZh
    ? [
        '海风把城市的灯光吹向远方',
        '旧码头留下安静的回声',
        '每一次呼吸都跟着潮汐发亮',
        '我们在午夜寻找自己的方向',
        '让未完成的旋律穿过窗',
        '把明天写在温柔的纸上'
      ].join('\n')
    : [
        'The sea carries city lights away',
        'Old piers keep every quiet echo',
        'Every breath is turning with the tide',
        'We find our way beneath the midnight glow',
        'Let unfinished melodies cross the room',
        'Write tomorrow on a softer page'
      ].join('\n');

  const messages = isZh
    ? {
        empty: '请输入或导入歌词。',
        noAudio: '请先加载音频。',
        audioFailed: '无法加载此音频，请尝试其他文件。',
        playbackFailed: '无法播放此音频，请重试。',
        lyricsFailed: '歌词文件读取失败。',
        untimed: '加载音频后，为第一行歌词打点即可开始生成 LRC。',
        ready: (count, total) => `已打点 ${count} / ${total} 行。`,
        selectLine: '点击歌词行可继续打点或修改时间。',
        clearTime: number => `清除第 ${number} 行的时间戳`,
        play: '播放',
        pause: '暂停',
        copied: '已复制 LRC 内容。',
        copyFailed: '复制失败，请手动复制输出内容。',
        exportFailed: '无法下载 LRC 文件。',
        handoffFailed: '无法将 LRC 传送到编辑器。'
      }
    : {
        empty: 'Enter or import lyrics.',
        noAudio: 'Load an audio file first.',
        audioFailed: 'Unable to load this audio file. Try another file.',
        playbackFailed: 'Unable to play this audio file. Try again.',
        lyricsFailed: 'Unable to read the lyrics file.',
        untimed: 'Load audio and timestamp the first lyric line to start generating LRC.',
        ready: (count, total) => `Timestamped ${count} of ${total} lines.`,
        selectLine: 'Select a lyric line to add or change its timestamp.',
        clearTime: number => `Clear timestamp on line ${number}`,
        play: 'Play',
        pause: 'Pause',
        copied: 'LRC copied to clipboard.',
        copyFailed: 'Copy failed. Select the output and copy it manually.',
        exportFailed: 'Unable to download the LRC file.',
        handoffFailed: 'Unable to send LRC to the editor.'
      };

  let audioUrl = '';
  let fileStem = 'lyrics';
  let lyricsRead = 0;
  let lines = [];
  let activeLine = null;
  let history = [];
  let lastResult = '';
  let timedCount = 0;
  let successReported = false;

  function pad(value) {
    return String(value).padStart(2, '0');
  }

  function formatTimestamp(centiseconds) {
    const minutes = Math.floor(centiseconds / 6000);
    const seconds = Math.floor(centiseconds / 100) % 60;
    return `[${pad(minutes)}:${pad(seconds)}.${pad(centiseconds % 100)}]`;
  }

  function setStatus(text, state = 'idle') {
    status.dataset.state = state;
    if (typeof tools.setStatus === 'function') tools.setStatus(status, text);
    else status.textContent = text;
  }

  function reportError(errorCode, text) {
    setStatus(text, 'error');
    tools.track('tool_error', { error_code: errorCode });
  }

  function metadata() {
    return {
      title: titleInput?.value.trim() || '',
      artist: artistInput?.value.trim() || '',
      album: albumInput?.value.trim() || ''
    };
  }

  function updateOutput() {
    const { title, artist, album } = metadata();
    const result = [];
    if (title) result.push(`[ti:${title}]`);
    if (artist) result.push(`[ar:${artist}]`);
    if (album) result.push(`[al:${album}]`);

    timedCount = 0;
    for (const line of lines) {
      if (line.time === null) continue;
      result.push(`${formatTimestamp(line.time)}${line.text}`);
      timedCount += 1;
    }

    lastResult = result.length ? `${result.join('\n')}\n` : '';
    output.value = lastResult;
    for (const button of [copyButton, downloadButton, editorButton]) {
      if (button) button.disabled = timedCount === 0;
    }

    if (!lines.length) setStatus(messages.empty);
    else if (!timedCount) setStatus(messages.untimed);
    else setStatus(messages.ready(timedCount, lines.length), 'ok');
  }

  function updateRows() {
    for (const [index, row] of Array.from(lineList.children).entries()) {
      const line = lines[index];
      const active = line === activeLine;
      const stamped = line.time !== null;
      const select = row.firstElementChild;
      const badge = select.children[1];
      row.classList.toggle('is-active', active);
      row.classList.toggle('is-stamped', stamped);
      select.setAttribute('aria-pressed', String(active));
      badge.classList.toggle('timed', stamped);
      badge.textContent = stamped ? formatTimestamp(line.time) : '—';
      row.lastElementChild.disabled = !stamped;
    }

    if (undoButton) undoButton.disabled = history.length === 0;
    if (resetButton) resetButton.disabled = !lines.some(line => line.time !== null);
  }

  function selectLine(line, scroll = false) {
    activeLine = line;
    updateRows();
    if (scroll && line) {
      lineList.children[lines.indexOf(line)]?.scrollIntoView?.({ block: 'nearest' });
    }
  }

  function renderRows() {
    const fragment = document.createDocumentFragment();
    const rowTag = lineList.matches('ul, ol') ? 'li' : 'div';

    for (const [index, line] of lines.entries()) {
      const row = document.createElement(rowTag);
      row.className = 'lrcgen-row';

      const select = document.createElement('button');
      select.type = 'button';
      select.className = 'lrcgen-row-select';

      const number = document.createElement('span');
      number.className = 'lrcgen-row-number';
      number.textContent = String(index + 1);

      const badge = document.createElement('span');
      badge.className = 'tool-badge lrcgen-row-time';

      const text = document.createElement('span');
      text.className = 'lrcgen-row-text';
      text.textContent = line.text;
      select.append(number, badge, text);

      const clear = document.createElement('button');
      clear.type = 'button';
      clear.className = 'tool-chip lrcgen-row-clear';
      clear.textContent = '×';
      clear.setAttribute('aria-label', messages.clearTime(index + 1));
      clear.title = messages.clearTime(index + 1);
      clear.addEventListener('click', event => {
        event.stopPropagation();
        line.time = null;
        history = history.filter(entry => entry.line !== line);
        select.focus();
        updateRows();
        updateOutput();
      });

      row.addEventListener('click', () => selectLine(line));
      row.append(select, clear);
      fragment.append(row);
    }

    lineList.replaceChildren(fragment);
    updateRows();
  }

  function syncLines() {
    const text = tools.stripLrcTimestamps(input.value);
    const next = text ? text.split('\n') : [];
    if (next.length === lines.length && next.every((text, index) => text === lines[index].text)) return;

    const previousIndex = lines.indexOf(activeLine);
    let start = 0;
    let oldEnd = lines.length;
    let newEnd = next.length;

    // Keep unchanged lines at both ends, including repeated lyrics.
    while (start < oldEnd && start < newEnd && lines[start].text === next[start]) start += 1;
    while (oldEnd > start && newEnd > start && lines[oldEnd - 1].text === next[newEnd - 1]) {
      oldEnd -= 1;
      newEnd -= 1;
    }

    const remaining = new Map();
    for (const line of lines.slice(start, oldEnd)) {
      if (!remaining.has(line.text)) remaining.set(line.text, []);
      remaining.get(line.text).push(line);
    }
    for (const matches of remaining.values()) matches.reverse();

    const middle = next.slice(start, newEnd).map(text => remaining.get(text)?.pop() || { text, time: null });
    lines = [...lines.slice(0, start), ...middle, ...lines.slice(oldEnd)];
    const retained = new Set(lines);
    history = history.filter(entry => retained.has(entry.line));
    if (!retained.has(activeLine)) {
      activeLine = lines[Math.min(Math.max(0, previousIndex), lines.length - 1)] || null;
    }
    renderRows();
  }

  function loadLyrics(text, name = 'lyrics') {
    lyricsRead += 1;
    fileStem = name;
    input.value = text;
    lines = [];
    history = [];
    activeLine = null;
    lineList.replaceChildren();
    syncLines();
    updateRows();
    updateOutput();
  }

  function readLyrics(file) {
    if (!file) return;
    const request = ++lyricsRead;
    const reader = new FileReader();
    reader.onload = () => {
      if (request !== lyricsRead) return;
      loadLyrics(String(reader.result || ''), file.name.replace(/\.[^.]+$/, '') || 'lyrics');
    };
    reader.onerror = () => {
      if (request === lyricsRead) setStatus(messages.lyricsFailed, 'error');
    };
    reader.readAsText(file);
  }

  function hasAudio() {
    return Boolean(audioUrl && !audio.error && audio.readyState >= 1 && Number.isFinite(audio.currentTime));
  }

  function updateClock() {
    if (!clock) return;
    const time = hasAudio() ? Math.max(0, Math.round(audio.currentTime * 100)) : 0;
    clock.textContent = formatTimestamp(time);
  }

  function updateAudioControls() {
    const enabled = hasAudio();
    if (playButton) {
      const label = audio.paused || audio.ended ? messages.play : messages.pause;
      playButton.disabled = !enabled;
      playButton.textContent = label;
    }
    if (backButton) backButton.disabled = !enabled;
    if (forwardButton) forwardButton.disabled = !enabled;
    updateClock();
  }

  function applyRate() {
    const value = Number(rate?.value);
    audio.playbackRate = [0.75, 1, 1.25].includes(value) ? value : 1;
  }

  function loadAudio(file) {
    if (!file) return;
    const previousUrl = audioUrl;
    audio.pause();
    audioUrl = URL.createObjectURL(file);
    audio.src = audioUrl;
    audio.load();
    if (previousUrl) URL.revokeObjectURL(previousUrl);
    if (audioName) audioName.textContent = file.name;
    updateAudioControls();
    updateOutput();
  }

  async function togglePlayback() {
    if (!hasAudio()) return;
    if (!audio.paused && !audio.ended) {
      audio.pause();
      return;
    }

    const source = audioUrl;
    try {
      await audio.play();
    } catch (error) {
      if (source === audioUrl && error.name !== 'AbortError' && !audio.error) {
        setStatus(messages.playbackFailed, 'error');
      }
    }
  }

  function seekBy(seconds) {
    if (!hasAudio()) return;
    const time = Math.max(0, audio.currentTime + seconds);
    audio.currentTime = Number.isFinite(audio.duration) ? Math.min(time, audio.duration) : time;
    updateClock();
  }

  function stamp() {
    syncLines();
    const ready = hasAudio();

    if (!lines.length) {
      updateOutput();
      if (!ready) tools.track('tool_error', { error_code: 'no_audio' });
      reportError('empty_input', ready ? messages.empty : `${messages.noAudio} ${messages.empty}`);
      return;
    }
    if (!ready) {
      reportError('no_audio', messages.noAudio);
      return;
    }
    if (!activeLine) {
      setStatus(`${messages.ready(timedCount, lines.length)} ${messages.selectLine}`, 'ok');
      return;
    }

    const index = lines.indexOf(activeLine);
    history.push({ line: activeLine, time: activeLine.time });
    activeLine.time = Math.max(0, Math.round(audio.currentTime * 100));
    selectLine(lines[index + 1] || null, true);
    updateOutput();

    if (!successReported && timedCount > 0) {
      successReported = true;
      tools.track('tool_success', { action: 'generate_lrc', line_count: timedCount });
    }
  }

  function undo() {
    const entry = history.pop();
    if (!entry) return;
    entry.line.time = entry.time;
    selectLine(entry.line, true);
    updateOutput();
  }

  function resetStamps() {
    for (const line of lines) line.time = null;
    history = [];
    selectLine(lines[0] || null);
    updateOutput();
  }

  function canExport() {
    syncLines();
    updateOutput();
    if (!lines.length) {
      reportError('empty_input', messages.empty);
      return false;
    }
    if (!timedCount) {
      reportError('no_timed_lines', messages.untimed);
      return false;
    }
    return true;
  }

  async function copyOutput() {
    if (!canExport()) return;
    const text = lastResult;
    const lineCount = timedCount;
    try {
      await navigator.clipboard.writeText(text);
      tools.track('tool_copy', { format: 'lrc', line_count: lineCount });
      tools.toast(messages.copied);
    } catch {
      reportError('clipboard', messages.copyFailed);
    }
  }

  function downloadOutput() {
    if (!canExport()) return;
    try {
      const name = tools.fileStem(metadata().title || fileStem);
      tools.downloadTextFile(`${name}.lrc`, lastResult);
    } catch {
      reportError('export_failed', messages.exportFailed);
      return;
    }
    tools.track('tool_export', { format: 'lrc', line_count: timedCount });
  }

  function openEditor() {
    if (!canExport()) return;
    const { title, artist, album } = metadata();
    const sent = tools.handoff.send({
      fromTool: 'lrc_generator',
      targetTool: 'lrc_editor',
      syncedLyrics: lastResult,
      title,
      artist,
      album
    });
    if (!sent) {
      reportError('storage', messages.handoffFailed);
      return;
    }
    window.location.assign(isZh ? '/zh/lrc-editor/' : '/lrc-editor/');
  }

  function bindExport(button, action) {
    if (!button) return;

    // A disabled button does not dispatch a user click. Its wrapper receives
    // pointer attempts while the button keeps its native disabled state.
    const control = document.createElement('span');
    control.className = 'lrcgen-export-control';
    button.before(control);
    control.append(button);
    control.addEventListener('click', event => {
      if (event.target === control && button.disabled) canExport();
    });
    button.addEventListener('click', event => {
      event.preventDefault();
      action();
    });
  }

  audioFile?.addEventListener('change', () => {
    loadAudio(audioFile.files?.[0]);
    audioFile.value = '';
  });

  audioDrop?.addEventListener('dragover', event => {
    event.preventDefault();
    audioDrop.classList.add('is-dragover');
  });

  audioDrop?.addEventListener('dragleave', event => {
    if (!audioDrop.contains(event.relatedTarget)) audioDrop.classList.remove('is-dragover');
  });

  audioDrop?.addEventListener('drop', event => {
    event.preventDefault();
    audioDrop.classList.remove('is-dragover');
    loadAudio(event.dataTransfer?.files?.[0]);
  });

  audio.onerror = () => {
    updateAudioControls();
    reportError('audio_load_failed', messages.audioFailed);
  };
  audio.addEventListener('loadedmetadata', () => {
    applyRate();
    updateAudioControls();
  });

  for (const eventName of ['play', 'pause', 'ended', 'emptied']) {
    audio.addEventListener(eventName, updateAudioControls);
  }
  for (const eventName of ['timeupdate', 'seeking', 'seeked']) {
    audio.addEventListener(eventName, updateClock);
  }

  playButton?.addEventListener('click', togglePlayback);
  backButton?.addEventListener('click', () => seekBy(-2));
  forwardButton?.addEventListener('click', () => seekBy(2));
  rate?.addEventListener('change', applyRate);

  window.addEventListener('pagehide', event => {
    if (!event.persisted && audioUrl) URL.revokeObjectURL(audioUrl);
  });

  lyricsFile?.addEventListener('change', () => {
    readLyrics(lyricsFile.files?.[0]);
    lyricsFile.value = '';
  });
  $('sample')?.addEventListener('click', () => loadLyrics(sample, 'midnight-lighthouse'));
  $('clear')?.addEventListener('click', () => loadLyrics(''));
  input.addEventListener('input', () => {
    lyricsRead += 1;
    syncLines();
    updateOutput();
  });
  $('load-lines')?.addEventListener('click', () => {
    syncLines();
    updateOutput();
    if (!lines.length) reportError('empty_input', messages.empty);
  });

  for (const field of [titleInput, artistInput, albumInput]) {
    field?.addEventListener('input', updateOutput);
  }

  stampButton?.addEventListener('click', stamp);
  undoButton?.addEventListener('click', undo);
  resetButton?.addEventListener('click', resetStamps);

  document.addEventListener('keydown', event => {
    if (event.defaultPrevented || event.isComposing || event.altKey || event.ctrlKey || event.metaKey) return;
    const focused = document.activeElement;
    if (
      focused?.matches('input, textarea, select, button, audio, a, summary') ||
      focused?.isContentEditable ||
      focused?.closest?.('.nm-feedback-dialog, [role="dialog"]')
    ) return;

    const action = event.key === 'Backspace' ? undo
      : event.key === ' ' || event.key === 'Enter' ? stamp : null;
    if (!action) return;
    event.preventDefault();
    if (!event.repeat) action();
  });

  bindExport(copyButton, copyOutput);
  bindExport(downloadButton, downloadOutput);
  bindExport(editorButton, openEditor);
  renderRows();
  syncLines();
  updateOutput();
  updateAudioControls();
})();
