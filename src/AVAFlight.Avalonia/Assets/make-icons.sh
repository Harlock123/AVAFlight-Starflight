#!/usr/bin/env bash
# Renders the app icon from its SVG sources into the files the platforms want (needs rsvg-convert and
# ImageMagick's magick; python3 writes the .icns). Run it after changing AppIcon.svg or AppIcon-small.svg,
# and commit what it writes:
#   AppIcon.ico   Windows: embedded in the .exe (ApplicationIcon) and the windows' title bar and taskbar icon
#   AppIcon.png   512 px, for Linux desktop entries and anything else that wants a picture
#   AppIcon.icns  macOS
# Sizes up to 24 px come from AppIcon-small.svg (fewer, heavier shapes so the planet and the ship stay clear); the rest
# from AppIcon.svg.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT

render() { # size source
  rsvg-convert -w "$1" -h "$1" "$here/$2" -o "$tmp/$1.png"
}
for s in 16 20 24; do render "$s" AppIcon-small.svg; done
for s in 32 40 48 64 128 256 512 1024; do render "$s" AppIcon.svg; done

magick "$tmp"/{16,20,24,32,40,48,64,128,256}.png "$here/AppIcon.ico"
cp "$tmp/512.png" "$here/AppIcon.png"

# An .icns is a header and PNG entries by type: 16 and 32 (and their @2x) for lists, up to 1024 for the Dock.
python3 - "$tmp" "$here/AppIcon.icns" <<'PY'
import struct, sys
src, out = sys.argv[1], sys.argv[2]
entries = [("icp4", 16), ("icp5", 32), ("ic11", 32), ("icp6", 64), ("ic12", 64), ("ic07", 128),
           ("ic08", 256), ("ic13", 256), ("ic09", 512), ("ic14", 512), ("ic10", 1024)]
body = b""
for kind, size in entries:
    data = open(f"{src}/{size}.png", "rb").read()
    body += kind.encode() + struct.pack(">I", len(data) + 8) + data
open(out, "wb").write(b"icns" + struct.pack(">I", len(body) + 8) + body)
PY
echo "Wrote AppIcon.ico, AppIcon.png and AppIcon.icns in $here"
