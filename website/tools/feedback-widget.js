(() => {
  'use strict';

  if (window.NotchMuseFeedback) return;

  const lang = document.documentElement.lang === 'zh-Hans' ? 'zh-Hans' : 'en';
  const sourcePage = window.location.pathname;
  const pageUrl = window.location.origin + sourcePage;
  const messageLimit = 1000;
  const defaultType = 'feature_request';
  const sheetId = 'nm-feedback-sheet';
  const titleId = 'nm-feedback-title';
  const privacyId = 'nm-feedback-privacy';
  const counterId = 'nm-feedback-counter';
  const languageIndex = lang === 'zh-Hans' ? 1 : 0;

  const types = {
    feature_request: [
      ['Feature idea', '功能建议'],
      ['What would you like this tool to do?', '你希望这个工具增加什么功能？']
    ],
    missing_lyrics: [
      ['Missing lyrics', '歌词缺失'],
      ['Which song could you not find?', '哪首歌没有找到歌词？']
    ],
    wrong_lyrics_match: [
      ['Wrong match', '歌词匹配错误'],
      ['Which song did you expect to find?', '你原本想找的是哪首歌？']
    ],
    download_format: [
      ['Format request', '下载格式需求'],
      ['Which download format would help you?', '你需要哪种下载格式？']
    ],
    download_failed: [
      ['Download failed', '下载失败'],
      ['What happened when you tried to download?', '下载时发生了什么？']
    ],
    view_only: [
      ['Just viewing lyrics', '仅在线查看歌词'],
      ['How was it to view the lyrics on this page?', '在这个页面查看歌词的体验如何？']
    ],
    positive: [
      ['Helpful / Praise', '正面评价'],
      ['What worked well for you?', '哪些地方对你有帮助？']
    ]
  };

  const copy = {
    feedback: ['Feedback', '反馈'],
    inline: ['Feedback on these results?', '对搜索结果有反馈？'],
    more: ['More…', '其他反馈…'],
    category: ['Feedback type', '反馈类型'],
    message: ['Your feedback (optional)', '你的建议（选填）'],
    email: ['Email for updates (optional)', '通知邮箱（选填）'],
    emailHint: [
      'If we fix this issue or add these lyrics, we’ll email you. No marketing emails, ever.',
      '如果我们修复了这个问题或补充了这首歌的歌词，会通过邮件通知你。平时绝不发送任何营销邮件。'
    ],
    invalidEmail: [
      'Please enter a valid email address, or leave it blank.',
      '邮箱格式似乎不正确，请检查后再提交。'
    ],
    privacy: [
      'No login required. Includes page URL, tool name, language, and timestamp only — please do not paste full lyrics.',
      '无需登录；仅附带当前页面、工具名、语言与提交时间，请勿粘贴完整歌词。'
    ],
    close: ['Close', '关闭'],
    submit: ['Send feedback', '发送反馈'],
    sending: ['Sending…', '发送中…'],
    again: ['Write another', '再写一条'],
    sent: [
      'Thanks for your feedback. It was sent to the NotchMuse team.',
      '感谢反馈，已发送给 NotchMuse 团队'
    ],
    deduplicated: [
      'Feedback received. It matched your previous submission and was merged.',
      '已收到（与刚才提交一致，已合并记录）'
    ],
    rateLimited: [
      'Too many submissions. Please wait a little and try again.',
      '提交过于频繁，请稍等片刻后重试。'
    ],
    tooLarge: [
      'Your feedback is too long. Please shorten it and try again.',
      '反馈内容过长，请缩短后重试。'
    ],
    network: [
      'Could not reach NotchMuse. Please check your connection and try again.',
      '暂时无法连接 NotchMuse，请检查网络后重试。'
    ],
    rejected: [
      'We could not send your feedback right now. Please try again later.',
      '暂时无法发送反馈，请稍后重试。'
    ]
  };

  const context = { toolName: '', searchState: 'idle' };
  const typeButtons = new Map();
  const inlineVariants = new WeakMap();
  let ui;
  let selectedType = defaultType;
  let currentPlacement = 'floating';
  let currentTrigger = null;
  let session = 0;
  let submitting = false;

  function text(key) {
    return copy[key][languageIndex];
  }

  function toolFromPath() {
    const segments = sourcePage.split('/').filter(Boolean);
    const last = segments.pop() || '';
    const route = (last === 'index.html' ? segments.pop() || '' : last)
      .replace(/\.html$/i, '')
      .toLowerCase()
      .replace(/-/g, '_');

    if (route === 'song_finder') return 'song_finder_by_lyrics';
    if (!route || /^(en|zh|zh_hans|tools|index)$/.test(route)) return 'website';
    return /^[a-z0-9_]+$/.test(route) ? route : 'website';
  }

  function pageToolName() {
    const marker = document.querySelector('[data-feedback-tool]');
    return document.body.dataset.toolName ||
      (marker && marker.dataset.feedbackTool) ||
      toolFromPath();
  }

  function element(tag, className, content) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (content !== undefined) node.textContent = content;
    return node;
  }

  function button(className, label) {
    const node = element('button', className, label);
    node.type = 'button';
    return node;
  }

  function configureTrigger(node) {
    node.setAttribute('aria-haspopup', 'dialog');
    node.setAttribute('aria-controls', sheetId);
  }

  function play(name, event) {
    const sound = window.benchoUX || window.NotchMuseUX;
    if (sound && typeof sound.play === 'function') {
      try { sound.play(name, event); } catch (error) {}
    }
  }

  function notify(method, ...args) {
    const tools = window.NotchMuseTools;
    if (tools && typeof tools[method] === 'function') {
      try { tools[method](...args); } catch (error) {}
    }
  }

  function selectType(type) {
    selectedType = typeButtons.has(type) ? type : defaultType;
    typeButtons.forEach((node, key) => {
      node.setAttribute('aria-pressed', String(key === selectedType));
    });
    ui.message.placeholder = types[selectedType][1][languageIndex];
    updateSongRow();
  }

  function updateSongRow() {
    const { query = '', track = '' } = window.__nmFeedbackContext || {};
    const song = (track.trim() || query.trim()).slice(0, 120);
    const relevant = selectedType === 'wrong_lyrics_match' || selectedType === 'missing_lyrics';
    ui.songRow.hidden = !relevant || !song;
    ui.songLabel.textContent = (languageIndex ? '附带当前歌曲：' : 'Include current song: ') + song;
    ui.songTag = `[Song: ${song}]`;
    updateCounter();
  }

  function feedbackMessage() {
    const body = ui.message.value.trim();
    if (ui.songRow.hidden || !ui.includeSong.checked) return body;
    return [ui.songTag, body].filter(Boolean).join('\n');
  }

  function updateCounter() {
    ui.counter.textContent = `${feedbackMessage().length} / ${messageLimit}`;
  }

  function updateSubmitting() {
    ui.submit.disabled = submitting;
    ui.submit.textContent = text(submitting ? 'sending' : 'submit');
    ui.form.setAttribute('aria-busy', String(submitting));
  }

  function resetForm(type) {
    ui.form.reset();
    ui.error.textContent = '';
    ui.successMessage.textContent = '';
    ui.success.hidden = true;
    ui.form.hidden = false;
    selectType(type);
    updateCounter();
    updateSubmitting();
  }

  function makeTypeFieldset() {
    const fieldset = element('fieldset', 'nm-feedback-fieldset');
    const group = element('div', 'nm-feedback-types');

    Object.keys(types).forEach(type => {
      const chip = button('nm-feedback-chip', types[type][0][languageIndex]);
      chip.dataset.feedbackType = type;
      chip.setAttribute('aria-pressed', 'false');
      chip.addEventListener('click', event => {
        if (selectedType === type) return;
        selectType(type);
        play('tick', event);
      });
      typeButtons.set(type, chip);
      group.appendChild(chip);
    });

    fieldset.append(element('legend', '', text('category')), group);
    return fieldset;
  }

  function mount() {
    if (ui || !document.body) return;

    const fab = button('nm-feedback-fab', text('feedback'));
    const icon = element('span', 'nm-feedback-icon');
    icon.setAttribute('aria-hidden', 'true');
    fab.insertBefore(icon, fab.firstChild);
    fab.dataset.feedbackTrigger = 'floating';
    configureTrigger(fab);
    fab.setAttribute('aria-expanded', 'false');

    const sheet = element('section', 'nm-feedback-sheet');
    sheet.id = sheetId;
    sheet.hidden = true;
    sheet.setAttribute('role', 'dialog');
    sheet.setAttribute('aria-modal', 'false');
    sheet.setAttribute('aria-labelledby', titleId);

    const header = element('div', 'nm-feedback-header');
    const title = element('h2', 'nm-feedback-title', text('feedback'));
    title.id = titleId;
    title.tabIndex = -1;
    const closeButton = button('nm-feedback-close', '×');
    closeButton.setAttribute('aria-label', text('close'));
    closeButton.addEventListener('click', close);
    header.append(title, closeButton);

    const form = element('form', 'nm-feedback-form');
    form.method = 'post';
    form.autocomplete = 'off';
    form.noValidate = true;

    const field = element('div', 'nm-feedback-field');
    const label = element('label', 'nm-feedback-label', text('message'));
    const message = element('textarea', 'nm-feedback-message');
    message.id = 'nm-feedback-message';
    message.rows = 3;
    message.maxLength = messageLimit;
    message.setAttribute('aria-describedby', `${privacyId} ${counterId}`);
    message.addEventListener('input', updateCounter);
    label.htmlFor = message.id;
    const counter = element('span', 'nm-feedback-counter');
    counter.id = counterId;
    const privacy = element('p', 'nm-feedback-privacy', text('privacy'));
    privacy.id = privacyId;
    const songRow = element('label', 'nm-feedback-song');
    songRow.style.cssText = 'font-size:12px;background:transparent;overflow-wrap:anywhere';
    const includeSong = element('input');
    includeSong.type = 'checkbox';
    includeSong.defaultChecked = true;
    includeSong.addEventListener('change', updateCounter);
    const songLabel = element('span');
    songRow.append(includeSong, document.createTextNode(' '), songLabel);
    field.append(label, songRow, message, counter, privacy);

    const emailField = element('div', 'nm-feedback-email-field');
    const emailLabel = element('label', 'nm-feedback-label', text('email'));
    const email = element('input', 'nm-feedback-input');
    email.type = 'email';
    email.id = 'nm-feedback-email';
    email.name = 'contact_email';
    email.maxLength = 254;
    email.autocomplete = 'email';
    email.inputMode = 'email';
    email.placeholder = 'name@example.com';
    const emailHint = element('p', 'nm-feedback-hint', text('emailHint'));
    emailHint.id = 'nm-feedback-email-hint';
    emailLabel.htmlFor = email.id;
    email.setAttribute('aria-describedby', emailHint.id);
    emailField.append(emailLabel, email, emailHint);

    const honeypot = element('input', 'nm-feedback-hp');
    honeypot.type = 'text';
    honeypot.name = 'website';
    honeypot.tabIndex = -1;
    honeypot.autocomplete = 'off';
    honeypot.setAttribute('aria-hidden', 'true');

    const error = element('p', 'nm-feedback-error');
    error.setAttribute('role', 'alert');
    const submit = button('nm-feedback-submit', text('submit'));
    submit.type = 'submit';
    const formActions = element('div', 'nm-feedback-actions');
    formActions.appendChild(submit);
    const formFooter = element('div');
    formFooter.append(error, formActions);
    form.append(makeTypeFieldset(), field, emailField, honeypot, formFooter);
    form.addEventListener('submit', submitFeedback);

    const success = element('div', 'nm-feedback-success');
    success.hidden = true;
    const successMessage = element('p', 'nm-feedback-success-message');
    successMessage.tabIndex = -1;
    const writeAgain = button('nm-feedback-submit', text('again'));
    writeAgain.addEventListener('click', event => {
      resetForm(defaultType);
      ui.message.focus();
      play('step', event);
    });
    const successClose = button('nm-feedback-chip', text('close'));
    successClose.addEventListener('click', close);
    const successActions = element('div', 'nm-feedback-actions');
    successActions.append(writeAgain, successClose);
    success.append(successMessage, successActions);

    sheet.append(header, form, success);
    ui = { fab, sheet, title, form, message, email, counter, honeypot, error, submit, success, successMessage, songRow, includeSong, songLabel };
    resetForm(defaultType);
    window.addEventListener('nm-feedback-context', updateSongRow);

    fab.addEventListener('click', event => {
      if (!sheet.hidden && currentTrigger === fab) {
        close(event);
        return;
      }
      open({ placement: 'floating', trigger: fab, event });
    });

    document.body.append(fab, sheet);
    document.body.classList.add('has-feedback-widget');

    document.addEventListener('keydown', event => {
      if (event.key !== 'Escape' || event.defaultPrevented || event.isComposing || sheet.hidden) return;
      event.preventDefault();
      close(event);
    });

    document.addEventListener('click', event => {
      if (sheet.hidden || sheet.contains(event.target) || fab.contains(event.target)) return;
      const trigger = event.target.closest && event.target.closest('[data-feedback-trigger="results_inline"]');
      if (!trigger) close(event);
    });
  }

  function open(options = {}) {
    mount();
    if (!ui) return;

    const { placement, type, trigger, event } = options;
    const active = document.activeElement;
    const fallback = !ui.sheet.hidden && ui.sheet.contains(active) ? currentTrigger : active;

    currentTrigger = trigger || (fallback === document.body ? ui.fab : fallback);
    currentPlacement = placement === 'results_inline' ? 'results_inline' : 'floating';
    session += 1;
    resetForm(type);
    ui.sheet.hidden = false;
    ui.fab.setAttribute('aria-expanded', String(currentTrigger === ui.fab));

    if (typeButtons.has(type)) {
      ui.message.focus();
    } else {
      ui.title.focus();
    }

    play('step', event);
    notify('track', 'tool_feedback_open', { placement: currentPlacement });
  }

  function focusIfVisible(node) {
    if (!node || typeof node.focus !== 'function' || !node.isConnected) return;
    if (node.disabled || !node.getClientRects().length) return;
    if (window.getComputedStyle(node).visibility !== 'visible') return;
    node.focus({ preventScroll: true });
  }

  function close(event) {
    if (!ui || ui.sheet.hidden) return;

    const trigger = currentTrigger;
    currentTrigger = null;
    session += 1;
    ui.sheet.hidden = true;
    ui.fab.setAttribute('aria-expanded', 'false');
    resetForm(defaultType);
    focusIfVisible(trigger);
    play('tick', event);
  }

  function renderInline() {
    const noResults = context.searchState === 'no_results';
    const shortcuts = noResults
      ? ['missing_lyrics', 'wrong_lyrics_match', 'feature_request']
      : ['positive', 'missing_lyrics', 'wrong_lyrics_match', 'download_format'];
    const containers = document.querySelectorAll('[data-feedback-inline]');

    containers.forEach(container => {
      container.classList.add('tool-feedback-inline');
      if (inlineVariants.get(container) === noResults) return;

      const fragment = document.createDocumentFragment();
      fragment.appendChild(element('span', 'nm-feedback-inline-label', text('inline')));

      shortcuts.concat(null).forEach(type => {
        const chip = button('nm-feedback-chip', type ? types[type][0][languageIndex] : text('more'));
        chip.dataset.feedbackTrigger = 'results_inline';
        if (type) chip.dataset.feedbackType = type;
        configureTrigger(chip);
        chip.addEventListener('click', event => {
          open({ placement: 'results_inline', type: chip.dataset.feedbackType, trigger: chip, event });
        });
        fragment.appendChild(chip);
      });

      container.textContent = '';
      container.appendChild(fragment);
      inlineVariants.set(container, noResults);
    });

    return containers;
  }

  function setContext(values = {}) {
    if (typeof values.toolName === 'string') context.toolName = values.toolName.trim();
    if (typeof values.searchState === 'string') context.searchState = values.searchState.trim() || 'idle';
    renderInline();
  }

  function showInline(options = {}) {
    if (typeof options.searchState === 'string') {
      context.searchState = options.searchState.trim() || 'idle';
    }
    renderInline().forEach(container => {
      container.hidden = false;
    });
  }

  function hideInline() {
    document.querySelectorAll('[data-feedback-inline]').forEach(container => {
      container.hidden = true;
    });
  }

  function feedbackError(status, code) {
    if (code === 'invalid_email') return 'invalidEmail';
    if (status === 429 && code === 'rate_limited') return 'rateLimited';
    if (status === 400 && code === 'input_too_large') return 'tooLarge';
    return 'rejected';
  }

  function submitFeedback(event) {
    event.preventDefault();
    if (submitting || ui.sheet.hidden || ui.form.hidden) return;

    const message = feedbackMessage();
    if (message.length > messageLimit) {
      ui.error.textContent = text('tooLarge');
      play('bump', event);
      return;
    }

    const contactEmail = ui.email.value.trim();
    if (contactEmail && !/^[^\s@<>(),;:"[\]\\]+@[^\s@<>(),;:"[\]\\]+\.[^\s@<>(),;:"[\]\\]{2,}$/.test(contactEmail)) {
      ui.error.textContent = text('invalidEmail');
      ui.email.focus();
      play('bump', event);
      return;
    }

    const submittedSession = session;
    const payload = {
      project_name: 'NotchMuse',
      tool_name: context.toolName || pageToolName(),
      source_page: sourcePage,
      page_url: pageUrl,
      lang,
      placement: currentPlacement,
      search_state: context.searchState || 'idle',
      feedback_type: selectedType,
      message,
      contact_email: contactEmail,
      website: ui.honeypot.value
    };

    submitting = true;
    ui.error.textContent = '';
    updateSubmitting();

    fetch('/api/tools/feedback', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      referrerPolicy: 'no-referrer',
      body: JSON.stringify(payload)
    }).then(response => {
      return response.json().catch(() => null).then(data => {
        if ((response.status === 200 || response.status === 201) && data && data.ok) {
          finishSubmission(submittedSession, payload, event, data);
        } else {
          finishSubmission(submittedSession, payload, event, null, feedbackError(response.status, data && data.error));
        }
      });
    }, () => {
      finishSubmission(submittedSession, payload, event, null, 'network');
    });
  }

  function finishSubmission(submittedSession, payload, event, data, errorKey) {
    submitting = false;
    updateSubmitting();
    const isCurrent = session === submittedSession && !ui.sheet.hidden;

    if (!data) {
      if (isCurrent) {
        ui.error.textContent = text(errorKey);
        play('bump', event);
      }
      return;
    }

    const confirmation = text(data.deduplicated ? 'deduplicated' : 'sent');
    if (isCurrent) {
      ui.form.reset();
      ui.form.hidden = true;
      ui.successMessage.textContent = confirmation;
      ui.success.hidden = false;
      ui.successMessage.focus();
      play('landed', event);
    }

    notify('track', 'tool_feedback_submit', {
      placement: payload.placement,
      feedback_type: payload.feedback_type
    });
    notify('toast', confirmation);
  }

  function init() {
    mount();
    renderInline();
  }

  window.NotchMuseFeedback = { open, close, showInline, hideInline, setContext };

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
