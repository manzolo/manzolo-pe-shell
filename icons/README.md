# Manzolo PE Shell icons

18 original vector drawings for this project, released under the [MIT licence](../LICENSE) (Copyright © 2026 Andrea Manzi). The SVG sources, generated PNGs and rendering script are covered. No third-party artwork, fonts, trademarks or Windows logo are used; the Start mark is a custom geometric **M**.

Each SVG has a `32 × 32` viewBox. Flat fills, rounded joins and mostly two-unit outlines use pale white `#f4f8fc`, ink `#182c40`, mint `#83e4c4`, amber `#ffd58a` and coral `#ffb5a7`. Transparent margins and pale outlines provide contrast on the shell's dark taskbar (`#161a22`) and blue desktop (`#286e96`). Marks are paths/shapes, not font glyphs.

- `start` — Mint tile with a geometric M; Start button.
- `files` — Amber open folder; file manager and browsing.
- `system` — Monitor with processor; system and hardware information.
- `disks` — Two drive bays; volumes and storage diagnostics.
- `network` — Three linked nodes; adapters and connectivity.
- `repair` — Open spanner; repair and recovery actions.
- `usb` — Memory stick with contacts; removable media, without a USB logo.
- `tools` — Amber toolbox; utility collection.
- `security` — Shield with check; security and integrity checks.
- `terminal` — Prompt and cursor; command console.
- `script` — Folded page with code marks; scripts and automation.
- `program` — Generic application window; fallback program icon.
- `run` — Play arrow with motion strokes; launch a command.
- `reboot` — Returning arrow and power stem; restart the machine.
- `shutdown` — Coral power ring; turn off the machine.
- `close` — Coral cross; close a window or the shell.
- `refresh` — Two circulating arrows; reload or rescan.
- `info` — Information medallion; help and details.

## Re-render

From the repository root:

```sh
./icons/render.sh
```

The script also works when called by absolute path from another directory. It renders every `svg/*.svg` to `png/<name>-16.png`, `-24.png`, `-32.png` and `-48.png`, overwriting those outputs. All 72 outputs are 8-bit RGBA PNGs with transparent backgrounds.

Dependencies already installed on the authoring Linux machine: **Python 3 + CairoSVG** and **ImageMagick 7 (`magick`)**. No downloads, Inkscape or `rsvg-convert` are needed. CairoSVG draws a transparent 192 px master; ImageMagick downsamples it with Lanczos. This deliberately avoids the installed ImageMagick MSVG reader, which omitted strokes during the initial render check. Missing dependencies produce an error; they are not installed automatically.

Validation: all 18 icons were visually inspected at 16/24/32/48 px on both taskbar and desktop backgrounds. PNG dimensions, alpha transparency and nonblank coloured content were also checked. Use the closest PNG size in WinForms; source integration is outside the scope of this icon deliverable.
