---
name: ico-drawing
description: Use when drawing, redrawing, converting or checking a Windows .ico, such as an app icon, a favicon.ico, pixel art to icon, or an icon that looks blurry in the title bar or taskbar. Covers designing a mark that survives at 16 px, drawing it as SVG or as a text pixel grid, and building a multi-size .ico offline with the bundled make-ico tool.
---

# Drawing a Windows icon

An `.ico` is several pictures in one file, and Windows picks the nearest size.
Title bars use the 16 px one, the taskbar 24 or 32, Explorer 48 to 256. Leave
one out and Windows shrinks a bigger one, which is where blurry icons come from.
So the work is to draw a mark that reads at 16 px, not to draw a nice 256 px one.

## Order of work

1. **Find the idea.** One object that says what the app is for. If the app has a
   logo, use its square mark. Otherwise draw one from the app's own colours; do
   not borrow a stock glyph or trace someone else's logo.
2. **Draw the small one first**, on a 16 x 16 grid, by either method below.
   If it does not read there, change the idea rather than adding detail.
3. **Draw the large one** as the same shape with more air and rounder corners.
4. **Build**, with a preview sheet.
5. **Look at the sheet.** It shows every size on light and on dark, then 16, 24
   and 32 enlarged. The tool can tell that a size exists, not that it reads.

## What works

- One silhouette, two or three colours, no text beyond a single letter.
- A filled tile behind the mark holds on any taskbar. A bare mark needs to
  show on both light `#F3F3F3` and dark `#202020`: a navy outline
  disappears on dark.
- At least 3:1 contrast between the mark and what it sits on.
- At 16 px, edges on whole pixels and lines a whole pixel wide or more. A line
  from 3.5 to 4.5 becomes two grey ones.
- Check symmetry by counting pixels. A 1 px divider needs an odd space to
  be centred in, a 2 px one an even space.
- No pure black, no gradients or shadows: they turn to mud when small.

## Method 1: SVG

For smooth shapes. Use a square `viewBox`: 256 for the large drawing, 16 for
the small one.

```svg
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 16 16">
  <rect width="16" height="16" rx="3" fill="#4169E1"/>
  <path d="M3 3H13V13H3ZM4 6V12H7V6ZM9 6V12H12V6Z" fill="#FFFFFF" fill-rule="evenodd"/>
</svg>
```

The tool reads `path`, `rect`, `circle`, `ellipse`, `line`, `polyline`,
`polygon` and plain `g`, with solid fills and strokes as attributes. A
`transform`, `style`, gradient or `text` stops it with an error instead of
drawing the icon with a piece missing.

## Method 2: pixel art

For a retro look, or exact control of the small sizes. A `.txt` file with one
letter per colour, then a square grid where `.` is transparent:

```
n = #191970
b = #4169E1
w = #FFFFFF
........
...nn...
..nbbn..
.nbbbbn.
.nwbbbn.
.nwwbbn.
..nnnn..
........
```

Draw at 16 x 16 or 32 x 32. Whole multiples stay perfectly sharp; a 16 grid is
slightly soft at 24 px, because each pixel has to cover one and a half.

## Build

Nothing to install: the C# compiler comes with Windows. Build the tool into a
temporary folder, not the repo. In Git Bash:

```
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
"$CSC" -nologo "-out:$(cygpath -w "$TMP/make-ico.exe")" -r:System.Drawing.dll \
  -r:System.Xml.dll -r:System.Xml.Linq.dll "$(cygpath -w <skill>/scripts/make-ico.cs)"

"$TMP/make-ico.exe" app.svg app.ico -small app-small.svg -preview sheet.png
"$TMP/make-ico.exe" -check app.ico
```

`csc` needs the backslash paths that `cygpath -w` gives. The `-small` drawing
is used at 24 px and below; `-smallupto 32` moves that line. Either input can be
SVG or `.txt`. The result holds 256, 128, 64, 48, 32, 24 and 16 px as 32-bit
images with masks. `-check` exits 1 if a size is missing, empty or not 32-bit.

Keep the drawings in the repo beside the `.ico`, so the next change starts from
them. Look at an existing icon before replacing it.

## Put it in the app

In a VB.NET project, `<ApplicationIcon>` covers the `.exe` in Explorer and the
taskbar, but not the title bars. For those, see "The app's own icon in every
window" in the `vbnet-winforms` skill's `references/designer.md`. Explorer
caches icons, so an old one showing after a rebuild may only be the cache: run
`-check` on the file before redrawing anything.

Icons inside a window, on a button or in a sidebar, are a different job. Use a
glyph font or a single-colour PNG there, not an `.ico`.
