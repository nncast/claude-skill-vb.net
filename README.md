<h1 align="center">claude-skill-vb.net</h1>

<p align="center">
  <img src="https://img.shields.io/badge/VB.NET-Windows_Forms-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt="VB.NET">
  <img src="https://img.shields.io/badge/status-maintained-1A7F37?style=flat-square" alt="status">
  <img src="https://img.shields.io/badge/Claude_Code-skills-D97757?style=flat-square&logo=anthropic&logoColor=white" alt="Claude Code">
  <img src="https://img.shields.io/badge/license-MIT-1A7F37?style=flat-square" alt="license">
</p>

A skill for [Claude Code](https://claude.com/claude-code) covering my six
[`vb.net-*`](https://github.com/nncast?tab=repositories&q=vb.net) Windows Forms
apps. They share a data-access module, a form layout and a set of habits, and
MWRS sets the architecture the others are drafts of. Written down once here so
the same ground is not re-derived in every session.

A skill is a folder with a `SKILL.md` inside it. The frontmatter says what the
skill is for, and Claude Code loads the body when the work matches.

## Skills

| Skill | What it covers |
|---|---|
| [`vbnet-winforms`](skills/vbnet-winforms/SKILL.md) | The architecture MWRS sets the pattern for (business rules in their own module, one transaction per operation, activity logging, dialogs that pass data by property and answer with `DialogResult`), the `Conn` data-access module all six share, the section-form conventions, editing `.Designer.vb` as text, PowerPacks shapes and anchoring, building and screenshotting a form, and the rule about never running against a real database. |

## What the conventions look like

All four shots are from one of the six apps running against a throwaway
database, and they are here as samples of what the skill describes rather
than as documentation of that app.

A section form: the list, a search box, and New, Update and Delete. No input
panel, because adding and editing happen in a dialog.

![A section form: a list of employees with a search box and three buttons](assets/section-list.png)

The dialog that New, Update and a double-click on a row all open. One dialog
per record type, holding a `RecordID` property where 0 means a new record, so
the header reads "New" or "Edit" and the id sits at the right.

![A wide edit dialog with a dark header band and Cancel and Save in the footer](assets/dialog-wide.png)

The same shape at the other end of the scale, for a record with two fields.

![A small edit dialog with two fields](assets/dialog-small.png)

A dialog whose footer is not Save and Cancel: approving a leave request is
two different outcomes, so it carries three buttons and the field the
decision is made on stays editable while the text behind it does not.

![A review dialog with Cancel, Reject and Approve](assets/dialog-review.png)

## Using them

Clone the repository and point your personal skills folder at it, so the
skills load in every project without being committed to any of them.

Windows:

```
git clone https://github.com/nncast/claude-skill-vb.net.git
mklink /J "%USERPROFILE%\.claude\skills\vbnet-winforms" "<clone>\skills\vbnet-winforms"
```

macOS and Linux:

```
git clone https://github.com/nncast/claude-skill-vb.net.git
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
