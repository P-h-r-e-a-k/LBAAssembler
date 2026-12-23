#!/usr/bin/env bash
# A script steps through a menu with waitfor and `wait <n> polls`, from inside it.
#
#   1. Options opens from play, the script waits for each page and row before it presses the next
#      key, and comes back to play. Two Downs in a row are two presses: a press of a key still
#      held starts one poll after it lifts. The tick budget never moves while the menu is up, so
#      every step here ran at a poll. A row that shows a value is found by its label.
#   2. `wait <n> polls` counts inside a menu, where a tick wait would stand still.
#   3. `onscreen` says what waitfor sees, in its own words.
#   4. A condition the engine does not know fails the run at once, with the reason; so does a
#      script whose waitfor is its last line and never holds (here: cut short by the budget).
#   5. A recording of the walk holds the keys it pressed and no `waitfor`, which steers a
#      script as `wait` does, and replays clean: the keys a menu took at its polls come back.
# Tier: medium
TESTNAME=script_waitfor
. "$(dirname "$0")/lib.sh"
precheck
need_save
export LC_ALL=C

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"; _lib_cleanup' EXIT

# run <name> <script text> <args...>: the script as --exec-file in a folder of its own.
run() {
    local d="$tmp/$1" text=$2
    shift 2
    rm -rf "$d"
    mkdir -p "$d"
    printf '%b' "$text" >"$tmp/$(basename "$d").cfg"
    ctl --user-dir "$(engine_path "$d")" --language English --resolution 640x480 --vsync on \
        --load "$(engine_path "$LBA2_TEST_SAVE")" --fixed-dt 16 \
        --exec-file "$(engine_path "$tmp/$(basename "$d").cfg")" "$@" \
        >"$tmp/$(basename "$d").out" 2>"$tmp/$(basename "$d").err" </dev/null
}
menu_lines() { grep '^\[INFO\] menu: \(open\|close\|cursor\)' "$tmp/$1/adeline.log" | sed 's/^\[INFO\] menu: //' | paste -sd, -; }

# --- 1, 2, 3. a walk through Options -----------------------------------------------------------
run walk 'wait 60\nkey 61 3\nwaitfor menu options\nonscreen
key down 2\nwaitfor cursor Display\nkey enter 2\nwaitfor menu display\nonscreen
key down 2\nwaitfor cursor Resolution\nkey down 2\nkey down 2\nwait 8 polls\nonscreen\nkey esc 2
waitfor menu options\nonscreen\nkey esc 2\nwaitfor play\nonscreen\nexit\n' --tick 400 --exit \
    || fail "the walk failed: $(tail -2 "$tmp/walk.err")"
said=$(sed -n 's/^\[control\] onscreen: //p' "$tmp/walk.out" | paste -sd'|' -)
[ "$said" = "menu options, cursor Return to the game|menu display, cursor Return to previous menu|menu display, cursor Bilinear OFF|menu options, cursor Display|play" ] \
    || fail "walk: onscreen said '$said'"

# --- 4. failures -------------------------------------------------------------------------------
run bogus 'wait 2\nwaitfor menuu\nhelp cube\n' --tick 40 --exit && fail "an unknown condition passed"
grep -q 'waitfor menuu: conditions are menu \[page\], cursor <row>, title, gamemenu, play, dialog' "$tmp/bogus.err" \
    || fail "an unknown condition did not say why: $(tail -2 "$tmp/bogus.err")"
! grep -q '^\[control\] cube - ' "$tmp/bogus.out" || fail "the line after a failed waitfor ran"

run unmet 'wait 2\nwaitfor menu options\n' --tick 40 --exit && fail "a waitfor never met passed"
grep -q 'never finished: still waiting for menu options when the run ended at tick 40' "$tmp/unmet.err" \
    || fail "a waitfor never met did not say so: $(tail -3 "$tmp/unmet.err")"

# --- 5. recorded and replayed ------------------------------------------------------------------
walk_text='wait 60\nkey 61 3\nwaitfor menu options\nkey down 2\nwaitfor cursor Display
key enter 2\nwaitfor menu display\nkey down 2\nwait 6 polls\nkey esc 2
waitfor menu options\nkey esc 2\nwaitfor play\n'
run rec "$walk_text" --record "$(engine_path "$tmp/walk.rec")" --tick 200 --exit \
    || fail "the recorded walk failed: $(tail -2 "$tmp/rec.err")"
grep -aq 'key enter 2' "$tmp/walk.rec" || fail "the recording holds none of the walk's keys"
! grep -aq 'waitfor' "$tmp/walk.rec" || fail "the recording holds a waitfor line"
mkdir -p "$tmp/replay"
ctl --user-dir "$(engine_path "$tmp/replay")" --language English --fixed-dt 16 \
    --replay "$(engine_path "$tmp/walk.rec")" --tick 300 --exit >"$tmp/replay.out" 2>&1 </dev/null \
    || fail "the replay failed: $(tail -2 "$tmp/replay.out")"
grep -q 'first hash mismatch -1, clock drift max 0 ms first at tick -1, stream drift first at poll -1' "$tmp/replay.out" \
    || fail "the walk did not replay clean: $(grep -m1 'replay ended' "$tmp/replay.out")"

pass
