(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  const zh = document.documentElement.lang === 'zh-Hans';
  const text = (en, cn) => zh ? cn : en;
  const get = id => document.getElementById('ac-' + id);
  const board = get('board');
  const canvas = get('canvas');
  const ctx = canvas.getContext('2d');
  const status = get('status');
  const hint = get('share-hint');
  const fileInput = get('file');
  const dropzone = get('dropzone');
  const searchInput = get('search-input');
  const searchButton = get('search-btn');
  const searchStatus = get('search-status');
  const results = get('search-results');
  const downloadButton = get('download-png');
  const copyButton = get('copy-png');
  const sizes = [3, 4, 5];
  const slots = Array(25).fill(null);
  let gridSize = 3;
  let selected = -1;
  let dragging = -1;
  let searchVersion = 0;
  let importVersion = 0;
  let revision = 0;

  function sampleCover(index) {
    const art = document.createElement('canvas');
    art.width = art.height = 600;
    const pen = art.getContext('2d');
    const titles = [
      ['Glass Tide', '玻璃潮汐'], ['After Hours', '午夜之后'], ['Soft Orbit', '柔软轨道'],
      ['Paper Sun', '纸太阳'], ['Blue Transit', '蓝色旅途'], ['Slow Bloom', '缓慢绽放'],
      ['Amber Radio', '琥珀电台'], ['Night Ferry', '夜渡'], ['Quiet Current', '静流']
    ];
    const artists = [
      ['June Harbor', '六月港'], ['Velvet Pines', '丝绒松林'], ['Luna Vale', '月谷'],
      ['Moss Avenue', '青苔大道'], ['Iris Lake', '鸢尾湖']
    ];
    const title = titles[index % titles.length][Number(zh)];
    const artist = artists[index % artists.length][Number(zh)];
    const hue = (index * 137 + 12) % 360;
    const accent = `hsl(${hue}, 78%, 68%)`;
    const backdrop = pen.createLinearGradient(0, 0, 450, 600);
    backdrop.addColorStop(0, `hsl(${hue}, 62%, 49%)`);
    backdrop.addColorStop(1, `hsl(${(hue + 48) % 360}, 55%, 14%)`);
    pen.fillStyle = backdrop;
    pen.fillRect(0, 0, 600, 600);

    pen.save();
    pen.translate(300, 300);
    pen.rotate(index * 0.71);
    pen.strokeStyle = 'rgba(255,255,255,.24)';
    pen.lineWidth = 3;
    for (let x = -450; x <= 450; x += 26) {
      pen.beginPath();
      pen.moveTo(x, -450);
      pen.lineTo(x, 450);
      pen.stroke();
    }
    pen.restore();

    const x = 300 + Math.sin(index * 2) * 55;
    const y = 274 + Math.cos(index * 3) * 28;
    function circle(radius, color) {
      pen.beginPath();
      pen.arc(x, y, radius, 0, Math.PI * 2);
      pen.fillStyle = color;
      pen.fill();
    }

    pen.shadowColor = 'rgba(0,0,0,.5)';
    pen.shadowBlur = 35;
    pen.shadowOffsetY = 18;
    circle(229, '#101014');
    pen.shadowColor = 'transparent';
    const sheen = pen.createLinearGradient(x - 200, y - 180, x + 200, y + 180);
    ['#101014', '#44444c', '#101014', '#292932', '#09090c'].forEach((color, i) => {
      sheen.addColorStop(i / 4, color);
    });
    circle(225, sheen);
    pen.lineWidth = 1.5;
    for (let radius = 88; radius < 222; radius += 4) {
      pen.strokeStyle = radius % 20 ? 'rgba(255,255,255,.11)' : '#09090c';
      pen.beginPath();
      pen.arc(x, y, radius, 0, Math.PI * 2);
      pen.stroke();
    }
    circle(81, accent);
    circle(61, `hsl(${(hue + 35) % 360}, 80%, 80%)`);
    pen.fillStyle = '#17171c';
    pen.textAlign = 'center';
    pen.font = 'bold 17px sans-serif';
    pen.fillText(String(index + 1).padStart(2, '0'), x, y - 23);
    pen.font = 'bold 12px sans-serif';
    pen.fillText(artist, x, y + 32, 95);
    circle(9, '#141418');
    return { image: art, src: art.toDataURL(), title, artist, isSample: true };
  }

  function drawCover(cover, x, y, size) {
    const image = cover.image;
    const width = image.naturalWidth || image.width;
    const height = image.naturalHeight || image.height;
    const side = Math.min(width, height);
    ctx.drawImage(image, (width - side) / 2, (height - side) / 2, side, side, x, y, size, size);
    if (!get('show-titles').checked || !cover.title) return;

    const shade = ctx.createLinearGradient(0, y + size * 0.58, 0, y + size);
    shade.addColorStop(0, 'rgba(0,0,0,0)');
    shade.addColorStop(1, 'rgba(0,0,0,.86)');
    ctx.fillStyle = shade;
    ctx.fillRect(x, y, size, size);
    const inset = size * 0.055;
    const maxWidth = size - inset * 2;

    function line(value, offset, font, color) {
      ctx.font = font;
      ctx.fillStyle = color;
      let label = value;
      if (ctx.measureText(label).width > maxWidth) {
        const chars = Array.from(value);
        let low = 0;
        let high = chars.length;
        while (low < high) {
          const mid = Math.ceil((low + high) / 2);
          if (ctx.measureText(chars.slice(0, mid).join('') + '…').width <= maxWidth) low = mid;
          else high = mid - 1;
        }
        label = chars.slice(0, low).join('') + '…';
      }
      ctx.fillText(label, x + inset, y + size * offset);
    }

    line(cover.title, cover.artist ? 0.864 : 0.932, `700 ${Math.round(size * 0.076)}px sans-serif`, '#fff');
    if (cover.artist) {
      line(cover.artist, 0.938, `${Math.round(size * 0.055)}px sans-serif`, 'rgba(255,255,255,.84)');
    }
  }

  function draw() {
    const dimension = gridSize === 5 ? 1500 : gridSize * 400;
    if (canvas.width !== dimension || canvas.height !== dimension) {
      canvas.width = canvas.height = dimension;
    }
    ctx.imageSmoothingQuality = 'high';
    ctx.fillStyle = get('bg').value;
    ctx.fillRect(0, 0, dimension, dimension);
    const gap = Number(get('gap').value);
    const size = (dimension - gap * (gridSize - 1)) / gridSize;
    for (let i = 0; i < gridSize ** 2; i++) {
      if (!slots[i]) continue;
      const x = (i % gridSize) * (size + gap);
      const y = Math.floor(i / gridSize) * (size + gap);
      drawCover(slots[i], x, y, size);
    }
    if (get('show-watermark').checked) {
      ctx.save();
      ctx.textAlign = 'right';
      ctx.font = `600 ${Math.round(dimension * 0.013)}px sans-serif`;
      ctx.fillStyle = 'rgba(255,255,255,.72)';
      ctx.shadowColor = 'rgba(0,0,0,.9)';
      ctx.shadowBlur = 4;
      ctx.fillText('notchmuse.com', dimension - 12, dimension - 7);
      ctx.restore();
    }
  }

  function select(index) {
    selected = index;
    for (const tile of board.children) {
      const active = Number(tile.dataset.index) === selected;
      tile.classList.toggle('is-selected', active);
      tile.setAttribute('aria-pressed', String(active));
    }
  }

  function endDrag() {
    dragging = -1;
    for (const tile of board.children) {
      tile.classList.remove('is-dragging', 'is-dragover');
    }
  }

  function makeTile(cover, index) {
    const tile = document.createElement('div');
    tile.className = 'ac-tile';
    tile.dataset.index = String(index);
    tile.draggable = true;
    tile.tabIndex = 0;
    tile.setAttribute('role', 'button');
    const label = text(`Slot ${index + 1}`, `第 ${index + 1} 格`);
    tile.setAttribute('aria-label', cover ? `${label} · ${cover.title}` : label);
    tile.addEventListener('click', () => select(index));
    tile.addEventListener('keydown', event => {
      if (event.target !== tile || !['Enter', ' '].includes(event.key)) return;
      event.preventDefault();
      select(index);
    });
    tile.addEventListener('dragstart', event => {
      dragging = index;
      event.dataTransfer.effectAllowed = 'move';
      event.dataTransfer.setData('text/plain', String(index));
      tile.classList.add('is-dragging');
    });
    tile.addEventListener('dragover', event => {
      if (dragging < 0) return;
      event.preventDefault();
      event.dataTransfer.dropEffect = 'move';
      tile.classList.add('is-dragover');
    });
    tile.addEventListener('dragleave', event => {
      if (!tile.contains(event.relatedTarget)) tile.classList.remove('is-dragover');
    });
    tile.addEventListener('dragend', endDrag);
    tile.addEventListener('drop', event => {
      event.preventDefault();
      const from = dragging;
      endDrag();
      if (from < 0 || from === index) return;
      [slots[from], slots[index]] = [slots[index], slots[from]];
      selected = -1;
      render();
    });

    if (cover) {
      const img = new Image();
      img.crossOrigin = 'anonymous';
      img.draggable = false;
      img.alt = cover.title;
      img.src = cover.src;
      const remove = document.createElement('button');
      remove.type = 'button';
      remove.className = 'ac-tile-remove';
      remove.textContent = '×';
      remove.setAttribute('aria-label', text(`Remove ${cover.title}`, `移除${cover.title}`));
      remove.addEventListener('click', event => {
        event.stopPropagation();
        slots[index] = null;
        selected = index;
        render();
        board.children[index].focus();
      });
      tile.append(img, remove);
    } else {
      tile.classList.add('is-empty');
      tile.textContent = '+';
    }
    return tile;
  }

  function render({ userAction = true } = {}) {
    revision++;
    hint.hidden = true;
    dragging = -1;
    board.style.gridTemplateColumns = `repeat(${gridSize}, minmax(0, 1fr))`;
    const visible = slots.slice(0, gridSize ** 2);
    board.replaceChildren(...visible.map(makeTile));
    select(selected);
    draw();
    const count = visible.filter(Boolean).length;
    status.textContent = text(`${count} of ${visible.length} slots filled`, `已填入 ${count} / ${visible.length} 格`);
    downloadButton.disabled = copyButton.disabled = count === 0;
    if (userAction && count) tools.track('tool_success', { action: 'generate_collage' });
  }

  function fillSamples({ userAction = true } = {}) {
    importVersion++;
    slots.fill(null);
    for (let i = 0; i < gridSize ** 2; i++) slots[i] = sampleCover(i);
    selected = -1;
    render({ userAction });
  }

  function addCovers(covers) {
    let added = 0;
    const limit = gridSize ** 2;
    for (const cover of covers) {
      let index = selected >= 0 && selected < limit ? selected : slots.slice(0, limit).indexOf(null);
      if (index < 0) index = slots.slice(0, limit).findIndex(item => item?.isSample);
      if (index < 0 || index >= limit) break;
      slots[index] = cover;
      selected = -1;
      added++;
    }
    if (added) render();
    if (added < covers.length) {
      status.textContent = text(
        'Grid full. Select a tile to replace it or clear the grid.',
        '拼图已满。请选择要替换的格子，或清空拼图。'
      );
    }
  }

  function showResult(item) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'ac-search-result';
    const img = new Image();
    img.crossOrigin = 'anonymous';
    img.alt = '';
    const title = String(item.album || item.title || text('Untitled', '未命名'));
    const artist = String(item.artist || '');
    const label = document.createElement('span');
    label.textContent = [title, artist].filter(Boolean).join(' · ');
    const src = tools.artworkProxy(item.artworkUrl);
    img.addEventListener('error', () => {
      button.disabled = true;
      label.textContent = text('Cover unavailable', '封面无法加载');
    });
    img.src = src;
    button.append(img, label);
    button.addEventListener('click', async () => {
      const version = importVersion;
      try {
        if (!img.complete) await img.decode();
        if (!img.naturalWidth) throw new Error('invalid_image');
        if (version === importVersion && results.contains(button)) {
          addCovers([{ image: img, src, title, artist }]);
        }
      } catch {
        if (results.contains(button)) {
          searchStatus.textContent = text('Could not load this cover.', '无法加载此封面。');
        }
      }
    });
    results.append(button);
  }

  get('search-form').addEventListener('submit', async event => {
    event.preventDefault();
    const q = searchInput.value.trim();
    const version = ++searchVersion;
    results.replaceChildren();
    searchButton.disabled = false;
    if (!q) {
      searchStatus.textContent = text('Enter an album or artist.', '请输入专辑或歌手名称。');
      searchInput.focus();
      return;
    }
    searchButton.disabled = true;
    searchStatus.textContent = text('Searching…', '正在搜索…');
    try {
      const data = await tools.request('artwork-search', { q });
      if (version !== searchVersion) return;
      const items = Array.isArray(data) ? data : data?.results;
      const covers = Array.isArray(items) ? items.filter(item => item?.artworkUrl) : [];
      if (!covers.length) {
        searchStatus.textContent = text('No covers found. Try another search.', '未找到封面，请尝试其他关键词。');
        tools.track('tool_no_results', { action: 'cover_search' });
        return;
      }
      covers.forEach(showResult);
      searchStatus.textContent = text('Choose a cover to add it.', '点击封面即可添加。');
      tools.track('tool_success', { action: 'cover_search', result_count: covers.length });
      window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
    } catch {
      if (version === searchVersion) {
        searchStatus.textContent = text('Search failed. Please try again.', '搜索失败，请重试。');
      }
    } finally {
      if (version === searchVersion) searchButton.disabled = false;
    }
  });

  async function importFiles(files) {
    const images = Array.from(files).filter(file => file.type.startsWith('image/'));
    if (!images.length) {
      status.textContent = text('Choose image files to upload.', '请选择图片文件。');
      return;
    }
    const version = importVersion;
    const covers = [];
    let failed = false;
    status.textContent = text('Loading images…', '正在加载图片…');
    for (const file of images) {
      if (version !== importVersion) return;
      if (covers.length >= gridSize ** 2) break;
      const url = URL.createObjectURL(file);
      try {
        const image = new Image();
        image.crossOrigin = 'anonymous';
        image.src = url;
        await image.decode();
        if (version !== importVersion) return;
        const art = document.createElement('canvas');
        art.width = art.height = 600;
        const side = Math.min(image.naturalWidth, image.naturalHeight);
        art.getContext('2d').drawImage(image, (image.naturalWidth - side) / 2,
          (image.naturalHeight - side) / 2, side, side, 0, 0, 600, 600);
        covers.push({
          image: art,
          src: art.toDataURL(),
          title: file.name.replace(/\.[^.]+$/, ''),
          artist: ''
        });
      } catch {
        failed = true;
      } finally {
        URL.revokeObjectURL(url);
      }
    }
    if (version !== importVersion) return;
    addCovers(covers);
    if (failed) status.textContent = text('Some images could not be loaded.', '部分图片无法加载。');
  }

  fileInput.addEventListener('change', () => {
    const files = Array.from(fileInput.files);
    fileInput.value = '';
    if (files.length) importFiles(files);
  });
  dropzone.addEventListener('click', event => {
    if (event.target === fileInput || event.target.closest('label, a, #ac-sample, #ac-clear')) return;
    if (dropzone.tagName === 'LABEL') return;
    event.preventDefault();
    fileInput.click();
  });
  dropzone.addEventListener('keydown', event => {
    if (event.target !== dropzone || !['Enter', ' '].includes(event.key)) return;
    event.preventDefault();
    fileInput.click();
  });
  dropzone.addEventListener('dragover', event => {
    event.preventDefault();
    dropzone.classList.add('is-dragover');
  });
  dropzone.addEventListener('dragleave', () => dropzone.classList.remove('is-dragover'));
  dropzone.addEventListener('drop', event => {
    event.preventDefault();
    dropzone.classList.remove('is-dragover');
    if (event.dataTransfer.files.length) importFiles(event.dataTransfer.files);
  });

  get('sample').addEventListener('click', () => fillSamples());
  get('clear').addEventListener('click', () => {
    importVersion++;
    slots.fill(null);
    selected = -1;
    render();
  });

  for (const size of sizes) {
    const tab = get('grid-' + size);
    tab.addEventListener('click', event => {
      event.preventDefault();
      tools.selectTab(tab.closest('[data-tool-tabs]'), tab);
      gridSize = size;
      selected = -1;
      render();
    });
  }

  for (const id of ['show-titles', 'show-watermark', 'gap', 'bg']) {
    get(id).addEventListener('change', () => render());
  }

  function pngBlob() {
    return new Promise((resolve, reject) => {
      canvas.toBlob(blob => {
        if (blob) resolve(blob);
        else reject(new Error('export_failed'));
      }, 'image/png');
    });
  }

  async function exportPng(copy) {
    const size = gridSize;
    const version = revision;
    try {
      if (copy) {
        if (!navigator.clipboard?.write || !window.ClipboardItem) throw new Error('clipboard');
        const item = new ClipboardItem({ 'image/png': pngBlob() });
        await navigator.clipboard.write([item]);
        tools.track('tool_copy', { format: 'png' });
      } else {
        const blob = await pngBlob();
        // The shared tools-common.js helper takes the filename first.
        tools.downloadBlob(`album-collage-${size}x${size}.png`, blob);
        tools.track('tool_export', { format: 'png' });
      }
      if (version !== revision) return;
      hint.hidden = false;
      status.textContent = copy
        ? text('PNG copied to the clipboard.', 'PNG 已复制到剪贴板。')
        : text('PNG download started.', '已开始下载 PNG。');
    } catch {
      if (version !== revision) return;
      status.textContent = copy
        ? text('Could not copy the image. Allow clipboard access or download the PNG.', '无法复制图片。请允许访问剪贴板或下载 PNG。')
        : text('Could not export the PNG. Please try again.', '无法导出 PNG，请重试。');
    }
  }

  downloadButton.addEventListener('click', () => exportPng(false));
  copyButton.addEventListener('click', () => exportPng(true));
  hint.hidden = true;
  fillSamples({ userAction: false });
})();
