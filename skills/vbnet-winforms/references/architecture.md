# MWRS is the reference architecture

The water refilling station app went furthest, and the others are best read as
earlier drafts of it. When a new feature needs somewhere to live, copy how
MWRS does it rather than inventing a shape.

## What the numbers say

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

## Carried across, December 2026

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

## One dialog per record type, not two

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

## Stray files that are not in the build

employee-management carries an empty `Admin/Conn.vb` holding nothing but
`Module Conn` / `End Module`, and pharmacy carries its two stale `.vbproj`
files. None of them compile into anything. Read the `.vbproj` for what is
actually built before assuming a file matters.

## Measured against an outside layered app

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

## Business rules live outside the forms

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

## Everything the user did is recorded

`Globals.vb` holds the session - `UserID`, `UserName`, `UserRole` - and
`LogActivity(moduleName, action, recordID)` writes to `tblactivitylogs`, and
every operation in `OrderLogic` logs itself before committing. Sign-in and
sign-out are recorded separately in
`tblloginlogs`, and `LogOut()` stamps the logout time before clearing the
session. The A8 Logs section reads both back with filters by user and date.

Anything that writes should log; copy the `LogActivity` call into the same
transaction as the write.

## Dialogs carry their own data in and out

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

## Sections are numbered and duplicated by role

`Dashboard/Admin/Sections-A/A1 Home.vb` through `A9 Report.vb`, and
`Dashboard/Employee/Sections-E/E1 Home.vb` through `E6 Customers.vb`. The
number is the order it appears in the sidebar, so the folder reads in the same
order as the screen. The employee set is the admin set minus what employees
may not touch: users, logs and reports simply have no E form. Sign-in reads
the role and opens the matching dashboard, so a permission is enforced by the
section not existing rather than by a check inside it.

The duplication is the cost of that approach. The shared logic lives in
`OrderLogic` and the `Dlg*` forms, so an A and E pair differ only in layout.

## Reports

Crystal Reports: an `.rpt` per report under `ReportDocument/`, its generated
`RPT*.vb` class beside it, shown in a `CrystalReportViewer` on the A9 Report
section with a `DlgReportFilter` for the date range. This is the only part
that needs the Crystal runtime installed, and the only part the other five
repos have no equivalent of.
