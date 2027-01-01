# Manzolo PE Shell

A small Windows-like shell for **Windows PE**: a desktop with icons, a taskbar with the open windows
and a clock, a Start menu by category. WinPE has no Explorer: out of the box it gives you one
command prompt. This is one 70 KB program that makes it usable with a mouse.

![The shell running in WinPE](docs/shell.png)

It was born for [Manzolo PE](https://github.com/manzolo/manzolo-pe) (a WinPE you build yourself
with Microsoft's free ADK), but it does not depend on it: it runs in any WinPE that has the
`WinPE-NetFX` component, and on a normal Windows too (handy to try it).

- **Desktop**: gradient or wallpaper; the items you mark `"desktop": true` in rows from the top
  left, each on its plate with the name on an opaque label; a card with the title and the version.
  An icon can be dragged where you want it (for the session: in WinPE nothing outlives a reboot).
  The right button on an icon opens it or puts it back in its place; on the desktop it tidies the
  icons, opens Run, and changes the **screen resolution**: the sizes Windows offers there (with the
  basic display driver of WinPE they are what the firmware gives, sometimes one only), and after a
  change a question that goes back by itself in 12 seconds if nobody answers, in case the screen
  shows nothing at the new size. The desktop and the bar follow a change made by another program too.
- **Taskbar**: Start, one button per open window with its title and its state in words (active,
  open, minimised; click: bring to front, click again: minimise), the whole title in a box on
  hover, `+N` for the windows that do not fit; the network (a click opens a panel: kind of
  connection, the address with a Copy button, the way out when there is none); the clock; a strip
  in the corner that shows the desktop and puts back what it minimised. Maximised windows stop
  above the bar.
- **Start menu**: a **search over every tool** (open Start and type; `Enter` starts the first
  result), your items by category, one `featured` item on top of its category, plus whatever it
  finds in a folder you choose on *every* drive (drop a portable tool on the USB stick and it shows
  up, no rebuild), Run, Reboot, Shut down.
- **Keyboard**: `Win` opens Start, `Win+R` the Run box, `Win+<letter>` the item that asked for it;
  in Start `Ctrl+F` goes to the search, arrows and `Tab` move, `Esc` empties the search, then closes.
- **Configuration**: one `shell.json` next to the exe. English and Italian built in.

## Use it in your WinPE

1. Get `ManzoloShell.zip` from the [releases](https://github.com/manzolo/manzolo-pe-shell/releases)
   (or build it, below) and put its content in the image, for example in `X:\PE\Shell`.
2. Write a `shell.json` next to the exe: start from [`shell.example.json`](shell.example.json).
   Without it the shell still starts, with the tools every WinPE has.
3. Start it from `Windows\System32\startnet.cmd`:

   ```bat
   wpeinit
   start "" /wait X:\PE\Shell\ManzoloShell.exe
   ```

   When the shell is closed ("Close shell" in the Start menu) the prompt comes back; exit code 0
   means closed on purpose. Errors are written to `shell.log` next to the exe.

Your image needs `WinPE-WMI` and `WinPE-NetFX` (the .NET Framework subset of WinPE):

```bat
Dism /Image:mount /Add-Package /PackagePath:"%WinPERoot%\amd64\WinPE_OCs\WinPE-WMI.cab"
Dism /Image:mount /Add-Package /PackagePath:"%WinPERoot%\amd64\WinPE_OCs\WinPE-NetFX.cab"
```

### `shell.json`

| Key | Meaning |
|---|---|
| `title` | Name shown on the desktop and in the Start menu |
| `version`, `subtitle` | The second line of the desktop card and of the Start header (`subtitle_it` for Italian) |
| `language` | `en` or `it`: picks `name_it` / `category_it` where an item has them |
| `items` | The programs: `name`, `category`, `path`, and optionally `args`, `desktop`, `winKey`, `icon`; `featured` (first and taller in its category, with `hint` as second line; Start opens on that category), `networkHelp` (the item the network panel offers) |
| `scan` | Folders looked for on every drive each time Start opens |
| `scanCategory` | The category for what `scan` finds |
| `categoryIcons` | Category name → icon name (a file of `icons\`, without size and extension) |
| `hideParentConsole` | Hide the console that started the shell (the `startnet.cmd` window) |
| `color1`, `color2`, `wallpaper` | The desktop |
| `reboot`, `shutdown` | Command lines; default `wpeutil.exe reboot` / `shutdown` |

A `path` can be a full path, a bare name (`cmd.exe`: looked for in System32 and `PATH`),
`%SHELL%\…` (the shell's own folder) or `?:\…` (looked for on every drive, for tools that live on
the stick or on the ISO, whose letter you cannot know). **An item that is not found is not shown**:
one configuration serves a rich stick and a bare one. Line comments (`//`) are allowed.

## Build it

On any 64-bit Windows, no SDK and no Visual Studio: the C# compiler of .NET Framework 4 is part of
Windows.

```bat
git clone https://github.com/manzolo/manzolo-pe-shell
cd manzolo-pe-shell
build.cmd
```

Expected: `built …\out\ManzoloShell.exe` in a couple of seconds, with the `icons` folder next to it.
`out\ManzoloShell.exe --check` reads the configuration, looks for the items and writes the count to
`out\shell.log` without opening any window (exit 0 if it found at least one): the action uses it.

That compiler is C# 5: **no** string interpolation, `?.`, `nameof`, expression-bodied members,
`out var`. The source stays inside that.

### Try it

- **On Windows**: run `out\ManzoloShell.exe`. It sits over your desktop; "Close shell" in the Start
  menu puts everything back (work area included).
- **In WinPE, quickly, without rebuilding an image**: put `out\` in the scan folder of a stick
  (for Manzolo PE: `ManzoloPE\Tools\ManzoloShell\`) and start it from the prompt or the old menu.
- **In QEMU**: `-cpu host` (WinPE 26100 reboots with the default CPU), and in UEFI from Ventoy
  `-vga virtio`. A test stick image must have a partition table: WinPE does not mount a
  "superfloppy" (FAT with no partitions).

### Publish a version

Tag it: the action builds, checks, and attaches `ManzoloShell.zip` to a release.

```bash
git tag v0.1 && git push origin v0.1
```

## How it is made

| File | What is inside |
|---|---|
| `src/Core.cs` | Win32 calls, a small JSON reader, configuration, finding the items, starting programs |
| `src/Ui.cs` | `Theme` (colours, radii, fonts), the painted controls, `DesktopForm`, `TaskbarForm`, `NetForm`, `StartForm`, `RunForm`, `Main` |
| `docs/DESIGN.md` | The look: the decisions and where each lives in `Theme` |
| `docs/REVIEW.md` | The first code review, with what is still to do |
| `icons/svg`, `icons/png` | The icon set (original, same licence) and `icons/render.sh` to redo the PNGs |
| `build.cmd` | The whole build |

Things worth knowing before changing it:

- **The JSON reader is hand written** because WinPE's .NET is a subset: `System.Web.Extensions`
  is not guaranteed there. Same reason for `DriveInfo` and `NetworkInterface` instead of WMI.
- **The taskbar never takes the focus** (`WS_EX_NOACTIVATE`): so a click on a window's button can
  still see which window was in front, and minimise it if it was that one.
- **The desktop pins itself to the bottom** of the window order (`WM_WINDOWPOSCHANGING`).
- **Work area and minimised windows**: with no Explorer, nobody tells Windows that the bar takes
  space (`SPI_SETWORKAREA`): the shell does, and restores it on exit. A minimised window stays on
  the screen as a stub with three buttons; the metric that should hide them (`ARW_HIDE`) is set but
  WinPE does not honour it, so the bar moves each stub off the screen (`SetWindowPlacement`, and
  `SetWindowPos` for a console, which ignores the first).
- **Tooltips of a window that never takes the focus** need `ShowAlways`.
- **No composition in WinPE**: no blur, no per-pixel transparency. Everything is painted with GDI+,
  rounded shapes clear their corners with the colour behind, the wallpaper is cached in one bitmap
  (scaled to fill, cut where it overflows, never stretched).
- **Fonts**: WinPE ships Segoe UI *without its regular face*; asking for it gives italic text.
  The shell uses Tahoma when `segoeui.ttf` is missing.
- **64-bit only**: WinPE amd64 has no 32-bit subsystem. The same goes for the tools you add.

## Licence and credits

[MIT](LICENSE), code and icon set (original drawings). Windows and Windows PE are Microsoft's and
stay under Microsoft's terms: this project is not affiliated with or endorsed by Microsoft and ships
no Microsoft files. Microsoft and Windows are trademarks of the Microsoft group of companies. Written with Claude (code) and Codex (review,
icons).
