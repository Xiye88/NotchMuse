(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  if (!tools) return;

  const isZh = document.documentElement.lang === 'zh-Hans';
  const $ = id => document.getElementById(id);
  const input = $('pdf-input');
  const preview = $('pdf-preview');
  const status = $('pdf-status');
  const downloadButton = $('pdf-download');
  const printButton = $('pdf-print');
  const titleInput = $('pdf-title');
  const artistInput = $('pdf-artist');
  const stripInput = $('pdf-strip-lrc');
  const paperInput = $('pdf-paper');
  const fontSizeInput = $('pdf-font-size');
  const columnsInput = $('pdf-columns');
  const pageNumbersInput = $('pdf-page-numbers');
  const dropzone = $('pdf-dropzone');
  const fileInput = $('pdf-file');

  if (!input || !preview || !status) return;

  const FONT_STACK = '"PingFang SC", "Hiragino Sans GB", "Microsoft YaHei", "Noto Sans CJK SC", -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif';

  const sampleLines = isZh
    ? [
        '夜航灯塔 · Midnight Lighthouse',
        '原创双语歌词排版示例',
        '海风把城市的灯光吹向远方',
        'The sea carries city lights away',
        '旧码头留下安静的回声',
        'Old piers keep every quiet echo',
        '每一朵浪花都记得归途',
        'Every wave remembers where it came from',
        '我们在夜色里听见城市呼吸',
        'We hear the city breathing in the dark',
        '把未说完的话写进清晨的风',
        'Write the words we never finished',
        '让旋律慢慢穿过窗',
        'Let the melody cross the room',
        '当第一束光落在海面',
        'When the first light reaches the sea',
        '我们仍然向着明天歌唱',
        'We keep singing toward tomorrow',
        '',
        '潮汐把远方的灯光带回岸边',
        'The tide brings distant lights back to shore',
        '月光沿着屋檐缓慢流淌',
        'Moonlight moves slowly along the roof',
        '每一次呼吸都跟着潮汐发亮',
        'Every breath is turning with the tide',
        '我们在沉默中找到节拍',
        'We find the rhythm inside the silence',
        '把漂泊写成一首温柔的歌',
        'Turn the drifting into a gentle song',
        '让远方不再只是远方',
        'Let the distance become close again',
        '星星在水面交换微小的秘密',
        'Stars trade tiny secrets on the water',
        '而我们把名字留在风里',
        'And we leave our names inside the wind',
        '',
        '如果明天仍然有雨',
        'If tomorrow still arrives with rain',
        '就让窗边的灯继续亮着',
        'Let the window light remain awake',
        '如果道路通向更远的海',
        'If the road leads to a farther sea',
        '请记得我们曾经并肩',
        'Remember that we once stood side by side',
        '每一次离开都带着回声',
        'Every departure carries an echo',
        '每一次归来都有新的光',
        'Every return brings another light',
        '愿未完成的旋律继续生长',
        'May unfinished melodies continue growing',
        '愿安静的心保持清醒',
        'May quiet hearts remain awake',
        '我们在午夜互相照亮',
        'At midnight we illuminate each other',
        '直到天边出现第一道蓝',
        'Until the first blue reaches the sky',
        '',
        '海风把城市的灯光吹向远方',
        'The sea carries city lights away',
        '我们在夜色里听见城市呼吸',
        'We hear the city breathing in the dark',
        '把明天写在温柔的纸上',
        'Write tomorrow on a softer page'
      ]
    : [
        'Midnight Lighthouse',
        'An original bilingual layout sample',
        'The sea carries city lights away',
        '海风把城市的灯光吹向远方',
        'Old piers keep every quiet echo',
        '旧码头留下安静的回声',
        'Every wave remembers where it came from',
        '每一朵浪花都记得归途',
        'We hear the city breathing in the dark',
        '我们在夜色里听见城市呼吸',
        'Write the words we never finished',
        '把未说完的话写进清晨的风',
        'Let the melody cross the room',
        '让旋律慢慢穿过窗',
        'When the first light reaches the sea',
        '当第一束光落在海面',
        'We keep singing toward tomorrow',
        '我们仍然向着明天歌唱',
        '',
        'The tide brings distant lights back to shore',
        '潮汐把远方的灯光带回岸边',
        'Moonlight moves slowly along the roof',
        '月光沿着屋檐缓慢流淌',
        'Every breath is turning with the tide',
        '每一次呼吸都跟着潮汐发亮',
        'We find the rhythm inside the silence',
        '我们在沉默中找到节拍',
        'Turn the drifting into a gentle song',
        '把漂泊写成一首温柔的歌',
        'Let the distance become close again',
        '让远方不再只是远方',
        'Stars trade tiny secrets on the water',
        '星星在水面交换微小的秘密',
        'And we leave our names inside the wind',
        '而我们把名字留在风里',
        '',
        'If tomorrow still arrives with rain',
        '如果明天仍然有雨',
        'Let the window light remain awake',
        '就让窗边的灯继续亮着',
        'If the road leads to a farther sea',
        '如果道路通向更远的海',
        'Remember that we once stood side by side',
        '请记得我们曾经并肩',
        'Every departure carries an echo',
        '每一次离开都带着回声',
        'Every return brings another light',
        '每一次归来都有新的光',
        'May unfinished melodies continue growing',
        '愿未完成的旋律继续生长',
        'May quiet hearts remain awake',
        '愿安静的心保持清醒',
        'At midnight we illuminate each other',
        '我们在午夜互相照亮',
        'Until the first blue reaches the sky',
        '直到天边出现第一道蓝',
        '',
        'The sea carries city lights away',
        '海风把城市的灯光吹向远方',
        'We hear the city breathing in the dark',
        '我们在夜色里听见城市呼吸',
        'Write tomorrow on a softer page',
        '把明天写在温柔的纸上'
      ];

  const sample = sampleLines.join('\n');

  const messages = isZh
    ? {
        empty: '请输入歌词，或取消去除时间标签后再试。',
        ready: (pages, lines) => `已排版 ${pages} 页 · 共 ${lines} 行`,
        copied: 'PDF 已准备下载。',
        loaded: name => `已加载文件：${name}`,
        failed: '文件读取失败。'
      }
    : {
        empty: 'Enter lyrics, or disable timestamp removal and try again.',
        ready: (pages, lines) => `${pages} pages · ${lines} lines ready`,
        copied: 'PDF is ready to download.',
        loaded: name => `Loaded file: ${name}`,
        failed: 'Unable to read the file.'
      };

  let canvases = [];
  let fileStem = 'lyrics';
  let hasRenderedUserContent = false;
  let successReported = false;
  let errorReported = false;

  function cleanInput(text) {
    let value = String(text || '').replace(/\r\n?/g, '\n');

    if (stripInput?.checked) {
      value = value
        .replace(/^\s*\[(?:ti|ar|al|by|offset|re|ve|length):[^\]]*\]\s*$/gim, '')
        .replace(/\[\d{1,3}:\d{2}(?:[.:]\d{1,3})?\]/g, '')
        .replace(/<\d{1,3}:\d{2}(?:[.:]\d{1,3})?>/g, '');
    }

    return value
      .split('\n')
      .map(line => line.trimEnd())
      .join('\n')
      .trim();
  }

  function getPageSize() {
    return paperInput?.value === 'letter'
      ? { width: 612, height: 792 }
      : { width: 595.28, height: 841.89 };
  }

  function getFontSize() {
    return { sm: 9, md: 11, lg: 14 }[fontSizeInput?.value || 'md'];
  }

  function tokenizeForWrap(text) {
    const tokens = [];
    let word = '';

    const flush = () => {
      if (word) {
        tokens.push(word);
        word = '';
      }
    };

    for (const char of text) {
      const isLatin = /[A-Za-z0-9]/.test(char);
      if (isLatin) {
        word += char;
      } else {
        flush();
        tokens.push(char);
      }
    }

    flush();
    return tokens;
  }

  function wrapLine(ctx, text, maxWidth) {
    if (!text) return [''];

    const tokens = tokenizeForWrap(text);
    const lines = [];
    let current = '';

    for (const token of tokens) {
      const candidate = current + token;
      if (current && ctx.measureText(candidate).width > maxWidth) {
        lines.push(current.trimEnd());
        current = token.trimStart();

        if (ctx.measureText(current).width > maxWidth) {
          let fragment = '';
          for (const char of current) {
            if (fragment && ctx.measureText(fragment + char).width > maxWidth) {
              lines.push(fragment);
              fragment = char;
            } else {
              fragment += char;
            }
          }
          current = fragment;
        }
      } else {
        current = candidate;
      }
    }

    if (current || !lines.length) lines.push(current.trimEnd());
    return lines;
  }

  function drawPage(canvas, pageLines, pageNumber, totalPages, size, layout) {
    const scale = 2;
    const ctx = canvas.getContext('2d');
    const width = Math.round(size.width * scale);
    const height = Math.round(size.height * scale);

    canvas.width = width;
    canvas.height = height;
    canvas.style.width = '100%';
    canvas.style.height = 'auto';

    ctx.fillStyle = '#ffffff';
    ctx.fillRect(0, 0, width, height);
    ctx.textBaseline = 'top';
    ctx.font = `${layout.fontSize * scale}px ${FONT_STACK}`;
    ctx.fillStyle = '#202020';

    const left = layout.margin * scale;
    const top = layout.margin * scale;
    const right = width - left;
    const bottom = height - layout.margin * scale - (layout.pageNumbers ? 24 * scale : 0);
    const columnGap = 28 * scale;
    const columnWidth = layout.columns === 2
      ? (right - left - columnGap) / 2
      : right - left;
    const lineHeight = layout.lineHeight * scale;

    let column = 0;
    let x = left;
    let y = top;

    if (pageNumber === 1) {
      if (layout.title) {
        ctx.font = `700 ${22 * scale}px ${FONT_STACK}`;
        ctx.fillStyle = '#171717';
        ctx.fillText(layout.title, left, y);
        y += 32 * scale;
      }

      if (layout.artist) {
        ctx.font = `${12 * scale}px ${FONT_STACK}`;
        ctx.fillStyle = '#777777';
        ctx.fillText(layout.artist, left, y);
        y += 24 * scale;
      }

      if (layout.title || layout.artist) {
        ctx.strokeStyle = '#d8d8d8';
        ctx.lineWidth = scale;
        ctx.beginPath();
        ctx.moveTo(left, y);
        ctx.lineTo(right, y);
        ctx.stroke();
        y += 20 * scale;
      }
    }

    ctx.font = `${layout.fontSize * scale}px ${FONT_STACK}`;
    ctx.fillStyle = '#202020';

    for (const line of pageLines) {
      if (line === '') {
        y += lineHeight * 0.65;
      } else {
        ctx.fillText(line, x, y, columnWidth);
        y += lineHeight;
      }

      if (y + lineHeight > bottom) {
        column += 1;
        if (column >= layout.columns) break;
        x = left + column * (columnWidth + columnGap);
        y = layout.margin * scale;
      }
    }

    if (layout.pageNumbers) {
      ctx.font = `${9 * scale}px ${FONT_STACK}`;
      ctx.fillStyle = '#777777';
      const label = isZh
        ? `第 ${pageNumber} / ${totalPages} 页`
        : `Page ${pageNumber} / ${totalPages}`;
      const textWidth = ctx.measureText(label).width;
      ctx.fillText(label, (width - textWidth) / 2, height - 22 * scale);
    }
  }

  function paginateLines(lines, size, layout) {
    const probe = document.createElement('canvas');
    const ctx = probe.getContext('2d');
    ctx.font = `${layout.fontSize * 2}px ${FONT_STACK}`;

    const columnCount = layout.columns;
    const contentWidth = size.width * 2 - layout.margin * 4;
    const columnGap = 28 * 2;
    const columnWidth = columnCount === 2
      ? (contentWidth - columnGap) / 2
      : contentWidth;
    const lineHeight = layout.lineHeight * 2;
    const usableHeight = size.height * 2 - layout.margin * 4 - (layout.pageNumbers ? 24 * 2 : 0);
    const linesPerColumn = Math.max(1, Math.floor(usableHeight / lineHeight));

    const wrapped = [];
    for (const line of lines) {
      wrapped.push(...wrapLine(ctx, line, columnWidth));
    }

    const firstPageCapacity = Math.max(1, linesPerColumn - (layout.title || layout.artist ? 5 : 0));
    const pageCapacity = linesPerColumn * columnCount;
    const pages = [];
    let index = 0;

    while (index < wrapped.length || !pages.length) {
      const capacity = pages.length === 0 ? firstPageCapacity : pageCapacity;
      pages.push(wrapped.slice(index, index + capacity));
      index += capacity;
    }

    return pages;
  }

  function render({ userAction = false } = {}) {
    const cleanText = cleanInput(input.value);
    preview.replaceChildren();
    preview.dataset.pageCount = '0';
    canvases = [];

    if (!cleanText) {
      downloadButton.disabled = true;
      printButton.disabled = true;
      status.textContent = messages.empty;

      if (userAction && !errorReported) {
        tools.track('tool_error', {
          action: 'generate_pdf',
          error_code: 'empty_input'
        });
        errorReported = true;
      }
      return;
    }

    const size = getPageSize();
    const layout = {
      margin: 52,
      fontSize: getFontSize(),
      lineHeight: getFontSize() <= 9 ? 16 : getFontSize() <= 11 ? 19 : 23,
      columns: Number(columnsInput?.value || 1),
      pageNumbers: pageNumbersInput?.checked !== false,
      title: titleInput?.value.trim() || '',
      artist: artistInput?.value.trim() || ''
    };

    const lines = cleanText.split('\n');
    const pages = paginateLines(lines, size, layout);

    canvases = pages.map((pageLines, index) => {
      const canvas = document.createElement('canvas');
      drawPage(canvas, pageLines, index + 1, pages.length, size, layout);

      const label = document.createElement('div');
      label.className = 'pdf-page-label';
      label.textContent = isZh ? `第 ${index + 1} 页` : `Page ${index + 1}`;
      const wrapper = document.createElement('figure');
      wrapper.className = 'pdf-page';
      wrapper.append(canvas, label);
      preview.append(wrapper);
      return canvas;
    });

    preview.dataset.pageCount = String(canvases.length);
    downloadButton.disabled = false;
    printButton.disabled = false;
    status.textContent = messages.ready(canvases.length, lines.filter(Boolean).length);
    hasRenderedUserContent = userAction;

    if (userAction && !successReported) {
      tools.track('tool_success', {
        action: 'generate_pdf',
        line_count: lines.filter(Boolean).length
      });
      window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      successReported = true;
    }
  }

  function base64ToBytes(dataUrl) {
    const base64 = dataUrl.slice(dataUrl.indexOf(',') + 1);
    const binary = atob(base64);
    const bytes = new Uint8Array(binary.length);

    for (let index = 0; index < binary.length; index += 1) {
      bytes[index] = binary.charCodeAt(index);
    }

    return bytes;
  }

  function concatBytes(parts) {
    const length = parts.reduce((total, part) => total + part.length, 0);
    const output = new Uint8Array(length);
    let offset = 0;

    for (const part of parts) {
      output.set(part, offset);
      offset += part.length;
    }

    return output;
  }

  function ascii(value) {
    return new TextEncoder().encode(value);
  }

  function buildPdfFromCanvases(canvasList, pageWidthPt, pageHeightPt) {
    const objects = [];
    const pageReferences = [];
    const imageObjects = [];
    const contentObjects = [];

    for (const canvas of canvasList) {
      const imageBytes = base64ToBytes(canvas.toDataURL('image/jpeg', 0.9));
      const imageObject = objects.length + 1;
      objects.push({
        body: concatBytes([
          ascii(`<< /Type /XObject /Subtype /Image /Width ${canvas.width} /Height ${canvas.height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length ${imageBytes.length} >>\nstream\n`),
          imageBytes,
          ascii('\nendstream')
        ])
      });
      imageObjects.push(imageObject);

      const content = `q ${pageWidthPt} 0 0 ${pageHeightPt} 0 0 cm /Im0 Do Q`;
      const contentBytes = ascii(content);
      const contentObject = objects.length + 1;
      objects.push({
        body: concatBytes([
          ascii(`<< /Length ${contentBytes.length} >>\nstream\n`),
          contentBytes,
          ascii('\nendstream')
        ])
      });
      contentObjects.push(contentObject);

      pageReferences.push(null);
    }

    const pagesObject = objects.length + 1;
    objects.push(null);
    const pageObjectNumbers = [];

    for (let index = 0; index < canvasList.length; index += 1) {
      const pageObject = objects.length + 1;
      pageObjectNumbers.push(pageObject);
      objects.push({
        body: ascii(
          `<< /Type /Page /Parent ${pagesObject} 0 R /MediaBox [0 0 ${pageWidthPt} ${pageHeightPt}] ` +
          `/Resources << /XObject << /Im0 ${imageObjects[index]} 0 R >> >> ` +
          `/Contents ${contentObjects[index]} 0 R >>`
        )
      });
    }

    objects[pagesObject - 1] = {
      body: ascii(
        `<< /Type /Pages /Kids [${pageObjectNumbers.map(number => `${number} 0 R`).join(' ')}] ` +
        `/Count ${pageObjectNumbers.length} >>`
      )
    };

    const catalogObject = objects.length + 1;
    objects.push({
      body: ascii(`<< /Type /Catalog /Pages ${pagesObject} 0 R >>`)
    });

    const chunks = [ascii('%PDF-1.4\n%\xFF\xFF\xFF\xFF\n')];
    const offsets = [0];
    let offset = chunks[0].length;

    objects.forEach((object, index) => {
      offsets[index + 1] = offset;
      const header = ascii(`${index + 1} 0 obj\n`);
      const footer = ascii('\nendobj\n');
      chunks.push(header, object.body, footer);
      offset += header.length + object.body.length + footer.length;
    });

    const xrefOffset = offset;
    const xref = [
      `xref`,
      `0 ${objects.length + 1}`,
      `0000000000 65535 f `,
      ...offsets.slice(1).map(value => `${String(value).padStart(10, '0')} 00000 n `),
      `trailer`,
      `<< /Size ${objects.length + 1} /Root ${catalogObject} 0 R >>`,
      `startxref`,
      String(xrefOffset),
      `%%EOF`
    ].join('\n');

    chunks.push(ascii(xref));
    return concatBytes(chunks);
  }

  window.buildPdfFromCanvases = buildPdfFromCanvases;

  function downloadPdf() {
    if (!canvases.length) return;

    const size = getPageSize();
    const pdfBytes = buildPdfFromCanvases(canvases, size.width, size.height);
    const blob = new Blob([pdfBytes], { type: 'application/pdf' });
    tools.downloadBlob(`${tools.fileStem(fileStem)}.pdf`, blob);
    tools.track('tool_export', { format: 'pdf' });
    tools.toast(messages.copied);
  }

  function printPdf() {
    if (!canvases.length) return;

    const printWindow = window.open('', '_blank', 'noopener,noreferrer');
    if (!printWindow) return;

    const title = document.title || 'NotchMuse Lyrics';
    printWindow.document.write(`<!doctype html><title>${title}</title>`);
    printWindow.document.head.append(
      Object.assign(printWindow.document.createElement('style'), {
        textContent: '@page { margin: 0 } body { margin: 0; background: white } canvas { display: block; page-break-after: always; width: 100%; height: auto }'
      })
    );

    canvases.forEach(canvas => {
      const copy = document.createElement('canvas');
      copy.width = canvas.width;
      copy.height = canvas.height;
      copy.getContext('2d').drawImage(canvas, 0, 0);
      printWindow.document.body.append(copy);
    });

    printWindow.document.close();
    printWindow.focus();
    printWindow.print();
  }

  function loadText(text, name) {
    input.value = text;
    fileStem = name?.replace(/\.[^.]+$/, '') || 'lyrics';
    errorReported = false;
    successReported = false;
    render({ userAction: true });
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
    window.clearTimeout(input._pdfTimer);
    input._pdfTimer = window.setTimeout(() => render({ userAction: true }), 250);
  });

  [
    titleInput,
    artistInput,
    stripInput,
    paperInput,
    fontSizeInput,
    columnsInput,
    pageNumbersInput
  ].forEach(node => {
    node?.addEventListener('input', () => {
      successReported = false;
      render({ userAction: true });
    });
    node?.addEventListener('change', () => {
      successReported = false;
      render({ userAction: true });
    });
  });

  $('pdf-sample')?.addEventListener('click', () => {
    fileStem = 'midnight-lighthouse';
    loadText(sample, fileStem);
  });

  $('pdf-clear')?.addEventListener('click', () => {
    input.value = '';
    preview.replaceChildren();
    preview.dataset.pageCount = '0';
    canvases = [];
    errorReported = false;
    successReported = false;
    render({ userAction: true });
  });

  downloadButton.addEventListener('click', downloadPdf);
  printButton.addEventListener('click', printPdf);

  input.value = sample;
  if (titleInput && !titleInput.value) titleInput.value = isZh ? '夜航灯塔' : 'Midnight Lighthouse';
  if (artistInput && !artistInput.value) artistInput.value = 'NotchMuse';
  render({ userAction: false });
  bindFiles();
})();
