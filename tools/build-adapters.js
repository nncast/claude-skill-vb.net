// Writes one copy of the skill per agent that reads rules from its own path.
//
// Claude Code reads skills/vbnet-winforms/SKILL.md and opens a file from
// references/ only when the task needs it. Every other agent takes a single
// flat file, so this script concatenates the core and all five references
// into one, demoting their headings a level so the result reads as it did
// when the skill was one file. Edit the source files; everything this script
// writes is overwritten on the next run, which is why each output carries a
// generated banner. Run: node tools/build-adapters.js
'use strict';
const fs = require('fs');
const path = require('path');

const SOURCE = 'skills/vbnet-winforms/SKILL.md';
// Appended in reading order. Claude Code never sees this concatenation.
const REFERENCES = ['architecture', 'toolbox', 'designer', 'checking', 'look']
  .map(n => 'skills/vbnet-winforms/references/' + n + '.md');
// Stamped into every copy, so one pasted into another repository can be
// checked against a release instead of being silently stale.
const VERSION = fs.readFileSync('VERSION', 'utf8').trim();
const BANNER = '<!-- Generated from ' + SOURCE + ' by tools/build-adapters.js at v' + VERSION +
               '. Do not edit; edit the source and run the generator. -->';

// Read as LF: the repo's markdown is CRLF and the frontmatter match needs \n.
const raw = fs.readFileSync(SOURCE, 'utf8').replace(/\r\n/g, '\n');
const m = raw.match(/^---\n([\s\S]*?)\n---\n([\s\S]*)$/);
if (!m) throw new Error(SOURCE + ' has no frontmatter');

const meta = {};
for (const line of m[1].split('\n')) {
  const at = line.indexOf(':');
  if (at > 0 && !/^\s/.test(line)) meta[line.slice(0, at).trim()] = line.slice(at + 1).trim();
}
if (!meta.description) throw new Error('no description in frontmatter');

// The index of what to read when is for Claude Code only: in a flat copy the
// references are already below, so the table would send a reader nowhere.
const INDEX = /<!-- core-index:start -->[\s\S]*?<!-- core-index:end -->/;
let core = m[2].trim() + '\n';
if (!INDEX.test(core)) throw new Error(SOURCE + ' has no core-index block');
core = core.replace(INDEX,
  'Everything the references hold is inlined below, in reading order.');

// One level down, so each reference title sits under the core as a section.
const demote = s => s.replace(/^(#{1,5}) /gm, '$1# ');
const body = [core.trim()].concat(REFERENCES.map(f => {
  if (!fs.existsSync(f)) throw new Error('missing reference ' + f);
  return demote(fs.readFileSync(f, 'utf8').replace(/\r\n/g, '\n').trim());
})).join('\n\n') + '\n';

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
  const text = (o.head + BANNER + '\n\n' + body).replace(/\n/g, '\r\n');
  fs.writeFileSync(o.file, text);
  console.log('wrote ' + o.file);
}
