(function (window) {
  'use strict';

  var INITIALS = ['g', 'kk', 'n', 'd', 'tt', 'r', 'm', 'b', 'pp', 's', 'ss', '', 'j', 'jj', 'ch', 'k', 't', 'p', 'h'];
  var MEDIALS = ['a', 'ae', 'ya', 'yae', 'eo', 'e', 'yeo', 'ye', 'o', 'wa', 'wae', 'oe', 'yo', 'u', 'weo', 'we', 'wi', 'yu', 'eu', 'ui', 'i'];
  var FINALS = ['', 'k', 'k', 'ks', 'n', 'nj', 'nh', 't', 'l', 'lk', 'lm', 'lp', 'ls', 'lt', 'lp', 'lh', 'm', 'p', 'ps', 't', 't', 'ng', 't', 't', 'k', 't', 'p', 'h'];

  var FINAL_INDEX = {
    'ㄱ': 1, 'ㄲ': 2, 'ㄳ': 3, 'ㄴ': 4, 'ㄵ': 5, 'ㄶ': 6,
    'ㄷ': 7, 'ㄹ': 8, 'ㄺ': 9, 'ㄻ': 10, 'ㄼ': 11, 'ㄽ': 12,
    'ㄾ': 13, 'ㄿ': 14, 'ㅀ': 15, 'ㅁ': 16, 'ㅂ': 17, 'ㅄ': 18,
    'ㅅ': 19, 'ㅆ': 20, 'ㅇ': 21, 'ㅈ': 22, 'ㅊ': 23, 'ㅋ': 24,
    'ㅌ': 25, 'ㅍ': 26, 'ㅎ': 27
  };

  var JAPANESE_MONOGRAPHS = {
    'あ': 'a', 'い': 'i', 'う': 'u', 'え': 'e', 'お': 'o',
    'か': 'ka', 'き': 'ki', 'く': 'ku', 'け': 'ke', 'こ': 'ko',
    'さ': 'sa', 'し': 'shi', 'す': 'su', 'せ': 'se', 'そ': 'so',
    'た': 'ta', 'ち': 'chi', 'つ': 'tsu', 'て': 'te', 'と': 'to',
    'な': 'na', 'に': 'ni', 'ぬ': 'nu', 'ね': 'ne', 'の': 'no',
    'は': 'ha', 'ひ': 'hi', 'ふ': 'fu', 'へ': 'he', 'ほ': 'ho',
    'ま': 'ma', 'み': 'mi', 'む': 'mu', 'め': 'me', 'も': 'mo',
    'や': 'ya', 'ゆ': 'yu', 'よ': 'yo',
    'ら': 'ra', 'り': 'ri', 'る': 'ru', 'れ': 're', 'ろ': 'ro',
    'わ': 'wa', 'を': 'wo', 'ん': 'n',
    'が': 'ga', 'ぎ': 'gi', 'ぐ': 'gu', 'げ': 'ge', 'ご': 'go',
    'ざ': 'za', 'じ': 'ji', 'ず': 'zu', 'ぜ': 'ze', 'ぞ': 'zo',
    'だ': 'da', 'ぢ': 'ji', 'づ': 'zu', 'で': 'de', 'ど': 'do',
    'ば': 'ba', 'び': 'bi', 'ぶ': 'bu', 'べ': 'be', 'ぼ': 'bo',
    'ぱ': 'pa', 'ぴ': 'pi', 'ぷ': 'pu', 'ぺ': 'pe', 'ぽ': 'po',
    'ゔ': 'vu'
  };

  var JAPANESE_DIGRAPHS = {
    'きゃ': 'kya', 'きゅ': 'kyu', 'きょ': 'kyo',
    'しゃ': 'sha', 'しゅ': 'shu', 'しょ': 'sho',
    'ちゃ': 'cha', 'ちゅ': 'chu', 'ちょ': 'cho',
    'にゃ': 'nya', 'にゅ': 'nyu', 'にょ': 'nyo',
    'ひゃ': 'hya', 'ひゅ': 'hyu', 'ひょ': 'hyo',
    'みゃ': 'mya', 'みゅ': 'myu', 'みょ': 'myo',
    'りゃ': 'rya', 'りゅ': 'ryu', 'りょ': 'ryo',
    'ぎゃ': 'gya', 'ぎゅ': 'gyu', 'ぎょ': 'gyo',
    'じゃ': 'ja', 'じゅ': 'ju', 'じょ': 'jo',
    'びゃ': 'bya', 'びゅ': 'byu', 'びょ': 'byo',
    'ぴゃ': 'pya', 'ぴゅ': 'pyu', 'ぴょ': 'pyo',
    'いぇ': 'ye', 'うぃ': 'wi', 'うぇ': 'we', 'うぉ': 'wo',
    'きぇ': 'kye', 'ぎぇ': 'gye',
    'しぇ': 'she', 'じぇ': 'je',
    'ちぇ': 'che',
    'にぇ': 'nye', 'ひぇ': 'hye', 'びぇ': 'bye', 'ぴぇ': 'pye',
    'てぃ': 'ti', 'でぃ': 'di', 'とぅ': 'tu', 'どぅ': 'du',
    'ふぁ': 'fa', 'ふぃ': 'fi', 'ふぇ': 'fe', 'ふぉ': 'fo',
    'ふゅ': 'fyu', 'ゔぁ': 'va', 'ゔぃ': 'vi', 'ゔぇ': 've',
    'ゔぉ': 'vo', 'ゔゅ': 'vyu',
    'う゛ぁ': 'va', 'う゛ぃ': 'vi', 'う゛ぇ': 've', 'う゛ぉ': 'vo',
    'し゛ぇ': 'je', 'つぁ': 'tsa', 'つぃ': 'tsi', 'つぇ': 'tse',
    'つぉ': 'tso', 'てゅ': 'tyu', 'でゅ': 'dyu',
    'とぁ': 'twa', 'とぃ': 'twi', 'とぇ': 'twe', 'とぉ': 'two'
  };

  var JAPANESE_KANJI = {
    '世界': 'sekai', '未来': 'mirai', '時間': 'jikan', '言葉': 'kotoba', '笑顔': 'egao',
    '記憶': 'kioku', '季節': 'kisetsu', '夜空': 'yozora', '星空': 'hoshizora', '朝日': 'asahi',
    '夕日': 'yuuhi', '青空': 'aozora', '本当': 'hontou', '大切': 'taisetsu', '約束': 'yakusoku',
    '奇跡': 'kiseki', '永遠': 'eien', '瞬間': 'shunkan', '気持ち': 'kimochi', '一人': 'hitori',
    '二人': 'futari', '今日': 'kyou', '明日': 'ashita', '昨日': 'kinou', '今夜': 'konya',
    '大好き': 'daisuki', 'ありがとう': 'arigatou', '愛してる': 'aishiteru', '愛して': 'aishite',
    '大丈夫': 'daijoubu', 'さよなら': 'sayonara', '恋人': 'koibito', '恋心': 'koigokoro',
    '思い出': 'omoide', '願い': 'negai', '願い事': 'negaigoto', '希望': 'kibou', '未来へ': 'mirai e',
    '明日へ': 'ashita e', '毎日': 'mainichi', '毎晩': 'maiban', '最後': 'saigo', '最初': 'saisho',
    '最高': 'saikou', '最低': 'saitei', '本当に': 'hontou ni', '一緒': 'issho', '一緒に': 'issho ni',
    '世界中': 'sekaijuu', '遠く': 'tooku', '近く': 'chikaku', '大人': 'otona', '子供': 'kodomo',
    '友達': 'tomodachi', '家族': 'kazoku', '名前': 'namae', '理由': 'riyuu', '意味': 'imi',
    '答え': 'kotae', '未来図': 'miraizu', '運命': 'unmei', '奇麗': 'kirei', '綺麗': 'kirei',
    '自由': 'jiyuu', '孤独': 'kodoku', '幸せ': 'shiawase', '不安': 'fuan', '安心': 'anshin',
    '悲しい': 'kanashii', '嬉しい': 'ureshii', '楽しい': 'tanoshii', '寂しい': 'sabishii',
    '美しい': 'utsukushii', '新しい': 'atarashii', '優しい': 'yasashii', '大きい': 'ookii',
    '小さい': 'chiisai', '強い': 'tsuyoi', '弱い': 'yowai', '赤い': 'akai', '白い': 'shiroi',
    '黒い': 'kuroi', '青い': 'aoi', '遠い': 'tooi', '明るい': 'akarui', '暗い': 'kurai',
    '愛': 'ai', '恋': 'koi', '心': 'kokoro', '夜': 'yoru', '光': 'hikari', '風': 'kaze',
    '雨': 'ame', '空': 'sora', '星': 'hoshi', '夢': 'yume', '涙': 'namida', '君': 'kimi',
    '僕': 'boku', '私': 'watashi', '俺': 'ore', 'あなた': 'anata', '花': 'hana', '海': 'umi',
    '声': 'koe', '歌': 'uta', '手': 'te', '目': 'me', '道': 'michi', '雪': 'yuki',
    '月': 'tsuki', '夏': 'natsu', '春': 'haru', '秋': 'aki', '冬': 'fuyu', '桜': 'sakura',
    '翼': 'tsubasa', '扉': 'tobira', '鍵': 'kagi', '影': 'kage', '色': 'iro', '音': 'oto',
    '街': 'machi', '町': 'machi', '家': 'ie', '人': 'hito', '時': 'toki', '日': 'hi',
    '今': 'ima', '誰': 'dare', '何': 'nani', '全部': 'zenbu', '全て': 'subete', '力': 'chikara',
    '命': 'inochi', '体': 'karada', '頭': 'atama', '顔': 'kao', '髪': 'kami', '指': 'yubi',
    '足': 'ashi', '声': 'koe', '世界': 'sekai', '場所': 'basho', '景色': 'keshiki',
    '未来': 'mirai', '過去': 'kako', '現在': 'genzai', '始まり': 'hajimari', '終わり': 'owari',
    '上': 'ue', '下': 'shita', '中': 'naka', '前': 'mae', '後': 'ato', '灯台': 'toudai',
    '始め': 'hajime', '終わり': 'owari', '出会い': 'deai', '別れ': 'wakare', '涙': 'namida',
    '笑い': 'warai', '笑う': 'warau', '泣く': 'naku', '生きる': 'ikiru', '死ぬ': 'shinu',
    '信じる': 'shinjiru', '守る': 'mamoru', '変わる': 'kawaru', '変える': 'kaeru', '戻る': 'modoru',
    '進む': 'susumu', '走る': 'hashiru', '歩く': 'aruku', '飛ぶ': 'tobu', '歌う': 'utau',
    '踊る': 'odoru', '聞く': 'kiku', '聴く': 'kiku', '見る': 'miru', '見える': 'mieru',
    '知る': 'shiru', '忘れる': 'wasureru', '覚える': 'oboeru', '感じる': 'kanjiru', '伝える': 'tsutaeru',
    '求める': 'motomeru', '愛する': 'aisuru', '好き': 'suki', '嫌い': 'kirai', '大事': 'daiji',
    '大切な': 'taisetsu na', '本物': 'honmono', '真実': 'shinjitsu', '嘘': 'uso', '秘密': 'himitsu',
    '答え': 'kotae', '問い': 'toi', '理由': 'riyuu', '約束': 'yakusoku', '未来': 'mirai',
    '一番': 'ichiban', '初めて': 'hajimete', '何度も': 'nando mo', 'いつも': 'itsumo',
    'ずっと': 'zutto', 'もっと': 'motto', 'きっと': 'kitto', 'たぶん': 'tabun', '何時': 'itsu',
    '何処': 'doko', '何故': 'naze', '本気': 'honki', '元気': 'genki', '大地': 'daichi',
    '太陽': 'taiyou', '月明かり': 'tsukiakari', '光景': 'koukei', '風景': 'fuukei',
    '音楽': 'ongaku', '物語': 'monogatari', '主人公': 'shujinkou', '声': 'koe', '歌声': 'utagoe',
    '恋愛': 'renai', '青春': 'seishun', '人生': 'jinsei', '毎日': 'mainichi', '世界観': 'sekaikan'
  };

  function isHangul(ch) {
    return ch >= '\uAC00' && ch <= '\uD7A3';
  }

  function isKana(ch) {
    return ch >= '\u3040' && ch <= '\u30FF';
  }

  function isHan(ch) {
    return ch >= '\u4E00' && ch <= '\u9FFF';
  }

  function detectLanguage(text) {
    var hangul = 0;
    var kana = 0;
    var han = 0;

    for (var i = 0; i < String(text || '').length; i += 1) {
      var ch = text.charAt(i);
      if (isHangul(ch)) {
        hangul += 1;
      } else if (isKana(ch)) {
        kana += 1;
      } else if (isHan(ch)) {
        han += 1;
      }
    }

    if (hangul > 0 && (kana === 0 || hangul >= kana)) {
      return 'ko';
    }
    if (kana > 0) {
      return 'ja';
    }
    if (han > 0) {
      return 'zh';
    }
    return 'auto';
  }

  function decomposeHangul(ch) {
    var code = ch.charCodeAt(0) - 0xAC00;
    var initial = Math.floor(code / 588);
    var medial = Math.floor((code % 588) / 28);
    var final = code % 28;
    return {
      ch: ch,
      initial: initial,
      medial: medial,
      final: final,
      onset: INITIALS[initial],
      vowel: MEDIALS[medial],
      coda: FINALS[final]
    };
  }

  function isPalatalMedial(medial) {
    return medial === 20 || medial === 2 || medial === 6 || medial === 12 || medial === 17;
  }

  function codaParts(finalIndex) {
    var parts = {
      3: [1, 19],
      5: [4, 22],
      6: [4, 27],
      9: [1, 8],
      10: [1, 16],
      11: [8, 17],
      12: [8, 19],
      13: [8, 25],
      14: [8, 26],
      15: [8, 27],
      18: [17, 19]
    };
    return parts[finalIndex] || null;
  }

  function romanizeKoreanWord(word) {
    var syllables = [];
    for (var i = 0; i < word.length; i += 1) {
      syllables.push(decomposeHangul(word.charAt(i)));
    }

    for (i = 0; i < syllables.length - 1; i += 1) {
      var current = syllables[i];
      var next = syllables[i + 1];
      var nextIsIeung = next.initial === 11;
      var nextIsPalatal = nextIsIeung && isPalatalMedial(next.medial);

      if (current.final === 27 && next.initial === 11) {
        current.final = 0;
        current.coda = '';
      }

      if ((current.final === 6 || current.final === 15) && next.initial === 11) {
        current.final = current.final === 6 ? 4 : 8;
        current.coda = current.final === 4 ? 'n' : 'l';
      }

      if (nextIsPalatal && (current.final === 7 || current.final === 25)) {
        next.initial = current.final === 7 ? 12 : 14;
        next.onset = current.final === 7 ? 'j' : 'ch';
        current.final = 0;
        current.coda = '';
        continue;
      }

      if (current.final === 27 && (next.initial === 0 || next.initial === 3 || next.initial === 7 || next.initial === 12)) {
        next.initial = { 0: 15, 3: 16, 7: 17, 12: 14 }[next.initial];
        next.onset = { 15: 'k', 16: 't', 17: 'p', 14: 'ch' }[next.initial];
        current.final = 0;
        current.coda = '';
        continue;
      }

      if ((current.final === 1 || current.final === 2 || current.final === 7 || current.final === 17 || current.final === 22) &&
          next.initial === 18) {
        next.initial = { 1: 15, 2: 15, 7: 16, 17: 17, 22: 14 }[current.final];
        next.onset = { 15: 'k', 16: 't', 17: 'p', 14: 'ch' }[next.initial];
        current.final = 0;
        current.coda = '';
        continue;
      }

      if (next.initial === 2 || next.initial === 6 || next.initial === 7) {
        if (current.final === 1 || current.final === 2 || current.final === 24) {
          current.final = 21;
          current.coda = 'ng';
        } else if (current.final === 7 || current.final === 19 || current.final === 20 || current.final === 22 || current.final === 23 || current.final === 25) {
          current.final = 4;
          current.coda = 'n';
        } else if (current.final === 17 || current.final === 26 || current.final === 18) {
          current.final = 16;
          current.coda = 'm';
        }
      }

      if (current.final === 4 && next.initial === 5) {
        current.final = 8;
        current.coda = 'l';
        next.initial = 5;
        next.onset = 'l';
      } else if (current.final === 8 && next.initial === 2) {
        next.initial = 5;
        next.onset = 'l';
      }

      if (nextIsIeung && current.final > 0 && current.final !== 21 && current.final !== 27) {
        var parts = codaParts(current.final);
        if (parts) {
          current.final = parts[0];
          current.coda = FINALS[parts[0]];
          next.initial = parts[1] === 19 ? 9 : parts[1] === 22 ? 12 : parts[1] === 27 ? 18 : parts[1];
          next.onset = INITIALS[next.initial];
        } else {
          next.initial = current.final === 1 ? 0 :
            current.final === 4 ? 2 :
            current.final === 7 ? 3 :
            current.final === 8 ? 5 :
            current.final === 16 ? 6 :
            current.final === 17 ? 7 :
            current.final === 19 ? 9 :
            current.final === 20 ? 9 :
            current.final === 24 ? 15 :
            current.final === 25 ? 16 :
            current.final === 26 ? 17 : next.initial;
          next.onset = INITIALS[next.initial];
          current.final = 0;
          current.coda = '';
        }
      }
    }

    var result = '';
    for (i = 0; i < syllables.length; i += 1) {
      var syllable = syllables[i];
      var onset = syllable.onset;
      if (syllable.initial === 5 && i > 0 && syllables[i - 1].final === 8) {
        onset = 'l';
      }
      result += onset + syllable.vowel + syllable.coda;
    }
    return result;
  }

  function romanizeKorean(text) {
    return String(text || '').replace(/[\uAC00-\uD7A3]+/g, romanizeKoreanWord);
  }

  function toHiragana(ch) {
    var code = ch.charCodeAt(0);
    if (code >= 0x30A1 && code <= 0x30F6) {
      return String.fromCharCode(code - 0x60);
    }
    return ch;
  }

  function japaneseKanaRomaji(text) {
    var source = String(text || '');
    var result = '';
    var smallTsu = false;

    function isBoundary(ch) {
      return !ch || /[\s,，、。.!！?？:：;；「」『』（）()［］\[\]{}]/.test(ch);
    }

    for (var i = 0; i < source.length; i += 1) {
      var original = source.charAt(i);
      var ch = toHiragana(original);

      if (ch === 'っ') {
        smallTsu = true;
        continue;
      }

      if (ch === 'ー') {
        var vowelMatch = result.match(/[aeiou](?!.*[aeiou])/);
        if (vowelMatch) {
          result += vowelMatch[0];
        } else {
          result += original;
        }
        continue;
      }

      var nextOriginal = source.charAt(i + 1);
      var nextKana = toHiragana(nextOriginal);
      var pair = JAPANESE_DIGRAPHS[ch + nextKana];
      var romaji = pair || JAPANESE_MONOGRAPHS[ch];

      if (pair) {
        i += 1;
      }

      if (!romaji) {
        result += original;
        smallTsu = false;
        continue;
      }

      if (ch === 'は' || ch === 'へ' || ch === 'を') {
        var before = source.charAt(i - 1);
        var after = source.charAt(i + 1);
        if ((isBoundary(before) || /[、。,.!?！？]/.test(before)) &&
            (isBoundary(after) || /[、。,.!?！？]/.test(after))) {
          romaji = ch === 'は' ? 'wa' : ch === 'へ' ? 'e' : 'o';
        } else if (isBoundary(after) || /[、。,.!?！？]/.test(after)) {
          romaji = ch === 'は' ? 'wa' : ch === 'へ' ? 'e' : 'o';
        }
      }

      if (ch === 'ん') {
        var following = toHiragana(source.charAt(i + 1));
        if (/^[aiueoy]/.test(JAPANESE_MONOGRAPHS[following] || JAPANESE_DIGRAPHS[following + toHiragana(source.charAt(i + 2))] || '')) {
          romaji = "n'";
        }
      }

      if (smallTsu) {
        if (romaji.indexOf('ch') === 0) {
          romaji = 't' + romaji;
        } else if (/^[bcdfghjklmpqrstvwxyz]/i.test(romaji)) {
          romaji = romaji.charAt(0) + romaji;
        }
        smallTsu = false;
      }

      result += romaji;
    }

    return result;
  }

  function romanizeJapaneseDetailed(text) {
    var source = String(text || '');
    var keys = Object.keys(JAPANESE_KANJI).sort(function (a, b) {
      return b.length - a.length;
    });
    var result = '';
    var unmatched = 0;
    var kanaBuffer = '';

    function flushKana() {
      if (kanaBuffer) {
        result += japaneseKanaRomaji(kanaBuffer);
        kanaBuffer = '';
      }
    }

    for (var i = 0; i < source.length;) {
      var matched = null;
      for (var k = 0; k < keys.length; k += 1) {
        if (source.substr(i, keys[k].length) === keys[k]) {
          matched = keys[k];
          break;
        }
      }

      if (matched) {
        flushKana();
        result += JAPANESE_KANJI[matched];
        i += matched.length;
        continue;
      }

      var ch = source.charAt(i);
      if (isKana(ch)) {
        kanaBuffer += ch;
      } else {
        flushKana();
        if (isHan(ch)) {
          unmatched += 1;
        }
        result += ch;
      }
      i += 1;
    }

    flushKana();
    return { text: result, unmatchedKanjiCount: unmatched };
  }

  function romanizeJapanese(text) {
    return romanizeJapaneseDetailed(text).text;
  }

  function stripPinyinTones(value) {
    return String(value || '')
      .replace(/[āáǎà]/g, 'a')
      .replace(/[ēéěè]/g, 'e')
      .replace(/[īíǐì]/g, 'i')
      .replace(/[ōóǒò]/g, 'o')
      .replace(/[ūúǔù]/g, 'u')
      .replace(/[ǖǘǚǜ]/g, 'v')
      .replace(/[ĀÁǍÀ]/g, 'A')
      .replace(/[ĒÉĚÈ]/g, 'E')
      .replace(/[ĪÍǏÌ]/g, 'I')
      .replace(/[ŌÓǑÒ]/g, 'O')
      .replace(/[ŪÚǓÙ]/g, 'U')
      .replace(/[ǕǗǙǛ]/g, 'V');
  }

  function romanizeChinese(text, options) {
    options = options || {};
    var tones = options.tones !== false;
    var map = window.NotchMusePinyin || {};
    var source = String(text || '');
    var output = '';
    var chineseRun = '';

    function flushChinese() {
      if (!chineseRun) {
        return;
      }
      var syllables = [];
      for (var j = 0; j < chineseRun.length; j += 1) {
        var mapped = map[chineseRun.charAt(j)];
        if (mapped) {
          syllables.push(tones ? mapped : stripPinyinTones(mapped));
        } else {
          syllables.push(chineseRun.charAt(j));
        }
      }
      output += syllables.join(' ');
      chineseRun = '';
    }

    for (var i = 0; i < source.length; i += 1) {
      var ch = source.charAt(i);
      if (isHan(ch) && map[ch]) {
        chineseRun += ch;
      } else {
        flushChinese();
        output += ch;
      }
    }
    flushChinese();

    return output
      .replace(/[ \t]+([,，。.!！?？:：;；、])/g, '$1')
      .replace(/([（(［\[])[ \t]+/g, '$1')
      .replace(/[ \t]+([）)］\]])/g, '$1');
  }

  function parseTimestampLine(line) {
    var timestamps = [];
    var match;
    var timestampPattern = /\[(\d{1,3}):(\d{2})(?:\.(\d{1,3}))?\]/g;

    while ((match = timestampPattern.exec(line))) {
      var minutes = Number(match[1]);
      var seconds = Number(match[2]);
      var fraction = match[3] || '';
      if (seconds < 60) {
        timestamps.push({
          raw: match[0],
          time: minutes * 60 + seconds + Number(fraction ? ('0.' + fraction) : 0)
        });
      }
    }

    return {
      timestamps: timestamps,
      text: line.replace(timestampPattern, '')
    };
  }

  function romanizeByLanguage(text, language) {
    if (language === 'ko') {
      return { text: romanizeKorean(text), unmatchedKanjiCount: 0 };
    }
    if (language === 'ja') {
      return romanizeJapaneseDetailed(text);
    }
    if (language === 'zh') {
      return { text: romanizeChinese(text), unmatchedKanjiCount: 0 };
    }
    return { text: text, unmatchedKanjiCount: 0 };
  }

  function processLyrics(input, options) {
    options = options || {};
    var source = String(input == null ? '' : input);
    var lang = options.lang || 'auto';
    var mode = options.mode || 'bilingual';
    var tones = options.tones !== false;
    var keepTimestamps = options.keepTimestamps !== false;
    var lines = source.split(/\r?\n/);
    var entries = [];
    var metadata = [];
    var isLrc = false;
    var globalDetected = detectLanguage(source);
    var unmatchedKanjiCount = 0;

    for (var i = 0; i < lines.length; i += 1) {
      var line = lines[i];
      var metadataMatch = line.match(/^\[(ti|ar|al|by|offset):[^\]]*\]$/i);

      if (metadataMatch) {
        metadata.push(line);
        continue;
      }

      var parsed = parseTimestampLine(line);
      if (parsed.timestamps.length) {
        isLrc = true;
        var lineLanguage = lang === 'auto' ? detectLanguage(parsed.text) : lang;
        if (lineLanguage === 'auto') {
          lineLanguage = globalDetected;
        }
        var romanized = romanizeByLanguage(parsed.text, lineLanguage);
        if (lineLanguage === 'zh' && options.tones === false) {
          romanized.text = romanizeChinese(parsed.text, { tones: false });
        }
        unmatchedKanjiCount += romanized.unmatchedKanjiCount;
        entries.push({
          original: parsed.text,
          romanized: romanized.text,
          timestamps: parsed.timestamps.map(function (item) { return item.raw; })
        });
      } else if (line.trim() !== '') {
        var plainLanguage = lang === 'auto' ? detectLanguage(line) : lang;
        if (plainLanguage === 'auto') {
          plainLanguage = globalDetected;
        }
        var plainRomanized = romanizeByLanguage(line, plainLanguage);
        if (plainLanguage === 'zh' && options.tones === false) {
          plainRomanized.text = romanizeChinese(line, { tones: false });
        }
        unmatchedKanjiCount += plainRomanized.unmatchedKanjiCount;
        entries.push({
          original: line,
          romanized: plainRomanized.text,
          timestamps: []
        });
      }
    }

    var pairs = entries.map(function (entry) {
      return {
        original: entry.original,
        romanized: entry.romanized,
        timestamps: entry.timestamps
      };
    });

    var lrcLines = metadata.slice();
    var plainBlocks = [];

    entries.forEach(function (entry) {
      var changed = entry.romanized !== entry.original;
      var timestampPrefix = entry.timestamps.join('');

      if (mode === 'romanized_only') {
        if (isLrc && entry.timestamps.length) {
          lrcLines.push(timestampPrefix + entry.romanized);
        }
        plainBlocks.push(entry.romanized);
      } else {
        if (isLrc && entry.timestamps.length) {
          lrcLines.push(timestampPrefix + entry.original);
          if (changed) {
            lrcLines.push(timestampPrefix + entry.romanized);
          }
        }
        plainBlocks.push(entry.original + '\n' + entry.romanized);
      }
    });

    var lrcOutput = lrcLines.join('\n');
    var plainOutput = mode === 'romanized_only'
      ? plainBlocks.join('\n')
      : (plainBlocks.length ? plainBlocks.join('\n\n') + '\n' : '');

    return {
      output: isLrc && keepTimestamps ? lrcOutput : plainOutput,
      lrcOutput: lrcOutput,
      plainOutput: plainOutput,
      pairs: pairs,
      isLrc: isLrc,
      detectedLang: globalDetected,
      lineCount: entries.length,
      romanizedCount: entries.filter(function (entry) {
        return entry.romanized !== entry.original;
      }).length,
      unmatchedKanjiCount: unmatchedKanjiCount
    };
  }

  window.NotchMuseRomanize = {
    detectLanguage: detectLanguage,
    romanizeKorean: romanizeKorean,
    romanizeJapanese: romanizeJapanese,
    romanizeChinese: romanizeChinese,
    processLyrics: processLyrics,
    convert: processLyrics,
    romanize: processLyrics
  };
}(window));
