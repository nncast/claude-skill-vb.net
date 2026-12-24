<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="assets/wordmark-dark.svg">
    <img src="assets/wordmark.svg" alt="sash" width="200">
  </picture>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/version-1.4.0-111111?style=flat-square" alt="version">
  <img src="https://img.shields.io/badge/VB.NET-Windows_Forms-512BD4?style=flat-square&logo=dotnet&logoColor=white" alt="VB.NET">
  <img src="https://img.shields.io/badge/status-maintained-1A7F37?style=flat-square" alt="status">
  <img src="https://img.shields.io/badge/agents-6-512BD4?style=flat-square" alt="agents">
  <img src="https://img.shields.io/badge/license-MIT-1A7F37?style=flat-square" alt="license">
</p>

House rules for my six
[`vb.net-*`](https://github.com/nncast?tab=repositories&q=vb.net) Windows Forms
apps, written for whichever coding agent is in front of them. They share a
data-access module, a form layout and a set of habits, and MWRS sets the
architecture the others are drafts of. Written down once here so the same
ground is not re-derived in every session.

A sash is the frame that holds a window's panes, which is about the size of
what this covers: not the app, the frame it is built in.

The source is [`skills/vbnet-winforms/SKILL.md`](skills/vbnet-winforms/SKILL.md)
and the five files in
[`skills/vbnet-winforms/references/`](skills/vbnet-winforms/references). The
core holds what every task needs, about 2,000 tokens of it; a reference is
opened only when the task calls for it, so asking which database an app uses
no longer loads the colour palettes as well. Every agent file in the table
below is generated from all six concatenated, because nothing but Claude Code
reads rules on demand. There is one place to edit each fact and no copy that
quietly falls behind.

The repository also carries a few slash commands for the jobs in these repos
that have an order you have to get right.

## Agents

| Agent | File it reads | Installed by |
|---|---|---|
| Claude Code | `skills/vbnet-winforms/SKILL.md`, plus `references/` on demand | a junction into `~/.claude/skills` |
| Codex, Jules, Zed, and anything else that reads the standard | `AGENTS.md` | committed at the repo root |
| Cursor | `.cursor/rules/sash.mdc` | attaches on `*.vb`, `*.vbproj`, `*.Designer.vb` |
| GitHub Copilot | `.github/copilot-instructions.md` | picked up automatically |
| Windsurf | `.windsurf/rules/sash.md` | picked up automatically |
| Cline | `.clinerules/sash.md` | picked up automatically |

Copy the file your agent reads into the repository you are working in, or
clone this one beside it. Claude Code is the exception: it takes the skill
folder, because a skill carries its own frontmatter and loads only when the
work matches, rather than sitting in the context of every request.

After editing the core or any reference, regenerate the rest:

```
node tools/build-adapters.js
```

Each generated file opens with a banner saying so. Edit the source, never a
generated copy, or the next run overwrites it.

## Skills

| Skill | What it covers |
|---|---|
| [`vbnet-winforms`](skills/vbnet-winforms/SKILL.md) | The architecture MWRS sets the pattern for (business rules in their own module, one transaction per operation, activity logging, dialogs that pass data by property and answer with `DialogResult`), the `Conn` data-access module all six share, the section-form conventions, editing `.Designer.vb` as text, PowerPacks shapes and anchoring, building and screenshotting a form, and the rule about never running against a real database. |
| [`ico-drawing`](skills/ico-drawing/SKILL.md) | Drawing a Windows icon that still reads at 16 px, as SVG or as a text pixel grid, and building it into a multi-size `.ico` with a small bundled tool. Works offline with the C# compiler that comes with Windows. Not in the generated agent files; point other agents at the file itself. |

## Controls

[`ui/`](ui) holds Sash.UI, a small library of themed Windows Forms controls:
buttons, fields with their label and error built in, a search box, a sortable
list, check boxes, message boxes and toasts. The default colours meet WCAG 2.1 AA contrast, checked by tests. It is
written in C# and works from VB.NET, including projects in the Visual Studio
2012 format. It is an early version and has its own version number; the version
at the top of this page is the skills'. All six apps use it for their fields and buttons.

![The Sash.UI gallery](ui/assets/gallery-light.png)

![An orders screen built with it](ui/assets/orders-light.png)

## Example prompts

The skill loads on its own when the work matches, so these are ordinary
requests, not invocations. They are here to show the grain of it.

```
Add a Suppliers section to the pharmacy app, same shape as Customers.
```

```
frmPayroll still has its input panel. Move add and edit into a dialog.
```

```
Why is the position dropdown empty when I pick a department in DlgEmployee?
```

```
Check every colour pair in the clinic app against WCAG AA and fix the ones
that fail.
```

```
The billing dashboard's sidebar icons disappear in my screenshot but look
fine when I run it.
```

```
I want a board of cards grouped by status instead of a list. Is that a good
idea here, and what would it cost?
```

```
Ship the employee management work as v0.6.0.
```

```
Draw a pixel art water drop icon for the refilling station app.
```

## What it builds from a cold start

A task manager, asked for in one go with no follow-up design direction. The
four screens below came out of a single prompt, which is the useful part: the
conventions in the skill are what decided the dark rail, the rounded cards,
the status colours, the hidden ids and the WCAG AA pairs, not a later round
of corrections.

```
Build a task manager with what you know from the VB.NET WinForms skill.
Give me several designs to choose between rather than one, all over the same
data. Database ids are never shown in the UI. One of them should toggle
between a list and a board of cards without being two separate screens.
```

**A, the house style.** The layout the six apps already use: dark sidebar,
one rounded card, a ListView with the status word carrying the colour and
Done rows greyed back. Nothing here is new to the person using it.

![List design](assets/design-a-list.png)

**B, a board.** Three status columns of sticky cards, each with a colour bar
down its left edge, the due date in red and a HIGH chip when it matters. Good
for moving work along, poor for scanning twelve fields at once.

![Board design](assets/design-b-board.png)

**C, a dense grid.** A bound `DataGridView` behind a filter toolbar, with the
`Id` column hidden rather than absent, so the row still carries its key.
Statuses are coloured in `CellFormatting`, because a bound grid builds its
rows on the next layout pass and a loop straight after `DataSource` finds
none.

![Grid design](assets/design-c-grid.png)

**D, both, with a toggle.** The two views are not two screens: the row list is
read once per refresh and both renderings draw from that one list, so they
cannot disagree about what is late or whose task it is. The toggle swaps which
one is in the content panel and nothing else.

![Toggle, list view](assets/design-d-list.png)

![Toggle, board view](assets/design-d-board.png)

## Commands

| Command | What it does |
|---|---|
| `/vb-build` | Builds into the scratchpad so tracked `bin/` and `obj/` stay clean, Release then Debug, and reports only what failed. |
| `/vb-check` | Exercises the business logic against a `zz_claude_*` throwaway, with the whole never-touch-a-real-database rule spelled out, and asserts that refusals leave nothing behind. |
| `/vb-shot` | Screenshots a form with `PrintWindow`, which is the only thing that comes out right at 125% scaling, with the host config and the sign-in-by-reflection steps included. |
| `/vb-release` | The full ritual: typed branch, version bump in three places, `--no-ff` merge, annotated tag, a zip matching the previous release's layout, and notes under the standard headings. |

Each one is a markdown file in `commands/`. The frontmatter gives the
description shown in the picker and the argument hint; the body is the prompt
Claude Code runs, with `$ARGUMENTS`, `$1` and `$2` filled in from what you
type after the command.

## Using them with Claude Code

Clone the repository and point your personal skills folder at it, so the
skills load in every project without being committed to any of them.

Windows:

```
git clone https://github.com/nncast/sash.git
mklink /J "%USERPROFILE%\.claude\skills\vbnet-winforms" "<clone>\skills\vbnet-winforms"
```

macOS and Linux:

```
git clone https://github.com/nncast/sash.git
ln -s <clone>/skills/vbnet-winforms ~/.claude/skills/vbnet-winforms
```

The commands install the same way, into the commands folder instead:

```
mklink /J "%USERPROFILE%\.claude\commands\vbnet" "<clone>\commands"      :: Windows
ln -s <clone>/commands ~/.claude/commands/vbnet                          # macOS, Linux
```

A subfolder namespaces them, so they appear as `/vbnet:vb-build` and the
like. Link `commands` directly at `~/.claude/commands` instead if you would
rather type `/vb-build`.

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
description: Use when ... One sentence saying when it applies and what it covers.
---
```

The description is the only part Claude Code reads until the skill matches, so
it should name the repositories, file types or tasks it belongs to. Write the
body for someone who has not seen the code: what the convention is, and why,
not a restatement of what the code already says.

## License

[MIT](LICENSE), Janelle Ann Castillo
