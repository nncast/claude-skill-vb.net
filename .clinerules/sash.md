<!-- Generated from skills/vbnet-winforms/SKILL.md by tools/build-adapters.js at v1.4.0. Do not edit; edit the source and run the generator. -->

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

Everything the references hold is inlined below, in reading order.

## MWRS is the reference architecture

The water refilling station app went furthest, and the others are best read as
earlier drafts of it. When a new feature needs somewhere to live, copy how
MWRS does it rather than inventing a shape.

### What the numbers say

Counted 20 December 2026. Lines are non-designer `.vb`, forms are
`.Designer.vb` files, both excluding `obj/`, `bin/` and pharmacy's
`BACKUP SYSTEM`; the rest are `grep -o` counts of the token itself:

| | MWRS | employee | pharmacy | billing | clinic | crud |
|---|---|---|---|---|---|---|
| lines of code | 8297 | 3369 | 3221 | 2329 | 1840 | 2153 |
| forms | 48 | 26 | 25 | 17 | 10 | 14 |
| business-logic modules | 1 | 3 | 3 | 1 | 2 | 1 |
| dialog forms (`Dlg*`) | 27 | 7 | 8 | 5 | 2 | 5 |
| `BeginTransaction` calls | 17 | 18 | 11 | 7 | 7 | 8 |
| `Catch` blocks | 79 | 20 | 13 | 9 | 16 | 25 |
| `Throw New` guards | 26 | 31 | 14 | 8 | 13 | 21 |
| activity-log writes | 38 | 17 | 10 | 6 | 6 | 7 |
| reporting layer | Crystal | none | none | none | none | none |

MWRS is still about two and a half times the size of the next repo and still
the only one with a reporting layer, but the four habits that made it the
reference - a logic module, dialog forms, raised guards and an audit trail -
are now in all six, and employee-management raises more guards than MWRS
does. **Re-count before trusting this table.** It goes stale the moment a
repo is touched, and a stale copy of it here once claimed the other five had
none of the four, which is the opposite of the truth.

### Carried across, December 2026

The other five now have all four. The shape that worked in each, worth
following for anything new:

- **A logic module per cluster of tables**, not per form:
  `EmployeeLogic`/`LeaveLogic`/`RecordsLogic` (employee-management),
  `OrderLogic`/`DeliveryLogic`/`StockLogic` (pharmacy), `BillingLogic`
  (billing), `PatientLogic`/`AppointmentLogic` (clinic), one `RecordsLogic`
  (simple-crud). Each function: guards first, then
  `BeginTransaction`/work/`LogActivity`/`CommitTransaction`, with
  `RollbackTransaction` + `Throw` in the `Catch`.
- **The form keeps only control-level checks** - a box has something in it, a
  date parses - and catches `ApplicationException` to `MsgBox` its message
  unchanged, with a second `Catch ex As Exception` for everything else. The
  rules raise rather than `MsgBox`, so the logic never touches Windows Forms
  and stays callable from a test host.
- **`LogActivity(module, action, recordId)`** in the repo's globals module,
  writing `activitylog`/`tblactivitylog`. It joins the open transaction via
  `InTransaction()`: `Execute` inside one, `SetQuery` outside it. In the five
  it sits in a `Try`/`Catch` and swallows its own errors, a trail nobody can
  write not being worth failing a save over. **MWRS is the exception and does
  not**, so there a log that cannot be written rolls the whole operation back.
  Match the repo you are in rather than assuming either.
  `EnsureActivityLogTable()` creates the table on first use, so an existing
  database needs no script.
- **The actor column is never a foreign key.** employee-management stores
  `employeeid NULL`, clinic stores `actorrole` + `actorid`. Deleting someone
  must not erase the record that they were deleted; the view shows
  "(account removed)".
- **Reaching the log follows the app.** A sidebar item where there is a
  sidebar (employee-management, billing, pharmacy), a button opening a dialog
  where there is not (clinic, and simple-crud on all five forms since it has
  no main menu).
- **Verify by running the logic, not the UI.** Add
  `<Assembly: InternalsVisibleTo("XCheck")>` to `AssemblyInfo.vb`, build to a
  scratch `OutDir`, revert the attribute, then `csc` a small C# host that
  references the exe and calls the module against a throwaway `zz_claude_*`
  database built from a **sanitised** copy of the repo's `.sql` (strip whole
  `CREATE DATABASE`/`USE` statements first, or importing it wipes the real
  one). Assert that refusals leave neither a record nor a log line.

