#!/usr/bin/env bash
set -euo pipefail
root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
host="${ELEMENT_SOURCE_ROOT:?Use ./scripts/run.sh ui-check}"
project="$host/Element.Unity"
if [[ ! -f "$host/scripts/ui-preview/prepare.mjs" || ! -d "$project/Assets" ]]; then
  echo "Unity preview needs Element's test project. Set ELEMENT_SOURCE_ROOT to the Element checkout." >&2
  exit 1
fi
UNITY_EXE="${UNITY_EXE:-/Applications/Unity/Hub/Editor/6000.3.10f1/Unity.app/Contents/MacOS/Unity}"

# A separate Unity project, so font atlas writes and imports never touch Element.Unity.
fixture="$root/build/ElementDiscord.Unity"
out="$root/build/ElementDiscord-preview"
mkdir -p "$fixture" "$out"
for folder in Assets Packages ProjectSettings; do
  mkdir -p "$fixture/$folder"
  cp -R "$project/$folder/." "$fixture/$folder/"
done
target="$fixture/Assets/GeneratedSettingsPreview"
mkdir -p "$target/Editor"
node "$host/scripts/ui-preview/prepare.mjs" "$host" "$target"
node "$root/scripts/preview.mjs" "$root" "$target"
install -m 644 "$ADOFAI_MANAGED/Newtonsoft.Json.dll" "$target/Plugins/"
export ELEMENT_DISCORD_PICTURES="$root/ElementDiscord/Editing/Guide/Pictures"
export ELEMENT_DISCORD_TEST_GIF="$root/ElementDiscord.Tests/Pictures/test.gif"
export ELEMENT_DISCORD_PREVIEW="$out" UI_PREVIEW_SCALE=2 UNITY_MOD_MANAGER_DLL
if ! "$UNITY_EXE" -batchmode -quit -projectPath "$fixture" \
  -executeMethod Element.Editor.SettingsPreview.RenderChat -logFile "$out/editor.log" ||
  ! grep -q '^ELEMENT_DISCORD_PREVIEW_OK' "$out/editor.log"; then
  grep -E 'error CS|Exception|Failed|error:|Assertion' "$out/editor.log" | tail -30 >&2 || true
  tail -30 "$out/editor.log" >&2
  exit 1
fi
grep '^ELEMENT_DISCORD_' "$out/editor.log"
echo "Screenshots in $out"
