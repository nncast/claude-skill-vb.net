# How the designing works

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

## Responsiveness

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

## The RectangleShape error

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

## Placing labels: measure, never guess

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

## Icons and buttons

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

## The app's own icon in every window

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
