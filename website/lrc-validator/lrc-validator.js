(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);

  const dropzone = $('val-dropzone');
  const fileInput = $('val-file');
  const sampleButton = $('val-sample');
  const clearButton = $('val-clear');
  const input = $('val-input');
  const summary = $('val-summary');
  const status = $('val-status');
  const issuesList = $('val-issues');
  const autofixButton = $('val-autofix');
  const output = $('val-output');
  const copyButton = $('val-copy');
  const downloadButton = $('val-download');
  const editorLink = $('val-open-editor');
  const playerLink = $('val-open-player');

  if (!input || !summary || !status || !issuesList || !autofixButton || !output) return;

  const messages = isZh
    ? {
        empty: '请输入或导入 LRC 歌词。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。',
        validated: (errors, warnings) => `校验完成，发现 ${errors} 个错误和 ${warnings} 个警告。`,
        valid: '校验完成，未发现问题。',
        fixed: count => `已自动修复 ${count} 个问题。`,
        fixedClean: '歌词格式已经规范，无需修复。',
        copied: '已复制修复后的 LRC 内容。',
        copyFailed: '复制失败，请手动复制输出内容。',
        encodingUtf8Bom: '检测到 UTF-8 BOM。建议移除 BOM 后保存。',
        encodingUtf16: '检测到 UTF-16 BOM。文件需要转换为 UTF-8。',
        replacement: '检测到乱码替换符 U+FFFD，文件编码可能不正确。',
        missingBracket: '时间戳缺少右括号 ]。',
        invalidTimestamp: '时间戳格式非法，要求为 [mm:ss.xx]。',
        outOfOrder: '时间轴倒序，当前时间早于上一条有效时间。',
        extraBlank: '检测到多余空行。',
        noIssues: '没有发现问题。'
      }
    : {
        empty: 'Enter or import LRC lyrics.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.',
        validated: (errors, warnings) => `Validation complete. Found ${errors} errors and ${warnings} warnings.`,
        valid: 'Validation complete. No issues found.',
        fixed: count => `Automatically fixed ${count} issue${count === 1 ? '' : 's'}.`,
        fixedClean: 'The lyrics are already normalized.',
        copied: 'Fixed LRC copied.',
        copyFailed: 'Copy failed. Select the output and copy it manually.',
        encodingUtf8Bom: 'UTF-8 BOM detected. Remove the BOM before saving.',
        encodingUtf16: 'UTF-16 BOM detected. Convert the file to UTF-8.',
        replacement: 'Replacement character U+FFFD detected. The file encoding may be incorrect.',
        missingBracket: 'The timestamp is missing its closing bracket ].',
        invalidTimestamp: 'Invalid timestamp. Expected [mm:ss.xx].',
        outOfOrder: 'The timeline is out of order. This timestamp is earlier than the previous valid timestamp.',
        extraBlank: 'Extra blank line detected.',
        noIssues: 'No issues found.'
      };

  const sample = isZh
    ? '\uFEFF[ti:夜航灯塔]\n[ar:NotchMuse 原创示例]\n\n[00:04.20歌词\n[00:75.00]潮声把远处的灯光推向岸边\n[01:12,50]旧码头还留着未说完的回声\n[00:18.00]我们沿着潮汐寻找方向\n[00:10.50]把明天写在一张柔软的纸上\n\n\n'
    : '\uFEFF[ti:Midnight Lighthouse]\n[ar:NotchMuse Original Sample]\n\n[00:04.20The sea carries distant lights to shore\n[00:75.00]Old piers keep an unfinished echo\n[01:12,50]We follow the tide to find our way\n[00:18.00]Night air turns every window silver\n[00:10.50]Write tomorrow on a softer page\n\n\n';

  const metadataPattern = /^\s*\[(ti|ar|al|by|offset):[^\]]*\]\s*$/i;
  const strictTimestampPattern = /^\d{2,3}:\d{2}\.\d{2}$/;
  const timeLikePattern = /^\d{1,3}:/;

  let fileStem = 'lyrics';
  let lastIssues = [];
  let lastOutput = '';
  let lastByteInfo = null;
  let encodingState = 'UTF-8';
  let validationTimer = 0;

  function setStatus(text) {
    if (typeof tools.setStatus === 'function') tools.setStatus(status, text);
    else status.textContent = text;
  }

  function track(eventName, payload) {
    if (typeof tools.track === 'function') tools.track(eventName, payload);
  }

  function setActionButtons(enabled) {
    autofixButton.disabled = !enabled;
    copyButton.disabled = !enabled || !lastOutput;
    downloadButton.disabled = !enabled || !lastOutput;
  }

  function addIssue(issues, lineNo, type, severity, message, code) {
    issues.push({
      lineNo,
      type,
      severity,
      message,
      code: code || ''
    });
  }

  function getEncodingState(text, byteInfo) {
    if (byteInfo?.utf16) return byteInfo.utf16;
    if (byteInfo?.utf8Bom || String(text).startsWith('\uFEFF')) return 'UTF-8 BOM';
    if (String(text).includes('\uFFFD')) return '可能乱码';
    return 'UTF-8';
  }

  function validateLrc(text, byteInfo = null) {
    const source = String(text || '').replace(/\r\n?/g, '\n');
    const lines = source.split('\n');
    const issues = [];
    const encoding = getEncodingState(source, byteInfo);

    if (byteInfo?.utf16 === 'UTF-16 LE' || byteInfo?.utf16 === 'UTF-16 BE') {
      addIssue(
        issues,
        1,
        'bom_or_encoding',
        'warning',
        isZh
          ? `${encoding} BOM：请转换为 UTF-8 文件。`
          : `${encoding} BOM detected. Convert the file to UTF-8.`,
        lines[0] || ''
      );
    } else if (byteInfo?.utf8Bom || source.startsWith('\uFEFF')) {
      addIssue(issues, 1, 'bom_or_encoding', 'warning', messages.encodingUtf8Bom, lines[0] || '');
    }

    const replacementLine = lines.findIndex(line => line.includes('\uFFFD'));
    if (replacementLine !== -1) {
      addIssue(
        issues,
        replacementLine + 1,
        'bom_or_encoding',
        'warning',
        messages.replacement,
        lines[replacementLine]
      );
    }

    let previousTime = null;

    lines.forEach((line, index) => {
      const lineNo = index + 1;
      const trimmed = line.trim();

      if (trimmed === '') {
        const isLeading = index === 0;
        const isTrailing = index === lines.length - 1;
        const isAdjacentBlank = lines[index - 1]?.trim() === '' || lines[index + 1]?.trim() === '';

        if (isLeading || isTrailing || isAdjacentBlank) {
          addIssue(issues, lineNo, 'extra_blank_lines', 'warning', messages.extraBlank, line);
        }
        return;
      }

      if (metadataPattern.test(line)) return;

      const validTimes = [];
      const bracketTags = [...line.matchAll(/\[([^\]]*)\]/g)];

      for (const match of bracketTags) {
        const content = match[1];

        if (!content.includes(':')) continue;

        if (strictTimestampPattern.test(content)) {
          const [minutes, seconds, fraction] = content.split(/[.:]/).map(Number);

          if (seconds >= 60) {
            addIssue(
              issues,
              lineNo,
              'invalid_timestamp',
              'error',
              messages.invalidTimestamp,
              match[0]
            );
          } else {
            validTimes.push((minutes * 60 + seconds) * 1000 + fraction * 10);
          }
          continue;
        }

        addIssue(
          issues,
          lineNo,
          'invalid_timestamp',
          'error',
          messages.invalidTimestamp,
          match[0]
        );
      }

      const missingBracket = line.match(/\[(\d{1,3}):([^\]\n]*)$/);
      if (missingBracket && !line.includes(']')) {
        addIssue(
          issues,
          lineNo,
          'missing_bracket',
          'error',
          messages.missingBracket,
          missingBracket[0]
        );
      } else if (!bracketTags.length) {
        const malformedTag = line.match(/\[[^\]\n]*:[^\]\n]*\]?/);
        if (malformedTag && !metadataPattern.test(line)) {
          addIssue(
            issues,
            lineNo,
            'invalid_timestamp',
            'error',
            messages.invalidTimestamp,
            malformedTag[0]
          );
        }
      }

      for (const time of validTimes) {
        if (previousTime !== null && time < previousTime) {
          addIssue(
            issues,
            lineNo,
            'out_of_order',
            'error',
            messages.outOfOrder,
            line
          );
          break;
        }
        previousTime = time;
      }
    });

    return {
      issues,
      lines,
      encoding,
      errorCount: issues.filter(issue => issue.severity === 'error').length,
      warningCount: issues.filter(issue => issue.severity === 'warning').length
    };
  }

  function renderSummary(result) {
    summary.textContent = '';

    const badges = [
      [isZh ? '总行数' : 'Lines', result.lines.length],
      [isZh ? '错误' : 'Errors', result.errorCount],
      [isZh ? '警告' : 'Warnings', result.warningCount],
      [isZh ? '编码' : 'Encoding', result.encoding]
    ];

    badges.forEach(([label, value]) => {
      const badge = document.createElement('span');
      badge.className = 'lrcval-badge';
      badge.textContent = `${label}: ${value}`;
      summary.appendChild(badge);
    });
  }

  function renderIssues(issues) {
    issuesList.textContent = '';

    if (!issues.length) {
      const item = document.createElement('li');
      item.className = 'lrcval-item is-ok';
      item.textContent = `✓ ${messages.noIssues}`;
      issuesList.appendChild(item);
      return;
    }

    issues.forEach(issue => {
      const item = document.createElement('li');
      item.className = `lrcval-item is-${issue.severity}`;

      const lineNo = document.createElement('span');
      lineNo.className = 'lrcval-line-no';
      lineNo.textContent = isZh ? `第 ${issue.lineNo} 行` : `Line ${issue.lineNo}`;

      const detail = document.createElement('span');
      detail.className = 'lrcval-detail';
      detail.textContent = `${issue.type} ${issue.message}`;

      const code = document.createElement('code');
      code.className = 'lrcval-code';
      code.textContent = issue.code || ' ';

      item.append(lineNo, detail, code);
      issuesList.appendChild(item);
    });
  }

  function validate({ userAction = false, byteInfo = lastByteInfo } = {}) {
    const source = input.value;
    const result = validateLrc(source, byteInfo);

    lastIssues = result.issues;
    encodingState = result.encoding;
    renderSummary(result);
    renderIssues(result.issues);

    if (!source.trim()) {
      output.value = '';
      lastOutput = '';
      setActionButtons(false);
      setStatus(messages.empty);
      return result;
    }

    setActionButtons(true);
    setStatus(
      result.issues.length
        ? messages.validated(result.errorCount, result.warningCount)
        : messages.valid
    );

    if (userAction) {
      track('tool_success', {
        action: 'validate_lrc',
        line_count: result.lines.length
      });
    }

    return result;
  }

  function parseTimeContent(content) {
    const match = String(content).trim().match(/^(\d{1,3}):(\d{1,3})(?:[.,](\d{1,3}))?$/);
    if (!match) return null;

    let minutes = Number(match[1]);
    let seconds = Number(match[2]);
    let fraction = match[3] ? match[3] : '00';

    if (!Number.isFinite(minutes) || !Number.isFinite(seconds)) return null;

    const fractionValue = Number(fraction.padEnd(2, '0').slice(0, 2));
    const totalSeconds = minutes * 60 + seconds;
    const normalizedMinutes = Math.floor(totalSeconds / 60);
    const normalizedSeconds = totalSeconds % 60;

    return {
      minutes: normalizedMinutes,
      seconds: normalizedSeconds,
      fraction: fractionValue,
      timeMs: (normalizedMinutes * 60 + normalizedSeconds) * 1000 + fractionValue * 10
    };
  }

  function formatTimestamp(time) {
    return `[${String(time.minutes).padStart(2, '0')}:${String(time.seconds).padStart(2, '0')}.${String(time.fraction).padStart(2, '0')}]`;
  }

  function extractLeadingTimestamps(line) {
    let rest = line.trim();
    const timestamps = [];

    while (rest.startsWith('[')) {
      const closed = rest.match(/^\[([^\]]*)\]/);

      if (closed) {
        const parsed = parseTimeContent(closed[1]);

        if (parsed) {
          timestamps.push(parsed);
          rest = rest.slice(closed[0].length);
          continue;
        }

        if (closed[1].includes(':')) {
          rest = rest.slice(closed[0].length);
          continue;
        }

        break;
      }

      const missing = rest.match(/^\[(\d{1,3}):(\d{1,3})(?:[.,](\d{1,3}))?/);

      if (missing) {
        const parsed = parseTimeContent(
          `${missing[1]}:${missing[2]}${missing[3] === undefined ? '' : `.${missing[3]}`}`
        );

        if (parsed) {
          timestamps.push(parsed);
          rest = rest.slice(missing[0].length);
          continue;
        }
      }

      break;
    }

    return {
      timestamps,
      text: rest.trim()
    };
  }

  function autoFixLrc(text) {
    const normalized = String(text || '')
      .replace(/^\uFEFF/, '')
      .replace(/\r\n?/g, '\n');

    const metadata = [];
    const lyricEntries = [];
    const looseLines = [];

    normalized.split('\n').forEach((line, index) => {
      const trimmed = line.trim();

      if (!trimmed) return;

      if (metadataPattern.test(trimmed)) {
        metadata.push(trimmed);
        return;
      }

      const extracted = extractLeadingTimestamps(trimmed);

      if (!extracted.timestamps.length) {
        const withoutBrokenTag = trimmed.replace(/^\[[^\]\n]*\]/, '').trim();
        if (withoutBrokenTag) looseLines.push(withoutBrokenTag);
        return;
      }

      const lyricText = extracted.text;
      if (!lyricText) return;

      extracted.timestamps.forEach(time => {
        lyricEntries.push({
          timeMs: time.timeMs,
          timestamp: formatTimestamp(time),
          text: lyricText,
          index
        });
      });
    });

    lyricEntries.sort((a, b) => a.timeMs - b.timeMs || a.index - b.index);

    const result = [
      ...metadata,
      ...lyricEntries.map(entry => `${entry.timestamp}${entry.text}`),
      ...looseLines
    ];

    return result.length ? `${result.join('\n')}\n` : '';
  }

  function bindHandoffLink(anchor, path, targetTool) {
    if (!anchor) return;
    anchor.href = path;
    anchor.addEventListener('click', () => {
      const syncedLyrics = output.value || input.value;
      if (!syncedLyrics.trim()) return;
      tools.handoff?.send?.({
        fromTool: 'lrc_validator',
        targetTool,
        syncedLyrics
      });
      track('tool_handoff', { target_tool: targetTool });
    });
  }

  function performAutofix() {
    const source = input.value;
    if (!source.trim()) return;

    const result = validate({ userAction: false });
    const fixed = autoFixLrc(source);
    const fixedIssues = result.issues.length;

    output.value = fixed;
    lastOutput = fixed;
    setActionButtons(true);
    copyButton.disabled = !fixed;
    downloadButton.disabled = !fixed;

    setStatus(fixedIssues ? messages.fixed(fixedIssues) : messages.fixedClean);

    track('tool_success', {
      action: 'autofix_lrc',
      line_count: fixed ? fixed.split('\n').filter(Boolean).length : 0
    });
  }

  async function copyOutput() {
    if (!lastOutput) return;

    try {
      await navigator.clipboard.writeText(lastOutput);
      track('tool_copy', { format: 'lrc' });
      if (typeof tools.toast === 'function') tools.toast(messages.copied);
      else setStatus(messages.copied);
    } catch {
      setStatus(messages.copyFailed);
    }
  }

  function downloadOutput() {
    if (!lastOutput) return;

    if (typeof tools.downloadTextFile === 'function') {
      tools.downloadTextFile(`${fileStem || 'lyrics'}.lrc`, lastOutput);
    } else {
      const blob = new Blob([lastOutput], { type: 'text/plain;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `${fileStem || 'lyrics'}.lrc`;
      link.click();
      URL.revokeObjectURL(url);
    }

    track('tool_export', { format: 'lrc' });
  }

  function decodeFile(buffer) {
    const bytes = new Uint8Array(buffer);
    const byteInfo = {
      utf8Bom: bytes[0] === 0xef && bytes[1] === 0xbb && bytes[2] === 0xbf,
      utf16: null
    };

    if (bytes[0] === 0xff && bytes[1] === 0xfe) byteInfo.utf16 = 'UTF-16 LE';
    if (bytes[0] === 0xfe && bytes[1] === 0xff) byteInfo.utf16 = 'UTF-16 BE';

    let encoding = 'utf-8';
    if (byteInfo.utf16 === 'UTF-16 LE') encoding = 'utf-16le';
    if (byteInfo.utf16 === 'UTF-16 BE') encoding = 'utf-16be';

    try {
      return {
        text: new TextDecoder(encoding, { fatal: false }).decode(bytes),
        byteInfo
      };
    } catch {
      return {
        text: String.fromCharCode(...bytes),
        byteInfo
      };
    }
  }

  function loadFile(file) {
    if (!file) return;

    const reader = new FileReader();

    reader.onload = event => {
      const decoded = decodeFile(event.target.result);
      input.value = decoded.text;
      fileStem = file.name.replace(/\.[^.]+$/, '') || 'lyrics';
      lastByteInfo = decoded.byteInfo;

      const result = validate({ userAction: true, byteInfo: decoded.byteInfo });
      setStatus(`${messages.loaded(file.name)} ${status.textContent}`);
    };

    reader.onerror = () => setStatus(messages.failed);
    reader.readAsArrayBuffer(file);
  }

  if (fileInput && dropzone) {
    fileInput.addEventListener('change', () => {
      loadFile(fileInput.files?.[0]);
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
      loadFile(event.dataTransfer?.files?.[0]);
    });
  }

  input.addEventListener('input', () => {
    window.clearTimeout(validationTimer);
    validationTimer = window.setTimeout(() => {
      lastByteInfo = null;
      lastOutput = '';
      output.value = '';
      validate({ userAction: true });
    }, 250);
  });

  sampleButton?.addEventListener('click', () => {
    fileStem = 'lrc-validator-sample';
    lastByteInfo = null;
    input.value = sample;
    lastOutput = '';
    output.value = '';
    validate({ userAction: true });
  });

  clearButton?.addEventListener('click', () => {
    lastByteInfo = null;
    input.value = '';
    output.value = '';
    lastOutput = '';
    lastIssues = [];
    validate({ userAction: true });
  });

  autofixButton.addEventListener('click', performAutofix);
  copyButton.addEventListener('click', copyOutput);
  downloadButton.addEventListener('click', downloadOutput);
  bindHandoffLink(editorLink, isZh ? '/zh/lrc-editor/' : '/lrc-editor/', 'lrc_editor');
  bindHandoffLink(playerLink, isZh ? '/zh/lrc-player/' : '/lrc-player/', 'lrc_player');

  const incoming = tools.handoff?.consume?.('lrc_validator');
  const imported = incoming?.syncedLyrics || incoming?.plainLyrics;

  if (imported) {
    input.value = imported;
    fileStem = incoming.title || 'lyrics';
    validate({ userAction: false });
  } else {
    input.value = sample;
    validate({ userAction: false });
  }

  setActionButtons(Boolean(input.value.trim()));
})();
