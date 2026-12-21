(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);
  const input = $('vtt-input');
  const output = $('vtt-output');
  const status = $('vtt-status');
  const copyButton = $('vtt-copy');
  const downloadButton = $('vtt-download');
  const durationInput = $('vtt-last-duration');
  const minimumInput = $('vtt-min-duration');
  const dropzone = $('vtt-dropzone');
  const fileInput = $('vtt-file');

  if (!input || !output || !status) return;

  const sample = isZh
    ? [
        '[ti:夜航灯塔]',
        '[ar:NotchMuse 原创示例]',
        '[al:本地歌词工具]',
        '[00:00.50]海风把城市的灯光吹向远方',
        '[00:04.20]旧码头留下安静的回声',
        '[00:08.10][00:24.00]每一次呼吸都跟着潮汐发亮',
        '[00:12.40]我们在午夜寻找自己的方向',
        '[00:16.80]让未完成的旋律穿过窗',
        '[00:21.00]把明天写在温柔的纸上'
      ].join('\n')
    : [
        '[ti:Midnight Lighthouse]',
        '[ar:NotchMuse Original Sample]',
        '[al:Local Lyrics Tool]',
        '[00:00.50]The sea carries city lights away',
        '[00:04.20]Old piers keep every quiet echo',
        '[00:08.10][00:24.00]Every breath is turning with the tide',
        '[00:12.40]We find our way beneath the midnight glow',
        '[00:16.80]Let unfinished melodies cross the room',
        '[00:21.00]Write tomorrow on a softer page'
      ].join('\n');

  const messages = isZh
    ? {
        empty: '请输入或导入 LRC 歌词。',
        invalid: '未检测到有效的 LRC 时间戳（格式如 [00:12.34]）。',
        ready: (count, duration, metadata) =>
          `已转换 ${count} 条字幕，总时长 ${duration}${metadata ? `，跳过 ${metadata} 个元数据标签` : ''}。`,
        copied: 'WebVTT 内容已复制。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。',
        copyFailed: '复制失败，请手动复制输出内容。'
      }
    : {
        empty: 'Enter or import LRC lyrics.',
        invalid: 'No valid LRC timestamps found (expected [mm:ss.xx]).',
        ready: (count, duration, metadata) =>
          `Converted ${count} subtitles, total duration ${duration}${metadata ? `, skipped ${metadata} metadata tags` : ''}.`,
        copied: 'WebVTT copied to clipboard.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.',
        copyFailed: 'Copy failed. Select the output and copy it manually.'
      };

  let fileStem = 'lyrics';
  let lastResult = '';
  let lastEntries = [];
  let errorReported = false;
  let successReported = false;

  const timestampPattern = /\[(\d{1,3}):(\d{2})(?:[.:](\d{1,3}))?\]/g;
  const wordTimestampPattern = /<\d{1,3}:\d{2}(?:[.:]\d{1,3})?>/g;
  const metadataPattern = /^\s*\[(ti|ar|al|by|offset|re|ve|length):[^\]]*\]/i;

  function fractionToMs(value) {
    if (!value) return 0;
    if (value.length === 1) return Number(value) * 100;
    if (value.length === 2) return Number(value) * 10;
    return Number(value.slice(0, 3));
  }

  function parseLrc(text) {
    const entries = [];
    let metadataCount = 0;

    for (const row of String(text || '').replace(/\r\n?/g, '\n').split('\n')) {
      const metadataMatches = row.match(/\[(ti|ar|al|by|offset|re|ve|length):[^\]]*\]/gi);
      if (metadataMatches) metadataCount += metadataMatches.length;

      timestampPattern.lastIndex = 0;
      const tags = [...row.matchAll(timestampPattern)];
      if (!tags.length) continue;

      const lyric = row
        .replace(timestampPattern, '')
        .replace(wordTimestampPattern, '')
        .trim();

      if (!lyric || metadataPattern.test(row)) continue;

      for (const tag of tags) {
        const timeMs =
          (Number(tag[1]) * 60 + Number(tag[2])) * 1000 + fractionToMs(tag[3]);

        entries.push({ timeMs, text: lyric });
      }
    }

    entries.sort((a, b) => a.timeMs - b.timeMs);
    return { entries, metadataCount };
  }

  function pad(value, length = 2) {
    return String(value).padStart(length, '0');
  }

  function formatVttTime(ms) {
    const value = Math.max(0, Math.round(ms));
    const hours = Math.floor(value / 3600000);
    const minutes = Math.floor((value % 3600000) / 60000);
    const seconds = Math.floor((value % 60000) / 1000);
    const milliseconds = value % 1000;

    return `${pad(hours)}:${pad(minutes)}:${pad(seconds)}.${pad(milliseconds, 3)}`;
  }

  function formatDuration(ms) {
    const seconds = Math.max(0, Math.ceil(ms / 1000));
    return `${Math.floor(seconds / 60)}:${pad(seconds % 60)}`;
  }

  function setStatus(text) {
    if (typeof tools.setStatus === 'function') tools.setStatus(status, text);
    else status.textContent = text;
  }

  function setButtons(enabled) {
    if (copyButton) copyButton.disabled = !enabled;
    if (downloadButton) downloadButton.disabled = !enabled;
  }

  function convert({ userAction = false } = {}) {
    const source = input.value;
    const { entries, metadataCount } = parseLrc(source);

    output.value = '';
    lastResult = '';
    lastEntries = [];

    if (!source.trim()) {
      setButtons(false);
      setStatus(messages.empty);
      return;
    }

    if (!entries.length) {
      setButtons(false);
      setStatus(messages.invalid);

      if (!errorReported) {
        tools.track('tool_error', { error_code: 'invalid_lrc' });
        errorReported = true;
      }

      return;
    }

    const minimumMs = Math.max(0, Number(minimumInput?.value || 0.5) * 1000);
    const lastDurationMs = Math.max(0, Number(durationInput?.value || 4) * 1000);

    const blocks = entries.map((entry, index) => {
      const next = entries[index + 1]?.timeMs;
      const end = next === undefined
        ? entry.timeMs + lastDurationMs
        : Math.max(entry.timeMs + minimumMs, next);

      return [
        `${formatVttTime(entry.timeMs)} --> ${formatVttTime(end)}`,
        entry.text
      ].join('\n');
    });

    lastResult = `WEBVTT\n\n${blocks.join('\n\n')}\n`;
    lastEntries = entries;
    output.value = lastResult;
    setButtons(true);

    const totalMs = entries.at(-1).timeMs + lastDurationMs;
    setStatus(messages.ready(entries.length, formatDuration(totalMs), metadataCount));

    if (userAction && !successReported) {
      tools.track('tool_success', {
        action: 'convert_lrc_to_vtt',
        line_count: entries.length
      });
      window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      successReported = true;
    }
  }

  async function copyOutput() {
    if (!lastResult) return;

    try {
      await navigator.clipboard.writeText(lastResult);
      tools.track('tool_copy', {
        format: 'vtt',
        line_count: lastEntries.length
      });
      tools.toast(messages.copied);
    } catch {
      tools.track('tool_error', {
        action: 'convert_lrc_to_vtt',
        error_code: 'clipboard'
      });
      setStatus(messages.copyFailed);
    }
  }

  function downloadOutput() {
    if (!lastResult) return;

    const blob = new Blob([lastResult], {
      type: 'text/vtt;charset=utf-8'
    });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');

    link.href = url;
    link.download = `${tools.fileStem(fileStem)}.vtt`;
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.setTimeout(() => URL.revokeObjectURL(url), 0);

    tools.track('tool_export', {
      format: 'vtt',
      line_count: lastEntries.length
    });
  }

  function loadText(text, name, userAction = true) {
    input.value = text;

    if (name) {
      fileStem = name.replace(/\.[^.]+$/, '') || 'lyrics';
    }

    errorReported = false;
    successReported = false;
    convert({ userAction });
  }

  function bindFileInput() {
    if (!dropzone || !fileInput) return;

    const read = file => {
      if (!file) return;

      const reader = new FileReader();

      reader.onload = event => {
        loadText(String(event.target.result || ''), file.name);
        setStatus(`${messages.loaded(file.name)} ${status.textContent}`);
      };

      reader.onerror = () => setStatus(messages.failed);
      reader.readAsText(file);
    };

    fileInput.addEventListener('change', () => {
      read(fileInput.files?.[0]);
      fileInput.value = '';
    });

    dropzone.addEventListener('dragover', event => {
      event.preventDefault();
      dropzone.classList.add('is-dragover');
    });

    dropzone.addEventListener('dragleave', () => {
      dropzone.classList.remove('is-dragover');
    });

    dropzone.addEventListener('drop', event => {
      event.preventDefault();
      dropzone.classList.remove('is-dragover');
      read(event.dataTransfer?.files?.[0]);
    });
  }

  input.addEventListener('input', () => {
    errorReported = false;
    successReported = false;
    window.clearTimeout(input._vttTimer);
    input._vttTimer = window.setTimeout(() => convert({ userAction: true }), 250);
  });

  durationInput?.addEventListener('input', () => {
    successReported = false;
    convert({ userAction: true });
  });

  minimumInput?.addEventListener('input', () => {
    successReported = false;
    convert({ userAction: true });
  });

  $('vtt-sample')?.addEventListener('click', () => {
    fileStem = 'midnight-lighthouse';
    errorReported = false;
    successReported = false;
    loadText(sample, fileStem);
  });

  $('vtt-clear')?.addEventListener('click', () => {
    input.value = '';
    output.value = '';
    errorReported = false;
    successReported = false;
    convert({ userAction: true });
  });

  copyButton?.addEventListener('click', copyOutput);
  downloadButton?.addEventListener('click', downloadOutput);

  const incoming = tools.handoff?.consume('lrc_to_vtt');
  const imported = incoming?.syncedLyrics || incoming?.plainLyrics;

  if (imported) {
    loadText(imported, incoming.title || 'lyrics', true);
  } else {
    input.value = sample;
    convert({ userAction: false });
  }

  bindFileInput();
})();
