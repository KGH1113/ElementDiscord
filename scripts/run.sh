#!/usr/bin/env bash
set -euo pipefail

root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
case "${1:-help}" in
  build|check|ui-check|package|update-check|install|release) ;;
  help|--help|-h)
    echo 'Usage: ./scripts/run.sh build|check|ui-check|package|update-check [scenario]|install|release [--yes]'
    exit 0
    ;;
  *) echo "Unknown task: $1" >&2; exit 2 ;;
esac

cd "$root"
if [[ -f "$root/.env" ]]; then
  set -a
  # shellcheck disable=SC1091
  source "$root/.env"
  set +a
fi

export ADOFAI_DIR="${ADOFAI_DIR:-$HOME/Library/Application Support/Steam/steamapps/common/A Dance of Fire and Ice}"
export ADOFAI_MODS_DIR="${ADOFAI_MODS_DIR:-$ADOFAI_DIR/Mods}"
export ADOFAI_MANAGED="${ADOFAI_MANAGED:-$ADOFAI_DIR/ADanceOfFireAndIce.app/Contents/Resources/Data/Managed}"
export UNITY_MOD_MANAGER_DLL="${UNITY_MOD_MANAGER_DLL:-$ADOFAI_MANAGED/UnityModManager/UnityModManager.dll}"
if [[ -z "${DOTNET_EXE:-}" ]]; then
  DOTNET_EXE="$(command -v dotnet || printf '%s/dotnet' "${DOTNET_ROOT:-$HOME/.dotnet}")"
fi
export DOTNET_EXE

# Element's repository: the launcher and the updater are its sources, and ui-check runs in its Unity project.
export ELEMENT_SOURCE_ROOT="${ELEMENT_SOURCE_ROOT:-$root/../impl-resourcepack}"
if [[ "${ELEMENT_DISCORD_TEST_LOCAL_KIT:-0}" == 1 ]]; then
  export ELEMENT_KIT_DLL="${ELEMENT_KIT_DLL:-$ELEMENT_SOURCE_ROOT/build/Element/ElementKit.dll}"
fi
if [[ -f "$ELEMENT_SOURCE_ROOT/vendor/elementui/analyzers/ElementUI.Analyzers.dll" ]]; then
  export ELEMENT_UI_ANALYZER="${ELEMENT_UI_ANALYZER:-$ELEMENT_SOURCE_ROOT/vendor/elementui/analyzers/ElementUI.Analyzers.dll}"
fi

if [[ "$1" == release ]]; then
  exec "$root/scripts/release.sh" ElementDiscord "${@:2}"
fi

test_bin="$root/ElementDiscord.Tests/bin/Release/net8.0"
stage="$root/build/ElementDiscord"
destination="$ADOFAI_MODS_DIR/ElementDiscord"

refuse_while_playing() {
  if pgrep -x ADanceOfFireAndIce >/dev/null; then
    echo "The game is running. Close it before installing." >&2
    exit 1
  fi
}
if [[ "$1" == install ]]; then refuse_while_playing; fi

"$DOTNET_EXE" build "$root/ElementDiscord.Tests/ElementDiscord.Tests.csproj" --configuration Release --nologo \
  -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false
if [[ "$1" == build ]]; then exit 0; fi

# The suites run side by side, and one that hangs is stopped and reported rather than waited for.
tests="$test_bin/ElementDiscord.Tests.dll"
jobs_running=()
while read -r suite; do
  # Discord stops answering an app that connects again and again, so ui-check asks it once, from Unity.
  if [[ "$1" == ui-check && "$suite" == installed ]]; then continue; fi
  perl -e 'alarm shift; exec @ARGV' "${ELEMENT_DISCORD_TEST_SECONDS:-45}" "$DOTNET_EXE" "$tests" "$suite" &
  jobs_running+=("$!:$suite")
done < <("$DOTNET_EXE" "$tests")
failed=0
for job in "${jobs_running[@]}"; do
  wait "${job%%:*}" || { echo "FAIL  ${job#*:} failed or ran out of time" >&2; failed=1; }
done
if [[ $failed != 0 ]]; then exit 1; fi
if [[ "$1" == check ]]; then exit 0; fi
if [[ "$1" == ui-check ]]; then
  exec "$root/scripts/ui-check.sh" "$test_bin/ElementKit.dll"
fi

node "$root/scripts/package.mjs" ElementDiscord
if [[ "$1" == update-check ]]; then
  exec "$root/scripts/update-check/run.sh" ElementDiscord "${@:2}"
fi

if [[ "$1" == install ]]; then
  refuse_while_playing
  mkdir -p "$destination"
  # The player's switch stays. Other versions go: a local install starts over and, marked as one, never updates itself.
  rsync -a --delete --exclude /UpdateSettings.json "$stage/" "$destination/"
  diff -r -x UpdateSettings.json "$stage" "$destination"
  version="$(node -p 'require(process.argv[1]).Version' "$stage/Info.json")"
  touch "$destination/Runtime/versions/$version/.development"
  echo "Installed and verified $version in $destination"
fi
