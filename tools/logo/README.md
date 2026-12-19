# The mark and the wordmark

A lowercase s drawn as two bands: a bar, a half turn, a bar, a half turn, a
bar. It is the first letter of the name, so the mark and the word are the
same thing rather than an emblem sitting in front of one.

`make-logo.cs` holds the path data and renders the mark on its own.
`make-wordmark.cs` draws the whole word, every letter on the same 13-unit
band and the same grid, so the lockup owes nothing to an installed font and
there is no question about whose outlines are being redistributed. Both
measure the drawn shape with `GraphicsPath.Widen` rather than quoting a box,
since the band width pushes past the path on every side.

To rebuild:

```
csc -out:make-logo.exe -r:System.Drawing.dll make-logo.cs
make-logo.exe <repo>/assets

csc -out:make-wordmark.exe -r:System.Drawing.dll make-wordmark.cs
make-wordmark.exe <repo>/assets
```

`favicon.ico` is built from `icon-1024.png` separately, at 256, 128, 64, 48,
32, 24 and 16 px. The mark is still readable as an s at 16.
