(function () {
  'use strict';

  async function copyText(text) {
    try {
      await navigator.clipboard.writeText(text);
      return;
    } catch {
      const field = document.createElement('textarea');
      const previous = document.activeElement;
      field.value = text;
      field.readOnly = true;
      field.style.cssText = 'position:fixed;top:0;left:-9999px;opacity:0';
      document.body.appendChild(field);
      try {
        field.select();
        if (!document.execCommand('copy')) throw new Error('Copy failed');
      } finally {
        field.remove();
        if (previous && previous.focus) previous.focus({ preventScroll: true });
      }
    }
  }

  function setup(bar) {
    const code = bar.querySelector('code[data-cli-cmd]');
    const button = bar.querySelector('[data-cli-copy]');
    if (!code) return;

    const tabs = Array.from(bar.querySelectorAll('[data-cli-tab]'));
    const initial = tabs.find(tab => tab.getAttribute('aria-selected') === 'true' || tab.classList.contains('active') || tab.classList.contains('is-active')) || tabs[0];
    const original = code.textContent.trim();
    const commands = new Map(tabs.map(tab => [tab, tab.dataset.cliCmd || tab.dataset.command || tab.dataset.cmd || (tab === initial ? original : '')]));
    const label = button && (button.querySelector('[data-cli-label]') || button);
    let active = initial;
    let timer;
    let savedNodes;
    let revision = 0;

    function reset() {
      clearTimeout(timer);
      if (savedNodes) {
        label.replaceChildren(...savedNodes);
        savedNodes = null;
      }
    }

    function select(tab) {
      const command = commands.get(tab);
      if (!command) return;
      revision++;
      reset();
      active = tab;
      code.textContent = command;
      tabs.forEach(item => {
        const selected = item === tab;
        item.classList.toggle('active', selected);
        item.classList.toggle('is-active', selected);
        item.setAttribute('aria-selected', String(selected));
      });
    }

    tabs.forEach(tab => tab.addEventListener('click', event => {
      event.preventDefault();
      select(tab);
    }));
    if (initial) select(initial);
    if (!button) return;

    button.addEventListener('click', async event => {
      event.preventDefault();
      const command = code.textContent.trim();
      if (!command) return;
      const method = (active && (active.dataset.method || active.dataset.cliTab || active.textContent.trim())) || bar.dataset.method || command.split(/\s+/)[0];
      const platform = bar.dataset.platform || bar.dataset.cliPlatform || (/powershell|^irm\s/i.test(method + ' ' + command) || /^irm\s/i.test(command) ? 'windows' : 'mac');
      const current = ++revision;
      const chinese = /^zh/i.test(bar.closest('[lang]')?.lang || navigator.language);
      let copied = false;
      try {
        await copyText(command);
        copied = true;
      } catch {
        const range = document.createRange();
        range.selectNodeContents(code);
        const selection = window.getSelection();
        selection.removeAllRanges();
        selection.addRange(range);
      }
      if (current === revision) {
        reset();
        savedNodes = Array.from(label.childNodes);
        label.textContent = copied ? (chinese ? '已复制' : 'Copied') : (chinese ? '请手动复制' : 'Copy manually');
        timer = setTimeout(reset, 1800);
      }
      if (!copied) return;
      const properties = { method, platform };
      try { window.gtag?.('event', 'cli_install_copy', properties); } catch {}
      try { window.posthog?.capture?.('cli_install_copy', properties); } catch {}
    });
  }

  function init() {
    document.querySelectorAll('.cli-install-bar').forEach(setup);
  }
  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init, { once: true });
  } else {
    init();
  }
})();
