#!/usr/bin/env node
// Nexid i18n tooling.
//   node scripts/i18n.mjs extract   -> writes src/i18n/messages.en.json (sorted source keys, with the files that use them)
//   node scripts/i18n.mjs check     -> per-locale coverage, unused and missing keys; exits 1 if a catalog has an invalid placeholder
//   node scripts/i18n.mjs report    -> writes public/i18n/coverage.json (consumed by the docs "Translations" page)
import { readFileSync, writeFileSync, readdirSync, statSync, mkdirSync, existsSync } from 'node:fs';
import { join, relative, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const WEB = join(dirname(fileURLToPath(import.meta.url)), '..');
const APP = join(WEB, 'src', 'app');
const CATALOGS = join(WEB, 'public', 'i18n');

function walk(dir, out = []) {
  for (const n of readdirSync(dir)) {
    const p = join(dir, n);
    if (statSync(p).isDirectory()) walk(p, out); else if ((p.endsWith('.ts') && !p.endsWith('.spec.ts')) || p.endsWith('.html')) out.push(p);
  }
  return out;
}

// Literal bodies: TS source escapes (\' \\) and, inside template literals, an extra level (\\' -> \').
const unescape = (s) => s.replace(/\\\\'/g, "'").replace(/\\'/g, "'").replace(/\\\\/g, '\\');
const PATTERNS = [
  /'((?:\\\\'|\\.|[^'\\\n])*)'\s*\|\s*t\b/g,          // {{ 'Text' | t }}  [x]="'Text' | t"
  /"((?:\\.|[^"\\\n])*)"\s*\|\s*t\b/g,                // {{ "It's" | t }} (Prettier double-quotes strings with an apostrophe)
  /(?<![\w.$])tk?\(\s*'((?:[^'\\\n]|\\.)*)'/g,    // t('Text') tk('Text')
  /(?<![\w.$])tk?\(\s*"((?:[^"\\\n]|\\.)*)"/g,
];

export function extract() {
  const keys = new Map();
  for (const file of walk(APP)) {
    const src = readFileSync(file, 'utf8');
    for (const re of PATTERNS) for (const m of src.matchAll(re)) {
      const k = unescape(m[1]);
      if (!k.trim()) continue;
      if (!keys.has(k)) keys.set(k, new Set());
      keys.get(k).add(relative(APP, file).replaceAll('\\', '/'));
    }
  }
  return keys;
}

const area = (files) => {
  const f = [...files];
  if (f.some((x) => x.startsWith('features/auth/') || x.startsWith('shared/') || x.startsWith('core/'))) return 'login';
  if (f.some((x) => x.startsWith('features/account/'))) return 'account';
  return 'admin';
};
const placeholders = (s) => [...s.matchAll(/\{(\w+)\}/g)].map((m) => m[1]).sort().join(',');

function catalogs() {
  if (!existsSync(CATALOGS)) return {};
  return Object.fromEntries(readdirSync(CATALOGS).filter((f) => /^[a-z]{2}(-[A-Za-z]+)?\.json$/.test(f))
    .map((f) => [f.slice(0, -5), JSON.parse(readFileSync(join(CATALOGS, f), 'utf8'))]));
}

function coverage() {
  const keys = extract(); const cats = catalogs(); const byArea = { login: [], account: [], admin: [] };
  for (const [k, files] of keys) byArea[area(files)].push(k);
  const result = { generated: new Date().toISOString(), totals: Object.fromEntries(Object.entries(byArea).map(([a, l]) => [a, l.length])), locales: {} };
  let bad = 0;
  for (const [code, cat] of Object.entries(cats)) {
    const row = { translated: 0, total: keys.size, areas: {}, unused: 0, invalid: [] };
    for (const [a, list] of Object.entries(byArea)) {
      const n = list.filter((k) => typeof cat[k] === 'string' && cat[k].length).length;
      row.areas[a] = { translated: n, total: list.length, percent: list.length ? Math.round((n * 1000) / list.length) / 10 : 100 };
      row.translated += n;
    }
    for (const [k, v] of Object.entries(cat)) {
      if (!keys.has(k)) row.unused++;
      else if (placeholders(k) !== placeholders(v)) row.invalid.push(k);
    }
    bad += row.invalid.length;
    row.percent = Math.round((row.translated * 1000) / keys.size) / 10;
    result.locales[code] = row;
  }
  return { result, keys, bad };
}

const cmd = process.argv[2] ?? 'check';
if (cmd === 'extract') {
  const keys = extract(); const out = {};
  for (const k of [...keys.keys()].sort((a, b) => a.localeCompare(b))) out[k] = [...keys.get(k)].sort();
  mkdirSync(join(WEB, 'src', 'i18n'), { recursive: true });
  writeFileSync(join(WEB, 'src', 'i18n', 'messages.en.json'), JSON.stringify(out, null, 2) + '\n');
  console.log(`${keys.size} source messages`);
} else {
  const { result, bad } = coverage();
  if (cmd === 'report') writeFileSync(join(CATALOGS, 'coverage.json'), JSON.stringify(result, null, 2) + '\n');
  console.log(`source messages: ${Object.values(result.totals).reduce((a, b) => a + b, 0)}  (login ${result.totals.login}, account ${result.totals.account}, admin ${result.totals.admin})`);
  for (const [c, r] of Object.entries(result.locales).sort())
    console.log(`${c.padEnd(8)} ${String(r.percent).padStart(5)}%  login ${r.areas.login.percent}%  account ${r.areas.account.percent}%  admin ${r.areas.admin.percent}%${r.unused ? `  unused ${r.unused}` : ''}${r.invalid.length ? `  INVALID ${r.invalid.length}` : ''}`);
  if (bad) { for (const [c, r] of Object.entries(result.locales)) for (const k of r.invalid) console.error(`${c}: placeholder mismatch in "${k}"`); process.exit(1); }
}
