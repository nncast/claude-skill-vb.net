---
description: Screenshot a form from a vb.net-* app against a throwaway database
argument-hint: [repo name] [form or dialog name]
---

Take a screenshot of `$2` in `$1`.

- `CopyFromScreen` is wrong on this machine: the display is scaled 125% and
  these apps are not DPI-aware. Use
  `PrintWindow(hwnd, hdc, PW_RENDERFULLCONTENT)` from a small C# host.
- Shoot at the window's natural size. Resizing first catches PictureBoxes
  mid-repaint and loses their images.
- The host needs its own `.exe.config` naming a `zz_claude_*` throwaway, or
  `ConfigurationManager` finds no connection string and the app puts up a
  blocking `MsgBox`.
- Sign in by reflection before showing anything
  (`GlobalModule.loggedinadminid`, `Globals.UserID`) and call `Conn.Connect()`
  by reflection, or the window blocks on a modal box and the host hangs.
- A section form is borderless and is normally hosted by `switchPanel`; set
  `TopLevel = True` to shoot it on its own.

Seed the throwaway with plausible demo rows first, never my real data, and
show me the image when it is done.
