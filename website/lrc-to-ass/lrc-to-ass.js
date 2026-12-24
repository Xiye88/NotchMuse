(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(`ass-${id}`);
  const input = $('input');
  const output = $('output');
  const status = $('status');
  const preview = $('preview');
  const copyButton = $('copy');
  const downloadButton = $('download');
  const openPlayer = $('open-player');
  const dropzone = $('dropzone');
  const fileInput = $('file');
  const lrcTab = $('mode-lrc2ass');
  const assTab = $('mode-ass2lrc');
  const styleOptions = $('style-options');
  const lrcOptions = $('to-lrc-options');

  if (!input || !output || !status || !lrcTab || !assTab) return;

  const messages = isZh
    ? {
        empty: format => `请输入或导入 ${format} 歌词。`,
        invalid: format => `未检测到有效的 ${format} 时间轴。`,
        ready: (count, format) => `已将 ${count} 行歌词转换为 ${format}。`,
        copied: format => `已复制 ${format} 内容。`,
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。',
        copyFailed: '复制失败，请手动复制输出内容。',
        playerUnavailable: '请先输入有效的同步歌词。'
      }
    : {
        empty: format => `Enter or import ${format} lyrics.`,
        invalid: format => `No valid ${format} timeline found.`,
        ready: (count, format) => `Converted ${count} lyric ${count === 1 ? 'line' : 'lines'} to ${format}.`,
        copied: format => `${format} copied to clipboard.`,
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.',
        copyFailed: 'Copy failed. Select the output and copy it manually.',
        playerUnavailable: 'Enter valid synced lyrics first.'
      };

  const sampleLines = isZh
    ? [
        '我把车票折成一只小船',
        '放进雨后街角的浅滩',
        '它绕过倒映的红绿灯',
        '比我先到家门前'
      ]
    : [
        'I fold my ticket into a boat',
        'And set it down where the rain still runs',
        'Past the lights, through a silver street',
        'It beats me home by half a beat'
      ];

  const sampleLrc = [
    '[ar:NotchMuse]',
    ...sampleLines.map((text, index) => `[00:${['01.20', '04.50', '08.00', '11.75'][index]}]${text}`)
  ].join('\n');

  const presets = {
    bottom_center: {
      primary: '&H00FFFFFF', outline: '&H00141414', alignment: 2,
      bold: 0, border: 3, shadow: 1, margin: 72
    },
    karaoke_gold: {
      primary: '&H003AD7FF', outline: '&H00132338', alignment: 2,
      bold: -1, border: 4, shadow: 2, margin: 88
    },
    cinema_minimal: {
      primary: '&H00F3F5F7', outline: '&H00202020', alignment: 2,
      bold: 0, border: 1, shadow: 0, margin: 48
    },
    top_caption: {
      primary: '&H00FFFFFF', outline: '&H00141414', alignment: 8,
      bold: -1, border: 3, shadow: 1, margin: 72
    }
  };

  let toAss = lrcTab.getAttribute('aria-selected') !== 'false';
  let fileStem = 'lyrics';
  let syncedLyrics = '';
  let lineCount = 0;
  let reportedState = '';
  let readVersion = 0;

  function numericValue(id, fallback) {
    const raw = $(id)?.value.trim();
    const value = Number(raw);
    return raw && Number.isFinite(value) ? value : fallback;
  }

  function offsetMs(id) {
    const value = Math.round(numericValue(id, 0) * 1000);
    return Number.isSafeInteger(value) ? value : 0;
  }

  function pad(value, width = 2) {
    return String(value).padStart(width, '0');
  }

  function formatAssTime(ms) {
    const ticks = Math.max(0, Math.round(ms / 10));
    const hours = Math.floor(ticks / 360000);
    const minutes = Math.floor(ticks / 6000) % 60;
    const seconds = Math.floor(ticks / 100) % 60;
    return `${hours}:${pad(minutes)}:${pad(seconds)}.${pad(ticks % 100)}`;
  }

  function formatLrcTime(ms, precision) {
    const value = Math.max(0, Math.round(ms));
    const minutes = Math.floor(value / 60000);
    const seconds = Math.floor(value / 1000) % 60;
    const fraction = pad(value % 1000, 3).slice(0, precision);
    return `[${pad(minutes)}:${pad(seconds)}.${fraction}]`;
  }

  function parseLrc(source) {
    const cues = [];
    const stamp = /^\[(\d+):([0-5]\d)(?:[.:](\d{1,3}))?\]\s*/;

    for (const line of source.split(/\r\n?|\n/)) {
      let text = line.trim();
      const times = [];
      let match;

      while ((match = stamp.exec(text))) {
        const ms = Number(match[1]) * 60000
          + Number(match[2]) * 1000
          + Number((match[3] || '').padEnd(3, '0'));
        if (Number.isSafeInteger(ms)) times.push(ms);
        text = text.slice(match[0].length);
      }

      if (!text) continue;
      for (const startMs of times) cues.push({ startMs, text });
    }

    return cues.sort((a, b) => a.startMs - b.startMs);
  }

  function parseAss(source, stripTags) {
    const cues = [];
    let inEvents = false;
    let startIndex = 1;
    let textIndex = 9;

    for (const raw of source.split(/\r\n?|\n/)) {
      const line = raw.trim();
      if (/^\[.*\]$/.test(line)) {
        inEvents = /^\[events\]$/i.test(line);
        startIndex = 1;
        textIndex = 9;
        continue;
      }
      if (!inEvents) continue;

      const header = line.match(/^format\s*:\s*(.*)$/i);
      if (header) {
        const fields = header[1].toLowerCase().split(',').map(field => field.trim());
        startIndex = fields.indexOf('start');
        textIndex = fields.indexOf('text');
        continue;
      }

      const dialogue = line.match(/^dialogue\s*:\s*(.*)$/i);
      if (!dialogue || startIndex < 0 || textIndex < 0) continue;

      const fields = dialogue[1].split(',');
      const time = fields[startIndex]?.trim().match(/^(\d+):([0-5]\d):([0-5]\d)\.(\d{1,3})$/);
      if (!time) continue;

      const startMs = Number(time[1]) * 3600000
        + Number(time[2]) * 60000
        + Number(time[3]) * 1000
        + Number(time[4].padEnd(3, '0'));
      if (!Number.isSafeInteger(startMs)) continue;

      let text = fields.slice(textIndex).join(',');
      if (stripTags) text = text.replace(/\{[^}]*\}/g, '');
      text = text.replace(/\\[Nn]/g, ' ').trim();
      if (text) cues.push({ startMs, text });
    }

    return cues.sort((a, b) => a.startMs - b.startMs);
  }

  function getStyle() {
    const preset = $('preset')?.value;
    const resolution = $('res')?.value;
    const [width, height] = ['1920x1080', '1280x720', '1080x1920'].includes(resolution)
      ? resolution.split('x').map(Number)
      : [1920, 1080];
    const font = $('font')?.value.split(',')[0].trim() || 'PingFang SC';
    const size = numericValue('fontsize', 46);
    return {
      ...(Object.hasOwn(presets, preset) ? presets[preset] : presets.bottom_center),
      width,
      height,
      font,
      size: size > 0 ? size : 46
    };
  }

  function buildAss(cues, style, lastDuration) {
    const lines = [
      '[Script Info]',
      'ScriptType: v4.00+',
      `PlayResX: ${style.width}`,
      `PlayResY: ${style.height}`,
      'ScaledBorderAndShadow: yes',
      '',
      '[V4+ Styles]',
      'Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding',
      `Style: Default,${style.font},${style.size},${style.primary},&H0000FFFF,${style.outline},&H80000000,${style.bold},0,0,0,100,100,0,0,1,${style.border},${style.shadow},${style.alignment},40,40,${style.margin},1`,
      '',
      '[Events]',
      'Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text'
    ];

    let endMs = 0;
    for (let index = 0; index < cues.length; index += 1) {
      const { startMs, text } = cues[index];
      if (index === 0 || startMs !== cues[index - 1].startMs) {
        let next = index + 1;
        while (next < cues.length && cues[next].startMs === startMs) next += 1;
        endMs = cues[next]?.startMs ?? startMs + lastDuration;
      }
      lines.push(`Dialogue: 0,${formatAssTime(startMs)},${formatAssTime(endMs)},Default,,0,0,0,,${text}`);
    }

    return `${lines.join('\n')}\n`;
  }

  function buildLrc(cues, precision) {
    return cues.map(cue => `${formatLrcTime(cue.startMs, precision)}${cue.text}\n`).join('');
  }

  function showPreview(cues, style) {
    if (!preview) return;
    preview.textContent = '';
    if (!cues.length) return;

    if (!toAss) {
      preview.textContent = cues.slice(0, 4)
        .map(cue => `${formatLrcTime(cue.startMs, Number($('precision')?.value) === 3 ? 3 : 2)} ${cue.text}`)
        .join('\n');
      preview.style.whiteSpace = 'pre-wrap';
      return;
    }

    const frame = document.createElement('div');
    const caption = document.createElement('div');
    Object.assign(frame.style, {
      display: 'flex',
      justifyContent: 'center',
      alignItems: style.alignment === 8 ? 'flex-start' : 'flex-end',
      aspectRatio: `${style.width} / ${style.height}`,
      width: '100%',
      maxHeight: '320px',
      background: '#18202c',
      containerType: 'inline-size',
      overflow: 'hidden'
    });
    Object.assign(caption.style, {
      fontFamily: $('font')?.value.trim() || 'PingFang SC, Arial',
      fontSize: `${style.size * 100 / style.width}cqw`,
      fontWeight: style.bold ? 'bold' : 'normal',
      color: `#${style.primary.slice(8, 10)}${style.primary.slice(6, 8)}${style.primary.slice(4, 6)}`,
      textShadow: `0 ${style.shadow}px ${style.border}px #000`,
      margin: `${style.margin * 100 / style.width}cqw 3%`,
      textAlign: 'center',
      overflowWrap: 'anywhere'
    });
    caption.textContent = cues[0].text;
    frame.appendChild(caption);
    preview.appendChild(frame);
  }

  function convert(userAction = false) {
    const source = input.value.trim();
    const sourceFormat = toAss ? 'LRC' : 'ASS';
    const targetFormat = toAss ? 'ASS' : 'LRC';
    const action = toAss ? 'convert_lrc_to_ass' : 'convert_ass_to_lrc';
    const offset = offsetMs(toAss ? 'offset' : 'lrc-offset');
    const cues = toAss ? parseLrc(source) : parseAss(source, $('strip-tags')?.checked !== false);

    for (const cue of cues) {
      const shifted = Math.max(0, cue.startMs + offset);
      cue.startMs = toAss ? Math.round(shifted / 10) * 10 : shifted;
    }

    lineCount = cues.length;
    copyButton.disabled = !lineCount;
    downloadButton.disabled = !lineCount;
    openPlayer?.setAttribute('aria-disabled', String(!lineCount));

    if (!lineCount) {
      output.value = '';
      syncedLyrics = '';
      showPreview([]);
      status.textContent = source ? messages.invalid(sourceFormat) : messages.empty(sourceFormat);
      if (source && userAction && reportedState !== 'error') {
        tools.track('tool_error', { action, error_code: toAss ? 'invalid_lrc' : 'invalid_ass' });
      }
      reportedState = source && userAction ? 'error' : '';
      return;
    }

    const style = getStyle();
    const duration = numericValue('last-dur', 4);
    const lastDuration = duration > 0 ? Math.max(10, Math.round(duration * 100) * 10) : 4000;
    const precision = !toAss && Number($('precision')?.value) === 3 ? 3 : 2;
    syncedLyrics = buildLrc(cues, precision);
    output.value = toAss ? buildAss(cues, style, lastDuration) : syncedLyrics;
    showPreview(cues, style);
    status.textContent = messages.ready(lineCount, targetFormat);

    if (userAction && reportedState !== 'success') {
      reportedState = 'success';
      tools.track('tool_success', { action, line_count: lineCount });
      window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
    }
  }

  function setMode(nextToAss) {
    toAss = nextToAss;
    lrcTab.setAttribute('aria-selected', String(toAss));
    assTab.setAttribute('aria-selected', String(!toAss));
    styleOptions.hidden = !toAss;
    lrcOptions.hidden = toAss;
    reportedState = '';
  }

  function sample() {
    if (toAss) return sampleLrc;
    const cues = parseLrc(sampleLrc);
    cues[0].text = `{\\i1}${cues[0].text}{\\i0}`;
    cues[2].text = cues[2].text.replace(isZh ? '倒映的' : ', ', isZh ? '倒映的\\N' : ',\\N');
    return buildAss(cues, { ...presets.bottom_center, width: 1920, height: 1080, font: 'PingFang SC', size: 46 }, 4000);
  }

  function loadText(text, stem) {
    readVersion += 1;
    fileStem = stem || 'lyrics';
    input.value = text;
    reportedState = '';
    convert(true);
  }

  function switchMode(nextToAss) {
    if (nextToAss === toAss) return;
    const wasSample = input.value === sample();
    readVersion += 1;
    setMode(nextToAss);
    if (wasSample) input.value = sample();
    convert(!wasSample);
  }

  function readFile(file) {
    if (!file) return;
    const version = ++readVersion;
    const reader = new FileReader();
    reader.onload = () => {
      if (version !== readVersion) return;
      if (/\.(ass|ssa)$/i.test(file.name)) setMode(false);
      else if (/\.lrc$/i.test(file.name)) setMode(true);
      loadText(String(reader.result || ''), file.name.replace(/\.[^.]+$/, ''));
      status.textContent = `${messages.loaded(file.name)} ${status.textContent}`;
    };
    reader.onerror = () => {
      if (version === readVersion) status.textContent = messages.failed;
    };
    reader.readAsText(file);
  }

  lrcTab.addEventListener('click', () => switchMode(true));
  assTab.addEventListener('click', () => switchMode(false));
  $('sample')?.addEventListener('click', () => loadText(sample(), 'notchmuse-paper-boat'));
  $('clear')?.addEventListener('click', () => loadText('', 'lyrics'));

  input.addEventListener('input', () => {
    readVersion += 1;
    convert(true);
  });

  for (const id of ['preset', 'font', 'fontsize', 'res', 'last-dur', 'offset', 'precision', 'strip-tags', 'lrc-offset']) {
    const control = $(id);
    control?.addEventListener('input', () => convert(true));
    control?.addEventListener('change', () => convert(true));
  }

  fileInput?.addEventListener('change', () => {
    readFile(fileInput.files?.[0]);
    fileInput.value = '';
  });

  dropzone?.addEventListener('click', event => {
    if (event.target === fileInput || event.target.closest('label')) return;
    fileInput?.click();
  });
  dropzone?.addEventListener('dragover', event => {
    event.preventDefault();
    dropzone.classList.add('is-dragover');
  });
  dropzone?.addEventListener('dragleave', () => dropzone.classList.remove('is-dragover'));
  dropzone?.addEventListener('drop', event => {
    event.preventDefault();
    dropzone.classList.remove('is-dragover');
    readFile(event.dataTransfer?.files?.[0]);
  });

  copyButton.addEventListener('click', async () => {
    if (!output.value) return;
    const format = toAss ? 'ass' : 'lrc';
    try {
      await navigator.clipboard.writeText(output.value);
    } catch {
      status.textContent = messages.copyFailed;
      tools.track('tool_error', {
        action: format === 'ass' ? 'convert_lrc_to_ass' : 'convert_ass_to_lrc',
        error_code: 'clipboard'
      });
      return;
    }
    tools.track('tool_copy', { format });
    tools.toast(messages.copied(format.toUpperCase()));
  });

  downloadButton.addEventListener('click', () => {
    if (!output.value) return;
    const format = toAss ? 'ass' : 'lrc';
    tools.downloadTextFile(`${tools.fileStem(fileStem)}.${format}`, output.value);
    tools.track('tool_export', { format });
  });

  if (openPlayer) {
    openPlayer.href = isZh ? '/zh/lrc-player/' : '/lrc-player/';
    openPlayer.addEventListener('click', event => {
      if (!syncedLyrics) {
        event.preventDefault();
        status.textContent = messages.playerUnavailable;
        return;
      }
      tools.handoff.send({ fromTool: 'lrc_to_ass', targetTool: 'lrc_player', syncedLyrics });
      tools.track('tool_handoff', { target_tool: 'lrc_player', line_count: lineCount });
    });
  }

  setMode(toAss);
  if (!input.value) input.value = sample();
  convert();
})();
