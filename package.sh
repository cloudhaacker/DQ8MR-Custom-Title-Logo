#!/usr/bin/env bash
# Builds the release zip from a build folder: extracts straight into the game folder.
# Usage: ./package.sh OUT_DIR
set -euo pipefail
out=${1:?build folder}; here=$(cd "$(dirname "$0")" && pwd)
v=$(grep -o 'Version = "[^"]*"' "$here/src/TitleLogoMod.cs" | cut -d'"' -f2)
stage="$out/release"; rm -rf "$stage"; mkdir -p "$stage/Mods/TitleLogo"
cp "$out/CustomTitleLogo-ver$v.dll" "$stage/Mods/"
cp "$here/assets/logo.png" "$stage/Mods/TitleLogo/logo.png"
cat > "$stage/Mods/TitleLogo/readme.txt" <<TXT
Custom Title Logo $v - Dragon Quest VIII: Masterpiece Reborn (PC), MelonLoader 0.5.7
Shows logo.png (this folder) in place of the title screen logo. Replace it with any PNG to use your own.
Optional logo.txt here: scale = 1.0, x = 0, y = 0 (size and nudge in pixels).
Logo: made by mike9k1 for the Masterpiece Reborn team, included with their permission.
Mod: John (cloudhaacker) had the idea, designs and tests; Claude, an AI by Anthropic, wrote the code.
https://github.com/cloudhaacker/DQ8MR-Custom-Title-Logo
TXT
rm -f "$out/CustomTitleLogo-$v.zip"; (cd "$stage" && zip -qr "../CustomTitleLogo-$v.zip" Mods)
echo "packaged $out/CustomTitleLogo-$v.zip"