### One dialog per record type, not two

MWRS has a `DlgAddX` and a `DlgEditX`. The other five went with one dialog
holding an integer `RecordID`, 0 meaning a new record, because add and edit
share every field and every guard:

```vb
Public Class DlgX
    ' 0 means a new x.
    Public Property RecordID As Integer

    Private Sub DlgX_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If RecordID > 0 Then
            Me.Text = "Edit x" : lbltitle.Text = "Edit x"
            lblrecordid.Text = "#" & RecordID.ToString() : LoadRecord()
        Else
            Me.Text = "New x" : lbltitle.Text = "New x" : lblrecordid.Text = "new"
        End If
        firstField.Select()
    End Sub
```

and one way in from the section form, used by all three entry points:

```vb
    ' New, Update and the list's double-click all go through the same dialog:
    ' it takes the id -- 0 to add -- and answers with its DialogResult.
    Private Sub OpenX(recordId As Integer)
        Using dlg As New DlgX()
            dlg.RecordID = recordId
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                fill()
                xid = Nothing
            End If
        End Using
    End Sub
```

What the section form loses: `validfields`, `clearfields`, `enablebuttons`,
`disablebuttons`, `loadform`, the `adding`/`updating` flags, `btnsave_Click`,
`btncancel_Click`, and the padlock PictureBoxes that marked a disabled button.
What it keeps: the list, a search box, New/Update/Delete, and a
`SelectedIndexChanged` that records the picked id. Buttons stay enabled and
say "Select a ... first" rather than greying out. Batch flows -- billing's
readings, bills and payments -- stay batch flows.

Dialog geometry that came out even across all five: a header band 56 px tall
in the app's dark colour, the title label at (18, 11) and the record id at
(W-120, 18); the card at y=56; the footer buttons at
`footTop = 56 + cardHeight + 14`, Save at `W-137`, Cancel at `W-137-131`;
`ClientSize = (W, footTop + 63)`. `FormBorderStyle.FixedDialog`, `MaximizeBox`
and `MinimizeBox` off, `ShowInTaskbar` off, `StartPosition = CenterParent`,
`AcceptButton` and `CancelButton` set.

Three traps worth knowing:

- Buttons anchored Bottom move when `ClientSize` shrinks, so a dialog that
  resizes itself must set `ClientSize` **first**, then the button `Location`s,
  with absolute values so running Load twice changes nothing.
- `Control.Visible` on a form that was never shown is False for every child.
  Assert on `ClientSize` instead.
- Name a ComboBox's `DisplayMember` and `ValueMember` **before** assigning
  `DataSource`. Binding first makes the list pick its own row and fire
  `SelectedIndexChanged` while `SelectedValue` is still a `DataRowView`, so a
  cascade that does `CInt(cmb.SelectedValue)` throws.

### Stray files that are not in the build

employee-management carries an empty `Admin/Conn.vb` holding nothing but
`Module Conn` / `End Module`, and pharmacy carries its two stale `.vbproj`
files. None of them compile into anything. Read the `.vbproj` for what is
actually built before assuming a file matters.

### Measured against an outside layered app

`cbrunomelo/TaskManager` (public, VB.NET Windows Forms, net48) is the same
kind of app built the other way round, and it is worth knowing as the
alternative rather than as a model:

- **UI:** three forms and four control types in all, counted from the
  designers: Label, Button, TextBox and one `DataGridView`. No ListView, no
  Panel, no PowerPacks, no board. The grid is bound
  (`dgvTask.DataSource = result.Data`) and the key columns hidden afterwards.
  Status is an enum shown as text in a cell.
- **Code:** Repository and Service layers behind interfaces, DTOs with
  FluentValidation validators, Entity Framework 6 over SQLite, and a
  `ResultViewModel` carrying success plus messages instead of throwing.

The layers buy testability without a database and validation declared in one
place. They cost roughly four files per entity and a NuGet graph. For apps
this size the house `XLogic` module reaches the same place with less: guards
first, one transaction, `ApplicationException` with a message written for the
reader. Keep the module. The two ideas worth taking are **binding a readout
grid rather than filling it row by row**, and **returning a result object
where failure is ordinary** rather than raising for something the user does
every day.

