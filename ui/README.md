# Sash.UI

Themed Windows Forms controls whose default colours meet WCAG 2.1 AA contrast,
checked by tests. Works from C# or VB.NET, on .NET Framework 4.8 and later and on
.NET 8 for Windows, including projects still in the Visual Studio 2012 format.

![The gallery in the light theme](https://raw.githubusercontent.com/nncast/sash/main/ui/assets/gallery-light.png)

![The gallery in the dark theme](https://raw.githubusercontent.com/nncast/sash/main/ui/assets/gallery-dark.png)

Early version: seven controls, and the API may still change.

## Controls

| Control | What it does |
|---|---|
| `SashButton` | Primary, Secondary, Destructive and Quiet variants. Set `AccentOverride` to any opaque colour and the label colour is chosen to stay at 4.5:1 or better. Set `TintImage` to paint a single-colour icon in the label colour. |
| `SashTextBox` | A text field with its label, hint and error built in. The label is also the name a screen reader announces. Set `Multiline` for an address or notes, in a field as tall as you make it. Set `UseSystemPasswordChar` for a password field with an eye button that shows or hides it. |
| `SashComboBox` | A drop-down. `Items`, `DataSource`, `SelectedValue` and the rest work as on a stock `ComboBox`. Picking only by default; set `DropDownStyle` to `DropDown` to allow typing. |
| `SashNumberBox` | A number with minus and plus buttons. Set `DecimalPlaces` to 2 for money. The default maximum is 999,999,999, not the stock 100. |
| `SashDateBox` | A date that can be typed, or picked from a calendar with F4. It can be empty: `Value` is then `Nothing`. Optional `MinDate` and `MaxDate`. |
| `SashTimeBox` | A time of day, typed or picked from a list with F4. It reads `9:30 AM`, `930`, `9p` and `14:30` alike. `Value` is a `TimeSpan`, or `Nothing` when empty. Optional `MinTime`, `MaxTime` and `StepMinutes`. |
| `SashCard` | A rounded panel with an optional title. |

`SashButton` is a real `Button`, so `AcceptButton`, `DialogResult` and Alt-key
mnemonics keep working.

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

## Other languages

Dates and numbers follow the user's Windows region. The few words the controls supply
themselves are in `SashStrings`; set them at startup:

```vb
SashStrings.ShowPassword = "Ipakita ang password"
```

## Your own theme

Change the colours on a `SashTheme`, then ask it what fails:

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

- Checked at 100% and 125% scaling only.
- High contrast is tested by simulating the setting, not yet by eye.
- The scroll bar of a long drop-down, time list or multi-line field keeps its Windows colours in the dark theme.
- The calendar shows the Gregorian calendar only.
- `MinTime` must be earlier than `MaxTime`, so a range cannot run past midnight.

## Develop

```
dotnet test tests/Sash.UI.Tests
```

`samples/Sash.Gallery.VB` is the gallery pictured above, an old-format VB.NET
project. Build the library in Release first, then the gallery with MSBuild.

## License

[MIT](https://github.com/nncast/sash/blob/main/LICENSE)
