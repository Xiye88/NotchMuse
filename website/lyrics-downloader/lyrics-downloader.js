(() => {
  'use strict';

  const tools = window.NotchMuseTools;
  const $ = id => document.getElementById(id);
  const zh = document.documentElement.lang === 'zh-Hans';
  const messages = zh ? {
    searching: '正在查找歌词版本…', found: n => '找到 ' + n + ' 个版本。',
    empty: '没有找到歌词。试试完整的歌曲名和歌手名。',
    invalid: '请输入歌曲名或歌手名。', error: '暂时无法搜索。请稍后重试。',
    limited: '搜索过于频繁。请稍等一分钟再试。',
    instrumental: '这个版本是纯音乐。', unavailable: '这个版本没有可导出的歌词。',
    selected: n => '最多选 6 行制作卡片 · 已选 ' + n + ' 行',
    limit: '一张卡片最多放 6 行。', copied: '已复制歌词。',
    copyError: '浏览器未能访问剪贴板，可切换到原始文本手动复制。',
    exported: format => '已下载 .' + format, handoffError: '当前浏览器无法传递歌词。',
    synced: '同步 .lrc', plain: '纯文本 .txt', instrumentalBadge: '纯音乐',
    catalog: 'LRCLIB 开放歌词库', cnCatalog: '补充中文歌词源', apple: 'Apple Music ↗'
  } : {
    searching: 'Finding versions…', found: n => n + (n === 1 ? ' version found.' : ' versions found.'),
    empty: 'No lyrics found. Try the full song title and artist.',
    invalid: 'Enter a song title or artist.', error: 'Search is temporarily unavailable. Try again shortly.',
    limited: 'Too many requests. Wait a minute and try again.',
    instrumental: 'This version is instrumental.', unavailable: 'This version has no exportable lyrics.',
    selected: n => 'Select up to 6 lines for a card · ' + n + ' selected',
    limit: 'A card can hold up to 6 lines.', copied: 'Lyrics copied.',
    copyError: 'Clipboard access failed. Open Raw text to copy manually.',
    exported: format => 'Downloaded .' + format, handoffError: 'This browser could not pass lyrics to the other tool.',
    synced: 'Synced .lrc', plain: 'Plain .txt', instrumentalBadge: 'Instrumental',
    catalog: 'LRCLIB open lyrics catalog', cnCatalog: 'Extended CJK lyrics', apple: 'Apple Music ↗'
  };

  const form = $('lyrics-search');
  const query = $('lyrics-query');
  const artist = $('lyrics-artist');
  const results = $('lyrics-results');
  const status = $('lyrics-status');
  const loading = $('lyrics-loading');
  const trackPanel = $('lyrics-selected-track');
  const list = $('lyric-lines');
  const raw = $('lyrics-raw');
  const rawToggle = $('lyrics-raw-toggle');
  const selection = $('lyrics-selection');
  const copy = $('lyrics-copy');
  const copyPlain = $('lyrics-copy-plain');
  const openEditor = $('lyrics-open-editor');
  const moreVersions = $('lyrics-more-versions');
  const moreLabel = moreVersions?.textContent;
  if (moreVersions) moreVersions.hidden = true;
  const tabs = [...document.querySelectorAll('[data-format]')];
  const exportButtons = [...document.querySelectorAll('[data-export]')];
  const scriptToggle = $('zh-script-toggle');
  const scriptButtons = scriptToggle ? [...scriptToggle.querySelectorAll('button[data-zh-script]')] : [];
  const zhScriptEnabled = Boolean(scriptToggle);
  let zhScriptMode = scriptButtons.find(button => button.getAttribute('aria-pressed') === 'true')?.dataset.zhScript || 'orig';
  let activeTrack;
  let lyrics = {};
  let sourceLyrics = {};
  let lyricLines = [];
  let format = 'lrc';
  let showRaw = false;
  let controller;
  let lastParams;
  let lastQuery = '';
  let currentTracks = [];
  let fetchedMore = false;

  function updateFeedbackContext() {
    window.__nmFeedbackContext = {
      query: lastQuery || '',
      track: activeTrack ? [activeTrack.trackName, activeTrack.artistName].filter(Boolean).join(' — ') : ''
    };
    window.dispatchEvent(new Event('nm-feedback-context'));
  }

  function beginQuery(params) {
    lastParams = { ...params };
    lastQuery = [params.q || params.track, params.artist].filter(Boolean).join(' — ');
    activeTrack = undefined;
    currentTracks = [];
    fetchedMore = false;
    if (moreVersions) {
      moreVersions.hidden = true;
      moreVersions.disabled = false;
      moreVersions.textContent = moreLabel;
    }
    updateFeedbackContext();
  }

  const selected = new Set();
  const thumbnailObserver = new IntersectionObserver(entries => {
    for (const entry of entries) {
      if (!entry.isIntersecting) continue;
      const image = entry.target;
      image.src = image.dataset.src;
      delete image.dataset.src;
      thumbnailObserver.unobserve(image);
    }
  }, { root: results, rootMargin: '120px' });

  const simplified = '爱怀恋着碍肮袄坝罢摆败办绊帮绑镑谤剥饱宝报备贝狈标表别宾滨饼并拨驳补参残蚕灿仓苍舱厕侧测层搀馋缠铲产长偿厂畅车彻尘陈衬称惩诚吃迟齿虫冲宠畴筹丑处触础储传创词辞聪从丛凑窜错达带贷单担胆弹当档党导灯邓敌涤点电淀顶锭订东冻栋斗读独断对队吨夺堕儿尔发罚阀丰风枫锋凤肤妇复该盖干赶秆赣冈刚钢缸广归龟轨规硅国过还汉号合轰红后壶户护欢环缓黄谎回汇会绘荤伙获击鸡积饥机绩极际剂济计记纪夹价坚歼艰间简见将浆讲酱奖降胶阶节洁结诫届紧尽进晋经惊竞旧举据剧惧觉开凯壳课垦恳库裤块矿扩腊来兰拦栏烂劳乐雷类离里礼历丽厉励连联炼练粮两辆疗辽猎临邻灵岭刘龙楼陆录虑滤卤虏鲁旅乱论锣萝逻骂买卖麦蛮猫贸么没霉们门闷梦弥谜绵缅庙灭民闽鸣亩纳难恼脑拟你腻酿鸟聂宁拧浓农诺欧盘辟骗飘凭评泼扑朴启气弃签迁钳浅钱枪墙桥乔亲轻庆穷权劝却确让热认纫荣绒软萨赛伞丧扫涩杀删闪陕伤舍摄设声胜师诗湿时识实蚀驶势释寿兽书术树帅双谁税顺说丝饲耸缩锁态坛汤烫涛腾题体条贴铁听厅头图团椭洼袜弯湾万网为韦违围卫温闻稳问乌无污吴务雾牺习系戏细虾吓峡鲜县线显现宪乡详响向萧销晓协写泻谢锌兴须选悬学寻训逊压亚严盐艳阳养样谣摇药爷页业叶医亿忆义艺议谊译异荫阴银饮隐应樱营蝇拥邮忧优犹游鱼娱与语吁誉圆园员缘远愿约跃运酝杂灾载赞脏凿责择则贼赠轧铡斋债沾毡战涨帐赵这针诊阵挣睁征证郑织职只纸钟终种众昼朱猪筑砖专转庄装壮状准浊资踪总纵钻';
  const traditional = '愛懷戀著礙骯襖壩罷擺敗辦絆幫綁鎊謗剝飽寶報備貝狽標錶別賓濱餅並撥駁補參殘蠶燦倉蒼艙廁側測層攙饞纏鏟產長償廠暢車徹塵陳襯稱懲誠喫遲齒蟲沖寵疇籌醜處觸礎儲傳創詞辭聰從叢湊竄錯達帶貸單擔膽彈當檔黨導燈鄧敵滌點電澱頂錠訂東凍棟鬥讀獨斷對隊噸奪墮兒爾發罰閥豐風楓鋒鳳膚婦復該蓋乾趕稈贛岡剛鋼缸廣歸龜軌規硅國過還漢號合轟紅後壺戶護歡環緩黃謊回匯會繪葷夥獲擊雞積饑機績極際劑濟計記紀夾價堅殲艱間簡見將漿講醬獎降膠階節潔結誡屆緊盡進晉經驚競舊舉據劇懼覺開凱殼課墾懇庫褲塊礦擴臘來蘭攔欄爛勞樂雷類離裡禮歷麗厲勵連聯煉練糧兩輛療遼獵臨鄰靈嶺劉龍樓陸錄慮濾鹵虜魯旅亂論鑼蘿邏罵買賣麥蠻貓貿麼沒黴們門悶夢彌謎綿緬廟滅民閩鳴畝納難惱腦擬你膩釀鳥聶寧擰濃農諾歐盤闢騙飄憑評潑撲樸啟氣棄籤遷鉗淺錢槍牆橋喬親輕慶窮權勸卻確讓熱認紉榮絨軟薩賽傘喪掃澀殺刪閃陝傷捨攝設聲勝師詩濕時識實蝕駛勢釋壽獸書術樹帥雙誰稅順說絲飼聳縮鎖態壇湯燙濤騰題體條貼鐵聽廳頭圖團橢窪襪彎灣萬網為韋違圍衛溫聞穩問烏無污吳務霧犧習係戲細蝦嚇峽鮮縣線顯現憲鄉詳響向蕭銷曉協寫瀉謝鋅興須選懸學尋訓遜壓亞嚴鹽豔陽養樣謠搖藥爺頁業葉醫億憶義藝議誼譯異蔭陰銀飲隱應櫻營蠅擁郵憂優猶遊魚娛與語籲譽圓園員緣遠願約躍運醞雜災載讚髒鑿責擇則賊贈軋鍘齋債沾氈戰漲帳趙這針診陣掙睜徵證鄭織職隻紙鐘終種眾晝朱豬築磚專轉莊裝壯狀準濁資蹤總縱鑽';
  const s2t = new Map([...simplified].map((char, index) => [char, traditional[index]]));
  const t2s = new Map([...traditional].map((char, index) => [char, simplified[index]]));

  function convertZhScript(text, mode) {
    if (mode === 'orig' || !text) return text;
    if (typeof window.NotchMuseZhScript?.convert === 'function') {
      return window.NotchMuseZhScript.convert(text, mode);
    }
    const table = mode === 's2t' ? s2t : t2s;
    return [...text].map(char => table.get(char) || char).join('');
  }

  function node(tag, className, text) {
    const element = document.createElement(tag);
    if (className) element.className = className;
    if (text) element.textContent = text;
    return element;
  }

  function cover(track, eager = false) {
    const art = node('span', 'tool-cover', Array.from(track.trackName || '♪').slice(0, 1).join('').toUpperCase());
    art.setAttribute('aria-hidden', 'true');
    if (track.artworkUrl) {
      const image = node('img');
      image.alt = '';
      image.addEventListener('error', () => image.remove(), { once: true });
      art.append(image);
      const src = tools.artworkProxy(track.artworkUrl);
      if (eager) image.src = src;
      else {
        image.dataset.src = src;
        thumbnailObserver.observe(image);
      }
    }
    return art;
  }

  function tags(track) {
    const badges = node('span', 'tool-badges');
    if (Number.isFinite(track.duration) && track.duration > 0) badges.append(node('span', 'tool-badge', tools.formatDuration(track.duration)));
    if (track.hasSynced) badges.append(node('span', 'tool-badge timed', messages.synced));
    if (track.hasPlain || track.hasSynced) badges.append(node('span', 'tool-badge', messages.plain));
    if (track.instrumental) badges.append(node('span', 'tool-badge', messages.instrumentalBadge));
    return badges;
  }

  function externalBadge(label, href) {
    const link = node('a', 'tool-badge', label);
    link.href = href;
    link.target = '_blank';
    link.rel = 'noopener noreferrer';
    return link;
  }

  function renderHeader(track) {
    const header = $('track-header');
    const text = node('div');
    const badges = node('div', 'tool-badges');
    if (track.source && track.source !== 'lrclib') badges.append(node('span', 'tool-badge', messages.cnCatalog));
    else badges.append(externalBadge(messages.catalog, 'https://lrclib.net/'));
    if (/^https:\/\/(?:music|itunes)\.apple\.com\//i.test(track.appleMusicUrl || '')) badges.append(externalBadge(messages.apple, track.appleMusicUrl));
    text.append(node('h3', '', track.trackName), node('p', 'tool-meta', [track.artistName, track.albumName].filter(Boolean).join(' · ')), badges);
    header.replaceChildren(cover(track, true), text);
  }

  function updateSelection() {
    selection.textContent = lyricLines.length ? messages.selected(selected.size) : '';
  }

  function drawLyrics() {
    const value = lyrics[format] || '';
    raw.hidden = !showRaw || !value;
    raw.textContent = showRaw ? value : '';
    rawToggle.setAttribute('aria-pressed', String(showRaw));
    rawToggle.disabled = !value;
    copy.disabled = !value;
    if (copyPlain) copyPlain.disabled = !lyrics.txt && !lyrics.lrc;
    if (openEditor) openEditor.disabled = !lyrics.lrc && !lyrics.txt;
    for (const button of exportButtons) button.disabled = !lyrics[button.dataset.export];

    list.hidden = showRaw || !lyricLines.length;
    list.replaceChildren();
    if (list.hidden) return updateSelection();

    const fragment = document.createDocumentFragment();
    for (const [index, line] of lyricLines.entries()) {
      const item = node('li');
      const button = node('button', 'lyric-line');
      button.type = 'button';
      button.setAttribute('aria-pressed', String(selected.has(index)));
      if (line.timeMs != null && format !== 'txt') {
        const time = node('time', '', tools.formatDuration(line.timeMs / 1000));
        time.dateTime = 'PT' + line.timeMs / 1000 + 'S';
        button.append(time);
      }
      button.append(node('span', '', line.text));
      button.addEventListener('click', event => {
        if (selected.has(index)) selected.delete(index);
        else if (selected.size < 6) selected.add(index);
        else {
          tools.playSound('bump', event);
          return tools.toast(messages.limit);
        }
        button.setAttribute('aria-pressed', String(selected.has(index)));
        tools.playSound('tick', event);
        updateSelection();
      });
      item.append(button);
      fragment.append(item);
    }
    list.append(fragment);
    updateSelection();
  }

  function applyScriptMode() {
    const synced = convertZhScript(sourceLyrics.lrc || '', zhScriptMode);
    const plain = convertZhScript(sourceLyrics.txt || '', zhScriptMode);
    lyrics = {
      lrc: synced,
      txt: plain,
      srt: synced ? tools.lrcToSrt(synced, activeTrack?.duration) : ''
    };
    lyricLines = synced
      ? tools.parseLrc(synced)
      : plain.split(/\r?\n/).map(text => ({ text })).filter(line => line.text.trim());
    drawLyrics();
  }

  function setFormat(next) {
    format = next;
    const tab = tabs.find(button => button.dataset.format === next);
    tools.selectTab(tab.parentElement, tab);
    drawLyrics();
  }

  function choose(track, button) {
    activeTrack = track;
    updateFeedbackContext();
    for (const row of results.querySelectorAll('.track-choice')) row.setAttribute('aria-pressed', String(row === button));
    selected.clear();
    showRaw = false;
    const synced = track.syncedLyrics || '';
    const plain = track.plainLyrics || tools.stripLrcTimestamps(synced);
    sourceLyrics = { lrc: synced, txt: plain };
    const timed = tools.parseLrc(synced);
    lyricLines = timed.length ? timed : plain.split(/\r?\n/).map(text => ({ text: text.trim() })).filter(line => line.text);
    lyrics = { lrc: timed.length ? synced : '', txt: plain, srt: timed.length ? tools.lrcToSrt(synced, track.duration) : '' };
    applyScriptMode();
    for (const tab of tabs) tab.disabled = !lyrics[tab.dataset.format];
    for (const link of [$('make-card'), $('translate-lyrics'), $('edit-lrc')]) link.hidden = !lyricLines.length;
    $('track-status').textContent = lyricLines.length ? '' : track.instrumental ? messages.instrumental : messages.unavailable;
    $('lyrics-empty').hidden = true;
    trackPanel.hidden = false;
    renderHeader(track);
    setFormat(lyrics.lrc ? 'lrc' : 'txt');
  }

  function showResults(tracks, hasMoreSources, preferred) {
    currentTracks = tracks;
    if (moreVersions) moreVersions.hidden = fetchedMore || hasMoreSources === false;
    const rows = tracks.map(track => {
      const item = node('li');
      const button = node('button', 'track-choice');
      const label = node('span', 'track-label');
      button.type = 'button';
      button.setAttribute('aria-pressed', 'false');
      label.append(node('strong', '', track.trackName), node('span', 'tool-meta', [track.artistName, track.albumName].filter(Boolean).join(' · ')), tags(track));
      button.append(cover(track), label);
      button.addEventListener('click', event => {
        if (activeTrack === track) return;
        tools.playSound('step', event);
        choose(track, button);
        const rect = trackPanel.getBoundingClientRect();
        if (rect.top < 0 || rect.top > window.innerHeight * 0.72) trackPanel.scrollIntoView({ behavior: window.matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth', block: 'nearest' });
      });
      item.append(button);
      return item;
    });
    results.replaceChildren(...rows);
    results.hidden = !tracks.length;
    if (!tracks.length) return;
    const preferredIndex = tracks.indexOf(preferred);
    if (preferredIndex >= 0) {
      const button = rows[preferredIndex].firstElementChild;
      if (preferred === activeTrack) button.setAttribute('aria-pressed', 'true');
      else choose(preferred, button);
      return;
    }
    const firstSynced = tracks.findIndex(track => track.hasSynced && !track.instrumental);
    const firstPlayable = tracks.findIndex(track => (track.hasPlain || track.hasSynced) && !track.instrumental);
    const best = firstSynced >= 0 ? firstSynced : firstPlayable >= 0 ? firstPlayable : 0;
    choose(tracks[best], rows[best].firstElementChild);
  }

  function versionKey(track) {
    const id = track.id ?? track.lrclibId;
    const identity = id ?? [track.trackName, track.artistName, track.albumName, track.duration, track.syncedLyrics, track.plainLyrics];
    return JSON.stringify([track.source || 'lrclib', String(id ?? ''), id == null ? identity : null]);
  }

  moreVersions?.addEventListener('click', async event => {
    event.preventDefault();
    if (!lastParams || fetchedMore || moreVersions.disabled || moreVersions.hidden) return;
    const current = controller;
    moreVersions.disabled = true;
    moreVersions.textContent = zh ? '正在查找更多版本…' : 'Checking more versions…';
    try {
      const payload = await tools.request('lyrics-search', { ...lastParams, more: 1 }, { signal: current.signal });
      if (current !== controller) return;
      const versions = new Map(currentTracks.map(track => [versionKey(track), track]));
      const added = [];
      for (const track of payload.results) {
        const key = versionKey(track);
        if (versions.has(key)) continue;
        versions.set(key, track);
        added.push(track);
      }
      fetchedMore = true;
      if (added.length === 0) {
        moreVersions.hidden = true;
        tools.showToast(zh ? '当前已是全部可用版本' : 'Already showing all available versions');
        return;
      }
      const tracks = [...versions.values()];
      const next = added[0];
      thumbnailObserver.disconnect();
      showResults(tracks, payload.hasMoreSources, next);
      status.textContent = tracks.length ? messages.found(tracks.length) : messages.empty;
      window.NotchMuseFeedback?.showInline?.({ searchState: tracks.length ? 'has_results' : 'no_results' });
      tools.showToast(zh ? '已加载更多版本，可在左侧切换' : 'Loaded more versions — pick from the list');
    } catch (error) {
      if (current === controller) tools.toast(error.message === 'rate_limited' ? messages.limited : messages.error);
    } finally {
      if (current === controller) {
        moreVersions.disabled = false;
        moreVersions.textContent = moreLabel;
      }
    }
  });

  async function search(params, event) {
    tools.playSound('step', event);
    tools.track('tool_start', { action: 'search' });
    controller?.abort();
    const current = controller = new AbortController();
    status.textContent = messages.searching;
    loading.hidden = false;
    results.hidden = true;
    form.querySelector('button[type="submit"]')?.setAttribute('aria-busy', 'true');
    thumbnailObserver.disconnect();
    results.replaceChildren();
    beginQuery(params);
    trackPanel.hidden = true;
    $('lyrics-empty').hidden = false;
    window.NotchMuseFeedback?.hideInline?.();
    try {
      const data = await tools.request('lyrics-search', params, { signal: current.signal });
      if (current !== controller) return;
      showResults(data.results, data.hasMoreSources);
      status.textContent = data.results.length ? messages.found(data.results.length) : messages.empty;
      if (data.results.length > 0) {
        tools.track('tool_success', { action: 'search', result_count: data.results.length, has_results: true, has_synced: data.results.some(track => Boolean(track.hasSynced)) });
        window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      } else {
        tools.track('tool_no_results', { action: 'search', result_count: 0, has_results: false, has_synced: false });
        window.NotchMuseFeedback?.showInline?.({ searchState: 'no_results' });
      }
    } catch (error) {
      if (current !== controller) return;
      status.textContent = error.message === 'rate_limited' ? messages.limited : error.message === 'invalid_query' ? messages.invalid : messages.error;
      tools.track('tool_error', { action: 'search', error_code: error.message });
      window.NotchMuseFeedback?.showInline?.({ searchState: 'no_results' });
    } finally {
      if (current === controller) {
        loading.hidden = true;
        form.querySelector('button[type="submit"]')?.setAttribute('aria-busy', 'false');
      }
    }
  }

  form.addEventListener('submit', event => {
    event.preventDefault();
    const q = query.value.trim();
    const filter = artist.value.trim();
    if (q) search(filter ? { q, artist: filter } : { q }, event);
    else if (filter) search({ q: filter }, event);
    else {
      status.textContent = messages.invalid;
      query.focus();
    }
  });

  for (const button of document.querySelectorAll('[data-song]')) {
    button.addEventListener('click', event => {
      query.value = button.dataset.song;
      artist.value = button.dataset.artist;
      search({ track: query.value, artist: artist.value }, event);
    });
  }

  for (const tab of tabs) {
    tab.addEventListener('click', event => {
      tools.playSound('tick', event);
      showRaw = tab.dataset.format === 'srt';
      setFormat(tab.dataset.format);
    });
  }

  if (zhScriptEnabled) {
    for (const button of scriptButtons) {
      button.addEventListener('click', event => {
        zhScriptMode = button.dataset.zhScript;
        for (const item of scriptButtons) item.setAttribute('aria-pressed', String(item === button));
        tools.playSound('tick', event);
        applyScriptMode();
      });
    }
  }

  rawToggle.addEventListener('click', event => {
    showRaw = !showRaw;
    tools.playSound('tick', event);
    drawLyrics();
  });

  async function copyLyrics(event, plain) {
    event.preventDefault();
    if (!activeTrack) return;
    const currentFormat = plain ? 'txt' : format;
    const value = plain
      ? tools.stripLrcTimestamps((lyrics.txt || lyrics.lrc || '').replace(/\[[a-z]+:[^\]\r\n]*\]/gi, ''))
      : lyrics[currentFormat];
    if (!value) return tools.toast(messages.unavailable);
    try {
      await navigator.clipboard.writeText(value);
      tools.playSound('landed', event);
      tools.showToast(plain ? (zh ? '已复制纯文本歌词' : 'Plain lyrics copied') : (zh ? '已复制歌词' : 'Lyrics copied'));
      tools.track('tool_copy', { format: currentFormat });
    } catch {
      tools.toast(messages.copyError);
      tools.track('tool_error', { action: 'copy', error_code: 'clipboard' });
    }
  }

  copy.addEventListener('click', event => copyLyrics(event, false));
  copyPlain?.addEventListener('click', event => copyLyrics(event, true));

  function openLrcEditor(event) {
    event.preventDefault();
    const text = lyrics.lrc || lyrics.txt;
    if (!activeTrack || !text) return;
    try {
      sessionStorage.setItem('notchmuse_lrc_handoff', JSON.stringify({
        text, title: activeTrack.trackName || '', artist: activeTrack.artistName || ''
      }));
    } catch {
      return tools.toast(messages.handoffError);
    }
    window.location.assign(zh ? '/zh/lrc-editor/' : '/lrc-editor/');
  }

  openEditor?.addEventListener('click', openLrcEditor);
  $('edit-lrc')?.addEventListener('click', openLrcEditor);

  for (const button of exportButtons) {
    button.addEventListener('click', event => {
      const extension = button.dataset.export;
      const filename = tools.fileStem([activeTrack.trackName, activeTrack.artistName].filter(Boolean).join(' - '));
      tools.downloadTextFile(filename + '.' + extension, lyrics[extension]);
      tools.playSound('landed', event);
      tools.toast(messages.exported(extension));
      tools.track('tool_export', { format: extension });
    });
  }

  for (const [id, targetTool] of [['make-card', 'lyrics_card_generator'], ['translate-lyrics', 'lyrics_translator'], ['play-lrc', 'lrc_player']]) {
    const link = $(id);
    if (!link) continue;
    link.addEventListener('click', event => {
      const selectedLines = [...selected].sort((a, b) => a - b).map(index => lyricLines[index].text);
      const saved = tools.handoff.send({
        title: activeTrack.trackName,
        artist: activeTrack.artistName,
        album: activeTrack.albumName,
        artworkUrl: activeTrack.artworkUrl,
        duration: activeTrack.duration,
        syncedLyrics: lyrics.lrc,
        plainLyrics: lyrics.txt,
        selectedLines,
        fromTool: 'lyrics_downloader',
        targetTool
      });
      if (!saved) {
        event.preventDefault();
        tools.toast(messages.handoffError);
        tools.track('tool_error', { action: 'handoff', error_code: 'storage' });
        return;
      }
      tools.track('tool_handoff', { target_tool: targetTool, line_count: selectedLines.length });
    });
  }

  const incoming = tools.handoff.consume('lyrics_downloader');
  if (incoming?.fromTool === 'lyrics_card_generator' || incoming?.fromTool === 'song_finder_by_lyrics') {
    query.value = [incoming.title, incoming.artist].filter(Boolean).join(' ').slice(0, 200);
  }

  if (incoming?.fromTool === 'song_finder_by_lyrics' && incoming.title) {
    const params = { track: incoming.title, artist: incoming.artist || '' };
    if (!incoming.lrclibId) search(params);
    else {
      beginQuery(params);
      const current = controller = new AbortController();
      status.textContent = messages.searching;
      loading.hidden = false;
      tools.track('tool_start', { action: 'search' });
      tools.request('lyrics-get', { id: incoming.lrclibId }, { signal: current.signal }).then(({ track }) => {
        if (current !== controller) return;
        showResults([{ ...track, artworkUrl: incoming.artworkUrl || track.artworkUrl }]);
        status.textContent = messages.found(1);
        tools.track('tool_success', { action: 'search', result_count: 1, has_results: true, has_synced: Boolean(track.hasSynced) });
        window.NotchMuseFeedback?.showInline?.({ searchState: 'has_results' });
      }).catch(() => {
        if (current === controller) search(params);
      }).finally(() => {
        if (current === controller) loading.hidden = true;
      });
    }
  }

  if (!incoming) {
    const params = new URLSearchParams(window.location.search);
    const q = (params.get('q') || '').trim().slice(0, 200);
    const track = (params.get('track') || '').trim().slice(0, 200);
    const artistName = (params.get('artist') || '').trim().slice(0, 200);
    if (q || track || artistName) {
      query.value = q || track;
      artist.value = artistName;
      search(q ? { q, ...(artistName ? { artist: artistName } : {}) } : track ? { track, ...(artistName ? { artist: artistName } : {}) } : { q: artistName });
    }
  }
})();
