---
name: vbnet-winforms
description: Use when writing, restyling or debugging any of the VB.NET Windows Forms apps in Projects\vb.net-* (employee management, billing and collection, clinic appointments, pharmacy inventory, water refilling station, simple CRUD). Covers the data-access and form conventions those repos share, how to edit .Designer.vb layouts safely, PowerPacks shapes and anchoring, building and screenshotting a form, and the rule about never touching a real database.
---

# VB.NET WinForms apps

Six sibling repos, all .NET Framework 4.8.1 Windows Forms from a Visual
Studio 2012 layout, all talking to XAMPP MariaDB through MySql.Data, and all
built on the same handful of conventions. Visual Studio is not driven from
here: designer files are edited as text, then the result is built and
screenshotted.

Repo -> project folder -> database:

| repo | project | database | connection name |
|---|---|---|---|
| vb.net-employee-management | EmployeeManagementSystem | dbemployee | EmployeeDb |
| vb.net-billing-collection-system | BillingAndCollectionSystem | dbbilling | BillingDb |
| vb.net-clinic-appointment-system | ClinicSystem | clinic | ClinicDb |
| vb.net-pharmacy-inventory | PharmacyInventory | dbpharmacy | PharmacyDb |
| vb.net-water-refilling-station | MWRS | dbmwrs | MwrsDb |
| vb.net-simple-crud | simpleCRUD | dbstudent | SQLite or MySQL |

Each repo nests the project one level deeper than the solution
(`vb.net-x/Project/Project/*.vb`), except MWRS, which is `MWRS/MWRS/`.
Each has `database/<name>.sql` holding the schema and seed rows.

## Hard rules

- **Never run anything against a real database.** `dbemployee`, `dbbilling`,
  `clinic`, `dbpharmacy`, `dbmwrs`, `dbstudent` hold the user's own data, and
  a database dropped here is gone: binary logging is off in XAMPP and there
  are no backups. Import the repo's `database/*.sql` into a throwaway
  `zz_claude_*` copy and point the built `.exe.config` at that instead.
  Strip the `CREATE DATABASE` / `USE` lines and import with
  `mysql -u root zz_claude_x < dump.sql`. A rename script that only matches
  `` `quoted` `` names will miss unquoted ones and run against the real
  database. Confirm the throwaway actually has the tables before running
  anything, and drop it when finished.
- **Build into the scratchpad**, never into the repo, so tracked `bin/` and
  `obj/` are not rewritten:
  ```
  MSYS_NO_PATHCONV=1 "C:/Windows/Microsoft.NET/Framework64/v4.0.30319/MSBuild.exe" \
    "<Project>/<Project>.vbproj" /p:Configuration=Debug \
    "/p:OutDir=$SCRATCH/o/" "/p:IntermediateOutputPath=$SCRATCH/i/" /v:minimal /nologo
  ```
  `MSYS_NO_PATHCONV=1` is needed in Git Bash or the `/p:` switches are
  path-mangled. `csc.exe` under Git Bash wants `-option`, not `/option`.
- Some repos carry **pre-existing deleted build artifacts** in the working
  tree. Stage explicit paths; never `git add -A`.
- `MWRS` needs the **Crystal Reports 13 runtime**, resolved from the GAC.
  All repos vendor `lib/Microsoft.VisualBasic.PowerPacks.Vs.dll` with a
  `HintPath`, because that assembly is not installed on this machine.
- Drive the UI through **UI Automation invoke or a direct event raise**, never
  real mouse or keyboard input: those land on the user's actual desktop.

## How the code works

Every repo has the same `Conn.vb` module. Learn this and all six are the same
app:

```vb
Connect()                                  ' opens the shared connection
GetQuery(sql, "tablename", P("@id", id))   ' fills ds.Tables("tablename")
SetQuery(sql, P("@id", id))                ' insert/update/delete, True on success
Execute(sql, ...)                          ' rows affected
GetValue(sql, ...)                         ' single scalar
BeginTransaction() / CommitTransaction() / RollbackTransaction()
GetLastInsertedID()
```

- **Anything the user typed goes through `P(...)`**, never pasted into the SQL
  text. This is the one rule the whole data layer exists to enforce.
- The connection string lives in `App.config`, not in code, and ships as
  `<Project>.exe.config` beside the program.
- `GetQuery` never opens the connection itself; sign-in calls `Connect()`
  first. Anything that opens a form outside the normal flow has to as well.
- Errors surface as a `MsgBox` titled "Database Error". A run that hangs is
  almost always one of those waiting for OK.

Other shared pieces: `Toast.Notify(message)` for a self-dismissing confirmation
instead of an OK box, `PasswordHasher` where there are logins, a
`GlobalModule` holding the signed-in user id, and in simple-crud a `Lookup`
module that fills combo boxes and blocks deletes that would orphan rows.

Forms follow a house shape. Section forms expose `fill()`, `clearfields()`,
`loadform()`, `enablebuttons()`, `disablebuttons()`, and the dashboard calls
them when switching. The shell is a borderless section form hosted in a panel:

```vb
Public Sub switchPanel(frm As Form)
    Panel2.Controls.Clear()
    frm.TopLevel = False
    Panel2.Controls.Add(frm)
    frm.Dock = DockStyle.Fill
    frm.Show()
End Sub
```

Section forms are `FormBorderStyle.None`; only the dashboards and the login
window are real windows. Sections are reached through VB's default form
instances (`frmEmployee.fill()`), so **helpers must work off the control
passed in, not off the default instance** - reading
`frmDashboard_a.lblhome` from a module marks the wrong window when more than
one exists.

