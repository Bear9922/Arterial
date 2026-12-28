#!/bin/bash
# Runs the installed Arterial in the real game without a headset, with every other mod moved aside.
# usage: run.sh name [scene]    Pictures and log land in out/name. Mods and saves are put back at the end;
# if the PC dies halfway, the mods are in BladeAndSorcery_Data/ModsAside.
S="$(cd "$(dirname "$0")" && pwd -W)"; G="/c/Program Files (x86)/Steam/steamapps/common/Blade & Sorcery"; D="$G/BladeAndSorcery_Data"
M="$D/StreamingAssets/Mods"; A="$D/ModsAside"; V="$HOME/Documents/My Games/BladeAndSorcery/Saves"; W="$S/out/$1/saves-before"
if tasklist | grep -qi "^bladeandsorcery\|^vrserver"; then echo "game or SteamVR is running, not touching it"; exit 1; fi
[ -e "$A" ] && { echo "$A is still there from a broken run, put those mods back first"; exit 1; }
[ -e "$W" ] && { echo "out/$1 exists, use a new name"; exit 1; }
mkdir -p "$S/out/$1" && cp -rp "$V" "$W" || { echo "could not back up the saves"; exit 1; }
before="$(ls "$M")"
back() {
  rm -rf "$M/ArterialGameTest"
  for d in "$A"/*/; do mv "$d" "$M/" || echo "COULD NOT PUT BACK $d"; done
  rmdir "$A" && [ "$before" = "$(ls "$M")" ] && echo "mods are back"
  cp -rp "$W/." "$V/" && diff -rq "$W" "$V" && echo "saves are back"
}
trap back EXIT
mkdir "$A"; for d in "$M"/*/; do [ "$(basename "$d")" = Arterial ] || mv "$d" "$A/"; done
mkdir "$M/ArterialGameTest"; cp "$S/mod"/* "$M/ArterialGameTest/"; echo "loaded for this run: $(ls -d "$M"/*/ | xargs -d '\n' -n1 basename | tr '\n' ' ')"
export VR_OVERRIDE="C:\\none" SteamAppId=629730 SteamGameId=629730 ARTEST_OUT="$S/out/$1" ARTEST_SCENE="$2"
timeout 150 "$G/BladeAndSorcery.exe" -screen-fullscreen 0 -screen-width 800 -screen-height 600 -skipintro -skipmodswarning -skipsandboxspoilwarning -level Arena -levelmode Sandbox -logFile "$S/out/$1/log.txt" >/dev/null; echo "exit $?"
