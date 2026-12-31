# Shell visual design

## Second design (version 0.4)

The first look (below) was rough where it mattered: outlined buttons on the bar, a narrow Start
menu with no search, a network text nobody could click. Version 0.4 keeps the palette and redraws
the rest. What changed, and where it lives in `src/Ui.cs`:

| Decision | Implementation |
| --- | --- |
| Opaque surfaces, fewer frames, corners of 6 to 8 px; no shadows, blur or animation (WinPE has no composition) | `Theme`: `Ink`, `Deep`, `Surface`, `Hot`, `Selected`, `Line`; `Radius` 6, `WindowRadius` 8. `ShellButton` has no outline: a fill on hover, an inner 2 px line for keyboard focus only. |
| Type: 14 px tools, 13 px categories and bar, 22 px page title | `Ui`, `Mid`, `Small`, `Heading`, `Title`, `Clock`, with the Tahoma fallback. |
| Start: header with a search field, a rail of categories, the page of one category or of the results, a footer | `StartForm`: `MenuHeader` 72, `CategoryWidth` 220, `MenuFooter` 62; the search is a native borderless `TextBox` in a painted field; `Fill()` builds the page. |
| "Save the data" first: one item of a category can be featured, taller and amber, without a duplicate entry | `Item.Featured`/`Hint`; `MenuList` rows have their own height (`FeaturedRow`). Start opens on that category. |
| A window on the bar says its state in words; active = fill and a long mint line, open = a short line, minimised = dimmed | `TaskButton`. The whole title and what a click does: an owner-drawn `ToolTip`. `+N` opens a `PopupList`. |
| The network can be clicked: kind of connection, address to copy, "an address is not the Internet", the way out | `NetInfo`, `NetForm`; the item marked `networkHelp` is the way out. |
| Show desktop in the corner; a second click puts back only what the first one minimised | `TaskbarForm.ToggleDesktop`, `peeked`. |
| Desktop: shortcuts in rows from the top left on opaque plates and labels, a card with name and version; the wallpaper is left alone | `DesktopForm.LayoutCells`, `Card`. |

Not done from the proposal: `Win+T` to walk the bar from the keyboard.

## First design (versions 0.1 to 0.3)

The shell uses the original icon palette: ink `#182c40`, mint `#83e4c4`, amber
`#ffd58a`, coral `#ffb5a7` and pale `#f4f8fc`. Quiet dark surfaces, generous rows
and restrained accents keep recovery tools easy to find. All implementation is
in `src/Ui.cs`; `Core.cs`, `Program.Main` and the keyboard hook are unchanged.

| Decision | Theme settings / implementation |
| --- | --- |
| Shared surfaces and feedback | `Ink`, `Mint`, `Amber`, `Coral`, `Pale`; `Surface`, `Hot`, `Pressed`, `Selected`, `Line`, `Text`, `Dim`. `ShellButton` paints rounded hover, pressed, selected and keyboard-focus states. |
| Consistent geometry and type | `Radius`, `WindowRadius`, `IndicatorRadius`, `Gap`; `Ui`, `UiBold`, `Small`, `Heading`, `Big`, all using `Face` and its WinPE Tahoma fallback. |
| Atmospheric desktop | `DesktopTint`, `GlowMint`, `GlowPale`, `GlowAmber`, `Pattern`, `PatternStep`, `Vignette`, `DesktopTitle`. `DesktopForm` caches the layered background once per size; configured colours and wallpaper still work. |
| Readable desktop icons | `DesktopCellWidth`, `DesktopCellHeight`, `DesktopIconSize`, `DesktopMargin`; `LabelShadow`, `LabelSoftShadow`, `DesktopHot`, `DesktopSelected`, `DesktopBorder`. |
| Calm taskbar | `Bar`, `BarTop`, `BarHeight`, `StartWidth`, `TaskMaxWidth`, `StatusWidth`, `ClockWidth`. Painted gradient/highlight, mint active underline, ellipsised titles, network tooltip and two-line clock. |
| Rounded Start menu | `MenuBack`, `MenuSide`, `MenuWidth`, `MenuHeight`, `MenuHeader`, `MenuFooter`, `CategoryWidth`, `RowHeight`, `IconSize`. `MenuList` paints 48 px rows and 24 px icons; `ScrollWidth`, `ScrollMinThumb`, `ScrollThumb` style its draggable scrollbar. |
| Matching Run box | `RunWidth`, `RunHeight`, `Input`, shared surfaces and mint focus border. Rounded Region, draggable header, painted buttons; a native borderless TextBox retains ordinary editing and clipboard behaviour. |

Start retains category hover selection, adds arrow/Page/Home/End navigation,
Enter/Space activation and tabbable actions, including **Close shell**. Both
lists scroll; the menu fits a 640×480 screen. Escape and deactivation still hide
Start. Power confirmations, singleton Run and taskbar activation rules remain.

All painted controls are double-buffered. Translucency is simulated with opaque
colours and parent-background painting, with no DWM, window opacity, animation
or effect timers. Views own and dispose icon copies; painting never extracts
executable icons. Cached desktop/wallpaper images, temporary GDI objects, removed
task buttons and taskbar icon bitmaps are disposed. Shell-owned PNGs are borrowed.

Validation here was static: full-file review, delimiter and prohibited-syntax
checks, unchanged Program comparison, whitespace checks, and menu/scrollbar
layout arithmetic. Compilation and visual/runtime verification still require
`build.cmd` on Windows and a WinPE smoke test, including both languages, long
lists/titles, missing icons, task activation and Run's Enter/Escape handling.