### Business rules live outside the forms

`OrderLogic.vb` is a module of about 500 lines holding every operation that
touches more than one table: creating, editing, cancelling and deleting an
order, taking payments, moving stock, assigning deliveries. No form knows how
any of that works. A section form validates its inputs, calls one function, and
reports the result:

```vb
If cmbcustomer.SelectedIndex = -1 Then
    MsgBox("Please select a customer.", MsgBoxStyle.Information, "Validation Error")
    Exit Sub
End If
...
Dim ids As Integer() = CreateOrder(CInt(cmbcustomer.SelectedValue), cmbordertype.Text, ReadCart(lvorderitems))
Toast.Notify("Order #" & ids(0) & " and sale #" & ids(1) & " saved.")
```

Three habits make that work, and all three are worth keeping:

- **One transaction per operation.** Every public function in `OrderLogic`
  opens with `BeginTransaction()` and ends `CommitTransaction()` inside a
  `Try`, with `RollbackTransaction()` then `Throw` in the `Catch`.
  Stock, the sale, the payment, the customer balance and the log entry all
  land together or not at all. Never spread one operation across several
  `SetQuery` calls from a button handler.
- **Rule violations are `ApplicationException` with a message meant for the
  person reading it** - "Order #12 is Completed and can’t be changed to
  Cancelled." The form catches `ApplicationException` and shows `ex.Message`
  as-is, with a second `Catch ex As Exception` for the rest, so the rule and
  its wording stay in one place.
- **Legal moves are a function, not scattered `If`s.**
  `AllowedNextStatuses(orderType, current)` returns the statuses an order may
  move to; the UI fills a combo box from it and `ChangeOrderStatus` checks
  against it again before writing. The screen cannot offer a move the data
  layer would reject, and nothing else can sneak one past it.

Read with `FOR UPDATE` when a decision depends on the row you are about to
change, as `ChangeOrderStatus` does, so two windows cannot both act on the
same order.

### Everything the user did is recorded

`Globals.vb` holds the session - `UserID`, `UserName`, `UserRole` - and
`LogActivity(moduleName, action, recordID)` writes to `tblactivitylogs`, and
every operation in `OrderLogic` logs itself before committing. Sign-in and
sign-out are recorded separately in
`tblloginlogs`, and `LogOut()` stamps the logout time before clearing the
session. The A8 Logs section reads both back with filters by user and date.

Anything that writes should log; copy the `LogActivity` call into the same
transaction as the write.

### Dialogs carry their own data in and out

Anything that is not a list is a `Dlg*` form in `Dialogs/`, grouped by the
section it belongs to. A dialog takes its inputs as **public properties** set
before `ShowDialog`, validates and saves itself, and signals the outcome with
`DialogResult`:

```vb
If DlgAddProduct.ShowDialog() = DialogResult.OK Then Fill()
```

The caller refreshes only on OK. The dialog never reaches back into the form
that opened it, which is why the same dialogs serve both the admin and the
employee copies of a section.

### Sections are numbered and duplicated by role

`Dashboard/Admin/Sections-A/A1 Home.vb` through `A9 Report.vb`, and
`Dashboard/Employee/Sections-E/E1 Home.vb` through `E6 Customers.vb`. The
number is the order it appears in the sidebar, so the folder reads in the same
order as the screen. The employee set is the admin set minus what employees
may not touch: users, logs and reports simply have no E form. Sign-in reads
the role and opens the matching dashboard, so a permission is enforced by the
section not existing rather than by a check inside it.

The duplication is the cost of that approach. The shared logic lives in
`OrderLogic` and the `Dlg*` forms, so an A and E pair differ only in layout.

### Reports

Crystal Reports: an `.rpt` per report under `ReportDocument/`, its generated
`RPT*.vb` class beside it, shown in a `CrystalReportViewer` on the A9 Report
section with a `DlgReportFilter` for the date range. This is the only part
that needs the Crystal runtime installed, and the only part the other five
repos have no equivalent of.

## The toolbox, and what each part is for

