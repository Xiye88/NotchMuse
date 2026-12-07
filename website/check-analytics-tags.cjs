const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');

function checkAnalyticsTags({ rootDir = __dirname } = {}) {
  const root = path.resolve(rootDir);
  const releases = path.join(root, 'releases');
  function collectHTML(dir) {
    return fs.readdirSync(dir, { withFileTypes: true }).flatMap(entry => {
      const file = path.join(dir, entry.name);
      if (entry.isDirectory() && file !== releases) return collectHTML(file);
      return entry.isFile() && entry.name.endsWith('.html') ? [file] : [];
    });
  }

  const files = collectHTML(root).sort();
  const failures = [];
  if (files.length < 30) failures.push(`Expected at least 30 website HTML pages, found ${files.length}`);
  for (const file of files) {
    const html = fs.readFileSync(file, 'utf8').replace(/<!--[\s\S]*?-->/g, '');
    const scripts = [...html.matchAll(/<script(?=\s|>)((?:[^>"']|"[^"]*"|'[^']*')*)>[\s\S]*?<\/script\s*>/gi)]
      .map(([, tag]) => Object.fromEntries(
        [...tag.matchAll(/([^\s=]+)(?:\s*=\s*(?:"([^"]*)"|'([^']*)'|([^\s"'=<>]+)))?/g)]
          .map(([, name, doubleQuoted, singleQuoted, unquoted]) =>
            [name.toLowerCase(), doubleQuoted ?? singleQuoted ?? unquoted ?? ''])
      ));
    const missing = [];
    if (!scripts.some(({ src }) => src?.split('?')[0] === '/analytics.js')) missing.push('GA4');
    if (!scripts.some(({ src }) => src?.split('?')[0] === '/posthog-init.js')) missing.push('PostHog');
    if (!scripts.some(({ src, 'data-site': site, 'data-api': api }) =>
      src === 'https://www.pvuv.ai/f.js' && site === 'f9FFRntt' && api === 'https://in.pvuv.ai')) {
      missing.push('PVUV');
    }
    if (missing.length) failures.push(`${path.relative(root, file)} missing ${missing.join(', ')}`);
  }
  assert(failures.length === 0, `Website analytics tag check failed:\n${failures.join('\n')}`);
  console.log(`PASS: verified GA4 + PostHog + PVUV tags across ${files.length} website HTML pages`);
}

module.exports = { checkAnalyticsTags };

if (require.main === module) {
  try {
    checkAnalyticsTags();
  } catch (error) {
    console.error(error.message);
    process.exitCode = 1;
  }
}
