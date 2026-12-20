# Checking the result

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
