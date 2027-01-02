'use strict';

const fs = require('fs');
const path = require('path');
const vm = require('vm');
const assert = require('assert').strict;

function eventTarget() {
  const listeners = new Map();

  return {
    addEventListener(type, listener) {
      if (!listeners.has(type)) listeners.set(type, []);
      listeners.get(type).push(listener);
    },
    dispatch(type, properties = {}) {
      const event = {
        type,
        target: this,
        currentTarget: this,
        preventDefault() {},
        stopPropagation() {},
        ...properties,
      };

      const handler = this[`on${type}`];
      if (typeof handler === 'function') handler.call(this, event);
      for (const listener of listeners.get(type) || []) listener.call(this, event);
    },
    hasListener(type) {
      return Boolean(listeners.get(type)?.length || typeof this[`on${type}`] === 'function');
    },
  };
}

function element() {
  const classes = new Set();
  let content = '';

  return {
    ...eventTarget(),
    value: '',
    disabled: false,
    dataset: {},
    style: {},
    children: [],
    classList: {
      add(...names) {
        for (const name of names) classes.add(name);
      },
      remove(...names) {
        for (const name of names) classes.delete(name);
      },
      contains(name) {
        return classes.has(name);
      },
      toggle(name, force = !classes.has(name)) {
        if (force) classes.add(name);
        else classes.delete(name);
        return force;
      },
    },
    setAttribute(name, value) {
      this[name] = String(value);
    },
    removeAttribute(name) {
      delete this[name];
    },
    append(...children) {
      this.children.push(...children);
    },
    appendChild(child) {
      this.append(child);
      return child;
    },
    replaceChildren(...children) {
      content = '';
      this.children = children;
    },
    get textContent() {
      return content + this.children.map(child => child.textContent ?? String(child)).join('');
    },
    set textContent(value) {
      this.replaceChildren();
      content = String(value);
    },
    get innerHTML() {
      return this.textContent;
    },
    set innerHTML(value) {
      this.textContent = value;
    },
    click() {
      if (!this.disabled) this.dispatch('click');
    },
    querySelector() {
      return null;
    },
    querySelectorAll() {
      return [];
    },
    focus() {},
    select() {},
  };
}

function loadTool(name, source) {
  const filename = path.join(__dirname, name, `${name}.js`);
  const nodes = new Map();
  const timers = new Map();
  let nextTimer = 0;

  function byId(id) {
    if (!nodes.has(id)) nodes.set(id, Object.assign(element(), { id }));
    return nodes.get(id);
  }

  function setTimeout(callback, _delay, ...args) {
    const id = ++nextTimer;
    timers.set(id, () => callback(...args));
    return id;
  }

  function flushTimers() {
    let count = 0;
    while (timers.size) {
      assert.ok(++count <= 100, `${name} kept scheduling timers`);
      const [id, callback] = timers.entries().next().value;
      timers.delete(id);
      callback();
    }
  }

  const document = {
    ...eventTarget(),
    readyState: 'loading',
    documentElement: Object.assign(element(), { lang: 'en' }),
    body: element(),
    getElementById: byId,
    createElement: element,
    createDocumentFragment: element,
    createTextNode: text => ({ textContent: String(text) }),
    querySelector: selector => selector.startsWith('#') ? byId(selector.slice(1)) : null,
    querySelectorAll: () => [],
  };

  const storage = new Map();
  const localStorage = {
    getItem: key => storage.get(key) ?? null,
    setItem: (key, value) => storage.set(key, String(value)),
    removeItem: key => storage.delete(key),
  };

  const sandbox = {
    ...eventTarget(),
    document,
    localStorage,
    sessionStorage: localStorage,
    location: new URL(`https://notchmuse.test/${name}/`),
    navigator: { language: 'en', languages: ['en'] },
    URL,
    URLSearchParams,
    TextDecoder,
    TextEncoder,
    setTimeout,
    clearTimeout: id => timers.delete(id),
    requestAnimationFrame: callback => setTimeout(() => callback(0), 0),
    cancelAnimationFrame: id => timers.delete(id),
    NotchMuseTools: {
      track() {},
      playSound() {},
      toast() {},
      selectTab() {},
      handoff: { consume: () => null, save: () => true },
      stripLrcTimestamps: text => String(text || '').replace(/\[\d{1,3}:\d{2}(?:[.:]\d{1,3})?\]/g, ''),
      setStatus(node, text) {
        node.textContent = text;
      },
      escapeHtml(text) {
        return String(text).replace(/[&<>"']/g, character => ({
          '&': '&amp;',
          '<': '&lt;',
          '>': '&gt;',
          '"': '&quot;',
          "'": '&#39;',
        })[character]);
      },
    },
  };

  sandbox.window = sandbox;
  sandbox.self = sandbox;

  vm.runInNewContext(source ?? fs.readFileSync(filename, 'utf8'), sandbox, {
    filename,
    timeout: 200,
  });
  document.readyState = 'interactive';
  document.dispatch('DOMContentLoaded');
  document.readyState = 'complete';
  sandbox.dispatch('load');

  return {
    window: sandbox,
    byId,
    input(prefix, text, settings = {}) {
      for (const [suffix, value] of Object.entries(settings)) {
        byId(`${prefix}-${suffix}`).value = String(value);
      }
      const input = byId(`${prefix}-input`);
      assert.ok(input.hasListener('input'), `${prefix}-input has no input handler`);
      input.value = text;
      input.dispatch('input');
      flushTimers();
      return byId(`${prefix}-output`).value;
    },
    sample(prefix, settings = {}) {
      for (const [suffix, value] of Object.entries(settings)) {
        byId(`${prefix}-${suffix}`).value = String(value);
      }
      const button = byId(`${prefix}-sample`);
      assert.ok(button.hasListener('click'), `${prefix}-sample has no click handler`);
      button.click();
      flushTimers();
      return byId(`${prefix}-output`).value;
    },
  };
}

