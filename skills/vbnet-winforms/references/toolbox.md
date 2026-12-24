# The toolbox, and what each part is for

Buttons and fields in all six repos come from Sash.UI, the library in this
repo's `ui/` folder: SashButton 272, SashTextBox 107, SashComboBox 68,
SashDateBox 21, SashNumberBox 10, SashTimeBox 3. The rest is stock: Label 384,
Panel 245, ListView 77, TextBox 49 (search boxes), PictureBox 31,
TableLayoutPanel 29, a few TabControls, and a `Chart` on the billing and MWRS
admin dashboards. PowerPacks `RectangleShape` draws the cards in five of the
six (134 of them); simple-crud dropped them in its flat redesign and draws
nothing.

## Sash.UI first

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

## Stock controls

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

## Compatibility, on these projects specifically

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

## Boards and cards, when a list is the wrong shape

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
