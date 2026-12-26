(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);

  const audioDropzone = $('lrc-audio-dropzone');
  const audioFile = $('lrc-audio-file');
  const audioName = $('lrc-audio-name');
  const audio = $('lrc-player-audio');

  const fileDropzone = $('lrc-file-dropzone');
  const textFile = $('lrc-text-file');
  const sampleButton = $('lrc-player-sample');
  const clearButton = $('lrc-player-clear');
  const input = $('lrc-player-input');

  const offsetReset = $('lrc-offset-reset');
  const offsetValue = $('lrc-offset-value');

  const autoscroll = $('lrc-autoscroll');
  const status = $('lrc-player-status');
  const error = $('lrc-player-error');
  const mismatch = $('lrc-player-mismatch');

  const stage = $('lrc-stage');
  const stageEmpty = $('lrc-stage-empty');

  const exportButton = $('lrc-player-export');
  const copyButton = $('lrc-player-copy');
  const editorButton = $('lrc-player-open-editor');

  if (!audio || !input || !stage || !status) return;

  const messages = isZh
    ? {
        empty: '请输入或导入 LRC 歌词。',
        sampleLoaded: '已载入原创示例歌词。',
        audioLoaded: name => `已加载音频：${name}`,
        audioFailed: '无法加载此音频，请尝试其他文件。',
        lyricsLoaded: count => `已加载 ${count} 行歌词。`,
        invalid: '未找到有效的 LRC 时间戳，请检查格式，例如 [00:12.34]歌词。',
        noAudio: '请先加载音频。',
        copied: '已复制当前 LRC。',
        copyFailed: '复制失败，请检查浏览器剪贴板权限。',
        exported: '已导出 LRC 文件。',
        exportFailed: '无法导出 LRC 文件。',
        mismatch: '歌词时长超出音频时长，可能是版本不匹配。你可以使用偏移按钮或前往 LRC Editor 校准。',
        offset: value => `${value > 0 ? '+' : ''}${value} ms`,
        handoff: '已将歌词传送到 LRC Editor。',
        handoffFailed: '无法将歌词传送到 LRC Editor。',
        handoffSource: '已从其他工具载入同步歌词。',
        audioDuration: seconds => `${seconds}`,
        clear: '已清空 LRC。'
      }
    : {
        empty: 'Enter or import an LRC file.',
        sampleLoaded: 'Original sample lyrics loaded.',
        audioLoaded: name => `Audio loaded: ${name}`,
        audioFailed: 'Unable to load this audio file. Try another file.',
        lyricsLoaded: count => `Loaded ${count} lyric lines.`,
        invalid: 'No valid LRC timestamps were found. Use a format such as [00:12.34]Lyric.',
        noAudio: 'Load an audio file first.',
        copied: 'Current LRC copied.',
        copyFailed: 'Copy failed. Check your browser clipboard permission.',
        exported: 'LRC file exported.',
        exportFailed: 'Unable to export the LRC file.',
        mismatch: 'The lyrics run longer than the audio and may be from a different version. Use the offset controls or open LRC Editor to calibrate.',
        offset: value => `${value > 0 ? '+' : ''}${value} ms`,
        handoff: 'Lyrics sent to LRC Editor.',
        handoffFailed: 'Unable to send lyrics to LRC Editor.',
        handoffSource: 'Synced lyrics loaded from another tool.',
        audioDuration: seconds => `${seconds}`,
        clear: 'LRC cleared.'
      };

  const sample = isZh
    ? [
        '[ti:码头灯火]',
        '[ar:NotchMuse 原创示例]',
        '[al:海港夜风]',
        '[00:02.00]海港夜风吹亮远行的船',
        '[00:06.00]码头灯火守着未眠的岸',
        '[00:10.00]潮声把星光写进夜色',
        '[00:14.00]我们沿着微光找到明天'
      ].join('\n')
    : [
        '[ti:Harbor Lights]',
        '[ar:NotchMuse Original Sample]',
        '[al:Night Wind by the Sea]',
        '[00:02.00]Harbor winds are lighting ships afar',
        '[00:06.00]Pier lights keep watch beside the sleeping shore',
        '[00:10.00]Tides write every star into the night',
        '[00:14.00]We follow gentle light toward tomorrow'
      ].join('\n');

  const timestampPattern = /\[(\d{1,3}):(\d{2})(?:[.:](\d{1,3}))?\]/g;
  const metadataPattern = /^\s*\[([a-z]+):([^\]]*)\]\s*$/i;

  let audioUrl = '';
  let audioFileName = '';
  let audioVersion = 0;
  let lyricsVersion = 0;
  let successSignature = '';
  let offsetMs = 0;
  let lines = [];
  let metadata = {
    title: '',
    artist: '',
    album: '',
    offset: ''
  };

  function pad(value, length = 2) {
    return String(value).padStart(length, '0');
  }

  function setStatus(text, state = 'idle') {
    status.dataset.state = state;
    if (typeof tools.setStatus === 'function') tools.setStatus(status, text);
    else status.textContent = text;
  }

  function showError(text, code) {
    if (error) {
      error.hidden = false;
      if (typeof tools.setStatus === 'function') tools.setStatus(error, text);
      else error.textContent = text;
    }
    setStatus(text, 'error');
    if (code) tools.track('tool_error', { error_code: code });
  }

  function clearError() {
    if (!error) return;
    error.hidden = true;
    error.replaceChildren();
  }

  function parseLrc(text) {
    const parsed = [];
    const nextMetadata = {
      title: '',
      artist: '',
      album: '',
      offset: ''
    };

    for (const row of String(text || '').replace(/\r\n?/g, '\n').split('\n')) {
      const metadataMatch = row.match(metadataPattern);
      if (metadataMatch) {
        const tagMap = { ti: 'title', ar: 'artist', al: 'album', offset: 'offset' };
        const mapped = tagMap[metadataMatch[1].toLowerCase()];
        if (mapped) nextMetadata[mapped] = metadataMatch[2].trim();
        continue;
      }

      const lyric = row.replace(timestampPattern, '').trim();
      if (!lyric) continue;

      timestampPattern.lastIndex = 0;
      for (const match of row.matchAll(timestampPattern)) {
        const minutes = Number(match[1]);
        const seconds = Number(match[2]);
        const fraction = (match[3] || '').padEnd(3, '0').slice(0, 3);
        const timeMs = (minutes * 60 + seconds) * 1000 + Number(fraction);

        if (minutes >= 0 && seconds < 60 && Number.isFinite(timeMs)) {
          parsed.push({ timeMs, text: lyric });
        }
      }
    }

    parsed.sort((a, b) => a.timeMs - b.timeMs);
    return { lines: parsed, metadata: nextMetadata };
  }

  function formatLineTime(timeMs) {
    const safeMs = Math.max(0, Math.round(timeMs));
    const minutes = Math.floor(safeMs / 60000);
    const seconds = Math.floor(safeMs / 1000) % 60;
    const centiseconds = Math.floor(safeMs / 10) % 100;
    return `[${pad(minutes)}:${pad(seconds)}.${pad(centiseconds)}]`;
  }

  function formatStageTime(timeMs) {
    const safeMs = Math.max(0, Math.round(timeMs));
    const minutes = Math.floor(safeMs / 60000);
    const seconds = Math.floor(safeMs / 1000) % 60;
    const centiseconds = Math.floor(safeMs / 10) % 100;
    return `${pad(minutes)}:${pad(seconds)}.${pad(centiseconds)}`;
  }

  function appliedTime(line) {
    return Math.max(0, line.timeMs + offsetMs);
  }

  function currentLrc() {
    const output = [];
    if (metadata.title) output.push(`[ti:${metadata.title}]`);
    if (metadata.artist) output.push(`[ar:${metadata.artist}]`);
    if (metadata.album) output.push(`[al:${metadata.album}]`);

    for (const line of lines) {
      output.push(`${formatLineTime(appliedTime(line))}${line.text}`);
    }

    return output.length ? `${output.join('\n')}\n` : '';
  }

  function setButtonsEnabled(enabled) {
    if (exportButton) exportButton.disabled = !enabled;
    if (copyButton) copyButton.disabled = !enabled;
  }

  function renderStage() {
    const fragment = document.createDocumentFragment();

    for (const [index, line] of lines.entries()) {
      const button = document.createElement('button');
      button.type = 'button';
      button.className = 'lrc-stage-line';
      button.dataset.index = String(index);
      button.dataset.timeMs = String(appliedTime(line));
      button.setAttribute('role', 'listitem');

      const time = document.createElement('span');
      time.className = 'lrc-stage-time';
      time.textContent = formatStageTime(appliedTime(line));

      const text = document.createElement('span');
      text.className = 'lrc-stage-text';
      text.textContent = line.text;

      button.append(time, text);
      fragment.append(button);
    }

    stage.replaceChildren(fragment);
    if (stageEmpty) stageEmpty.hidden = lines.length > 0;
    setButtonsEnabled(lines.length > 0);
  }

  function detectMismatch() {
    if (!mismatch) return;

    const hasDuration = Number.isFinite(audio.duration) && audio.duration > 0;
    const lastLine = lines.at(-1);
    const isMismatch = Boolean(hasDuration && lastLine && appliedTime(lastLine) > (audio.duration + 5) * 1000);

    mismatch.hidden = !isMismatch;
    if (isMismatch) mismatch.textContent = messages.mismatch;
  }

  function updateOffsetLabel() {
    if (offsetValue) offsetValue.textContent = messages.offset(offsetMs);
  }

  function updateAudioName() {
    if (!audioName) return;

    if (!audioFileName) {
      audioName.textContent = '';
      return;
    }

    const duration = Number.isFinite(audio.duration) && audio.duration > 0
      ? ` · ${tools.formatDuration(audio.duration)}`
      : '';

    audioName.textContent = `${audioFileName}${duration}`;
  }

  function renderPlayback(timeMs = audio.currentTime * 1000) {
    if (!lines.length) return;

    const currentTime = Math.max(0, Math.round(Number(timeMs) || 0));
    let activeIndex = -1;

    for (let index = 0; index < lines.length; index += 1) {
      if (appliedTime(lines[index]) <= currentTime) activeIndex = index;
      else break;
    }

    for (const [index, line] of lines.entries()) {
      const button = stage.children[index];
      if (!button) continue;

      const isActive = index === activeIndex;
      const isPast = activeIndex >= 0 && index < activeIndex;

      button.classList.toggle('is-active', isActive);
      button.classList.toggle('is-past', isPast);

      if (isActive) button.setAttribute('aria-current', 'true');
      else button.removeAttribute('aria-current');
    }

    if (autoscroll?.checked && activeIndex >= 0 && renderPlayback.lastActiveIndex !== activeIndex) {
      const activeButton = stage.children[activeIndex];
      if (activeButton) {
        const targetTop = activeButton.offsetTop - (stage.clientHeight - activeButton.offsetHeight) / 2;
        stage.scrollTo({
          top: Math.max(0, targetTop),
          behavior: 'smooth'
        });
      }
    }

    renderPlayback.lastActiveIndex = activeIndex;
  }

  function updateLyrics(text, message = '') {
    const parsed = parseLrc(text);
    lines = parsed.lines;
    metadata = parsed.metadata;
    lyricsVersion += 1;
    successSignature = '';
    renderStage();
    detectMismatch();

    if (!String(text || '').trim()) {
      clearError();
      setStatus(message || messages.empty);
      return;
    }

    if (!lines.length) {
      showError(messages.invalid, 'invalid_lrc');
      return;
    }

    clearError();
    setStatus(message || messages.lyricsLoaded(lines.length), 'ok');
    renderPlayback();
  }

  function loadTextFile(file) {
    if (!file) return;

    const reader = new FileReader();
    reader.onload = () => {
      const content = String(reader.result || '');
      input.value = content;
      updateLyrics(content);
    };
    reader.onerror = () => {
      showError(isZh ? '歌词文件读取失败。' : 'Unable to read the lyrics file.', 'invalid_lrc');
    };
    reader.readAsText(file);
  }

  function loadAudio(file) {
    if (!file) return;

    const previousUrl = audioUrl;
    audio.pause();
    audioUrl = URL.createObjectURL(file);
    audioFileName = file.name;
    audioVersion += 1;
    successSignature = '';
    audio.src = audioUrl;
    audio.load();

    if (previousUrl) URL.revokeObjectURL(previousUrl);

    updateAudioName();
    clearError();
    setStatus(messages.audioLoaded(file.name));
  }

  function hasAudio() {
    return Boolean(audioUrl && !audio.error && audio.readyState >= 1);
  }

  function reportPlaybackSuccess() {
    if (!hasAudio() || !lines.length) return;

    const signature = `${audioVersion}:${lyricsVersion}`;
    if (successSignature === signature) return;

    successSignature = signature;
    tools.track('tool_success', {
      action: 'play_lrc',
      line_count: lines.length
    });
  }

  function setOffset(value) {
    offsetMs = Number.isFinite(value) ? value : 0;
    updateOffsetLabel();
    renderStage();
    detectMismatch();
    renderPlayback();
  }

  function handleStageClick(event) {
    const button = event.target.closest('.lrc-stage-line');
    if (!button || !stage.contains(button)) return;

    const index = Number(button.dataset.index);
    const line = lines[index];
    if (!line) return;

    if (!hasAudio()) {
      showError(messages.noAudio, 'no_audio');
      return;
    }

    clearError();
    const target = appliedTime(line) / 1000;
    audio.currentTime = Number.isFinite(audio.duration)
      ? Math.min(target, audio.duration)
      : target;

    renderPlayback(audio.currentTime * 1000);
    reportPlaybackSuccess();
  }

  async function copyLrc() {
    if (!lines.length) {
      showError(messages.empty, 'empty_input');
      return;
    }

    try {
      await navigator.clipboard.writeText(currentLrc());
      tools.track('tool_copy', { format: 'lrc', line_count: lines.length });
      tools.toast(messages.copied);
      setStatus(messages.copied, 'ok');
    } catch {
      showError(messages.copyFailed, 'clipboard');
    }
  }

  function exportLrc() {
    if (!lines.length) {
      showError(messages.empty, 'empty_input');
      return;
    }

    try {
      const name = tools.fileStem(metadata.title || audioFileName?.replace(/\.[^.]+$/, '') || 'lyrics');
      tools.downloadTextFile(`${name}.lrc`, currentLrc());
      tools.track('tool_export', { format: 'lrc', line_count: lines.length });
      tools.toast(messages.exported);
      setStatus(messages.exported, 'ok');
    } catch {
      showError(messages.exportFailed, 'export_failed');
    }
  }

  function sendToEditor(event) {
    if (!lines.length) {
      event.preventDefault();
      showError(messages.empty, 'empty_input');
      return;
    }

    const sent = tools.handoff.send({
      fromTool: 'lrc_player',
      targetTool: 'lrc_editor',
      syncedLyrics: currentLrc(),
      title: metadata.title,
      artist: metadata.artist,
      album: metadata.album
    });

    if (!sent) {
      event.preventDefault();
      showError(messages.handoffFailed, 'storage');
      return;
    }

    tools.toast(messages.handoff);
  }

  function togglePlayback() {
    if (!hasAudio()) {
      showError(messages.noAudio, 'no_audio');
      return;
    }

    if (audio.paused || audio.ended) {
      audio.play().catch(() => {
        if (!audio.error) showError(messages.audioFailed, 'audio_load_failed');
      });
    } else {
      audio.pause();
    }
  }

  function bindDropzone(dropzone, callback) {
    if (!dropzone) return;

    dropzone.addEventListener('dragover', event => {
      event.preventDefault();
      dropzone.classList.add('is-dragover');
    });

    dropzone.addEventListener('dragleave', event => {
      if (!dropzone.contains(event.relatedTarget)) dropzone.classList.remove('is-dragover');
    });

    dropzone.addEventListener('drop', event => {
      event.preventDefault();
      dropzone.classList.remove('is-dragover');
      callback(event.dataTransfer?.files?.[0]);
    });
  }

  audioFile?.addEventListener('change', () => {
    loadAudio(audioFile.files?.[0]);
    audioFile.value = '';
  });

  textFile?.addEventListener('change', () => {
    loadTextFile(textFile.files?.[0]);
    textFile.value = '';
  });

  bindDropzone(audioDropzone, loadAudio);
  bindDropzone(fileDropzone, loadTextFile);

  input.addEventListener('input', () => {
    updateLyrics(input.value);
  });

  sampleButton?.addEventListener('click', () => {
    input.value = sample;
    updateLyrics(sample, messages.sampleLoaded);
  });

  clearButton?.addEventListener('click', () => {
    input.value = '';
    updateLyrics('', messages.clear);
  });

  const offsetButtons = new Map();
  for (const step of [200, 1000, 5000, 10000]) {
    offsetButtons.set($(`lrc-offset-minus-${step}`), -step);
    offsetButtons.set($(`lrc-offset-plus-${step}`), step);
  }
  document.querySelectorAll('[data-offset-delta]').forEach(button => {
    const delta = Number(button.dataset.offsetDelta);
    if (button.dataset.offsetDelta.trim() && Number.isSafeInteger(delta)) offsetButtons.set(button, delta);
  });
  offsetButtons.forEach((delta, button) => {
    button?.addEventListener('click', () => setOffset(offsetMs + delta));
  });
  for (const [direction, sign] of [['minus', -1], ['plus', 1]]) {
    $(`lrc-offset-custom-${direction}`)?.addEventListener('click', () => {
      const step = Math.round(Number($('lrc-offset-custom-sec')?.value) * 1000);
      if (Number.isSafeInteger(step) && step > 0) setOffset(offsetMs + sign * step);
    });
  }
  $('lrc-offset-sync-now')?.addEventListener('click', () => {
    const seconds = audio.currentTime;
    if (!lines.length || !hasAudio() || !Number.isFinite(seconds) || seconds < 0) {
      const message = isZh ? '请先加载音频和带时间戳的歌词。' : 'Please load audio and timed lyrics first.';
      if (window.NotchMuseTools?.showToast) window.NotchMuseTools?.showToast(message);
      else tools.toast?.(message);
      return;
    }
    setOffset(Math.round(seconds * 1000 - lines[0].timeMs));
    const message = (isZh ? '首句已对齐当前播放时间，偏移 ' : 'First line synced to playback. Offset ') + messages.offset(offsetMs);
    if (window.NotchMuseTools?.showToast) window.NotchMuseTools?.showToast(message);
    else tools.toast?.(message);
  });
  offsetReset?.addEventListener('click', () => setOffset(0));

  stage.addEventListener('click', handleStageClick);
  copyButton?.addEventListener('click', copyLrc);
  exportButton?.addEventListener('click', exportLrc);
  editorButton?.addEventListener('click', sendToEditor);

  audio.addEventListener('loadedmetadata', () => {
    updateAudioName();
    detectMismatch();
    setStatus(messages.audioLoaded(audioFileName || 'audio'), 'ok');
  });

  audio.addEventListener('error', () => {
    showError(messages.audioFailed, 'audio_load_failed');
  });

  for (const eventName of ['timeupdate', 'seeked', 'play', 'pause']) {
    audio.addEventListener(eventName, () => {
      renderPlayback();
    });
  }

  audio.addEventListener('play', reportPlaybackSuccess);

  document.addEventListener('keydown', event => {
    if (event.defaultPrevented || event.isComposing || event.altKey || event.ctrlKey || event.metaKey) return;
    if (event.key !== ' ') return;

    const focused = document.activeElement;
    if (
      focused?.matches('input, textarea, select, button, audio, a, summary, [contenteditable]') ||
      focused?.closest?.('.nm-feedback-dialog')
    ) return;

    if (!hasAudio()) return;

    event.preventDefault();
    togglePlayback();
  });

  window.addEventListener('pagehide', event => {
    if (!event.persisted && audioUrl) URL.revokeObjectURL(audioUrl);
  });

  updateOffsetLabel();
  renderStage();
  setStatus(messages.empty);

  const transfer = tools.handoff.consume('lrc_player');
  if (transfer?.syncedLyrics) {
    input.value = transfer.syncedLyrics;
    updateLyrics(transfer.syncedLyrics);
    tools.toast(messages.handoffSource);
  }
})();
