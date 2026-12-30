(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);

  const rowsContainer = $('lrced-rows');
  const rawInput = $('lrced-raw-input');
  const output = $('lrced-output');
  const stats = $('lrced-stats');
  const copyButton = $('lrced-copy');
  const downloadButton = $('lrced-download');
  const titleInput = $('lrced-title');
  const artistInput = $('lrced-artist');
  const albumInput = $('lrced-album');
  const offsetInput = $('lrced-offset');
  const dropzone = $('lrced-dropzone');
  const fileInput = $('lrced-file');

  if (!rowsContainer || !rawInput || !output || !stats) return;

  const sample = isZh
    ? [
        '[ti:夜航灯塔]',
        '[ar:NotchMuse 原创示例]',
        '[al:本地歌词工具]',
        '[00:00.50]海风把城市的灯光吹向远方',
        '[00:04.20]旧码头留下安静的回声',
        '[00:08.10]每一次呼吸都跟着潮汐发亮',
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
        '[00:08.10]Every breath is turning with the tide',
        '[00:12.40]We find our way beneath the midnight glow',
        '[00:16.80]Let unfinished melodies cross the room',
        '[00:21.00]Write tomorrow on a softer page'
      ].join('\n');

  const messages = isZh
    ? {
        empty: '请输入或导入 LRC 内容。',
        invalid: '未检测到有效的 LRC 时间戳。',
        invalidTimestamp: '时间戳格式无效，请使用 00:12.34。',
        ready: count => `已加载 ${count} 行歌词。`,
        edited: count => `已更新 ${count} 行歌词。`,
        copied: '已复制 LRC 内容。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。',
        handoff: from => (from === 'lrc_generator' ? '已从 LRC 歌词生成器加载打点结果。' : '已从纯文本歌词转 LRC 加载草稿。'),
        emptyRow: '暂无歌词行。'
      }
    : {
        empty: 'Enter or import LRC content.',
        invalid: 'No valid LRC timestamps were found.',
        invalidTimestamp: 'Invalid timestamp. Use a format such as 00:12.34.',
        ready: count => `Loaded ${count} lyric lines.`,
        edited: count => `Updated ${count} lyric lines.`,
        copied: 'LRC copied.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.',
        handoff: from => (from === 'lrc_generator' ? 'Synced lyrics loaded from LRC Generator.' : 'Draft loaded from Lyrics to LRC.'),
        emptyRow: 'No lyric rows.'
      };

  const timePattern = /^\d{1,3}:[0-5]\d(?:[.:]\d{1,3})?$/;
  const parsePattern = /\[(\d{1,3}):([0-5]\d)(?:[.:](\d{1,3}))?\]/g;
  const metadataPattern = /^\s*\[(ti|ar|al|by|offset|re|ve|length):([^\]]*)\]\s*$/i;

  let rows = [];
  let fileStem = 'lyrics';
  let lastResult = '';
  let successReported = false;
  let userHasEdited = false;
  let cumulativeShiftMs = 0;
  let shiftStartIndex = 0;
  let lastCheckedIndex = null;
  const selectedIndices = new Set();
  const shiftOrigins = new WeakMap();
  const rowAppliedShifts = new WeakMap();

  function notify(text) {
    if (window.NotchMuseTools?.showToast) window.NotchMuseTools?.showToast(text);
    else tools.toast?.(text);
  }

  function firstTimedRow() {
    return rows.find(row => parseTime(row.time) !== null && row.text.trim());
  }

  function updateShiftScope() {
    rowsContainer.querySelectorAll('.lrced-row').forEach((row, index) => {
      row.classList.toggle('is-shift-target', shiftStartIndex > 0 && index >= shiftStartIndex);
    });
    const scope = $('lrced-shift-scope');
    const reset = $('lrced-scope-reset');
    if (scope) {
      scope.textContent = shiftStartIndex > 0
        ? (isZh ? `作用范围：从第 ${shiftStartIndex + 1} 行起（共 ${rows.length - shiftStartIndex} 行）` : `Scope: from row ${shiftStartIndex + 1} onward (${rows.length - shiftStartIndex} rows)`)
        : (isZh ? '作用范围：全部行' : 'Scope: all rows');
    }
    if (reset) reset.hidden = shiftStartIndex === 0;
  }

  function updateBatchDeleteButton() {
    const button = $('lrced-batch-delete');
    if (!button) return;
    button.textContent = isZh ? `删除所选 (${selectedIndices.size})` : `Delete selected (${selectedIndices.size})`;
    button.hidden = selectedIndices.size === 0;
  }

  function updateShiftInfo() {
    const first = shiftStartIndex > 0 ? rows[shiftStartIndex] : firstTimedRow();
    const label = $('lrced-first-line');
    const badge = $('lrced-cumulative');
    if (label) label.textContent = first ? `${first.time} · ${first.text}` : '—';
    if (badge) badge.textContent = (isZh ? '已累计偏移：' : 'Total offset: ')
      + (cumulativeShiftMs > 0 ? '+' : '') + (cumulativeShiftMs / 1000).toFixed(2) + 's';
  }

  function setStatus(text, state = 'idle') {
    stats.dataset.state = state;
    if (typeof tools.setStatus === 'function') tools.setStatus(stats, text);
    else stats.textContent = text;
  }

  function setButtons(enabled) {
    if (copyButton) copyButton.disabled = !enabled;
    if (downloadButton) downloadButton.disabled = !enabled;
  }

  function fractionToMs(value) {
    if (!value) return 0;
    if (value.length === 1) return Number(value) * 100;
    if (value.length === 2) return Number(value) * 10;
    return Number(value.slice(0, 3));
  }

  function parseTime(value) {
    const match = String(value).match(/^(\d{1,3}):([0-5]\d)(?:[.:](\d{1,3}))?$/);
    if (!match) return null;
    return (Number(match[1]) * 60 + Number(match[2])) * 1000 + fractionToMs(match[3]);
  }

  function formatTime(ms) {
    const value = Math.max(0, Math.round(ms));
    const minutes = Math.floor(value / 60000);
    const seconds = Math.floor((value % 60000) / 1000);
    const centiseconds = Math.floor((value % 1000) / 10);
    return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}.${String(centiseconds).padStart(2, '0')}`;
  }

  function parseLrc(text) {
    const parsedRows = [];
    const metadata = {};

    for (const sourceRow of String(text || '').replace(/\r\n?/g, '\n').split('\n')) {
      const metadataMatch = sourceRow.match(metadataPattern);
      if (metadataMatch) {
        metadata[metadataMatch[1].toLowerCase()] = metadataMatch[2].trim();
        continue;
      }

      parsePattern.lastIndex = 0;
      const tags = [...sourceRow.matchAll(parsePattern)];
      if (!tags.length) continue;

      const lyric = sourceRow.replace(parsePattern, '').trim();
      for (const tag of tags) {
        parsedRows.push({
          timeMs: (Number(tag[1]) * 60 + Number(tag[2])) * 1000 + fractionToMs(tag[3]),
          text: lyric
        });
      }
    }

    parsedRows.sort((a, b) => a.timeMs - b.timeMs);
    return { rows: parsedRows, metadata };
  }

  function readRowsFromDom() {
    return [...rowsContainer.querySelectorAll('.lrced-row')].map(row => ({
      time: row.querySelector('.lrced-time-input')?.value.trim() || '',
      text: row.querySelector('.lrced-text-input')?.value || '',
      origin: shiftOrigins.get(row),
      appliedShiftMs: rowAppliedShifts.get(row) || 0
    }));
  }

  function renderRows() {
    rowsContainer.replaceChildren();

    rows.forEach((row, index) => {
      const item = document.createElement('div');
      item.className = 'lrced-row';
      item.dataset.index = String(index);
      item.classList.toggle('is-shift-target', shiftStartIndex > 0 && index >= shiftStartIndex);
      if (row.origin !== undefined) shiftOrigins.set(item, row.origin);
      rowAppliedShifts.set(item, row.appliedShiftMs || 0);

      const select = document.createElement('input');
      select.type = 'checkbox';
      select.className = 'lrced-select-box';
      select.checked = selectedIndices.has(index);
      select.setAttribute('aria-label', isZh ? `选择第 ${index + 1} 行` : `Select line ${index + 1}`);

      const number = document.createElement('span');
      number.className = 'lrced-row-number';
      number.textContent = String(index + 1);

      const time = document.createElement('input');
      time.className = 'lrced-time-input';
      time.value = row.time;
      time.setAttribute('aria-label', isZh ? `第 ${index + 1} 行时间戳` : `Timestamp for line ${index + 1}`);

      const controls = document.createElement('div');
      controls.className = 'lrced-time-controls';

      [
        ['-0.5s', -500],
        ['-0.1s', -100],
        ['+0.1s', 100],
        ['+0.5s', 500]
      ].forEach(([label, delta]) => {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = label;
        button.dataset.delta = String(delta);
        button.className = 'lrced-nudge-btn';
        controls.append(button);
      });

      const text = document.createElement('input');
      text.className = 'lrced-text-input';
      text.value = row.text;
      text.setAttribute('aria-label', isZh ? `第 ${index + 1} 行歌词` : `Lyrics for line ${index + 1}`);

      const actions = document.createElement('div');
      actions.className = 'lrced-row-actions';

      const insert = document.createElement('button');
      insert.type = 'button';
      insert.className = 'lrced-insert-btn';
      insert.textContent = isZh ? '下方插行' : 'Insert below';

      const remove = document.createElement('button');
      remove.type = 'button';
      remove.className = 'lrced-delete-btn';
      remove.textContent = isZh ? '删除行' : 'Delete';

      const fromHere = document.createElement('button');
      fromHere.type = 'button';
      fromHere.className = 'lrced-from-here-btn';
      fromHere.textContent = isZh ? '从此行起' : 'From here';
      fromHere.setAttribute('aria-pressed', String(shiftStartIndex === index));

      controls.append(
        ...controls.querySelectorAll('button')
      );
      actions.append(insert, fromHere, remove);
      item.append(select, number, time, controls, text, actions);
      rowsContainer.append(item);
    });
    updateShiftScope();
    updateBatchDeleteButton();
  }

  function validateRows() {
    let valid = rows.length > 0;

    rowsContainer.querySelectorAll('.lrced-row').forEach(row => {
      const input = row.querySelector('.lrced-time-input');
      const isValid = timePattern.test(input.value.trim());
      input.classList.toggle('is-invalid', !isValid);
      if (!isValid) valid = false;
    });

    return valid;
  }

  function metadataLine(tag, value) {
    return value.trim() ? `[${tag}:${value.trim()}]` : '';
  }

  function updateOutput({ userAction = false } = {}) {
    rows = readRowsFromDom();
    updateShiftInfo();
    output.value = '';
    lastResult = '';

    if (!validateRows()) {
      setButtons(false);
      setStatus(rows.length ? messages.invalidTimestamp : messages.emptyRow, 'error');

      if (userAction) {
        tools.track('tool_error', {
          error_code: rows.length ? 'invalid_timestamp' : 'invalid_lrc'
        });
      }
      return false;
    }

    const metadata = [
      metadataLine('ti', titleInput?.value || ''),
      metadataLine('ar', artistInput?.value || ''),
      metadataLine('al', albumInput?.value || ''),
      Number.isFinite(Number(offsetInput?.value)) && offsetInput?.value.trim() !== ''
        ? `[offset:${Math.trunc(Number(offsetInput.value))}]`
        : ''
    ].filter(Boolean);

    lastResult = [
      ...metadata,
      ...rows.map(row => `[${row.time}]${row.text}`)
    ].join('\n') + '\n';

    output.value = lastResult;
    setButtons(true);
    setStatus(userAction ? messages.edited(rows.length) : messages.ready(rows.length), 'ok');

    if (userAction && !successReported) {
      tools.track('tool_success', {
        action: 'edit_lrc',
        line_count: rows.length
      });
      successReported = true;
    }

    return true;
  }

  function loadLrc(text, userAction = true) {
    const parsed = parseLrc(text);
    const hasTimestamp = parsed.rows.length > 0;
    cumulativeShiftMs = 0;
    shiftStartIndex = 0;
    selectedIndices.clear();
    lastCheckedIndex = null;
    lastResult = '';

    if (!hasTimestamp) {
      rows = [];
      renderRows();
      updateShiftInfo();
      output.value = '';
      setButtons(false);
      setStatus(messages.invalid, 'error');
      if (userAction) tools.track('tool_error', { error_code: 'invalid_lrc' });
      return;
    }

    rows = parsed.rows.map(row => ({
      time: formatTime(row.timeMs),
      text: row.text
    }));

    if (titleInput && parsed.metadata.ti !== undefined) titleInput.value = parsed.metadata.ti;
    if (artistInput && parsed.metadata.ar !== undefined) artistInput.value = parsed.metadata.ar;
    if (albumInput && parsed.metadata.al !== undefined) albumInput.value = parsed.metadata.al;
    if (offsetInput && parsed.metadata.offset !== undefined) offsetInput.value = parsed.metadata.offset;

    renderRows();
    successReported = false;
    userHasEdited = userAction;
    updateOutput({ userAction });
  }

  function applyShift(shift) {
    if (!Number.isSafeInteger(shift) || !Number.isSafeInteger(cumulativeShiftMs + shift)) return false;
    rows = readRowsFromDom();
    if (!validateRows()) {
      setStatus(rows.length ? messages.invalidTimestamp : messages.emptyRow, 'error');
      return false;
    }

    for (let index = shiftStartIndex; index < rows.length; index += 1) {
      const row = rows[index];
      const current = parseTime(row.time);
      if (current === null) continue;
      if (row.origin === undefined) row.origin = current;
      row.time = formatTime(Math.max(0, current + shift));
      row.appliedShiftMs = (row.appliedShiftMs || 0) + shift;
    }
    cumulativeShiftMs += shift;
    renderRows();
    userHasEdited = true;
    return updateOutput({ userAction: true });
  }

  function sortRows() {
    rows = readRowsFromDom()
      .sort((a, b) => (parseTime(a.time) ?? 0) - (parseTime(b.time) ?? 0));
    shiftStartIndex = 0;
    selectedIndices.clear();
    lastCheckedIndex = null;

    renderRows();
    userHasEdited = true;
    updateOutput({ userAction: true });
  }

  function cleanRows() {
    rows = readRowsFromDom().filter(row => row.text.trim());
    shiftStartIndex = Math.min(shiftStartIndex, Math.max(rows.length - 1, 0));
    selectedIndices.clear();
    lastCheckedIndex = null;
    renderRows();
    userHasEdited = true;
    updateOutput({ userAction: true });
  }

  function stripCredits() {
    const creditPattern = /^\s*(?:作词|作曲|编曲|词曲|填词|谱曲|制作人|监制|混音|母带|录音|吉他|贝斯|鼓|弦乐|和声|出品|发行|策划|统筹|文案|封面|OP|SP|Lyricist|Lyrics\s*by|Composer|Composed\s*by|Arranger|Arranged\s*by|Producer|Produced\s*by|Mixed\s*by|Mastered\s*by|Vocal|Guitar|Bass|Drums)\s*[:：/／\-—]/i;
    const shortCreditPattern = /^\s*词\s*[:：]|^\s*曲\s*[:：]/;
    rows = readRowsFromDom();
    const originalCount = rows.length;
    rows = rows.filter(row => !creditPattern.test(row.text) && !shortCreditPattern.test(row.text));
    const removed = originalCount - rows.length;
    selectedIndices.clear();
    lastCheckedIndex = null;
    renderRows();
    userHasEdited = true;
    updateOutput({ userAction: true });
    notify(removed ? (isZh ? `已移除 ${removed} 行词曲制作信息` : `Removed ${removed} credit lines`) : (isZh ? '未发现词曲制作信息行' : 'No credit lines found'));
  }

  function addRow(index = rows.length - 1) {
    rows = readRowsFromDom();
    const atIndex = index + 1;
    const previousTime = rows[index] ? parseTime(rows[index].time) : 0;
    const newRow = {
      time: formatTime((previousTime ?? 0) + 3000),
      text: '',
      appliedShiftMs: 0
    };

    if (atIndex <= shiftStartIndex && shiftStartIndex > 0) shiftStartIndex += 1;
    const nextSelected = [...selectedIndices].map(i => (i >= atIndex ? i + 1 : i));
    selectedIndices.clear();
    nextSelected.forEach(i => selectedIndices.add(i));
    if (lastCheckedIndex !== null && lastCheckedIndex >= atIndex) lastCheckedIndex += 1;
    rows.splice(atIndex, 0, newRow);
    renderRows();
    userHasEdited = true;
    updateOutput({ userAction: true });

    rowsContainer.querySelectorAll('.lrced-row')[index + 1]
      ?.querySelector('.lrced-text-input')
      ?.focus();
  }

  function removeRow(index) {
    rows = readRowsFromDom();
    rows.splice(index, 1);
    if (index < shiftStartIndex) shiftStartIndex -= 1;
    if (rows.length === 0 || shiftStartIndex >= rows.length) shiftStartIndex = 0;
    const nextSelected = [...selectedIndices].filter(i => i !== index).map(i => (i > index ? i - 1 : i));
    selectedIndices.clear();
    nextSelected.forEach(i => selectedIndices.add(i));
    if (lastCheckedIndex === index) lastCheckedIndex = null;
    else if (lastCheckedIndex !== null && lastCheckedIndex > index) lastCheckedIndex -= 1;
    renderRows();
    userHasEdited = true;
    updateOutput({ userAction: true });
  }

  async function copyOutput() {
    if (!lastResult) return;

    try {
      await navigator.clipboard.writeText(lastResult);
      tools.track('tool_copy', { format: 'lrc', line_count: rows.length });
      tools.toast(messages.copied);
    } catch {
      tools.track('tool_error', { error_code: 'clipboard' });
      setStatus(isZh ? '复制失败，请手动复制输出内容。' : 'Copy failed. Select the output and copy it manually.', 'error');
    }
  }

  function downloadOutput() {
    if (!lastResult) return;

    tools.downloadTextFile(`${tools.fileStem(fileStem)}.lrc`, lastResult);
    tools.track('tool_export', { format: 'lrc', line_count: rows.length });
  }

  function readFile(file) {
    if (!file) return;

    const reader = new FileReader();
    reader.onload = event => {
      fileStem = file.name.replace(/\.[^.]+$/, '') || 'lyrics';
      loadLrc(String(event.target.result || ''), true);
      setStatus(`${messages.loaded(file.name)} ${stats.textContent}`, stats.dataset.state);
    };
    reader.onerror = () => setStatus(messages.failed, 'error');
    reader.readAsText(file);
  }

  rowsContainer.addEventListener('input', event => {
    if (
      event.target.matches('.lrced-time-input') ||
      event.target.matches('.lrced-text-input')
    ) {
      if (event.target.matches('.lrced-time-input')) shiftOrigins.delete(event.target.closest('.lrced-row'));
      userHasEdited = true;
      updateOutput({ userAction: true });
    }
  });

  rowsContainer.addEventListener('click', event => {
    const rowElement = event.target.closest('.lrced-row');
    if (!rowElement) return;

    const index = Number(rowElement.dataset.index);
    const checkbox = event.target.closest('.lrced-select-box');
    if (checkbox) {
      const start = event.shiftKey && lastCheckedIndex !== null ? Math.min(lastCheckedIndex, index) : index;
      const end = event.shiftKey && lastCheckedIndex !== null ? Math.max(lastCheckedIndex, index) : index;
      if (event.shiftKey && lastCheckedIndex !== null) {
        for (let current = start; current <= end; current += 1) {
          if (checkbox.checked) selectedIndices.add(current);
          else selectedIndices.delete(current);
          rowsContainer.querySelector(`.lrced-row[data-index="${current}"] .lrced-select-box`).checked = checkbox.checked;
        }
      } else if (checkbox.checked) {
        selectedIndices.add(index);
      } else {
        selectedIndices.delete(index);
      }
      lastCheckedIndex = index;
      updateBatchDeleteButton();
      return;
    }

    const fromHere = event.target.closest('.lrced-from-here-btn');
    if (fromHere) {
      shiftStartIndex = shiftStartIndex === index ? 0 : index;
      updateShiftScope();
      notify(shiftStartIndex ? (isZh ? `已选择从第 ${index + 1} 行起整体平移` : `Shifts now apply from row ${index + 1} onward`) : (isZh ? '已恢复全部行平移' : 'Shifts now apply to all rows'));
      return;
    }

    const nudge = event.target.closest('.lrced-nudge-btn');

    if (nudge) {
      shiftOrigins.delete(rowElement);
      const current = parseTime(rowElement.querySelector('.lrced-time-input').value) ?? 0;
      rowElement.querySelector('.lrced-time-input').value = formatTime(
        Math.max(0, current + Number(nudge.dataset.delta))
      );
      userHasEdited = true;
      updateOutput({ userAction: true });
      return;
    }

    if (event.target.closest('.lrced-insert-btn')) {
      addRow(index);
      return;
    }

    if (event.target.closest('.lrced-delete-btn')) {
      removeRow(index);
    }
  });

  $('lrced-load-btn')?.addEventListener('click', () => {
    fileStem = 'lyrics';
    loadLrc(rawInput.value, true);
  });

  $('lrced-apply-shift')?.addEventListener('click', () => applyShift(Math.round(Number($('lrced-shift-ms')?.value))));
  document.querySelectorAll('[data-lrced-quick-shift]').forEach(button => {
    button.addEventListener('click', () => applyShift(Number(button.dataset.lrcedQuickShift)));
  });
  for (const [direction, sign] of [['minus', -1], ['plus', 1]]) {
    $(`lrced-custom-${direction}`)?.addEventListener('click', () => {
      const step = Math.round(Number($('lrced-custom-sec')?.value) * 1000);
      if (step > 0) applyShift(sign * step);
    });
  }
  $('lrced-shift-reset')?.addEventListener('click', () => {
    rows = readRowsFromDom();
    for (const row of rows) {
      if (row.appliedShiftMs || row.origin !== undefined) {
        const current = parseTime(row.time);
        const restored = row.origin !== undefined
          ? row.origin
          : (current === null ? current : current - row.appliedShiftMs);
        if (restored !== null) row.time = formatTime(Math.max(0, restored));
      }
      row.appliedShiftMs = 0;
      row.origin = undefined;
    }
    cumulativeShiftMs = 0;
    renderRows();
    userHasEdited = true;
    updateOutput({ userAction: true });
  });
  $('lrced-scope-reset')?.addEventListener('click', () => {
    shiftStartIndex = 0;
    updateShiftScope();
    notify(isZh ? '已恢复全部行平移' : 'Shifts now apply to all rows');
  });
  $('lrced-anchor-apply')?.addEventListener('click', () => {
    const first = shiftStartIndex > 0 ? rows[shiftStartIndex] : firstTimedRow();
    if (!first) return notify(messages.invalid);
    const value = $('lrced-anchor-target')?.value.trim() || '';
    const targetMs = /^(?:\d+(?:\.\d+)?|\.\d+)$/.test(value)
      ? Math.round(Number(value) * 1000) : parseTime(value);
    if (!Number.isSafeInteger(targetMs)) return notify(isZh ? '请输入有效时间，例如 00:43.50 或 43.5。' : 'Enter a time such as 00:43.50 or 43.5.');
    const firstMs = parseTime(first.time);
    const baseline = first.origin !== undefined ? first.origin : (firstMs - cumulativeShiftMs);
    const desiredTotal = targetMs - baseline;
    if (applyShift(desiredTotal - cumulativeShiftMs)) notify(isZh ? '已按首句对齐全曲。' : 'Lyrics aligned to the first line.');
  });
  $('lrced-sort-btn')?.addEventListener('click', sortRows);
  $('lrced-clean-btn')?.addEventListener('click', cleanRows);
  $('lrced-strip-credits')?.addEventListener('click', stripCredits);
  $('lrced-batch-delete')?.addEventListener('click', () => {
    const count = selectedIndices.size;
    if (!count) return;
    rows = readRowsFromDom().filter((row, index) => !selectedIndices.has(index));
    selectedIndices.clear();
    lastCheckedIndex = null;
    shiftStartIndex = Math.min(shiftStartIndex, Math.max(rows.length - 1, 0));
    renderRows();
    userHasEdited = true;
    updateOutput({ userAction: true });
    notify(isZh ? `已删除 ${count} 行` : `Deleted ${count} rows`);
  });
  $('lrced-add-row-btn')?.addEventListener('click', () => addRow());

  [titleInput, artistInput, albumInput, offsetInput]
    .filter(Boolean)
    .forEach(node => node.addEventListener('input', () => {
      userHasEdited = true;
      updateOutput({ userAction: true });
    }));

  $('lrced-sample')?.addEventListener('click', () => {
    fileStem = 'midnight-lighthouse';
    rawInput.value = sample;
    loadLrc(sample, true);
  });

  $('lrced-clear')?.addEventListener('click', () => {
    rows = [];
    cumulativeShiftMs = 0;
    shiftStartIndex = 0;
    selectedIndices.clear();
    lastCheckedIndex = null;
    lastResult = '';
    updateShiftInfo();
    rawInput.value = '';
    output.value = '';
    renderRows();
    setButtons(false);
    setStatus(messages.empty, 'error');
    tools.track('tool_error', { error_code: 'empty_input' });
  });

  copyButton?.addEventListener('click', copyOutput);
  downloadButton?.addEventListener('click', downloadOutput);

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

  let lookup;
  try {
    const key = 'notchmuse_lrc_handoff';
    const stored = sessionStorage.getItem(key);
    if (stored !== null) {
      sessionStorage.removeItem(key);
      lookup = JSON.parse(stored);
    }
  } catch {
    // Storage may be unavailable or contain malformed JSON.
  }
  const fromLookup = typeof lookup?.text === 'string' && lookup.text.trim();
  const incoming = fromLookup ? null : tools.handoff?.consume('lrc_editor');

  if (fromLookup) {
    rawInput.value = lookup.text;
    if (titleInput) titleInput.value = lookup.title || '';
    if (artistInput) artistInput.value = lookup.artist || '';
    loadLrc(lookup.text, false);
    if (rows.length) notify(isZh ? '已载入来自歌词查找页的歌词' : 'Loaded lyrics from Lyrics Lookup');
  } else if (incoming?.syncedLyrics) {
    if (titleInput) titleInput.value = incoming.title || '';
    if (artistInput) artistInput.value = incoming.artist || '';
    if (albumInput) albumInput.value = incoming.album || '';
    rawInput.value = incoming.syncedLyrics;
    loadLrc(incoming.syncedLyrics, false);
    tools.toast(messages.handoff(incoming.fromTool));
  } else {
    rawInput.value = sample;
    loadLrc(sample, false);
  }
})();
