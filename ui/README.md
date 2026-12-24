# Sash.UI

Themed Windows Forms controls whose default colours meet WCAG 2.1 AA contrast,
checked by tests. Works from C# or VB.NET, on .NET Framework 4.8 and later and on
.NET 8 for Windows, including projects still in the Visual Studio 2012 format.

![The gallery in the light theme](https://raw.githubusercontent.com/nncast/sash/main/ui/assets/gallery-light.png)

![The gallery in the dark theme](https://raw.githubusercontent.com/nncast/sash/main/ui/assets/gallery-dark.png)

![An orders screen: search, filters, a sorted list and actions](https://raw.githubusercontent.com/nncast/sash/main/ui/assets/orders-light.png)

Early version: the API may still change.

## Controls

| Control | What it does |
|---|---|
| `SashButton` | Primary, Secondary, Destructive, DestructiveOutline and Quiet variants. Set `AccentOverride` to any opaque colour and the label colour is chosen to stay at 4.5:1 or better. Set `TintImage` to paint a single-colour icon in the label colour. |
| `SashTextBox` | A text field with its label, hint and error built in. The label is also the name a screen reader announces. Set `Multiline` for an address or notes, in a field as tall as you make it. Set `UseSystemPasswordChar` for a password field with an eye button that shows or hides it. |
| `SashComboBox` | A drop-down. `Items`, `DataSource`, `SelectedValue` and the rest work as on a stock `ComboBox`. Picking only by default; set `DropDownStyle` to `DropDown` to allow typing. |
| `SashNumberBox` | A number with minus and plus buttons. Set `DecimalPlaces` to 2 for money. The default maximum is 999,999,999, not the stock 100. |
| `SashDateBox` | A date that can be typed, or picked from a calendar with F4. It can be empty: `Value` is then `Nothing`. Optional `MinDate` and `MaxDate`. |
| `SashTimeBox` | A time of day, typed or picked from a list with F4. It reads `9:30 AM`, `930`, `9p` and `14:30` alike. `Value` is a `TimeSpan`, or `Nothing` when empty. Optional `MinTime`, `MaxTime` and `StepMinutes`. |
| `SashSearchBox` | A search field. `SearchChanged` waits until the user stops typing, so a query runs once per search, not once per letter. Enter searches at once and Esc clears it. |
| `SashListView` | A list with columns, for the place of a stock `ListView`. `EmptyText`, a column that takes the spare width (`StretchColumn`), sorting by heading (`Sortable`) and row colours that stay readable (`SetTone`). |
| `SashCheckBox`, `SashRadioButton` | On or off, and one of several. |
| `SashCard` | A rounded panel with an optional title. |
| `SashMessage` | Message boxes. `Show` tells, `Confirm` asks. |
| `SashToast` | A short message that goes away by itself and never takes the keyboard. |

`SashButton` is a real `Button`, so `AcceptButton`, `DialogResult` and Alt-key
mnemonics keep working. The check box, radio button and list are the real stock
controls underneath in the same way.

## Use it

Download the zip from the [latest release](https://github.com/nncast/sash/releases/latest),
or from this `ui` folder build the library with the .NET 8 SDK or later:

```
dotnet build src/Sash.UI -c Release
```

Copy `Sash.UI.dll` from the `net48` folder into your project's `lib` folder
and reference it like any other DLL. Then, in VB.NET:

```vb
Imports Sash.UI.Controls
Imports Sash.UI.Theming

Dim save As New SashButton() With {.Text = "&Save"}
Dim price As New SashTextBox() With {.LabelText = "Price"}
price.ErrorText = "Enter a number, such as 35.00"

SashTheme.Apply(SashTheme.Dark(), Me)
```

In a form opened later, call `SashTheme.Apply(Me)` to give it the theme in use. In the dark
theme the title bar and scroll bars go dark too, on Windows 10 version 2004 and later.

## Check a form before saving

`AllFilled` puts "This is required" under every empty field and moves the cursor to the
first one. `Refuse` does the same for one field, with your own message:

```vb
If Not SashField.AllFilled(txtName, cmbCategory, dtpDelivery) Then Exit Sub

Dim price As Decimal
If Not Decimal.TryParse(txtPrice.Text, price) Then
    txtPrice.Refuse("Enter a number, such as 35.00")
    Exit Sub
End If
```

Both messages go away as soon as the field changes. One set through `ErrorText` stays
until you clear it.

The date and time fields explain themselves when they cannot read what was typed, and
`AllFilled` counts them as empty then. For one that may be left empty, check `IsValid`,
because `Value` alone cannot tell an empty field from a mistyped one:

```vb
If Not dtpDelivery.IsValid Then Exit Sub
```

To store a date and a time in one column, add them:

```vb
Dim starts As Date = dtpDelivery.Value.Value + tmDelivery.Value.Value
```

The time field keeps only what it shows. Seconds are dropped unless `Format` shows them,
as `"T"` does.

## Lists

In a `.Designer.vb` file, `System.Windows.Forms.ListView` can be replaced with
`Sash.UI.Controls.SashListView` as it is. Then, for example:

```vb
lvOrders.EmptyText = "No orders yet"
lvOrders.StretchColumn = 1
lvOrders.Sortable = True

Dim item = lvOrders.Items.Add(New ListViewItem(New String() {"1039", "Dante Cruz", "Overdue"}))
lvOrders.SetTone(item, SashTone.Danger)
```

Sorting reads numbers, money and dates by value and keeps the order when the list is
filled again. Leave it off for a list that shows one page of many, because only the page
would be sorted. An item's `ForeColor`, when you set one, is used only where it can be read on the
row, so a yellow row on white is shown in the text colour instead.

Columns scale with the form. Those of a stock list do not, so their text is cut off at
higher display scaling.

## Ask and tell

```vb
If Not SashMessage.Confirm(Me, "Delete order 1039? You cannot undo this.", "Delete", SashTone.Danger) Then Exit Sub
DeleteOrder(1039)
SashToast.Show(Me, "Order 1039 deleted")
```

`Confirm` returns `True` only when the user pressed the button you named. For something
dangerous the cursor starts on Cancel, so Enter alone does no harm. Use a toast for what
worked, and `SashMessage.Show` for an error, which has to wait until it is read.

## Filters and clearing

`Compact` leaves out the empty line below a field, for a row of filters. The field grows if
it gets a hint or an error. `SashField.ClearAll(txtName, cmbCategory, dtpDelivery)` empties
fields for a new record.

## Other languages

Dates and numbers follow the user's Windows region. The few words the controls supply
themselves are in `SashStrings`; set them at startup:

```vb
SashStrings.ShowPassword = "Ipakita ang password"
```

## Your own theme

Start from your own accent. The label, hover, pressed and focus colours are worked out
from it so that they pass, whatever the accent is:

```vb
SashTheme.Apply(SashTheme.Light().WithAccent(Color.SeaGreen), Me)
```

Or change the colours one by one, then ask the theme what fails:

```vb
Dim theme = SashTheme.Light()
theme.Accent = Color.DodgerBlue
For Each problem In theme.Validate()
    Console.WriteLine(problem)   ' OnAccent on Accent: 3.24:1, needs 4.5:1
Next
```

## Other free libraries

[ReaLTaiizor](https://github.com/Taiizor/ReaLTaiizor),
[SunnyUI](https://github.com/yhuse/SunnyUI),
[AntdUI](https://github.com/AntdUI/AntdUI) and
[Krypton](https://github.com/Krypton-Suite/Standard-Toolkit) are mature and have far
more controls. Choose Sash.UI if checked contrast matters more to you than range.

## Scaling and high contrast

Corners, spacing and the eye icon follow the display scaling of a DPI-aware app.
Images do not: supply them at the size you need.

When Windows high contrast mode is on, controls use the colours the user picked there
instead of the theme. Call `SashTheme.Apply` on each form, so it also follows when the
mode is switched while the app is open.

## Not there yet

- Checked at 100% and 125% scaling. 150% to 300% are tested by simulating the setting, not yet on a real display.
- A list can be sorted by heading only with the mouse. Call `SortBy` from a button or menu to offer it to keyboard users.
- A list is themed in its Details view only, and group headings keep their Windows colours.
- High contrast is tested by simulating the setting, not yet by eye.
- The calendar shows the Gregorian calendar only.
- `MinTime` must be earlier than `MaxTime`, so a range cannot run past midnight.

## Develop

```
dotnet test tests/Sash.UI.Tests
```

`samples/Sash.Gallery.VB` is the gallery pictured above, an old-format VB.NET
project. Press "Show a list" in it for the orders screen. Build the library in Release first, then the gallery with MSBuild.

## License

[MIT](https://github.com/nncast/sash/blob/main/LICENSE)
