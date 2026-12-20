---
name: vbnet-winforms
description: Use when writing, restyling or debugging any of the VB.NET Windows Forms apps in Projects\vb.net-* (employee management, billing and collection, clinic appointments, pharmacy inventory, water refilling station, simple CRUD). Covers the architecture MWRS sets the pattern for (domain logic in its own module, one transaction per operation, activity logging, dialogs by DialogResult), the data-access and form conventions all six share, how to edit .Designer.vb layouts safely, PowerPacks shapes and anchoring, building and screenshotting a form, and the rule about never touching a real database.
---

# VB.NET WinForms apps

Six sibling repos, all .NET Framework 4.8.1 Windows Forms from a Visual
Studio 2012 layout, all talking to XAMPP MariaDB through MySql.Data, and all
built on the same handful of conventions. **MWRS (water refilling station) is
the biggest and the furthest along; when something needs a shape, copy
MWRS** - though the other five have since caught up on the habits that made
it the reference. Visual Studio is not driven from here: designer files are
edited as text, then the result is built and screenshotted.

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
(`vb.net-x/Project/Project/*.vb`), except MWRS, which is just
`vb.net-water-refilling-station/MWRS/`. Pharmacy carries three `.vbproj` files; the
solution builds **`PharmaInventory.vbproj`**, and `PharmacyInventory.vbproj`
and `BACKUP SYSTEM.vbproj` are the stale ones. Only PharmaInventory has the
right `..\lib\` HintPaths; the others fail on PowerPacks and MySql.Data.
Each repo has `database/<name>.sql` with the schema and seed rows.

## Hard rules

- **Never run anything against a real database.** `dbemployee`, `dbbilling`,
  `clinic`, `dbpharmacy`, `dbmwrs`, `dbstudent` hold the user's own data, and
  a database dropped here is gone: binary logging is off in XAMPP and there
  are no backups. Import the repo's `database/*.sql` into a throwaway
  `zz_claude_*` copy and point the built `.exe.config` at that instead.
  Strip the whole `CREATE DATABASE` and `USE` **statements**, not the lines
  they start on: one broken over two lines survives a line-wise `sed`, and
  the import then lands on the real database. Check the stripped copy, then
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
- **The copyright year is the current one.** `AssemblyCopyright` in
  `My Project/AssemblyInfo.vb` and the `Copyright (c) <year> Janelle Ann
  Castillo` line in `LICENSE` are both seeded by the template and both go
  stale. Check them whenever a repo is touched for a release.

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

<!-- core-index:start -->
## Where the rest is

This file is what every task needs. The rest sits in `references/` and is
read when the task calls for it:

| read | before |
|---|---|
| `references/architecture.md` | adding or changing a feature: where logic, dialogs, transactions, logging and reports go, and how the six repos compare |
| `references/designer.md` | editing a `.Designer.vb`, placing controls, anchoring, PowerPacks shapes, window icons |
| `references/toolbox.md` | choosing a control, or deciding whether a list, a grid or a board fits |
| `references/checking.md` | building a form, screenshotting it, or driving it from a check host |
| `references/look.md` | picking a colour, or matching an app's palette |

Read the one that covers the task rather than guessing at what it says. They
are written to be read whole.
<!-- core-index:end -->
