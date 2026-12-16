(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);

  const dropzone = $('l2l-dropzone');
  const fileInput = $('l2l-file');
  const input = $('l2l-input');
  const output = $('l2l-output');
  const stats = $('l2l-stats');
  const startInput = $('l2l-start');
  const intervalInput = $('l2l-interval');
  const blankMode = $('l2l-blank-mode');
  const titleInput = $('l2l-title');
  const artistInput = $('l2l-artist');
  const albumInput = $('l2l-album');
  const copyButton = $('l2l-copy');
  const downloadButton = $('l2l-download');
  const handoffButton = $('l2l-to-editor');

  if (!input || !output || !stats || !startInput || !intervalInput) return;

  const sample = isZh
    ? [
        '海风把城市的灯光吹向远方',
        '旧码头留下安静的回声',
        '',
        '每一次呼吸都跟着潮汐发亮',
        '我们在午夜寻找自己的方向',
        '让未完成的旋律穿过窗',
        '把明天写在温柔的纸上'
      ].join('\n')
    : [
        'The sea carries city lights away',
        'Old piers keep every quiet echo',
        '',
        'Every breath is turning with the tide',
        'We find our way beneath the midnight glow',
        'Let unfinished melodies cross the room',
        'Write tomorrow on a softer page'
      ].join('\n');

  const messages = isZh
    ? {
        empty: '请输入或导入纯文本歌词。',
        invalidStart: '起始时间必须是大于或等于 0 的数字。',
        invalidInterval: '每行间隔必须大于 0 且不超过 600 秒。',
        ready: count => `已生成 ${count} 行估算 LRC 草稿。此结果基于固定间隔估算，并非真实音频同步。`,
        ignored: '已忽略原有时间戳，并按草稿间隔重新估算。',
        copied: '已复制 LRC 内容。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。',
        handedOff: '已发送到 LRC Editor。'
      }
    : {
        empty: 'Enter or import plain-text lyrics.',
        invalidStart: 'The start time must be a number greater than or equal to 0.',
        invalidInterval: 'The interval must be greater than 0 and no more than 600 seconds.',
        ready: count => `Generated an estimated LRC draft with ${count} lines. This uses fixed intervals and is not real audio synchronization.`,
        ignored: 'Existing timestamps were ignored and replaced with estimated intervals.',
        copied: 'LRC copied.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.',
        handedOff: 'Sent to LRC Editor.'
      };

  const timestampPattern = /\[\d{1,3}:[0-5]\d(?:[.:]\d{1,3})?\]/g;
  let fileStem = 'lyrics';
  let lastResult = '';
  let lastLineCount = 0;
  let successReported = false;
  let ignoredTimestampNotice = false;

  function setStatus(text, state = 'idle') {
    stats.dataset.state = state;
    if (typeof tools.setStatus === 'function') tools.setStatus(stats, text);
    else stats.textContent = text;
  }

  function setButtons(enabled) {
    copyButton && (copyButton.disabled = !enabled);
    downloadButton && (downloadButton.disabled = !enabled);
    handoffButton && (handoffButton.disabled = !enabled);
  }

  function metadataLine(tag, value) {
    return value.trim() ? `[${tag}:${value.trim()}]` : '';
  }

  function fractionToCentiseconds(value) {
    if (!value) return '00';
    return value.length === 1 ? `${value}0` : value.slice(0, 2);
  }

  function formatTime(seconds) {
    const value = Math.max(0, seconds);
    const minutes = Math.floor(value / 60);
    const remaining = value - minutes * 60;
    const wholeSeconds = Math.floor(remaining);
    const centiseconds = Math.round((remaining - wholeSeconds) * 100);

    if (centiseconds === 100) {
      return `${String(minutes + Math.floor((wholeSeconds + 1) / 60)).padStart(2, '0')}:${String((wholeSeconds + 1) % 60).padStart(2, '0')}.00`;
    }

    return `${String(minutes).padStart(2, '0')}:${String(wholeSeconds).padStart(2, '0')}.${String(centiseconds).padStart(2, '0')}`;
  }

  function parseValues() {
    const start = Number(startInput.value);
    const interval = Number(intervalInput.value);

    if (!Number.isFinite(start) || start < 0) {
      return { error: messages.invalidStart, errorCode: 'invalid_interval' };
    }

    if (!Number.isFinite(interval) || interval <= 0 || interval > 600) {
      return { error: messages.invalidInterval, errorCode: 'invalid_interval' };
    }

    return { start, interval };
  }

  function convert({ userAction = false } = {}) {
    const source = input.value;
    const values = parseValues();

    output.value = '';
    lastResult = '';
    lastLineCount = 0;
    setButtons(false);

    if (!source.trim()) {
      setStatus(messages.empty, 'error');
      if (userAction) tools.track('tool_error', { error_code: 'empty_input' });
      return;
    }

    if (values.error) {
      setStatus(values.error, 'error');
      if (userAction) tools.track('tool_error', { error_code: values.errorCode });
      return;
    }

    const rows = source.replace(/\r\n?/g, '\n').split('\n');
    const hasTimestamps = rows.some(row => timestampPattern.test(row));
    timestampPattern.lastIndex = 0;
    ignoredTimestampNotice = hasTimestamps;

    const lyrics = [];
    let lineIndex = 0;

    for (const row of rows) {
      const text = row.replace(timestampPattern, '').trim();
      timestampPattern.lastIndex = 0;

      if (!text) {
        if (blankMode?.value === 'pause') lineIndex += 1;
        continue;
      }

      lyrics.push(`[${formatTime(values.start + lineIndex * values.interval)}]${text}`);
      lineIndex += 1;
    }

    if (!lyrics.length) {
      setStatus(messages.empty, 'error');
      if (userAction) tools.track('tool_error', { error_code: 'empty_input' });
      return;
    }

    const metadata = [
      metadataLine('ti', titleInput?.value || ''),
      metadataLine('ar', artistInput?.value || ''),
      metadataLine('al', albumInput?.value || '')
    ].filter(Boolean);

    lastResult = [...metadata, ...lyrics].join('\n') + '\n';
    lastLineCount = lyrics.length;
    output.value = lastResult;
    setButtons(true);

    const statusText = `${messages.ready(lastLineCount)}${ignoredTimestampNotice ? ` ${messages.ignored}` : ''}`;
    setStatus(statusText, 'ok');

    if (userAction && !successReported) {
      tools.track('tool_success', {
        action: 'estimate_lrc',
        line_count: lastLineCount
      });
      successReported = true;
    }
  }

  async function copyOutput() {
    if (!lastResult) return;

    try {
      await navigator.clipboard.writeText(lastResult);
      tools.track('tool_copy', { format: 'lrc', line_count: lastLineCount });
      tools.toast(messages.copied);
    } catch {
      tools.track('tool_error', { error_code: 'clipboard' });
      setStatus(isZh ? '复制失败，请手动复制输出内容。' : 'Copy failed. Select the output and copy it manually.', 'error');
    }
  }

  function downloadOutput() {
    if (!lastResult) return;

    tools.downloadTextFile(`${tools.fileStem(fileStem)}.lrc`, lastResult);
    tools.track('tool_export', { format: 'lrc', line_count: lastLineCount });
  }

  function handoffToEditor() {
    if (!lastResult) return;

    const sent = tools.handoff?.send({
      fromTool: 'lyrics_to_lrc',
      targetTool: 'lrc_editor',
      syncedLyrics: lastResult,
      title: titleInput?.value || '',
      artist: artistInput?.value || '',
      album: albumInput?.value || ''
    });

    if (sent) {
      tools.track('tool_handoff', {
        target_tool: 'lrc_editor',
        line_count: lastLineCount
      });
      tools.toast(messages.handedOff);
      window.location.href = isZh ? '/zh/lrc-editor/' : '/lrc-editor/';
    }
  }

  function loadText(text, name, userAction = true) {
    input.value = String(text || '');
    if (name) fileStem = name.replace(/\.[^.]+$/, '') || 'lyrics';
    successReported = false;
    convert({ userAction });
  }

  function readFile(file) {
    if (!file) return;

    const reader = new FileReader();
    reader.onload = event => {
      loadText(String(event.target.result || ''), file.name, true);
      setStatus(`${messages.loaded(file.name)} ${stats.textContent}`, stats.dataset.state);
    };
    reader.onerror = () => setStatus(messages.failed, 'error');
    reader.readAsText(file);
  }

  input.addEventListener('input', () => {
    successReported = false;
    window.clearTimeout(input._l2lTimer);
    input._l2lTimer = window.setTimeout(() => convert({ userAction: true }), 250);
  });

  [startInput, intervalInput, blankMode, titleInput, artistInput, albumInput]
    .filter(Boolean)
    .forEach(node => node.addEventListener('input', () => {
      successReported = false;
      convert({ userAction: true });
    }));

  $('l2l-sample')?.addEventListener('click', () => {
    fileStem = 'midnight-lighthouse';
    successReported = false;
    loadText(sample, fileStem, true);
  });

  $('l2l-clear')?.addEventListener('click', () => {
    input.value = '';
    output.value = '';
    successReported = false;
    convert({ userAction: true });
  });

  copyButton?.addEventListener('click', copyOutput);
  downloadButton?.addEventListener('click', downloadOutput);
  handoffButton?.addEventListener('click', handoffToEditor);

  fileInput?.addEventListener('change', () => {
    readFile(fileInput.files?.[0]);
    fileInput.value = '';
  });

  dropzone?.addEventListener('dragover', event => {
    event.preventDefault();
    dropzone.classList.add('is-dragover');
  });

  dropzone?.addEventListener('dragleave', () => {
    dropzone.classList.remove('is-dragover');
  });

  dropzone?.addEventListener('drop', event => {
    event.preventDefault();
    dropzone.classList.remove('is-dragover');
    readFile(event.dataTransfer?.files?.[0]);
  });

  input.value = '';
  convert({ userAction: false });
})();
