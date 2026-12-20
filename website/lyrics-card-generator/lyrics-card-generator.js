(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  const $ = id => document.getElementById(id);
  const zh = document.documentElement.lang === 'zh-Hans';
  const messages = zh ? {
    imported: '已从歌词下载器导入歌曲信息和歌词。', searching: '正在搜索封面…',
    noCovers: '没有找到封面。建议分开输入「歌名 歌手」，或只搜索歌名、英文艺名，也可以直接上传本地图片。',
    coverCount: n => '找到 ' + n + ' 张封面，点击应用。',
    coverError: '封面暂时无法加载。请重试或使用本地图片。',
    limited: '请求过于频繁。请稍等一分钟再试。',
    loading: '正在加载封面…', loaded: '已应用封面。', cleared: '已清除封面。',
    invalid: '请输入歌曲名、专辑名或歌手名。', image: '请选择可读取的图片文件。',
    copied: '已复制 PNG。', downloaded: '已下载 PNG。', exportFailed: '暂时无法生成 PNG。',
    clipboard: '无法复制图片，可以下载 PNG。', truncated: '部分文字放不下，请缩短歌词或选择更高的画幅。',
    presetUndo: '已应用示例内容。你可以一键恢复原内容。',
    undo: '一键撤销恢复原内容',
    shareCopied: '分享文案已复制。'
  } : {
    imported: 'Track details and lyrics imported from Lyrics Downloader.', searching: 'Searching for artwork…',
    noCovers: 'No artwork found. Try “song title artist”, search by title or English artist name, or upload a local image.',
    coverCount: n => n + (n === 1 ? ' cover found. Select it to apply.' : ' covers found. Select a cover to apply.'),
    coverError: 'The cover could not load. Try again or use a local image.',
    limited: 'Too many requests. Wait a minute and try again.',
    loading: 'Loading cover…', loaded: 'Cover applied.', cleared: 'Cover cleared.',
    invalid: 'Enter a song, album, or artist.', image: 'Choose a readable image file.',
    copied: 'PNG copied.', downloaded: 'PNG downloaded.', exportFailed: 'The PNG could not be created.',
    clipboard: 'Could not copy the image. You can download the PNG instead.',
    truncated: 'Some text does not fit. Shorten the lyrics or choose a taller ratio.',
    presetUndo: 'Example content applied. You can restore your original content.',
    undo: 'Undo and restore original content',
    shareCopied: 'Share text copied.'
  };

  const themes = {
    'vinyl-dark': { bg: '#171615', end: '#201b19', ink: '#f5f2ed', muted: '#c1b8b1', accent: '#ff8a36', rule: '#ffffff23', ornament: 'vinyl' },
    'warm-alabaster': { bg: '#f5f2ec', end: '#eae0d2', ink: '#242120', muted: '#65594f', accent: '#cc6924', rule: '#b368383b', ornament: 'line' },
    'misty-sage': { bg: '#162a25', end: '#234039', ink: '#f4faf7', muted: '#c1dad0', accent: '#9eebd1', rule: '#ffffff2b', ornament: 'wave' },
    'midnight-glass': { bg: '#111425', end: '#253a5c', ink: '#f6f7ff', muted: '#c8d2ec', accent: '#abc3ff', rule: '#ffffff30', ornament: 'glass' },
    'editorial-cream': { bg: '#f8ebd2', end: '#eee1c9', ink: '#2d211b', muted: '#6a5146', accent: '#974d37', rule: '#974d3745', ornament: 'quote' },
    'sunset-vinyl': { bg: '#35191e', end: '#743e2c', ink: '#fff5ed', muted: '#f0c8b6', accent: '#ffa771', rule: '#fff5ed40', ornament: 'vinyl' }
  };
  const sizes = { '1:1': [1080, 1080], '4:5': [1080, 1350], '9:16': [1080, 1920], '16:9': [1920, 1080] };
  const fonts = {
    sans: '-apple-system, BlinkMacSystemFont, "SF Pro Display", "Segoe UI", sans-serif',
    serif: 'Georgia, "Times New Roman", "Songti SC", serif',
    mono: '"SFMono-Regular", Consolas, "Liberation Mono", monospace',
    cjk: '"Songti SC", "Noto Serif CJK SC", "Noto Serif SC", SimSun, Georgia, serif'
  };

  const title = $('card-title');
  const artist = $('card-artist');
  const album = $('card-album');
  const lyrics = $('card-lyrics');
  const translation = $('card-translation');
  const font = $('card-font');
  const fontSize = $('card-font-size');
  const accent = $('card-accent');
  const signature = $('card-signature');
  const showUrl = $('card-show-url');
  const canvas = $('card-canvas');
  const stage = $('card-stage');
  const coverQuery = $('cover-query');
  const coverStatus = $('cover-status');
  const coverPicker = $('cover-picker');
  const coverFile = $('cover-file');
  const coverDrop = $('cover-drop');
  const clearCover = $('cover-clear');
  const presetUndoBar = $('preset-undo-bar');
  const presetUndoText = $('preset-undo-text');
  const presetUndoButton = $('preset-undo-btn');
  const shareBar = $('card-share-bar');
  const shareCopy = $('card-share-copy');
  const templates = [...document.querySelectorAll('[data-template]')];
  const swatches = [...document.querySelectorAll('[data-accent]')];
  const selections = { mode: 'single', align: 'left', ratio: '1:1' };
  const classic = {
    title: 'Midnight Harbor', artist: 'NotchMuse Studio', album: 'Evening Sessions', template: 'vinyl-dark', font: 'sans',
    lines: 'Lantern light across the quiet bay\nFootsteps echo down the wooden pier\nEvery chorus finds its steady pace'
  };
  const presets = {
    classic,
    bilingual: {
      ...classic,
      template: 'misty-sage',
      lines: 'The tide holds the last of the light\nOur footsteps fade into the blue\nThe evening keeps a place for you',
      translation: '潮水留住最后一点微光\n我们的足音淡入暮色\n傍晚仍为你留着一个位置'
    },
    chinese: {
      title: '午夜港湾', artist: 'NotchMuse Studio', album: '夜间录音室', template: 'warm-alabaster', font: 'cjk',
      lines: '微光照亮安静的港湾水面\n脚步声轻轻回荡在木质码头\n每一句旋律都踩准自己的节拍'
    }
  };

  let template = 'vinyl-dark';
  let chosenAccent = 'default';
  let artwork;
  let artworkGeneration = 0;
  let coverSearch;
  let renderFrame;
  let beganEditing = false;
  let userEdited = false;
  let undoSnapshot;

  const analytics = extra => ({
    template, aspect_ratio: selections.ratio, bilingual: selections.mode === 'bilingual', ...extra
  });

  function edit(event) {
    if (!beganEditing) {
      beganEditing = true;
      tools.track('tool_start', analytics({ action: 'edit' }));
      tools.track('tool_success', analytics({ action: 'edit' }));
    }
    if (event?.type === 'click') tools.playSound('tick', event);
    queueRender();
  }

  function chooseTemplate(value) {
    template = value;
    for (const button of templates) button.setAttribute('aria-pressed', String(button.dataset.template === value));
    if (chosenAccent === 'default') accent.value = themes[template].accent;
  }

  function chooseSegment(key, value) {
    selections[key] = value;
    const tab = [...document.querySelectorAll('[data-' + key + ']')].find(button => button.dataset[key] === value);
    if (tab) tools.selectTab(tab.parentElement, tab);
    if (key === 'mode') $('translation-field').hidden = selections.mode !== 'bilingual';
    if (key === 'ratio') {
      const [width, height] = sizes[selections.ratio];
      $('card-dimensions').textContent = width + ' × ' + height;
      stage.style.setProperty('--card-ratio', width / height);
      canvas.style.aspectRatio = width + ' / ' + height;
    }
  }

  function chooseAccent(value) {
    chosenAccent = value;
    for (const button of swatches) button.setAttribute('aria-pressed', String(button.dataset.accent === value));
    if (value !== 'custom') accent.value = value === 'default' ? themes[template].accent : value;
  }

  function loadPreset(preset) {
    title.value = preset.title;
    artist.value = preset.artist;
    album.value = preset.album;
    lyrics.value = preset.lines;
    translation.value = preset.translation || '';
    font.value = preset.font;
    chooseTemplate(preset.template);
    chooseSegment('mode', preset.translation ? 'bilingual' : 'single');
    resetCover();
  }

  function snapshotForm() {
    return {
      title: title.value,
      artist: artist.value,
      album: album.value,
      lyrics: lyrics.value,
      translation: translation.value,
      font: font.value,
      template,
      mode: selections.mode
    };
  }

  function restoreSnapshot(snapshot) {
    if (!snapshot) return;
    title.value = snapshot.title;
    artist.value = snapshot.artist;
    album.value = snapshot.album;
    lyrics.value = snapshot.lyrics;
    translation.value = snapshot.translation;
    font.value = snapshot.font;
    chooseTemplate(snapshot.template);
    chooseSegment('mode', snapshot.mode);
    queueRender();
  }

  function showPresetUndo() {
    if (!presetUndoBar) return;
    if (presetUndoText) presetUndoText.textContent = messages.presetUndo;
    if (presetUndoButton) presetUndoButton.textContent = messages.undo;
    presetUndoBar.hidden = false;
  }

  function resetCover() {
    artworkGeneration++;
    artwork = undefined;
    clearCover.disabled = true;
    $('cover-source').hidden = true;
    for (const button of coverPicker.querySelectorAll('button')) button.setAttribute('aria-pressed', 'false');
  }

  function circle(ctx, x, y, radius, color, stroke = false) {
    ctx.beginPath();
    ctx.arc(x, y, radius, 0, 2 * Math.PI);
    if (stroke) {
      ctx.strokeStyle = color;
      ctx.stroke();
    } else {
      ctx.fillStyle = color;
      ctx.fill();
    }
  }

  function vinyl(ctx, x, y, radius, color) {
    circle(ctx, x, y, radius, '#101014');
    ctx.lineWidth = 1.25;
    for (const ring of [.49, .62, .75, .89]) circle(ctx, x, y, radius * ring, '#ffffff23', true);
    circle(ctx, x, y, radius * .32, color);
    circle(ctx, x, y, radius * .075, '#151217');
  }

  function drawCover(ctx, image, x, y, w, h) {
    const scale = Math.max(w / image.naturalWidth, h / image.naturalHeight);
    const width = w / scale;
    const height = h / scale;
    ctx.drawImage(image, (image.naturalWidth - width) / 2, (image.naturalHeight - height) / 2, width, height, x, y, w, h);
  }

  function rounded(ctx, x, y, width, height, radius) {
    ctx.beginPath();
    ctx.roundRect(x, y, width, height, radius);
  }

  function drawBackground(ctx, w, h, theme, color) {
    const gradient = ctx.createLinearGradient(0, 0, w, h);
    gradient.addColorStop(0, theme.bg);
    gradient.addColorStop(1, theme.end);
    ctx.fillStyle = gradient;
    ctx.fillRect(0, 0, w, h);

    if (theme.ornament === 'glass' && artwork) {
      ctx.save();
      ctx.globalAlpha = .72;
      ctx.filter = 'blur(42px)';
      drawCover(ctx, artwork, -84, -84, w + 168, h + 168);
      ctx.restore();
      ctx.fillStyle = '#090e20a8';
      rounded(ctx, 29, 29, w - 58, h - 58, 36);
      ctx.fill();
    }

    const center = w - 160;
    const glow = ctx.createRadialGradient(center, 120, 0, center, 120, 630);
    glow.addColorStop(0, color + (theme.ornament === 'glass' ? '24' : '1f'));
    glow.addColorStop(1, color + '00');
    ctx.fillStyle = glow;
    ctx.fillRect(0, 0, w, h);
    ctx.strokeStyle = theme.rule;
    ctx.lineWidth = 1.5;
    rounded(ctx, 29, 29, w - 58, h - 58, 32);
    ctx.stroke();
  }

  function drawOrnament(ctx, w, pad, artSize, theme, color) {
    const x = w - pad - artSize / 2;
    const y = pad + artSize / 2;
    ctx.fillStyle = color;
    switch (theme.ornament) {
      case 'vinyl':
        vinyl(ctx, x, y, artSize * .45, color);
        break;
      case 'wave':
        for (const [i, height] of [18, 37, 27, 48, 32].entries()) {
          rounded(ctx, x - 42 + i * 20, y - height / 2, 5, height, 2.5);
          ctx.fill();
        }
        break;
      case 'quote':
        ctx.font = '172px Georgia, serif';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'top';
        ctx.fillText('“', x, pad - 8);
        break;
      default:
        ctx.fillRect(x - 36, y, 72, 2);
        circle(ctx, x, y + 12, 3, color);
    }
  }

  const segmenter = typeof Intl.Segmenter === 'function'
    ? new Intl.Segmenter(undefined, { granularity: 'grapheme' })
    : null;
  const graphemes = value => segmenter
    ? Array.from(segmenter.segment(value), part => part.segment)
    : Array.from(value);

  function ellipsis(ctx, text, width) {
    if (ctx.measureText(text).width <= width) return text;
    const characters = graphemes(text);
    while (characters.length && ctx.measureText(characters.join('') + '…').width > width) characters.pop();
    return characters.join('') + '…';
  }

  function ellipsisByline(ctx, artistText, albumText, isCjkAlbum, width) {
    const byline = [artistText, albumText].filter(Boolean).join(' · ');
    if (!byline || ctx.measureText(byline).width <= width) return byline;

    if (!isCjkAlbum || !albumText) return ellipsis(ctx, byline, width);

    const prefix = artistText ? artistText + ' · ' : '';
    const open = '《';
    const close = '》';
    const available = width - ctx.measureText(prefix + open + close).width;
    if (available <= 0) return ellipsis(ctx, prefix + open + close, width);

    const albumCharacters = graphemes(albumText);
    while (albumCharacters.length && ctx.measureText(albumCharacters.join('') + '…').width > available) {
      albumCharacters.pop();
    }

    let shortenedAlbum = albumCharacters.join('');
    if (shortenedAlbum !== albumText) shortenedAlbum += '…';
    return ellipsis(ctx, prefix + open + shortenedAlbum + close, width);
  }

  function wrap(ctx, text, width) {
    const rows = [];
    let row = '';
    const tokens = text.match(/\s+|[\p{Script=Han}\p{Script=Hiragana}\p{Script=Katakana}\p{Script=Hangul}]|[^\s\p{Script=Han}\p{Script=Hiragana}\p{Script=Katakana}\p{Script=Hangul}]+/gu) || [];

    for (const token of tokens) {
      if (ctx.measureText(row + token).width > width && row.trim()) {
        rows.push(row.trimEnd());
        row = '';
      }
      if (ctx.measureText(token).width > width) {
        for (const character of graphemes(token)) {
          if (row && ctx.measureText(row + character).width > width) {
            rows.push(row);
            row = '';
          }
          row += character;
        }
      } else if (row || token.trim()) {
        row += token;
      }
    }

    if (row.trim()) rows.push(row.trimEnd());
    return rows;
  }

  function layoutLyrics(ctx, lines, width, height, family) {
    const ratio = selections.ratio;
    const baseSize = Number(fontSize.value);
    const target = ratio === '9:16'
      ? Math.min(86, Math.round(baseSize * 1.48))
      : ratio === '4:5'
        ? Math.min(78, Math.round(baseSize * 1.15))
        : baseSize;
    const lineMultiplier = ratio === '9:16' ? 1.42 : ratio === '4:5' ? 1.32 : 1.25;
    const paragraphGap = ratio === '9:16' ? .68 : ratio === '4:5' ? .54 : .47;

    let rows;
    let total;

    for (let size = target; size >= 16; size -= 2) {
      rows = [];
      total = 0;

      for (const [index, pair] of lines.entries()) {
        for (const [text, translated] of [[pair.original, false], [pair.translated, true]]) {
          if (!text) continue;
          const pointSize = translated ? size * .65 : size;
          const rowHeight = pointSize * lineMultiplier;
          const textFont = (translated ? '400 ' : '600 ') + pointSize + 'px ' + family;
          ctx.font = textFont;

          for (const line of wrap(ctx, text, width)) {
            rows.push({ text: line, translated, font: textFont, y: total, height: rowHeight });
            total += rowHeight;
          }
        }

        if (index < lines.length - 1) total += size * paragraphGap;
      }

      if (total <= height) break;
    }

    const truncated = total > height;
    if (truncated) {
      rows = rows.filter(row => row.y + row.height <= height);
      if (rows.length) {
        const last = rows.at(-1);
        ctx.font = last.font;
        last.text = ellipsis(ctx, last.text + '…', width);
      }
    }

    return { rows, total: Math.min(total, height), truncated };
  }

  function draw(output, pixelWidth, pixelHeight) {
    output.width = pixelWidth;
    output.height = pixelHeight;

    const [w, h] = sizes[selections.ratio];
    const ctx = output.getContext('2d', { alpha: false });
    ctx.scale(pixelWidth / w, pixelHeight / h);

    const theme = themes[template];
    const color = chosenAccent === 'default' ? theme.accent : accent.value;
    const pad = selections.ratio === '9:16' ? 84 : 88;
    const artSize = selections.ratio === '9:16' ? 156 : 128;
    const artEnd = pad + artSize;
    const headerRule = selections.ratio === '9:16' ? pad + artSize + 52 : artEnd + 42;
    const footerRule = selections.ratio === '9:16' ? h - 168 : h - 139;
    const textWidth = w - pad * 2;
    const titleText = title.value.trim() || 'NotchMuse';
    const albumText = album.value.trim();
    const isCjkAlbum = zh && /[\u3400-\u9fff\u3040-\u30ff\uac00-\ud7af]/.test(albumText);
    const albumLabel = albumText && albumText.toLowerCase() !== titleText.toLowerCase()
      ? (isCjkAlbum ? '《' + albumText + '》' : albumText)
      : '';
    const artistText = artist.value.trim();

    drawBackground(ctx, w, h, theme, color);
    drawOrnament(ctx, w, pad, artSize, theme, color);

    ctx.save();
    rounded(ctx, pad, pad, artSize, artSize, 23);
    ctx.clip();
    if (artwork) {
      drawCover(ctx, artwork, pad, pad, artSize, artSize);
    } else {
      ctx.fillStyle = '#202026';
      ctx.fillRect(pad, pad, artSize, artSize);
      vinyl(ctx, pad + artSize / 2, pad + artSize / 2, artSize * .39, color);
    }
    ctx.restore();

    const ornamentReserve = theme.ornament === 'vinyl' ? 112 : theme.ornament === 'quote' ? 86 : 68;
    const metaX = artEnd + 32;
    const metaWidth = Math.max(240, textWidth - artSize - 32 - ornamentReserve);
    const byline = ellipsisByline(ctx, artistText, albumLabel, isCjkAlbum, metaWidth);

    ctx.textAlign = 'left';
    ctx.textBaseline = 'middle';
    ctx.fillStyle = theme.ink;
    ctx.font = '700 40px ' + fonts.sans;
    ctx.fillText(ellipsis(ctx, titleText, metaWidth), metaX, pad + (byline ? 48 : 65));

    ctx.fillStyle = theme.muted;
    ctx.font = '400 30px ' + fonts.sans;
    ctx.fillText(byline, metaX, pad + 94);

    ctx.fillStyle = theme.rule;
    ctx.fillRect(pad, headerRule, textWidth, 1.5);
    ctx.fillRect(pad, footerRule, textWidth, 1.5);

    const translations = selections.mode === 'bilingual' ? translation.value.split(/\r?\n/) : [];
    const lines = lyrics.value.split(/\r?\n/).map((text, index) => ({
      original: text.trim(),
      translated: translations[index]?.trim()
    })).filter(line => line.original);

    const family = template === 'editorial-cream' && font.value === 'sans'
      ? fonts.serif
      : fonts[font.value];
    const room = footerRule - headerRule - 68;
    const layout = layoutLyrics(
      ctx,
      lines.length ? lines.slice(0, 6) : [{ original: '♪' }],
      textWidth,
      room,
      family
    );
    const baseline = headerRule + 34 + (room - layout.total) / 2;

    ctx.textAlign = selections.align;
    ctx.textBaseline = 'top';
    for (const row of layout.rows) {
      ctx.font = row.font;
      ctx.fillStyle = row.translated ? theme.muted : theme.ink;
      ctx.fillText(row.text, selections.align === 'center' ? w / 2 : pad, baseline + row.y);
    }

    const urlText = 'notchmuse.com';
    const showUrlText = showUrl?.checked;
    const signatureY = h - 88;

    if (signature.checked && showUrlText) {
      ctx.textAlign = 'left';
      ctx.textBaseline = 'middle';
      ctx.font = '500 24px ' + fonts.sans;
      ctx.fillStyle = theme.muted;
      ctx.fillText(urlText, pad, signatureY);

      ctx.textAlign = 'right';
      ctx.font = '600 27px ' + fonts.sans;
      ctx.fillText('NotchMuse', w - pad, signatureY);
      const nameWidth = ctx.measureText('NotchMuse').width;
      ctx.fillStyle = color;
      ctx.fillText('♪', w - pad - nameWidth - 9, signatureY);
    } else if (signature.checked) {
      ctx.textAlign = 'right';
      ctx.textBaseline = 'middle';
      ctx.font = '600 27px ' + fonts.sans;
      ctx.fillStyle = theme.muted;
      ctx.fillText('NotchMuse', w - pad, signatureY);
      const nameWidth = ctx.measureText('NotchMuse').width;
      ctx.fillStyle = color;
      ctx.fillText('♪', w - pad - nameWidth - 9, signatureY);
    } else if (showUrlText) {
      ctx.textAlign = 'right';
      ctx.textBaseline = 'middle';
      ctx.font = '500 24px ' + fonts.sans;
      ctx.fillStyle = theme.muted;
      ctx.fillText(urlText, w - pad, signatureY);
    }

    return layout.truncated || lines.length > 6;
  }

  function queueRender() {
    if (renderFrame) return;
    renderFrame = requestAnimationFrame(() => {
      renderFrame = undefined;
      const [width, height] = sizes[selections.ratio];
      const pixels = Math.max(1, Math.round(canvas.getBoundingClientRect().width * (window.devicePixelRatio || 1)));
      $('card-fit-status').textContent = draw(
        canvas,
        pixels,
        Math.max(1, Math.round(pixels * height / width))
      ) ? messages.truncated : '';
    });
  }

  async function applyCover(src, appleURL, choice) {
    const generation = ++artworkGeneration;
    coverStatus.textContent = messages.loading;
    clearCover.disabled = false;

    const image = new Image();
    image.src = src;

    try {
      await image.decode();
      if (generation !== artworkGeneration) return;

      artwork = image;
      for (const button of coverPicker.querySelectorAll('button')) {
        button.setAttribute('aria-pressed', String(button === choice));
      }

      const fromApple = /^https:\/\/(?:music|itunes)\.apple\.com\//i.test(appleURL || '');
      $('cover-source').hidden = !fromApple;
      if (fromApple) $('cover-apple-link').href = appleURL;
      coverStatus.textContent = messages.loaded;
      queueRender();
      tools.track('tool_success', analytics({ action: 'cover_load' }));
    } catch {
      if (generation !== artworkGeneration) return;
      coverStatus.textContent = messages.coverError;
      clearCover.disabled = !artwork;
      tools.track('tool_error', analytics({ action: 'cover_load', error_code: 'invalid_image' }));
    }
  }

  function showCovers(results) {
    const choices = results.map(result => {
      const button = document.createElement('button');
      button.type = 'button';
      button.setAttribute('aria-pressed', 'false');
      button.title = [result.trackName, result.artistName, result.albumName].filter(Boolean).join(' · ');
      button.setAttribute('aria-label', button.title);

      const frame = document.createElement('span');
      frame.className = 'tool-cover';
      frame.textContent = '♪';

      const image = new Image();
      image.alt = '';
      image.addEventListener('error', () => image.remove(), { once: true });
      image.src = tools.artworkProxy(result.artworkThumb);
      frame.append(image);
      button.append(frame);

      button.addEventListener('click', event => {
        tools.playSound('tick', event);
        applyCover(tools.artworkProxy(result.artworkUrl), result.appleMusicUrl, button);
      });

      return button;
    });

    coverPicker.replaceChildren(...choices);
  }

  $('cover-search').addEventListener('submit', async event => {
    event.preventDefault();

    const q = coverQuery.value.trim()
      || [title.value.trim(), artist.value.trim()].filter(Boolean).join(' ').slice(0, 200);

    if (!q) {
      coverStatus.textContent = messages.invalid;
      return;
    }

    coverSearch?.abort();
    const current = coverSearch = new AbortController();
    coverStatus.textContent = messages.searching;
    coverPicker.replaceChildren();
    tools.track('tool_start', analytics({ action: 'cover_search' }));

    try {
      const { results } = await tools.request('artwork-search', { q }, { signal: current.signal });
      if (current !== coverSearch) return;

      showCovers(results);
      coverStatus.textContent = results.length ? messages.coverCount(results.length) : messages.noCovers;
      tools.track('tool_success', analytics({ action: 'cover_search', result_count: results.length }));
    } catch (error) {
      if (current !== coverSearch) return;
      coverStatus.textContent = error.message === 'rate_limited' ? messages.limited : messages.coverError;
      tools.track('tool_error', analytics({ action: 'cover_search', error_code: error.message }));
    }
  });

  async function upload(file, event) {
    if (!file?.type.startsWith('image/')) {
      coverStatus.textContent = messages.image;
      return;
    }

    tools.playSound('plop', event);
    const url = URL.createObjectURL(file);
    try {
      await applyCover(url);
    } finally {
      URL.revokeObjectURL(url);
    }
  }

  coverFile.addEventListener('change', event => {
    if (coverFile.files[0]) upload(coverFile.files[0], event);
    coverFile.value = '';
  });

  coverDrop.addEventListener('dragover', event => {
    event.preventDefault();
    coverDrop.classList.add('is-dragover');
  });

  coverDrop.addEventListener('dragleave', () => coverDrop.classList.remove('is-dragover'));

  coverDrop.addEventListener('drop', event => {
    event.preventDefault();
    coverDrop.classList.remove('is-dragover');
    upload(event.dataTransfer.files[0], event);
  });

  clearCover.addEventListener('click', event => {
    resetCover();
    coverStatus.textContent = messages.cleared;
    edit(event);
  });

  for (const button of templates) {
    button.addEventListener('click', event => {
      chooseTemplate(button.dataset.template);
      edit(event);
    });
  }

  for (const button of swatches) {
    button.addEventListener('click', event => {
      chooseAccent(button.dataset.accent);
      edit(event);
    });
  }

  for (const button of document.querySelectorAll('[data-preset]')) {
    button.addEventListener('click', event => {
      if (userEdited) {
        undoSnapshot = snapshotForm();
        showPresetUndo();
      }
      loadPreset(presets[button.dataset.preset]);
      edit(event);
    });
  }

  if (presetUndoButton) {
    presetUndoButton.addEventListener('click', event => {
      restoreSnapshot(undoSnapshot);
      undoSnapshot = undefined;
      if (presetUndoBar) presetUndoBar.hidden = true;
      userEdited = true;
      edit(event);
    });
  }

  for (const key of Object.keys(selections)) {
    for (const button of document.querySelectorAll('[data-' + key + ']')) {
      button.addEventListener('click', event => {
        chooseSegment(key, button.dataset[key]);
        edit(event);
      });
    }
  }

  for (const input of [title, artist, album, lyrics, translation]) {
    input.addEventListener('input', event => {
      userEdited = true;
      edit(event);
    });
  }

  for (const input of [font, fontSize, signature]) {
    input.addEventListener('input', edit);
  }

  if (showUrl) showUrl.addEventListener('input', edit);
  accent.addEventListener('input', event => {
    chooseAccent('custom');
    edit(event);
  });

  function pngBlob() {
    const output = document.createElement('canvas');
    draw(output, ...sizes[selections.ratio]);

    return new Promise((resolve, reject) => {
      output.toBlob(blob => {
        if (blob) resolve(blob);
        else reject(new Error('export_failed'));
      }, 'image/png');
    });
  }

  function showShareBar() {
    if (shareBar) shareBar.hidden = false;
  }

  function shareText() {
    const songTitle = title.value.trim() || 'NotchMuse';
    const artistName = artist.value.trim() || (zh ? '未知歌手' : 'Unknown artist');
    return `「${songTitle}」— ${artistName} | Made with NotchMuse https://notchmuse.com/zh/lyrics-card-generator/`;
  }

  $('card-download').addEventListener('click', async event => {
    const metadata = analytics({ format: 'png' });
    const filename = tools.fileStem(title.value) + '-lyrics.png';

    try {
      tools.downloadBlob(filename, await pngBlob());
      tools.playSound('landed', event);
      tools.toast(messages.downloaded);
      tools.track('tool_export', metadata);
      showShareBar();
    } catch {
      tools.toast(messages.exportFailed);
      tools.track('tool_error', { ...metadata, action: 'export', error_code: 'export_failed' });
    }
  });

  $('card-copy').addEventListener('click', async event => {
    const metadata = analytics({ format: 'png' });

    try {
      if (!window.ClipboardItem || !navigator.clipboard?.write) throw new Error('clipboard');
      await navigator.clipboard.write([new ClipboardItem({ 'image/png': pngBlob() })]);
      tools.playSound('landed', event);
      tools.toast(messages.copied);
      tools.track('tool_copy', metadata);
      showShareBar();
    } catch {
      tools.toast(messages.clipboard);
      tools.track('tool_error', { ...metadata, action: 'copy', error_code: 'clipboard' });
    }
  });

  if (shareCopy) {
    shareCopy.addEventListener('click', async event => {
      try {
        if (!navigator.clipboard?.writeText) throw new Error('clipboard');
        await navigator.clipboard.writeText(shareText());
        tools.playSound('tick', event);
        tools.toast(messages.shareCopied);
      } catch {
        tools.toast(messages.clipboard);
      }
    });
  }

  $('find-lyrics').addEventListener('click', () => {
    const saved = tools.handoff.send({
      title: title.value,
      artist: artist.value,
      album: album.value,
      fromTool: 'lyrics_card_generator',
      targetTool: 'lyrics_downloader'
    });
    if (saved) tools.track('tool_handoff', { target_tool: 'lyrics_downloader' });
  });

  if (presetUndoBar) presetUndoBar.hidden = true;
  if (shareBar) shareBar.hidden = true;

  $('card-fallback').hidden = true;
  canvas.hidden = false;
  $('card-download').disabled = false;
  $('card-copy').disabled = false;
  chooseSegment('ratio', '1:1');

  const incoming = tools.handoff.consume('lyrics_card_generator');
  if (incoming && ['lyrics_downloader', 'lyrics_translator', 'song_finder_by_lyrics'].includes(incoming.fromTool)) {
    title.value = incoming.title || '';
    artist.value = incoming.artist || '';
    album.value = incoming.album || '';
    coverQuery.value = [title.value, artist.value].filter(Boolean).join(' ').slice(0, 200);

    const lines = incoming.originalLines?.length
      ? incoming.originalLines
      : incoming.selectedLines?.length
        ? incoming.selectedLines
        : (incoming.plainLyrics || tools.stripLrcTimestamps(incoming.syncedLyrics)).split(/\r?\n/).filter(Boolean);

    lyrics.value = lines.slice(0, 6).join('\n');

    const translated = incoming.translationLines || incoming.bilingualLines || [];
    if (incoming.bilingual || translated.some(Boolean)) {
      chooseSegment('mode', 'bilingual');
      translation.value = translated.join('\n');
    }

    const banner = $('card-import');
    banner.textContent = incoming.fromTool === 'lyrics_downloader'
      ? messages.imported
      : zh
        ? '已导入歌曲信息和可用歌词。'
        : 'Track details and available lyrics imported.';
    banner.hidden = false;

    if (incoming.artworkUrl) applyCover(tools.artworkProxy(incoming.artworkUrl));
  }

  new ResizeObserver(queueRender).observe(stage);
  window.addEventListener('resize', queueRender);
  queueRender();
})();