Buttons and fields in all six repos come from Sash.UI, the library in this
repo's `ui/` folder: SashButton 272, SashTextBox 107, SashComboBox 68,
SashDateBox 21, SashNumberBox 10, SashTimeBox 3. The rest is stock: Label 384,
Panel 245, ListView 77, TextBox 49 (search boxes), PictureBox 31,
TableLayoutPanel 29, a few TabControls, and a `Chart` on the billing and MWRS
admin dashboards. PowerPacks `RectangleShape` draws the cards in five of the
six (134 of them); simple-crud dropped them in its flat redesign and draws
nothing.

### Sash.UI first

Before reaching for a stock control, check whether Sash.UI has it. It keeps the
colours at WCAG AA, and a new stock button next to Sash ones looks wrong.
`ui/README.md` has the full list and examples.

| The task | Sash.UI |
| --- | --- |
| A button | `SashButton`, with a `Variant`: Primary, Secondary, Destructive, Quiet |
| A text, password, number, date, time or drop-down field | `SashTextBox`, `SashNumberBox`, `SashDateBox`, `SashTimeBox`, `SashComboBox`. The label, hint and error are built in, so add no Label and no ErrorProvider |
| Required fields | `If Not SashField.AllFilled(txtName, cmbUnit) Then Exit Sub` |
| One bad value | `txtPrice.Refuse("Enter a number, such as 35.00")` |