Control names are prefixed by type: `btn` `lbl` `txt` `cmb` `lv` `pnl` `pic`
`dtp`, plus `ico` for an icon label and `lock` for the padlock badge over a
button whose action is not available yet.

## How the designing works

Layouts are absolutely positioned - no layout panels - with
`Microsoft.VisualBasic.PowerPacks` shapes drawing the rounded cards. Edit the
`.Designer.vb` as text.

Write a small Node script rather than hand-editing: match each
`Me.<name>.<Property> = ...` line and replace it, and **assert exactly one
match** so a rename or a second form cannot be hit by accident. Designer files
are **CRLF with a BOM**; a script that writes LF produces a diff touching every
line, and a multi-line search written with `\n` silently matches nothing.

Adding a control takes four edits inside `InitializeComponent` plus the field
list at the bottom:

1. `Me.<name> = New System.Windows.Forms.Label()` in the declaration block
2. `Me.<parent>.Controls.Add(Me.<name>)`
3. a `'<name>` property block
4. `Friend WithEvents <name> As System.Windows.Forms.Label`

**Z-order is the order of `Controls.Add`: added first means in front.** That is
backwards from the obvious guess and is the usual reason a new label is
invisible. The `ShapeContainer` is added last because it is the background.

Never touch hand-written code in the `.vb` file. To run something at load,
append a **second** `Handles MyBase.Load` sub before the final `End Class`;
WinForms runs both. To make another control fire an existing handler, extend
its clause: `Handles lblleave.Click, icoleave.Click`.

### Shapes and resizing

A `RectangleShape` or `LineShape` is **not a Control**: no `Anchor`, so it does
not move or stretch. Each repo has `Responsive.vb`:

- `Responsive.Hold(Me)` - minimum size, clamped to the screen, so a layout
  drawn larger than this display still opens
- `Responsive.Fill(list)` - the last ListView column takes the spare width
- `Responsive.Follow(shape, Follows.Width Or Follows.Height Or Follows.Right Or Follows.Down)`

`Follow` only works if the shape's own `ShapeContainer` resizes, so check that
container's `Anchor` first. Where a control sits inside a drawn outline, both
must follow the same edges or the card and its contents come apart.

The standard card is an outer `Panel` holding a `ShapeContainer` (the rounded
outline) with a plain inner `Panel` on top. **Inset the inner panel past the
corner radius** - about 14 px for `CornerRadius = 30` - or its square corners
poke through the rounded outline.

Anchoring rules that held up across all six repos: only the main list and the
containers on its path grow, everything else keeps its drawn size and moves;
login and small `Dlg*` dialogs stay fixed; a panel grows along an axis only if
it has no real children, has one child covering most of it, or its children
leave slack at that edge; same-size siblings on one row take one side together
or the row splits; anything below the main list anchors Bottom or the growing
list covers it.

### Icons and buttons

Use **Segoe MDL2 Assets** glyphs in a Label (`Text = ChrW(&HE80F)`) rather than
colour emoji: they are single-colour, so they take the label's `ForeColor` and
can brighten with the open nav item. Verified codes: `E80F` home, `E902`
people, `E821` briefcase, `E8D4` contact card, `EC92` calendar with clock,
`E787` calendar, `E8EF` calculator, `E7E8` power, `E77B` person. Render a
candidate sheet with `System.Drawing` before trusting a code.

Windows draws a disabled button's caption in grey whatever `ForeColor` says, so
it disappears on a dark filled button. `Ui.TrackButtons(Me)` (simple-crud and
employee management) drops the fill back to whatever the button sits on and
keeps an outline, so the grey caption reads; it repaints any badge laid over
the button too.

### Checking the result

`CopyFromScreen` misaligns at 125% display scaling from a process that is not
DPI-aware. Use `PrintWindow(hwnd, hdc, PW_RENDERFULLCONTENT)` from a small C#
host compiled **into the app's own output folder**, and copy the app's
`.exe.config` next to the host: `ConfigurationManager` reads the *host's*
config, so without that the app reports a missing connection string.

The host also has to stand in for signing in, or a modal box blocks `Show()`:
set the signed-in user id by reflection (`GlobalModule.loggedinadminid`,
`Globals.UserID`), and call `Conn.Connect()` by reflection. `Server=localhost`
sometimes fails where `127.0.0.1` works. To exercise a click without a mouse:

```csharp
typeof(Control).GetMethod("OnClick", BindingFlags.NonPublic | BindingFlags.Instance)
    .Invoke(ctl, new object[] { EventArgs.Empty });
```

If a run hangs, read the blocking dialog's text with UI Automation rather than
guessing at it.

## Look

Each app has its own palette, taken from the reference its author worked from.
Whatever the palette, the same rules apply: no pure black, every text and
background pair at WCAG AA, 3:1 on field outlines, real icons rather than
emoji, and dark reserved for one surface such as the sidebar while content
cards stay light. The system colours these forms shipped with do not pass:
`SystemColors.ControlDarkDark` is 3.6:1 on a cream page.

PeopleSphere (employee management) runs on page `#FAF4E4`, ink `#1B031D`,
white cards with a thin ink outline, muted text `#6D586F`, dimmed sidebar text
`#A99BAB`, and four card pastels `#F6D868` `#F5B8DA` `#99AC65` `#B7CBEE`.
