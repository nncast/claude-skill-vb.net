# The mark

Two bands crossing once, with horizontal tails. The path data in
`make-logo.cs` is the only definition; everything in `../../assets` is
rendered from it, so the SVG and the PNGs cannot disagree.

To rebuild:

```
csc -out:make-logo.exe -r:System.Drawing.dll make-logo.cs
make-logo.exe <repo>/assets
```

`favicon.ico` is built from `icon-1024.png` separately, at 256, 128, 64, 48,
32, 24 and 16 px.