Newer than the 0.2.0 DLL the apps carry in `lib/`, so update the DLL first:
`SashListView`, `SashSearchBox`, `SashCheckBox`, `SashRadioButton`,
`SashMessage` (for `MsgBox`), `SashToast` (for each app's own `Toast`), and the
`DestructiveOutline` variant.

Traps when converting a form:

- **A field sets its own height from its font**, message line included: 90 px
  at Segoe UI 12, 81 px at 10.2. Space the rows for that.
- **`Focused` on a field is always False in 0.2.0.** Use `ContainsFocus`.
- **A form kept as VB's default instance keeps its old messages.** Clear
  `ErrorText` in `Load`.
- **Fields are transparent**, so the panel behind needs a colour of its own.
- **`SashDateBox` drops the time of day.** Add a `SashTimeBox` if it matters.

### Stock controls

That is not the whole box, it is what a list-and-dialog CRUD app needs. When a
new task does not fit that shape, pick from the table rather than bending a
ListView into something it is not.

| The task | Reach for | Not | Why |
| --- | --- | --- | --- |
| Rows the user reads and picks one of | `ListView`, `View.Details`, `FullRowSelect` | `DataGridView` | the house default; lighter, and it styles to a flat look without fighting |
| Rows the user edits in place | `DataGridView` | `ListView` | ListView has no cell editor; a grid is the only in-place editor in the box |
| A list straight out of a query, no hand-filling | `DataGridView` with `DataSource` set to the rows | a `For Each` adding ListViewItems | columns come from the properties; hide the keys afterwards with `Columns("Id").Visible = False` |
| Thousands of rows | `ListView` with `VirtualMode` | a panel of cards | cards past a few hundred make scrolling crawl |
| Cards seen at a glance, kanban columns | `FlowLayoutPanel` per column, a `UserControl` per card | `ListView` | status becomes the layout, not a column |
| Dragging a card between columns | `DoDragDrop` + `AllowDrop` on the target panel | | works fine; the card needs a `MouseDown` threshold or clicks become drags |
| Free text over one line | `TextBox` with `Multiline` | `RichTextBox` | RichTextBox only earns its place if you need formatting |
| A number | `NumericUpDown`, `Maximum` set | `TextBox` + `TryParse` | the default `Maximum` is 100 and silently clamps |
| A date | `DateTimePicker`, `Format = Custom` | `MaskedTextBox` | the Long format runs past a narrow box |
| A choice from a fixed list | `ComboBox`, `DropDownStyle = DropDownList` | `ListBox` | DropDown lets people type a value that is not there |
| A choice from table rows | `ComboBox` with `DisplayMember`/`ValueMember` **named before** `DataSource` | | bind first and `SelectedValue` is a `DataRowView` while the cascade reads it |
| On or off | `CheckBox` | two `RadioButton`s | |
| App-wide commands | `MenuStrip` | a row of Buttons | budget for a renderer, see below |
| Commands for the row under the cursor | `ContextMenuStrip` on the ListView | | |
| A status line | `StatusStrip` | a floating Label | it docks and keeps its place when the window grows |
| Work that takes a second | `BackgroundWorker`, or Async/Await | a polling `Timer` | 4.8.1 has Async/Await; a Timer that polls just hides the freeze |
| Runs in the background, no window | `NotifyIcon` | | balloon tips surface as Windows 10/11 toasts with little control over them |
| Progress or a badge on the taskbar button | `ITaskbarList3` COM interop | | there is no managed Windows Forms API for it |
| Charts | `System.Windows.Forms.DataVisualization.Charting` | an image | in the box on 4.8.1, just add the Reference, as billing does |
| Printing | `PrintDocument` + `PrintPreviewDialog` | Crystal | Crystal is MWRS only and needs its runtime installed on the machine |
| Picking a file or folder | `OpenFileDialog`, `SaveFileDialog`, `FolderBrowserDialog` | a TextBox for a path | |
| Rounded cards and rules | PowerPacks shapes, or a `GraphicsPath` in `OnPaint` | | shapes are the house style; see the caveat below |
| Anything genuinely custom | `UserControl` with `OnPaint` | a Panel full of Labels | one control to place, one place to style |

### Compatibility, on these projects specifically

- **Target is .NET Framework 4.8.1** in all eight project files. Anything that
  is .NET Core or WinUI only is out. WPF through `ElementHost` technically
  works and is not worth the seam.
- **`Microsoft.VisualBasic.PowerPacks.Vs.dll` is not installed on this
  laptop.** It is vendored into each repo's `lib/`. A new project either
  vendors it too or does without, as simple-crud does.
- **A PowerPacks shape is not a Control**: no `Anchor`, no `Controls.Add`, and
  hiding one does not reflow anything. `Responsive.Follow` re-applies the
  delta on the container's `SizeChanged`. A `ShapeContainer` *is* a Control,
  and it sits behind whatever was added to `Controls` before it.
- **These apps are not DPI-aware.** At 125% scaling `CopyFromScreen` comes out
  cropped and offset; `PrintWindow` with `PW_RENDERFULLCONTENT` is correct.
  `AutoScaleDimensions` must match the form font (Segoe UI 9.75pt = 7x17) or
  WinForms rescales every control against a size the layout never had.
- **`Panel.DoubleBuffered` is protected.** A scrolling board of cards flickers
  until you subclass the panel or set the property by reflection.
- **`ListView.OwnerDraw` needs all three handlers** (`DrawColumnHeader`,
  `DrawItem`, `DrawSubItem`). Miss one and that part of the list draws nothing.
- **`MenuStrip` and `ToolStrip` default to `ToolStripProfessionalRenderer`,
  which is Office 2003 grey.** A flat look needs a custom
  `ProfessionalColorTable`, so cost that in before adding a menu bar to an app
  that has lived without one.
- **A disabled `Button` draws grey text whatever `ForeColor` says.**
  `Ui.TrackEnabled` drops the fill instead of relying on the colour.
- **Icon glyphs:** Segoe MDL2 Assets (Windows 10+) is what
  employee-management uses. Segoe Fluent Icons is Windows 11 only, so do not
  reach for it. The other repos put emoji straight in label text, which
  renders in colour and needs no font check.
- **Windows 11 rounds form corners itself**, `FixedDialog` included. Do not
  draw your own.
- **Binding versus hand-filling.** All six repos fill a ListView row by row,
  which is why every `fill()` reads the same and why a column can silently go
  missing when the query grows a field (payroll's Payment Date did exactly
  that). Binding a `DataGridView` to the rows instead costs one line and
  cannot drift from the query, but it generates its own columns, so the order,
  headers and widths have to be set back afterwards and the default grid
  styling fights a flat look. Worth it for a screen that is purely a readout;
  not worth converting the existing six.

- **Colour is never the only signal.** A status shown as a coloured card or a
  coloured row still carries its word, and the pair still has to clear WCAG AA
  on the background it sits on.

### Boards and cards, when a list is the wrong shape

A list is right when the rows are alike and the user scans one column to find
one row. A board is right when a single field **is** the question being asked.
Across these six that happens exactly once, for a to-do app's status: Pending,
In progress, Done, Late. Nothing in billing, payroll, stock or appointments
works that way, which is why every existing section is a list and should stay
one. Do not reach for cards because they look nicer.

Built here, a board is:

- one `FlowLayoutPanel` per status column, `AutoScroll` on, `WrapContents`
  off, `FlowDirection = TopDown`
- one `UserControl` per card, fixed width, height left to `AutoSize`
- `DoDragDrop` from the card's `MouseMove` once the pointer has moved past a
  few pixels, or every click becomes a drag; `AllowDrop` on the target panel,
  and the drop handler calls the **same logic function the Update dialog
  calls**, so the guards and the trail line are not bypassed
- the panel subclassed for no reason other than turning `DoubleBuffered` on,
  since it is protected and a scrolling board flickers without it

What a board costs: scrolling crawls past a few hundred cards, there is no
sorting or filtering, and nothing lines up to compare across. So ship a board
**and** a list over the same data with a toggle, never a board alone. The list
is where bulk work happens; the board is where the day is read.

A card carries its status in words as well as colour, and that pair clears
WCAG AA against the card's own background, not the form's.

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

### Responsiveness

The layouts are absolutely positioned, so nothing is responsive by default.
Anchors set in the designer do most of the work; every repo also carries a
`Responsive.vb` module with three helpers for what an anchor cannot do.

- `Responsive.Hold(Me)` - sets `MinimumSize` to the size the layout was drawn
  for, **clamped to the screen's working area**, so a window drawn for a wide
  monitor still opens movable and closable on a small one. Call it from the
  form's `Load`: by then the designer has applied the border style, so the
  frame is counted in.
- `Responsive.Fill(list)` - the last *visible* ListView column takes the width
  the window gains, so a widened window leaves no empty band past the last
  column. It re-measures on every `SizeChanged`, so a form that sets its own
  column widths while loading is still accounted for, and it skips columns
  held at zero width - the ones carrying a record's id.
- `Responsive.Follow(shape, how)` - keeps a drawn shape in step with the panel
  it is on. `Follows` is a flag enum: `Width`, `Height`, `Right`, `Down`,
  `Size`.

Call them from a **second** `Handles MyBase.Load` sub, leaving the designer's
own load path alone:

```vb
' Window resizing. Holds the window to the size this layout was drawn for,
' and keeps the drawn panels in step with the anchored ones.
Private Sub ResponsiveLoad(sender As Object, e As EventArgs) Handles MyBase.Load
    Responsive.Hold(Me)
    Responsive.Fill(Me.lvorders)
    Responsive.Follow(Me.RectangleShape2, Responsive.Follows.Height)
    Responsive.Follow(Me.RectangleShape1, Responsive.Follows.Height)
End Sub
```

Anchoring rules that held up across all six repos: only the main list and the
containers on its path grow, everything else keeps its drawn size and moves;
login and small `Dlg*` dialogs stay fixed; a panel grows along an axis only if
it has no real children, has one child covering most of it, or its children
leave slack at that edge; same-size siblings on one row take one side together
or the row splits; anything below the main list anchors Bottom or the growing
list covers it.

### The RectangleShape error

The rounded card outlines are `RectangleShape`s, and a PowerPacks `Shape` **is
not a Control**. It has no `Anchor` and no `Dock`, it is not in `Controls`, and
it is not in the tab order. So when the window is resized the panel and the
list inside it stretch and the drawn outline does not: the card border stops
halfway down the panel, or the list runs out past a border that stayed where
it was drawn. Nothing throws and nothing is logged, and it never shows at the
designed size - only once someone drags the window.

Three things have to line up, and the first two are the ones that get missed:

1. **The `ShapeContainer` must itself resize.** It *is* a real control, so give
   it the same `Anchor` as the panel it covers - `Top, Bottom, Left` for a card
   that grows downward - with an explicit `Location` and `Size`. A container
   left at its drawn size never raises `SizeChanged`, so `Follow` is hooked to
   an event that never fires and the shape never moves. The symptom is
   identical to `Follow` not having been called at all, which is what sends
   you looking in the wrong file.
2. **Call `Follow` once per shape.** It captures the container's size and the
   shape's bounds as they stood at `Load`, then re-applies the difference on
   every `SizeChanged`. Call it twice on one shape and two handlers each apply
   the full delta, so the shape grows at double rate and slides off the panel.
   Keep every call in the one `ResponsiveLoad` sub and nowhere else - in
   particular, never in a `fill()` that re-runs.
3. **`Shape` has no single `Bounds`.** A `LineShape` carries `X1,Y1,X2,Y2`; a
   `SimpleShape` carries `Location` and `Size`. `Responsive` reads and writes
   through a `TryCast` to each, which is also why a shape type it does not
   know is left alone silently instead of crashing.

Where a control sits inside a drawn outline, the control's `Anchor` and the
shape's `Follows` must name the same edges, or the card and its contents come
apart.

### Placing labels: measure, never guess

Absolute layout makes three mistakes easy. All three compile, throw nothing,
and look right in the designer - they were each caught only by taking a
screenshot and looking at it.

**A label placed at a guessed y lands on the one above it.** A 19 pt bold
heading is taller than the 34 px it looks like, so a caption written at
`y + 34` sat on top of it. Read the real bottom, and give a stack one gap:

```vb
' Heading, caption and the button row share one gap: each reads the bottom of
' the row above instead of guessing how tall a font renders.
Const gap As Integer = 10
head.Location = New Point(248, 26)
Me.Controls.Add(head)
caption.Location = New Point(250, head.Bottom + gap)
Me.Controls.Add(caption)
Dim rowY As Integer = caption.Bottom + gap
```

An `AutoSize` label sizes itself the moment `Text` and `Font` are set, so
`.Bottom` is readable before it is ever parented.

**Two controls on one row must not share pixels.** A card title allowed
`width - 66` and a HIGH chip starting at `width - 60` overlap by 18 px, and
because the control added *first* paints in front, the title covered the
chip's left edge rather than wrapping. Take the neighbour's width off the
label's own, conditionally if the neighbour is conditional:

```vb
title.Size = New Size(width - If(t.Priority = "High", 94, 36), 40)
```

**`MaximumSize` set after the text does nothing.** An `AutoSize` label measures
itself when `Text` is assigned; a `MaximumSize` applied afterwards never
triggers a re-measure, so the label keeps the width of one long line and the
parent clips it with no ellipsis - which reads as "the text is too long"
rather than "the wrap never happened". Either set `MaximumSize` before `Text`,
or turn `AutoSize` off and give the label a fixed `Size`: a non-AutoSize label
wraps inside its bounds, which is what a two-line card title wants anyway.

The standard card is an outer `Panel` holding a `ShapeContainer` (the rounded
outline) with a plain inner `Panel` on top. **Inset the inner panel past the
corner radius** - about 14 px for `CornerRadius = 30` - or its square corners
poke through the rounded outline.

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

### The app's own icon in every window

Windows Forms gives each new window its own default icon, so
`<ApplicationIcon>` in the vbproj dresses the taskbar and Explorer but not a
single title bar. Setting `Me.Icon` in each designer spreads the same line
across the project. Instead one `AppIcon.vb` module at the project root hooks
`Application.Idle` once at startup and dresses any window not already wearing
the icon. Idle fires inside a dialog's own message loop too, so dialogs are
covered without the caller doing anything.

```vb
Module AppIcon
    Private ReadOnly resourceName As String = "RootNamespace.name.ico"
    Private hooked As Boolean

    Public Sub Hook()
        If hooked Then Exit Sub
        hooked = True
        AddHandler Application.Idle, AddressOf DressWindows
        DressWindows(Nothing, EventArgs.Empty)
    End Sub
End Module
```

Three things to wire: `<ApplicationIcon>` plus an `<EmbeddedResource>` for the
same `.ico` in the vbproj, `AppIcon.Hook()` as the first line of the startup
form's Load, and `AppIcon.Apply(window)` at the top of `Responsive.Hold` so a
window is dressed before it is first painted. A dialog with
`FormBorderStyle.FixedDialog` still shows no icon: that is what Windows does
for dialogs, and it is correct.

The `.ico` must be a real multi-size icon (256/128/64/48/32/24/16, bottom-up
32-bit DIBs with AND masks), not a renamed PNG. Build it from the app's own
logo, cropping the square mark out of a wordmark; where an app has no logo,
draw one from its own palette rather than borrowing a stock glyph. The
`ico-drawing` skill in the sash repo covers the drawing and has a tool that
builds and checks the file. Verify by
reflection: load the exe, read `AppIcon.Current`, call `Hook`, show a bare
`Form`, `Application.RaiseIdle`, and check the form's `Icon` is that object.

## Checking the result

`CopyFromScreen` misaligns at 125% display scaling from a process that is not
DPI-aware. Use `PrintWindow(hwnd, hdc, PW_RENDERFULLCONTENT)` from a small C#
host compiled **into the app's own output folder**, and give the host its own
`.exe.config`: `ConfigurationManager` reads the *host's* config, so without
one the app reports a missing connection string.

**Write that config from a heredoc naming the `zz_claude_*` throwaway, never
by copying or editing the app's own.** A `sed` over the real config once
missed `Database=dbbilling` because the pattern was lowercase, and the check
host wrote to the live database. Delete the app's `.exe.config` from the host
folder, `grep -q` the throwaway name in the host's before running anything,
and have the program refuse to start otherwise:

```csharp
string opened = Str("SELECT DATABASE()");
if (!opened.StartsWith("zz_claude")) {
    Console.WriteLine("  REFUSED: connected to '" + opened + "', not a throwaway.");
    return 2;
}
```

A validation `MsgBox` blocks the thread it is shown on, so a host that drives
dialogs needs a background watcher that finds `#32770` windows owned by this
process and sends them `WM_CLOSE`, counting them so a check can assert that a
message was shown.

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

**Pin the captured size, or the same window comes out at two sizes.** These
apps are DPI-unaware, so Windows decides per window whether to hand it real
pixels or a stretched 96 dpi surface, and the decision is not stable between
runs: one sweep gave 1256x759 for four windows and 1552x928 for the fifth,
the next sweep swapped which ones. Do not try to fix it by pinning
`AutoScaleMode` - that is a different mechanism and it will look like it
worked once. Re-assert the designed client size after `Show()`, pump the
message queue, then capture:

```vb
f.Show()
f.Activate()
f.ClientSize = New Size(1240, 720)
Application.DoEvents()
```

Calling `SetProcessDPIAware()` instead makes the size steady, but then every
font renders about 25% larger against coordinates drawn for 96 dpi, so fixed
layouts start overlapping. Leave the process DPI-unaware, as the real apps
are, and pin the size.

Shoot at the window's **natural** size: resizing just before the capture
catches panels mid-repaint and loses what they had drawn.

## Look

All six apps were measured against WCAG 2.1 AA on 24 December 2026, and every
label, field and button colour set in a designer passes. Colours set in code
need their own check. Keep it that way: check a new colour before using it, 4.5:1
against its background for normal text and 3:1 for a control boundary or a
state indicator. Card edges and other decoration are exempt.

A few results worth not re-deriving. `Color.Red` with white text is 4.00:1 and
fails; `Firebrick` is 6.68:1 and still reads as destructive. `DodgerBlue` with
white text is 3.24:1 and fails; `RoyalBlue` is 4.85:1. `DarkGray` as an outline
is 2.35:1 and fails; `Gray` is 3.95:1. `SystemColors.ControlDarkDark` is
3.60:1 on cream and fails, which is why no designer in these repos uses it any
more. Against white, `MidnightBlue` is 14.85:1 and `#414A6D` is 8.66:1.

Each app has its own palette, taken from the reference its author worked from.
An accent that works as a fill or a line is often too pale to be text on a light
page, so the billing orange and the clinic mint each have a darker twin for
words: `#A34F00` and `#0B7A58`. The clinic recognises placeholder text by its
colour, so `Globals.vb` and the designers must name the same one.

Whatever the palette, the same rules apply: no pure black, every text and
background pair at WCAG AA, 3:1 on field outlines, real icons rather than
emoji, and dark reserved for one surface such as the sidebar while content
cards stay light. The system colours these forms shipped with do not pass:
`SystemColors.ControlDarkDark` is 3.6:1 on a cream page.

PeopleSphere (employee management) runs on page `#FAF4E4`, ink `#1B031D`,
white cards with a thin ink outline, muted text `#6D586F`, dimmed sidebar text
`#A99BAB`, and four card pastels `#F6D868` `#F5B8DA` `#99AC65` `#B7CBEE`.

MWRS is the opposite arrangement and just as consistent: white surfaces,
`MidnightBlue` text, `RoyalBlue` for anything active or clickable, and
`#EDF3FE` as the tint behind the open sidebar item. Segoe UI at 10.2 for body
text, 12 for headings, 13.8 and up for figures. Keep to that set rather than
reaching for a new colour; `Red` is there for destructive actions only.
