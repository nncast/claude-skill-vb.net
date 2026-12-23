# Sash.UI

Themed Windows Forms controls whose default colours meet WCAG 2.1 AA contrast,
checked by tests. Works from C# or VB.NET, on .NET Framework 4.8 and later and on
.NET 8 for Windows, including projects still in the Visual Studio 2012 format.

![The gallery in the light theme](https://raw.githubusercontent.com/nncast/sash/main/ui/assets/gallery-light.png)

![The gallery in the dark theme](https://raw.githubusercontent.com/nncast/sash/main/ui/assets/gallery-dark.png)

Early version: three controls, and the API may still change.

## Controls

| Control | What it does |
|---|---|
| `SashButton` | Primary, Secondary, Destructive and Quiet variants. Set `AccentOverride` to any opaque colour and the label colour is chosen to stay at 4.5:1 or better. Set `TintImage` to paint a single-colour icon in the label colour. |
| `SashTextBox` | A text field with its label, hint and error built in. The label is also the name a screen reader announces. Set `UseSystemPasswordChar` for a password field with an eye button that shows or hides it. |
| `SashCard` | A rounded panel with an optional title. |

`SashButton` is a real `Button`, so `AcceptButton`, `DialogResult` and Alt-key
mnemonics keep working.

## Use it

From this `ui` folder, build the library with the .NET 8 SDK or later:

```
dotnet build src/Sash.UI -c Release
```

Copy `src/Sash.UI/bin/Release/net48/Sash.UI.dll` into your project's `lib` folder
and reference it like any other DLL. Then, in VB.NET:

```vb
Imports Sash.UI.Controls
Imports Sash.UI.Theming

Dim save As New SashButton() With {.Text = "&Save"}
Dim price As New SashTextBox() With {.LabelText = "Price"}
price.ErrorText = "Enter a number, such as 35.00"

SashTheme.Apply(SashTheme.Dark(), Me)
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

- No drop-down, number or date field.
- Checked at 100% and 125% scaling only.
- High contrast is tested by simulating the setting, not yet by eye.
- The eye button's screen reader names are in English only.

## Develop

```
dotnet test tests/Sash.UI.Tests
```

`samples/Sash.Gallery.VB` is the gallery pictured above, an old-format VB.NET
project. Build the library in Release first, then the gallery with MSBuild.

## License

[MIT](https://github.com/nncast/sash/blob/main/LICENSE)
