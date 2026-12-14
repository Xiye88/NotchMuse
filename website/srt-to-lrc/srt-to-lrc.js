(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);
  const input = $('srt-input');
  const output = $('srt-output');
  const status = $('srt-status');
  const copyButton = $('srt-copy');
  const downloadButton = $('srt-download');
  const precisionInput = $('srt-precision');
  const multilineInput = $('srt-multiline');
  const titleInput = $('srt-title');
  const artistInput = $('srt-artist');
  const dropzone = $('srt-dropzone');
  const fileInput = $('srt-file');

  if (!input || !output || !status) return;

  const sample = isZh
    ? [
        '1',
        '00:00:01,200 --> 00:00:04,000',
        '潮汐把远方的灯光带回岸边',
        '我们在夜色里听见城市呼吸',
        '',
        '2',
        '00:00:04.500 --> 00:00:08.750',
        '每一朵浪花都记得归途',
        '',
        '3',
        '00:00:09,000 --> 00:00:12,500',
        '把未说完的话写进清晨的风',
        '让旋律慢慢穿过窗',
        '',
        '4',
        '00:00:13.250 --> 00:00:17.000',
        '当第一束光落在海面',
        '我们仍然向着明天歌唱'
      ].join('\n')
    : [
        '1',
        '00:00:01,200 --> 00:00:04,000',
        'The tide brings distant lights back to shore',
        'We hear the city breathing in the dark',
        '',
        '2',
        '00:00:04.500 --> 00:00:08.750',
        'Every wave remembers where it came from',
        '',
        '3',
        '00:00:09,000 --> 00:00:12,500',
        'Write the words we never finished',
        'Into the morning wind',
        '',
        '4',
        '00:00:13.250 --> 00:00:17.000',
        'When the first light reaches the sea',
        'We keep singing toward tomorrow'
      ].join('\n');

  const messages = isZh
    ? {
        empty: '请输入或导入 SRT 字幕。',
        invalid: '未检测到有效的 SRT 时间轴（格式如 00:00:01,200 --> 00:00:04,000）。',
        ready: count => `已转换 ${count} 条字幕为 LRC。`,
        copied: '已复制 LRC 内容。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。'
      }
    : {
        empty: 'Enter or import SRT subtitles.',
        invalid: 'No valid SRT timeline found (expected 00:00:01,200 --> 00:00:04,000).',
        ready: count => `Converted ${count} subtitle cues to LRC.`,
        copied: 'LRC copied to clipboard.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.'
      };

  let fileStem = 'lyrics';
  let lastResult = '';
  let errorReported = false;
  let successReported = false;

  function parseTime(value) {
    const match = value.trim().match(/^(\d{2,}):(\d{2}):(\d{2})[,.](\d{3})$/);
    if (!match) return null;

    return Number(match[1]) * 3600000
      + Number(match[2]) * 60000
      + Number(match[3]) * 1000
      + Number(match[4]);
  }

  function cleanSubtitleText(text) {
    return text
      .replace(/<\/?(?:i|b|u|font|s|em|strong)(?:\s[^>]*)?>/gi, '')
      .replace(/<[^>]+>/g, '')
      .trim();
  }

  function parseSrt(text) {
    const blocks = String(text || '')
      .replace(/\r\n?/g, '\n')
      .trim()
      .split(/\n{2,}/);

    const cues = [];
    const timeline = /^\s*(\d{2,}:\d{2}:\d{2}[,.]\d{3})\s*-->\s*(\d{2,}:\d{2}:\d{2}[,.]\d{3})/;

    for (const block of blocks) {
      const lines = block.split('\n');
      const timeIndex = lines.findIndex(line => timeline.test(line));
      if (timeIndex < 0) continue;

      const match = lines[timeIndex].match(timeline);
      const startMs = parseTime(match[1]);
      if (startMs === null) continue;

      const textLines = lines
        .slice(timeIndex + 1)
        .map(cleanSubtitleText)
        .filter(Boolean);

      if (textLines.length) cues.push({ startMs, lines: textLines });
    }

    return cues;
  }

  function formatLrcTime(ms, precision) {
    const value = Math.max(0, Math.round(ms));
    const minutes = Math.floor(value / 60000);
    const seconds = Math.floor((value % 60000) / 1000);
    const fraction = precision === 3
      ? String(value % 1000).padStart(3, '0')
      : String(Math.floor((value % 1000) / 10)).padStart(2, '0');

    return `[${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}.${fraction}]`;
  }

  function convert({ userAction = false } = {}) {
    const source = input.value;
    output.value = '';

    if (!source.trim()) {
      copyButton.disabled = true;
      downloadButton.disabled = true;
      status.textContent = messages.empty;
      lastResult = '';
      return;
    }

    const cues = parseSrt(source);
    if (!cues.length) {
      copyButton.disabled = true;
      downloadButton.disabled = true;
      status.textContent = messages.invalid;
      lastResult = '';

      if (userAction && !errorReported) {
        tools.track('tool_error', {
          action: 'convert_srt_to_lrc',
          error_code: 'invalid_srt'
        });
        errorReported = true;
      }
      return;
    }

    const precision = Number(precisionInput?.value || 2);
    const mode = multilineInput?.value || 'space';
    const lines = [];

    if (titleInput?.value.trim()) lines.push(`[ti:${titleInput.value.trim()}]`);
    if (artistInput?.value.trim()) lines.push(`[ar:${artistInput.value.trim()}]`);

    for (const cue of cues) {
      const text = mode === 'split'
        ? cue.lines.map(line => `${formatLrcTime(cue.startMs, precision)}${line}`)
        : `${formatLrcTime(cue.startMs, precision)}${cue.lines.join(' ')}`;

      lines.push(...(Array.isArray(text) ? text : [text]));
    }

    lastResult = `${lines.join('\n')}\n`;
    output.value = lastResult;
    copyButton.disabled = false;
    downloadButton.disabled = false;
    status.textContent = messages.ready(cues.length);

    if (userAction && !successReported) {
      tools.track('tool_success', {
        action: 'convert_srt_to_lrc',
        line_count: cues.length
      });
      window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      successReported = true;
    }
  }

  async function copyOutput() {
    if (!lastResult) return;

    try {
      await navigator.clipboard.writeText(lastResult);
      tools.track('tool_copy', { format: 'lrc' });
      tools.toast(messages.copied);
    } catch {
      tools.track('tool_error', {
        action: 'convert_srt_to_lrc',
        error_code: 'clipboard'
      });
      status.textContent = isZh
        ? '复制失败，请手动复制输出内容。'
        : 'Copy failed. Select the output and copy it manually.';
    }
  }

  function downloadOutput() {
    if (!lastResult) return;
    tools.downloadTextFile(`${tools.fileStem(fileStem)}.lrc`, lastResult);
    tools.track('tool_export', { format: 'lrc' });
  }

  function loadText(text, name) {
    input.value = text;
    fileStem = name?.replace(/\.[^.]+$/, '') || 'lyrics';
    errorReported = false;
    successReported = false;
    convert({ userAction: true });
  }

  function bindFiles() {
    if (!dropzone || !fileInput) return;

    const read = file => {
      if (!file) return;
      const reader = new FileReader();
      reader.onload = event => {
        loadText(String(event.target.result || ''), file.name);
        status.textContent = `${messages.loaded(file.name)} ${status.textContent}`;
      };
      reader.onerror = () => {
        status.textContent = messages.failed;
      };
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
    window.clearTimeout(input._srtTimer);
    input._srtTimer = window.setTimeout(() => convert({ userAction: true }), 250);
  });

  [precisionInput, multilineInput, titleInput, artistInput].forEach(node => {
    node?.addEventListener('input', () => {
      successReported = false;
      convert({ userAction: true });
    });
    node?.addEventListener('change', () => {
      successReported = false;
      convert({ userAction: true });
    });
  });

  $('srt-sample')?.addEventListener('click', () => {
    fileStem = 'midnight-tide';
    loadText(sample, fileStem);
  });

  $('srt-clear')?.addEventListener('click', () => {
    input.value = '';
    output.value = '';
    errorReported = false;
    successReported = false;
    convert({ userAction: true });
  });

  copyButton.addEventListener('click', copyOutput);
  downloadButton.addEventListener('click', downloadOutput);

  input.value = sample;
  convert({ userAction: false });
  bindFiles();
})();