let total = 0;
let passed = 0;

function check(label, run) {
  total += 1;
  try {
    run();
    passed += 1;
    console.log(`[PASS] ${label}`);
  } catch (error) {
    process.exitCode = 1;
    console.error(`[FAIL] ${label}\n${error.stack || error}`);
  }
}

function convert(tool, prefix, source, settings) {
  return loadTool(tool).input(prefix, source, settings);
}

function lrcToSrt(source, settings) {
  return convert('lrc-to-srt', 'lrc', source, settings);
}

check('LRC to SRT numbers cues and writes comma-separated milliseconds', () => {
  assert.equal(
    lrcToSrt('[00:12.34]First\n[00:15.00]Second'),
    '1\n00:00:12,340 --> 00:00:15,000\nFirst\n\n' +
    '2\n00:00:15,000 --> 00:00:19,000\nSecond\n',
  );
});

check('LRC to SRT expands and sorts multiple timestamps on one line', () => {
  assert.equal(
    lrcToSrt('[00:20.00]Verse\n[00:10.00][00:45.50]Chorus'),
    '1\n00:00:10,000 --> 00:00:20,000\nChorus\n\n' +
    '2\n00:00:20,000 --> 00:00:45,500\nVerse\n\n' +
    '3\n00:00:45,500 --> 00:00:49,500\nChorus\n',
  );
});

check('LRC to SRT interprets one fractional digit as tenths', () => {
  assert.equal(
    lrcToSrt('[00:07.8]Tenths'),
    '1\n00:00:07,800 --> 00:00:11,800\nTenths\n',
  );
});

check('LRC to SRT preserves three fractional digits as milliseconds', () => {
  assert.equal(
    lrcToSrt('[00:07.125]Milliseconds'),
    '1\n00:00:07,125 --> 00:00:11,125\nMilliseconds\n',
  );
});

check('LRC to SRT skips metadata and malformed timestamp lines', () => {
  assert.equal(
    lrcToSrt('[ti:Harbor]\n[ar:An Artist]\n[00:2.00]Malformed\n[00:02.00]Kept'),
    '1\n00:00:02,000 --> 00:00:06,000\nKept\n',
  );
});

check('LRC to SRT uses the configured duration for the final cue', () => {
  assert.equal(
    lrcToSrt('[00:58.75]Last', { 'last-duration': 2.5 }),
    '1\n00:00:58,750 --> 00:01:01,250\nLast\n',
  );
});

