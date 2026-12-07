#!/usr/bin/env bash
# Installs the test APK on a running emulator/device and plays one shift:
# briefing -> tap -> work -> the timer runs out -> end-of-day summary.
# Waits for the logcat lines that tools/LogicTests check L1 pins down.
# Usage: emulator-shift.sh <apk> <output dir>
set -euo pipefail
APK="$1"
OUT="${2:-emulator-proof}"
PKG=com.listonosz.symulator
mkdir -p "$OUT"

log() { echo "[shift] $*"; }
shot() { adb exec-out screencap -p > "$OUT/$1.png" || true; }
seen() { adb logcat -d 2>/dev/null | grep -F "$1" >/dev/null; }
wait_for() { # <text> <seconds>
  local i
  for ((i = 0; i < $2; i += 2)); do
    if seen "$1"; then log "seen: $1 (after ~${i}s)"; return 0; fi
    sleep 2
  done
  log "NOT seen within $2 s: $1"
  return 1
}
finish() {
  adb logcat -d > "$OUT/logcat-full.txt" 2>/dev/null || true
  grep -F "[Listonosz]" "$OUT/logcat-full.txt" > "$OUT/listonosz-log.txt" || true
  {
    echo "device: $(adb shell getprop ro.product.model | tr -d '\r') / Android $(adb shell getprop ro.build.version.release | tr -d '\r') (API $(adb shell getprop ro.build.version.sdk | tr -d '\r')), abi $(adb shell getprop ro.product.cpu.abi | tr -d '\r')"
    echo "apk sha256: $(sha256sum "$APK" | cut -d' ' -f1)"
  } > "$OUT/device.txt"
  cat "$OUT/device.txt" "$OUT/listonosz-log.txt" || true
}
trap finish EXIT

adb wait-for-device
adb install -r -g "$APK"
adb logcat -c
adb shell monkey -p "$PKG" -c android.intent.category.LAUNCHER 1 >/dev/null

wait_for "[Listonosz] Start dnia" 180
sleep 3
shot 1-briefing

# Tap inside the screen in either orientation until the briefing turns into work.
read -r W H < <(adb shell wm size | sed -n 's/.*: \([0-9]*\)x\([0-9]*\).*/\1 \2/p' | tail -1)
M=$(( (W < H ? W : H) / 2 ))
for attempt in 1 2 3 4 5; do
  adb shell input tap "$M" "$M"
  if wait_for "[Listonosz] Praca rozpoczeta" 10; then break; fi
  [ "$attempt" -lt 5 ] || exit 1
done
sleep 3
shot 2-working

# The scene's shift lasts 300 s of game time; wait for the end-of-day summary.
wait_for "[Listonosz] Koniec dnia." 420
sleep 3
shot 3-day-end

adb shell pidof "$PKG" >/dev/null || { log "app is not running after the shift"; exit 1; }
if adb logcat -d | grep -E "FATAL EXCEPTION|Fatal signal|SIGSEGV" | grep -q .; then
  log "crash found in logcat"; exit 1
fi
log "OK: one full shift played on the emulator"
