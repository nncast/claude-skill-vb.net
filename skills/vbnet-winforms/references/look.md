# Look

All six apps were measured against WCAG 2.1 AA on 24 December 2026, and every
label, field and button colour set in a designer passes. Colours set in code
need their own check. Keep it that way: check a new colour before using it, 4.5:1
against its background for normal text and 3:1 for a control boundary or a
state indicator. Card edges and other decoration are exempt.

A few results worth not re-deriving. `Color.Red` with white text is 4.00:1 and
fails; `Firebrick` is 6.68:1 and still reads as destructive. `DodgerBlue` with
white text is 3.24:1 and fails; `RoyalBlue` is 4.85:1. `DarkGray` as an outline
is 2.35:1 and fails; `Gray` is 3.95:1. `SystemColors.ControlDarkDark` is
3.60:1 on cream and fails, which is why no designer in these repos uses it any
more. Against white, `MidnightBlue` is 14.85:1 and `#414A6D` is 8.66:1.

Each app has its own palette, taken from the reference its author worked from.
An accent that works as a fill or a line is often too pale to be text on a light
page, so the billing orange and the clinic mint each have a darker twin for
words: `#A34F00` and `#0B7A58`. The clinic recognises placeholder text by its
colour, so `Globals.vb` and the designers must name the same one.

Whatever the palette, the same rules apply: no pure black, every text and
background pair at WCAG AA, 3:1 on field outlines, real icons rather than
emoji, and dark reserved for one surface such as the sidebar while content
cards stay light. The system colours these forms shipped with do not pass:
`SystemColors.ControlDarkDark` is 3.6:1 on a cream page.

PeopleSphere (employee management) runs on page `#FAF4E4`, ink `#1B031D`,
white cards with a thin ink outline, muted text `#6D586F`, dimmed sidebar text
`#A99BAB`, and four card pastels `#F6D868` `#F5B8DA` `#99AC65` `#B7CBEE`.

MWRS is the opposite arrangement and just as consistent: white surfaces,
`MidnightBlue` text, `RoyalBlue` for anything active or clickable, and
`#EDF3FE` as the tint behind the open sidebar item. Segoe UI at 10.2 for body
text, 12 for headings, 13.8 and up for figures. Keep to that set rather than
reaching for a new colour; `Red` is there for destructive actions only.
