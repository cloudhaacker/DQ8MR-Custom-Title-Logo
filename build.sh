#!/usr/bin/env bash
# Usage: ./build.sh MANAGED_DIR MELONLOADER_DIR [OUT_DIR]
set -euo pipefail
m=${1:?Managed}; ml=${2:?MelonLoader}; out=${3:-out}; here=$(cd "$(dirname "$0")" && pwd)
v=$(grep -o 'Version = "[^"]*"' "$here/src/TitleLogoMod.cs" | cut -d'"' -f2)
mkdir -p "$out"
mcs -target:library -nostdlib -noconfig -nowarn:1701,1702 -out:"$out/CustomTitleLogo-ver$v.dll" \
  -r:"$m/mscorlib.dll" -r:"$m/System.dll" -r:"$m/System.Core.dll" -r:"$m/UnityEngine.dll" -r:"$m/UnityEngine.CoreModule.dll" \
  -r:"$m/UnityEngine.ImageConversionModule.dll" -r:"$m/Assembly-CSharp.dll" -r:"$ml/MelonLoader.dll" -r:"$ml/0Harmony.dll" "$here"/src/*.cs
echo "built $out/CustomTitleLogo-ver$v.dll"
