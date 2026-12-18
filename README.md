<h1 align="center">claude-skills</h1>

<p align="center">
  <img src="https://img.shields.io/badge/skills-1-D97757?style=flat-square" alt="skills">
  <img src="https://img.shields.io/badge/status-maintained-1A7F37?style=flat-square" alt="status">
  <img src="https://img.shields.io/badge/Claude_Code-skills-D97757?style=flat-square&logo=anthropic&logoColor=white" alt="Claude Code">
  <img src="https://img.shields.io/badge/license-MIT-1A7F37?style=flat-square" alt="license">
</p>

Skills for [Claude Code](https://claude.com/claude-code): short written-down
conventions for projects of mine that span more than one repository, so the
same ground does not get re-derived in every session.

A skill is a folder with a `SKILL.md` inside it. The frontmatter says what the
skill is for, and Claude Code loads the body when the work matches.

## Skills

| Skill | What it covers |
|---|---|
| [`vbnet-winforms`](skills/vbnet-winforms/SKILL.md) | The six `vb.net-*` Windows Forms apps: the `Conn` data-access module they share, the section-form conventions, editing `.Designer.vb` as text, PowerPacks shapes and anchoring, building and screenshotting a form, and the rule about never running against a real database. |

## Using them

Clone the repository and point your personal skills folder at it, so the
skills load in every project without being committed to any of them.

Windows:

```
git clone https://github.com/nncast/claude-skills.git
mklink /J "%USERPROFILE%\.claude\skills\vbnet-winforms" "<clone>\skills\vbnet-winforms"
```

macOS and Linux:

```
git clone https://github.com/nncast/claude-skills.git
ln -s <clone>/skills/vbnet-winforms ~/.claude/skills/vbnet-winforms
```

A junction or symlink keeps the two in step: editing the skill in either place
edits the file in the repository, so a change can be committed where it was
made. Copying the folder works too, but then the copies drift.

To use a skill in one project only, put it in that project's
`.claude/skills/` instead.

## Adding a skill

One folder per skill under `skills/`, each with a `SKILL.md` that opens with:

```markdown
---
name: kebab-case-name
description: Use when ... — one sentence saying when it applies and what it covers.
---
```

The description is the only part Claude Code reads until the skill matches, so
it should name the repositories, file types or tasks it belongs to. Write the
body for someone who has not seen the code: what the convention is, and why,
not a restatement of what the code already says.

## License

[MIT](LICENSE) — Janelle Ann Castillo