function srtToLrc(source, settings) {
  return convert('srt-to-lrc', 'srt', source, settings);
}

const fractionalSrt = '1\n00:00:01,347 --> 00:00:02,000\nHarbor';

check('SRT to LRC truncates 347 ms to .34 at two-digit precision', () => {
  assert.equal(srtToLrc(fractionalSrt, { precision: 2 }), '[00:01.34]Harbor\n');
});

check('SRT to LRC keeps .347 at three-digit precision', () => {
  assert.equal(srtToLrc(fractionalSrt, { precision: 3 }), '[00:01.347]Harbor\n');
});

const multilineSrt = '1\n00:00:02,000 --> 00:00:05,000\nHarbor\nLights';

check('SRT to LRC joins cue lines in space mode', () => {
  assert.equal(srtToLrc(multilineSrt, { multiline: 'space' }), '[00:02.00]Harbor Lights\n');
});

check('SRT to LRC repeats the cue timestamp in split mode', () => {
  assert.equal(
    srtToLrc(multilineSrt, { multiline: 'split' }),
    '[00:02.00]Harbor\n[00:02.00]Lights\n',
  );
});

check('SRT to LRC expresses hours as total minutes', () => {
  assert.equal(
    srtToLrc('1\n01:02:03,450 --> 01:02:05,000\nHarbor', { precision: 2 }),
    '[62:03.45]Harbor\n',
  );
});

check('VTT to LRC skips the header, NOTE and STYLE and strips class and voice tags', () => {
  const source = [
    'WEBVTT Harbor captions',
    '',
    'NOTE Ignore the cue-shaped lines in this note',
    '00:00:02.000 --> 00:00:03.000',
    'Hidden note',
    '',
    'STYLE',
    '::cue(.blue) { color: blue; }',
    '00:00:04.000 --> 00:00:05.000',
    'Hidden style block',
    '',
    'harbor-cue',
    '00:00:06.250 --> 00:00:08.000 align:start',
    '<c.blue>Harbor</c> <v Speaker>lights</v>',
  ].join('\n');

  assert.equal(
    convert('vtt-to-lrc', 'v2l', source, { precision: 2, multiline: 'space', offset: 0 }),
    '[00:06.25]Harbor lights\n',
  );
});

check('VTT to LRC sample button converts all four cues, including 00:01.050', () => {
  const tool = loadTool('vtt-to-lrc');
  const output = tool.sample('v2l', { precision: 3, multiline: 'space', offset: 0 });
  assert.equal(output.endsWith('\n'), true);
  assert.deepEqual(output.trimEnd().split('\n').sort(), [
    '[00:01.050]Every wave remembers where it came from',
    '[00:01.200]The tide brings distant lights back to shore We hear the city breathing in the dark',
    '[00:09.000]Write the words we never finished Into the morning wind',
    '[00:13.250]When the first light reaches the sea We keep singing toward tomorrow',
  ]);
});

function lrcToVtt(source, settings) {
  return convert('lrc-to-vtt', 'vtt', source, settings);
}

check('LRC to VTT writes the WEBVTT header and dotted millisecond timecodes', () => {
  assert.equal(
    lrcToVtt('[62:03.45]Harbor'),
    'WEBVTT\n\n01:02:03.450 --> 01:02:07.450\nHarbor\n',
  );
});

check('LRC to VTT strips inline word timestamps', () => {
  assert.equal(
    lrcToVtt('[00:12.00]Harbor <00:12.34>lights'),
    'WEBVTT\n\n00:00:12.000 --> 00:00:16.000\nHarbor lights\n',
  );
});

check('LRC to VTT enforces the configured minimum cue duration', () => {
  assert.equal(
    lrcToVtt('[00:10.00]First\n[00:10.10]Second', { 'min-duration': 0.75 }),
    'WEBVTT\n\n00:00:10.000 --> 00:00:10.750\nFirst\n\n' +
    '00:00:10.100 --> 00:00:14.100\nSecond\n',
  );
});

function validate(source) {
  const tool = loadTool('lrc-validator');
  tool.input('val', source);
  return {
    status: tool.byId('val-status').textContent,
    issues: tool.byId('val-issues').textContent,
  };
}

