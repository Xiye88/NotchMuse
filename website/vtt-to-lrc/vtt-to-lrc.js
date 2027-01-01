(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);

  const input = $('v2l-input');
  const output = $('v2l-output');
  const status = $('v2l-status');
  const copyButton = $('v2l-copy');
  const downloadButton = $('v2l-download');
  const precisionInput = $('v2l-precision');
  const offsetInput = $('v2l-offset');
  const multilineInput = $('v2l-multiline');
  const titleInput = $('v2l-title');
  const artistInput = $('v2l-artist');
  const dropzone = $('v2l-dropzone');
  const fileInput = $('v2l-file');
  const openPlayer = $('v2l-open-player');

  if (!input || !output || !status) return;

  const sample = isZh
    ? [
        'WEBVTT',
        '',
        '1',
        '00:00:01.200 --> 00:00:04.000 align:start position:0%',
        '<i>潮汐</i>把远方的<b>灯光</b>带回岸边',
        '我们在<c.blue>夜色</c>里听见<v 旁白>城市呼吸</v>',
        '',
        '2',
        '00:01.050 --> 00:04.750',
        '每一朵<u>浪花</u>都记得归途',
        '',
        '3',
        '00:00:09.000 --> 00:00:12.500',
        '把未说完的话写进清晨的风',
        '让旋律慢慢穿过窗',
        '',
        '4',
        '00:00:13.250 --> 00:00:17.000',
        '当第一束光落在海面',
        '我们仍然向着明天歌唱'
      ].join('\n')
    : [
        'WEBVTT',
        '',
        '1',
        '00:00:01.200 --> 00:00:04.000 align:start position:0%',
        '<i>The tide</i> brings distant <b>lights</b> back to shore',
        'We hear the <c.blue>city</c> breathing <v Narrator>in the dark</v>',
        '',
        '2',
        '00:01.050 --> 00:04.750',
        'Every <u>wave</u> remembers where it came from',
        '',
        '3',
        '00:00:09.000 --> 00:00:12.500',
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
        empty: '请输入或导入 WebVTT 字幕。',
        invalid: '未检测到有效的 WebVTT 时间轴。',
        ready: count => `已转换 ${count} 条字幕为 LRC。`,
        copied: '已复制 LRC 内容。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。',
        copyFailed: '复制失败，请手动复制输出内容。',
        playerUnavailable: '暂无有效的 LRC 输出，请先转换字幕。'
      }
    : {
        empty: 'Enter or import WebVTT subtitles.',
        invalid: 'No valid WebVTT timeline found.',
        ready: count => `Converted ${count} subtitle cues to LRC.`,
        copied: 'LRC copied to clipboard.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.',
        copyFailed: 'Copy failed. Select the output and copy it manually.',
        playerUnavailable: 'No valid LRC output is available yet.',
      };

  let fileStem = 'lyrics';
  let lastResult = '';
  let errorReported = false;
  let successReported = false;

  function parseTime(value) {
    const normalized = String(value || '').trim();
    const longMatch = normalized.match(/^(\d+):([0-5]\d):([0-5]\d)\.(\d{3})$/);
    const shortMatch = normalized.match(/^(\d+):([0-5]\d)\.(\d{3})$/);

    if (longMatch) {
      return Number(longMatch[1]) * 3600000
        + Number(longMatch[2]) * 60000
        + Number(longMatch[3]) * 1000
        + Number(longMatch[4]);
    }

    if (shortMatch) {
      return Number(shortMatch[1]) * 60000
        + Number(shortMatch[2]) * 1000
        + Number(shortMatch[3]);
    }

    return null;
  }

  function decodeEntities(text) {
    return text
      .replace(/&amp;/gi, '&')
      .replace(/&lt;/gi, '<')
      .replace(/&gt;/gi, '>')
      .replace(/&nbsp;/gi, ' ');
  }

  function cleanCueText(text) {
    return decodeEntities(String(text || ''))
      .replace(/<[^>]*>/g, '')
      .replace(/[ \t]+/g, ' ')
      .trim();
  }

  function parseVtt(text) {
    const lines = String(text || '')
      .replace(/^\uFEFF/, '')
      .replace(/\r\n?/g, '\n')
      .split('\n');

    const cues = [];
    const timeline = /^\s*(\d+:\d{2}(?::\d{2})?\.\d{3})\s*-->\s*(\d+:\d{2}(?::\d{2})?\.\d{3})(?:\s+.*)?$/;
    let index = 0;

    while (index < lines.length) {
      const line = lines[index].trim();

      if (!line) {
        index += 1;
        continue;
      }

      if (/^(?:NOTE|STYLE|REGION)(?:\s|$)/i.test(line)) {
        index += 1;
        while (index < lines.length && lines[index].trim()) index += 1;
        continue;
      }

      let match = line.match(timeline);
      if (!match && index + 1 < lines.length) {
        match = lines[index + 1].trim().match(timeline);
        if (match) index += 1;
      }

      if (!match) {
        index += 1;
        continue;
      }

      const startMs = parseTime(match[1]);
      if (startMs === null) {
        index += 1;
        continue;
      }

      index += 1;
      const textLines = [];

      while (index < lines.length && lines[index].trim()) {
        const cleaned = cleanCueText(lines[index]);
        if (cleaned) textLines.push(cleaned);
        index += 1;
      }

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

    const cues = parseVtt(source);
    if (!cues.length) {
      copyButton.disabled = true;
      downloadButton.disabled = true;
      status.textContent = messages.invalid;
      lastResult = '';

      if (userAction && !errorReported) {
        tools.track('tool_error', {
          action: 'convert_vtt_to_lrc',
          error_code: 'invalid_vtt'
        });
        errorReported = true;
      }
      return;
    }

    const precision = Number(precisionInput?.value || 2) === 3 ? 3 : 2;
    const offsetSec = Number(offsetInput?.value || 0);
    const offsetMs = Number.isFinite(offsetSec) ? Math.round(offsetSec * 1000) : 0;
    const mode = multilineInput?.value || 'space';
    const lines = [];

    if (titleInput?.value.trim()) lines.push(`[ti:${titleInput.value.trim()}]`);
    if (artistInput?.value.trim()) lines.push(`[ar:${artistInput.value.trim()}]`);

    const sortedCues = cues
      .map(cue => ({
        ...cue,
        startMs: Math.max(0, cue.startMs + offsetMs)
      }))
      .sort((a, b) => a.startMs - b.startMs);

    for (const cue of sortedCues) {
      const timestamp = formatLrcTime(cue.startMs, precision);

      if (mode === 'split') {
        cue.lines.forEach(line => lines.push(`${timestamp}${line}`));
      } else {
        lines.push(`${timestamp}${cue.lines.join(' ')}`);
      }
    }

    lastResult = `${lines.join('\n')}\n`;
    output.value = lastResult;
    copyButton.disabled = false;
    downloadButton.disabled = false;
    status.textContent = messages.ready(sortedCues.length);

    if (userAction && !successReported) {
      tools.track('tool_success', {
        action: 'convert_vtt_to_lrc',
        line_count: sortedCues.length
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
        action: 'convert_vtt_to_lrc',
        error_code: 'clipboard'
      });
      status.textContent = messages.copyFailed;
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
    window.clearTimeout(input._v2lTimer);
    input._v2lTimer = window.setTimeout(() => convert({ userAction: true }), 250);
  });

  [precisionInput, offsetInput, multilineInput, titleInput, artistInput].forEach(node => {
    node?.addEventListener('input', () => {
      successReported = false;
      convert({ userAction: true });
    });

    node?.addEventListener('change', () => {
      successReported = false;
      convert({ userAction: true });
    });
  });

  $('v2l-sample')?.addEventListener('click', () => {
    fileStem = 'midnight-tide';
    loadText(sample, fileStem);
  });

  $('v2l-clear')?.addEventListener('click', () => {
    input.value = '';
    output.value = '';
    errorReported = false;
    successReported = false;
    convert({ userAction: true });
  });

  copyButton.addEventListener('click', copyOutput);
  downloadButton.addEventListener('click', downloadOutput);

  openPlayer?.addEventListener('click', event => {
    if (!lastResult) {
      event.preventDefault();
      status.textContent = messages.playerUnavailable;
      return;
    }

    tools.handoff?.send?.({
      fromTool: 'vtt_to_lrc',
      targetTool: 'lrc_player',
      syncedLyrics: lastResult,
      title: titleInput?.value.trim() || '',
      artist: artistInput?.value.trim() || ''
    });

    tools.track('tool_handoff', {
      target_tool: 'lrc_player',
      line_count: parseVtt(input.value).length
    });
  });

  if (openPlayer) {
    openPlayer.href = isZh ? '/zh/lrc-player/' : '/lrc-player/';
  }

  input.value = sample;
  convert({ userAction: false });
  bindFiles();
})();
