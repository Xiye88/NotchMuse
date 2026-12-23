(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  const romanizer = window.NotchMuseRomanize;
  if (!tools || !romanizer) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);

  const input = $('rom-input');
  const output = $('rom-output');
  const status = $('rom-status');
  const dropzone = $('rom-dropzone');
  const fileInput = $('rom-file');
  const languageInput = $('rom-lang');
  const modeInput = $('rom-mode');
  const tonesInput = $('rom-tones');
  const keepTimestampsInput = $('rom-keep-ts');
  const copyButton = $('rom-copy');
  const downloadLrcButton = $('rom-download-lrc');
  const downloadTxtButton = $('rom-download-txt');
  const openCard = $('rom-open-card');

  if (!input || !output || !status) return;

  const samples = {
    ja: [
      '[00:00.00]夜空の灯台',
      '[00:05.20]静かな波を照らして',
      '[00:10.40]遠い港へ夢を送る',
      '[00:15.60]明日の道を見失わないように'
    ].join('\n'),
    ko: [
      '[00:00.00]밤바다 등대',
      '[00:05.20]고요한 파도를 비추고',
      '[00:10.40]먼 항구에 꿈을 보내',
      '[00:15.60]내일의 길을 잃지 않게'
    ].join('\n'),
    zh: [
      '[00:00.00]夜航灯塔',
      '[00:05.20]照亮安静的海浪',
      '[00:10.40]把梦想送往远方港口',
      '[00:15.60]让我们不再迷失明天的方向'
    ].join('\n')
  };

  const messages = isZh
    ? {
        empty: '请输入或导入歌词。',
        ready: count => `已罗马化 ${count} 行歌词。`,
        invalid: '暂时无法识别这段歌词。',
        copied: '已复制罗马化歌词。',
        copyFailed: '复制失败，请手动复制输出内容。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。',
        unavailable: '罗马化服务暂时不可用。'
      }
    : {
        empty: 'Enter or import lyrics.',
        ready: count => `Romanized ${count} lyric lines.`,
        invalid: 'Unable to recognize these lyrics.',
        copied: 'Romanized lyrics copied.',
        copyFailed: 'Copy failed. Select the output and copy it manually.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.',
        unavailable: 'The romanization service is temporarily unavailable.'
      };

  let fileStem = 'romanized-lyrics';
  let lastResult = null;
  let errorReported = false;

  function callRomanizer(source, options) {
    const convert = typeof romanizer.convert === 'function'
      ? romanizer.convert.bind(romanizer)
      : typeof romanizer.romanize === 'function'
        ? romanizer.romanize.bind(romanizer)
        : typeof romanizer === 'function'
          ? romanizer
          : null;
    if (!convert) throw new Error('romanizer_unavailable');
    return convert(source, options);
  }

  function normalizeResult(value, source, keepTimestamps, mode) {
    const result = value && typeof value === 'object' ? value : { output: String(value || '') };
    const outputText = String(result.output ?? result.text ?? result.lrcOutput ?? '');
    const lrcOutput = String(result.lrcOutput ?? (result.isLrc ? outputText : ''));
    const plainOutput = String(result.plainOutput ?? outputText.replace(/^\s*\[\d{1,3}:\d{2}(?:[.:]\d{1,3})?\]\s*/gm, ''));
    const sourceLines = String(source || '').replace(/\r\n?/g, '\n').split('\n').filter(line => line.trim());
    const pairs = Array.isArray(result.pairs) ? result.pairs : sourceLines.map((line, index) => ({
      original: String(result.originalLines?.[index] ?? line).replace(/^\s*\[\d{1,3}:\d{2}(?:[.:]\d{1,3})?\]\s*/, '').trim(),
      translation: String(result.translationLines?.[index] ?? '').trim()
    }));

    return {
      ...result,
      output: outputText,
      lrcOutput,
      plainOutput,
      isLrc: typeof result.isLrc === 'boolean' ? result.isLrc : /\[\d{1,3}:\d{2}(?:[.:]\d{1,3})?\]/.test(outputText),
      lineCount: Number.isInteger(result.lineCount) ? result.lineCount : pairs.length,
      pairs,
      originalLines: Array.isArray(result.originalLines) ? result.originalLines : pairs.map(pair => String(pair.original ?? pair.originalLine ?? '')),
      translationLines: Array.isArray(result.translationLines) ? result.translationLines : pairs.map(pair => String(pair.translation ?? pair.romanized ?? pair.translated ?? '')),
      mode,
      keepTimestamps
    };
  }

  function setDisabled(disabled) {
    copyButton && (copyButton.disabled = disabled);
    downloadTxtButton && (downloadTxtButton.disabled = disabled);
    downloadLrcButton && (downloadLrcButton.disabled = disabled || !lastResult?.isLrc);
    openCard && (openCard.disabled = disabled);
  }

  async function convert({ userAction = false } = {}) {
    const source = input.value;
    output.value = '';
    lastResult = null;

    if (!source.trim()) {
      setDisabled(true);
      status.textContent = messages.empty;
      return;
    }

    try {
      const value = await Promise.resolve(callRomanizer(source, {
        lang: languageInput?.value || 'auto',
        mode: modeInput?.value || 'bilingual',
        tones: Boolean(tonesInput?.checked),
        keepTimestamps: keepTimestampsInput?.checked !== false
      }));
      lastResult = normalizeResult(value, source, keepTimestampsInput?.checked !== false, modeInput?.value || 'bilingual');
      output.value = lastResult.output;
      setDisabled(false);
      status.textContent = messages.ready(lastResult.lineCount);
      errorReported = false;

      if (userAction) {
        tools.track('tool_success', { action: 'romanize_lyrics', line_count: lastResult.lineCount });
        window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      }
    } catch {
      setDisabled(true);
      status.textContent = messages.unavailable;
      if (userAction && !errorReported) {
        tools.track('tool_error', { action: 'romanize_lyrics', error_code: 'invalid_input' });
        errorReported = true;
      }
    }
  }

  async function copyOutput() {
    if (!lastResult) return;
    try {
      await navigator.clipboard.writeText(lastResult.output);
      tools.track('tool_copy', { format: lastResult.isLrc && lastResult.keepTimestamps ? 'lrc' : 'txt' });
      tools.toast(messages.copied);
    } catch {
      status.textContent = messages.copyFailed;
    }
  }

  function downloadOutput(format) {
    if (!lastResult) return;
    const text = format === 'lrc' ? lastResult.lrcOutput : lastResult.plainOutput;
    tools.downloadTextFile(`${tools.fileStem(fileStem)}.${format}`, text);
    tools.track('tool_export', { format });
  }

  function loadText(text, name, userAction = true) {
    input.value = text;
    fileStem = name?.replace(/\.[^.]+$/, '') || 'romanized-lyrics';
    errorReported = false;
    convert({ userAction });
  }

  function bindFiles() {
    if (!dropzone || !fileInput) return;
    const read = file => {
      if (!file) return;
      const reader = new FileReader();
      reader.onload = event => {
        loadText(String(event.target.result || ''), file.name, true);
        status.textContent = `${messages.loaded(file.name)} ${status.textContent}`;
      };
      reader.onerror = () => { status.textContent = messages.failed; };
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
    dropzone.addEventListener('dragleave', () => dropzone.classList.remove('is-dragover'));
    dropzone.addEventListener('drop', event => {
      event.preventDefault();
      dropzone.classList.remove('is-dragover');
      read(event.dataTransfer?.files?.[0]);
    });
  }

  input.addEventListener('input', () => {
    window.clearTimeout(input._romTimer);
    input._romTimer = window.setTimeout(() => convert({ userAction: true }), 180);
  });

  [languageInput, modeInput, tonesInput, keepTimestampsInput].forEach(node => {
    node?.addEventListener('change', () => convert({ userAction: true }));
  });

  [['rom-sample-ja', 'ja'], ['rom-sample-ko', 'ko'], ['rom-sample-zh', 'zh']].forEach(([id, language]) => {
    $(id)?.addEventListener('click', () => {
      if (languageInput) languageInput.value = language;
      fileStem = `romanized-${language}`;
      loadText(samples[language], fileStem, true);
    });
  });

  $('rom-clear')?.addEventListener('click', () => {
    input.value = '';
    output.value = '';
    errorReported = false;
    convert({ userAction: true });
  });

  copyButton?.addEventListener('click', copyOutput);
  downloadLrcButton?.addEventListener('click', () => downloadOutput('lrc'));
  downloadTxtButton?.addEventListener('click', () => downloadOutput('txt'));

  openCard?.addEventListener('click', () => {
    if (!lastResult) return;
    tools.handoff?.send?.({
      fromTool: 'romanized_lyrics',
      targetTool: 'lyrics_card_generator',
      originalLines: lastResult.originalLines,
      translationLines: lastResult.translationLines,
      bilingual: true
    });
    tools.track('tool_handoff', { target_tool: 'lyrics_card_generator' });
  });

  if (openCard) openCard.href = isZh ? '/zh/lyrics-card-generator/' : '/lyrics-card-generator/';

  input.value = samples.ja;
  if (languageInput) languageInput.value = 'ja';
  convert({ userAction: false });
  bindFiles();
})();
