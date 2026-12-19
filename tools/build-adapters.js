// Writes one copy of the skill per agent that reads rules from its own path.
//
// skills/vbnet-winforms/SKILL.md is the only file to edit. Everything this
// script writes is overwritten on the next run, which is why each output
// carries a generated banner. Run: node tools/build-adapters.js
'use strict';
const fs = require('fs');
const path = require('path');

const SOURCE = 'skills/vbnet-winforms/SKILL.md';
const BANNER = '<!-- Generated from ' + SOURCE + ' by tools/build-adapters.js. Do not edit. -->';

// Read as LF: the repo's markdown is CRLF and the frontmatter match needs \n.
const raw = fs.readFileSync(SOURCE, 'utf8').replace(/\r\n/g, '\n');
const m = raw.match(/^---\n([\s\S]*?)\n---\n([\s\S]*)$/);
if (!m) throw new Error(SOURCE + ' has no frontmatter');

const meta = {};
for (const line of m[1].split('\n')) {
  const at = line.indexOf(':');
  if (at > 0 && !/^\s/.test(line)) meta[line.slice(0, at).trim()] = line.slice(at + 1).trim();
}
const body = m[2].trim() + '\n';
if (!meta.description) throw new Error('no description in frontmatter');

// Cursor wants a one-line description; the skill's is a paragraph.
// First sentence only. Split on a period followed by a space and a capital,
// so 'VB.NET' and 'vb.net-*' are not mistaken for sentence ends.
const short = meta.description.split(/\.\s+(?=[A-Z])/)[0].replace(/^Use when /, 'For ') + '.';

const outputs = [
  // The cross-agent standard: Codex, Copilot, Cursor, Jules, Zed and others
  // read this one if it is at the repo root.
  { file: 'AGENTS.md', head: '' },
  { file: '.github/copilot-instructions.md', head: '' },
  { file: '.windsurf/rules/sash.md', head: '' },
  { file: '.clinerules/sash.md', head: '' },
  {
    file: '.cursor/rules/sash.mdc',
    // Not alwaysApply: the file is long, so it attaches when a VB file is in
    // play rather than riding on every request.
    head: ['---', 'description: ' + short, 'globs: **/*.vb,**/*.vbproj,**/*.Designer.vb',
           'alwaysApply: false', '---', ''].join('\n'),
  },
];

for (const o of outputs) {
  fs.mkdirSync(path.dirname(o.file), { recursive: true });
  fs.writeFileSync(o.file, o.head + BANNER + '\n\n' + body);
  console.log('wrote ' + o.file);
}
