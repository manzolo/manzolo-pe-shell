#!/bin/sh
# SPDX-License-Identifier: MIT
# Original Manzolo PE Shell artwork; CairoSVG rasterization, ImageMagick resizing.
set -eu

icon_dir=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
command -v magick >/dev/null 2>&1 || {
    echo 'ImageMagick 7 (magick) is required.' >&2
    exit 1
}
python3 -c 'import cairosvg' 2>/dev/null || {
    echo 'Python 3 with CairoSVG is required (available on the authoring machine).' >&2
    exit 1
}
mkdir -p "$icon_dir/png"
render_tmp=$(mktemp -d "${TMPDIR:-/tmp}/manzolo-icons.XXXXXX")
trap 'rm -rf -- "$render_tmp"' EXIT
trap 'exit 1' HUP INT TERM

count=0
for svg in "$icon_dir"/svg/*.svg; do
    [ -f "$svg" ] || continue
    name=$(basename -- "$svg" .svg)
    # This machine's ImageMagick MSVG reader drops SVG strokes. CairoSVG is
    # installed and preserves them. Transparent 192 px master; no upscaling.
    python3 - "$svg" "$render_tmp/master.png" <<'PY'
import sys
import cairosvg
cairosvg.svg2png(url=sys.argv[1], write_to=sys.argv[2],
                output_width=192, output_height=192)
PY
    for size in 16 24 32 48; do
        magick "$render_tmp/master.png" -filter Lanczos -resize "${size}x${size}" \
            -strip -depth 8 "PNG32:$render_tmp/$name-$size.png"
        mv -- "$render_tmp/$name-$size.png" "$icon_dir/png/$name-$size.png"
    done
    count=$((count + 1))
done
[ "$count" -gt 0 ] || { echo 'No SVG icons found.' >&2; exit 1; }
echo "Rendered $count icons at 16, 24, 32 and 48 px."