check('LRC validator reports a timestamp earlier than the preceding cue', () => {
  const result = validate('[00:04.00]First\n[00:02.00]Second');
  assert.match(result.issues, /timeline is out of order/i);
});

check('LRC validator reports an invalid timestamp', () => {
  const result = validate('[00:02.00]First\n[00:72.00]Invalid');
  assert.match(result.issues, /invalid timestamp/i);
});

check('LRC validator warns about extra blank lines', () => {
  const result = validate('[00:02.00]First\n\n\n[00:04.00]Second');
  assert.match(result.issues, /extra blank line/i);
  assert.match(result.status, /[1-9]\d* warnings?/i);
});

check('LRC validator accepts well-formed lyrics in chronological order', () => {
  const result = validate('[ti:Harbor]\n[ar:An Artist]\n[00:02.00]First\n[00:04.00]Second');
  assert.equal(result.status, 'Validation complete. No issues found.');
  assert.match(result.issues, /no issues found/i);
});

function translatorFixture(formatExports, mode) {
  const tag = '[00:04.50]';
  const original = 'Harbor <00:04.50>lights';
  const translated = 'Luces del puerto';
  const raw = `${tag}${original}`;
  const tags = [tag];
  const translations = [translated];
  const metadata = [];
  const row = {
    index: 0,
    lineIndex: 0,
    timeMs: 4500,
    startMs: 4500,
    timestamp: tag,
    prefix: tag,
    tags,
    timeTags: tags,
    timestamps: tags,
    text: original,
    original,
    source: original,
    translation: translated,
    translated,
    raw,
    isLrc: true,
    isLyric: true,
  };
  const rows = [row];
  const options = {
    rows,
    lines: rows,
    entries: rows,
    lyrics: rows,
    sourceLines: rows,
    translations,
    translatedLines: translations,
    metadata,
    metadataLines: metadata,
    metaLines: metadata,
    mode,
    exportMode: mode,
    isLrc: true,
    sourceFormat: 'lrc',
  };

  const result = formatExports(rows, { timed: true, alternate: false, mode });
  assert.ok(result && typeof result === 'object', 'Expected formatExports to return { txt, lrc }');
  return [result.lrc, result.txt].filter(value => typeof value === 'string');
}

const translatorFile = path.join(__dirname, 'lyrics-translator', 'lyrics-translator.js');

if (fs.existsSync(translatorFile)) {
  const translatorSource = fs.readFileSync(translatorFile, 'utf8');

  if (translatorSource.includes('NotchMuseTranslatorExport')) {
    let formatExports;
    let translatorError;
    try {
      const tool = loadTool('lyrics-translator', translatorSource);
      formatExports = tool.window.NotchMuseTranslatorExport?.formatExports;
    } catch (error) {
      translatorError = error;
    }

    function translatorOutput(mode) {
      if (translatorError) throw translatorError;
      assert.equal(typeof formatExports, 'function', 'Missing NotchMuseTranslatorExport.formatExports');
      return translatorFixture(formatExports, mode).join('\n');
    }

    check('Lyrics translator both mode includes original and translation', () => {
      const output = translatorOutput('both');
      assert.match(output, /Harbor/);
      assert.match(output, /Luces del puerto/);
    });

    check('Lyrics translator orig mode includes only the original', () => {
      const output = translatorOutput('orig');
      assert.match(output, /Harbor/);
      assert.doesNotMatch(output, /Luces del puerto/);
    });

    check('Lyrics translator trans mode includes only the translation', () => {
      const output = translatorOutput('trans');
      assert.match(output, /Luces del puerto/);
      assert.doesNotMatch(output, /Harbor/);
    });

    check('Lyrics translator strips inline word timestamps and retains the lyric', () => {
      for (const mode of ['both', 'orig']) {
        const output = translatorOutput(mode);
        assert.match(output, /Harbor lights/);
        assert.doesNotMatch(output, /<00:04\.50>/);
      }
    });
  }
}

if (passed === total) {
  console.log(`PASS: ${passed}/${total} golden LRC regression checks`);
} else {
  console.error(`FAIL: ${passed}/${total} golden LRC regression checks passed`);
}
