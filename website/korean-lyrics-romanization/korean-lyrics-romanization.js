(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  const romanizer = window.NotchMuseRomanize;
  if (!tools || !romanizer) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);

  const input = $('kr-input');
  const output = $('kr-output');
  const status = $('kr-status');
  const dropzone = $('kr-dropzone');
  const fileInput = $('kr-file');
  const keepTimestampsInput = $('kr-keep-ts');
  const bilingualButton = $('kr-mode-bilingual');
  const onlyButton = $('kr-mode-only');
  const copyButton = $('kr-copy');
  const downloadLrcButton = $('kr-download-lrc');
  const downloadTxtButton = $('kr-download-txt');
  const openCard = $('kr-open-card');
  const tabGroup = bilingualButton?.closest('[data-tool-tabs]') || onlyButton?.closest('[data-tool-tabs]');

  if (!input || !output || !status) return;

  const sample = [
    '[00:00.00]같이 걷는 밤',
    '[00:05.20]음악이 바람처럼 흐르고',
    '[00:10.40]한국어로 부르는 작은 노래',
    '[00:15.60]사랑은 멀리 있어도',
    '[00:20.80]좋아, 오늘은 웃어 봐',
    '[00:26.00]우리는 끝까지 함께 합니다'
  ].join('\n');

  const messages = isZh
    ? {
        empty: '请输入或导入韩语歌词。',
        ready: count => `已罗马化 ${count} 行韩语歌词。`,
        unavailable: '韩语罗马化服务暂时不可用。',
        copied: '已复制韩语罗马化歌词。',
        copyFailed: '复制失败，请手动复制输出内容。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。'
      }
    : {
        empty: 'Enter or import Korean lyrics.',
        ready: count => `Romanized ${count} Korean lyric lines.`,
        unavailable: 'The Korean romanization service is temporarily unavailable.',
        copied: 'Korean romanized lyrics copied.',
        copyFailed: 'Copy failed. Select the output and copy it manually.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.'
      };

  let fileStem = 'korean-lyrics-romanization';
  let lastResult = null;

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

    const mode = bilingualButton?.getAttribute('aria-selected') === 'true' ? 'bilingual' : 'romanized_only';
    try {
      const value = await Promise.resolve(callRomanizer(source, {
        lang: 'ko',
        mode,
        keepTimestamps: keepTimestampsInput?.checked !== false
      }));
      lastResult = normalizeResult(value, source, keepTimestampsInput?.checked !== false, mode);
      output.value = lastResult.output;
      setDisabled(false);
      status.textContent = messages.ready(lastResult.lineCount);

      if (userAction) {
        tools.track('tool_success', { action: 'romanize_korean', line_count: lastResult.lineCount });
        window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      }
    } catch {
      setDisabled(true);
      status.textContent = messages.unavailable;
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
    fileStem = name?.replace(/\.[^.]+$/, '') || 'korean-lyrics-romanization';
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

  [bilingualButton, onlyButton].forEach(button => {
    button?.addEventListener('click', () => {
      tools.selectTab(tabGroup, button);
      convert({ userAction: true });
    });
  });

  keepTimestampsInput?.addEventListener('change', () => convert({ userAction: true }));

  input.addEventListener('input', () => {
    window.clearTimeout(input._krTimer);
    input._krTimer = window.setTimeout(() => convert({ userAction: true }), 180);
  });

  $('kr-sample')?.addEventListener('click', () => {
    fileStem = 'korean-night-sea';
    loadText(sample, fileStem, true);
  });

  $('kr-clear')?.addEventListener('click', () => {
    input.value = '';
    output.value = '';
    convert({ userAction: true });
  });

  copyButton?.addEventListener('click', copyOutput);
  downloadLrcButton?.addEventListener('click', () => downloadOutput('lrc'));
  downloadTxtButton?.addEventListener('click', () => downloadOutput('txt'));

  openCard?.addEventListener('click', () => {
    if (!lastResult) return;
    tools.handoff?.send?.({
      fromTool: 'korean_lyrics_romanization',
      targetTool: 'lyrics_card_generator',
      originalLines: lastResult.originalLines,
      translationLines: lastResult.translationLines,
      bilingual: true
    });
    tools.track('tool_handoff', { target_tool: 'lyrics_card_generator' });
  });

  if (openCard) openCard.href = isZh ? '/zh/lyrics-card-generator/' : '/lyrics-card-generator/';

  input.value = sample;
  convert({ userAction: false });
  bindFiles();
})();
