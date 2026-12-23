#!/usr/bin/env bash
# `freeze on` holds one frame, `hide` leaves a part out of it and `spawn` puts one in.
#
#   1. Frozen, two captures 40 frames apart are the same file, the clock stands still between
#      them and an input moves nobody; off again, the clock goes on from the frozen moment.
#   2. `hide obj 0` changes the picture and `scenelist` no longer names the hero; `hide none`
#      gives the first picture back to the byte. A kind hidden whole keeps the rest hidden when
#      one of it is shown again. A number out of range and a word are refused.
#   3. `spawn` puts a sprite and a flow in the frozen frame, numbers past the data are refused
#      without ending the game, and hidden again they leave the first picture.
#   4. `freeze <seconds>` is still the main thread's hold, a moment of it here.
# Tier: medium
TESTNAME=scene_freeze
. "$(dirname "$0")/lib.sh"
precheck
need_save
export LC_ALL=C

tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"; _lib_cleanup' EXIT
mkdir -p "$tmp/user"
p="$(engine_path "$tmp")"

ctl --user-dir "$(engine_path "$tmp/user")" --load "$(engine_path "$LBA2_TEST_SAVE")" --fixed-dt 16 \
    --exec-at 60 "freeze on" \
    --exec-at 63 "status; screenshot $p/a.png; input up 30" \
    --exec-at 103 "status; screenshot $p/b.png; scenelist" \
    --exec-at 106 "input off; hide obj 0; hide" \
    --exec-at 109 "screenshot $p/hid.png; scenelist" \
    --exec-at 112 "hide none; hide extra all; hide extra 48 0; hide extra 49 0; hide obj 5000; hide obj five; hide" \
    --exec-at 115 "hide none; screenshot $p/c.png" \
    --exec-at 118 "spawn extra 4 on 0 up 1200; spawn flow 3 on 0 up 1200; spawn extra 99999 on 0; spawn flow 9999 on 0" \
    --exec-at 121 "screenshot $p/spawned.png; scenelist" \
    --exec-at 124 "hide extra all; hide flow all" \
    --exec-at 127 "screenshot $p/d.png" \
    --exec-at 130 "status; freeze off" \
    --exec-at 132 "status; freeze 1" \
    --tick 140 --exit >"$tmp/out" 2>"$tmp/err" </dev/null || fail "the run failed: $(tail -2 "$tmp/err")"

for f in a b hid c spawned d; do [ -s "$tmp/$f.png" ] || fail "no $f.png"; done
# --- 1 -----------------------------------------------------------------------------------------
cmp -s "$tmp/a.png" "$tmp/b.png" || fail "two captures of the frozen frame differ"
clocks=($(sed -n 's/.*TimerRefHR: \([0-9]*\).*/\1/p' "$tmp/out"))
[ "${#clocks[@]}" = 4 ] || fail "expected 4 clocks, got ${clocks[*]}"
[ "${clocks[0]}" = "${clocks[1]}" ] && [ "${clocks[0]}" = "${clocks[2]}" ] || fail "the clock moved while frozen: ${clocks[*]}"
[ "$((clocks[3] - clocks[0]))" -gt 0 ] && [ "$((clocks[3] - clocks[0]))" -le 48 ] \
    || fail "the clock did not carry on from the frozen moment: ${clocks[*]}"
# --- 2 -----------------------------------------------------------------------------------------
cmp -s "$tmp/a.png" "$tmp/hid.png" && fail "hide obj 0 changed nothing"
grep -q 'hidden: obj:0' "$tmp/out" || fail "hide did not list the hidden object"
[ "$(grep -c '  obj 0 body=' "$tmp/out")" = 2 ] || fail "scenelist did not leave the hidden hero out"
grep -q 'hidden: extra:0 .*extra:9 .* \.\.\.' "$tmp/out" || fail "showing one extra showed the kind"
grep -q 'hide obj: no obj 5000' "$tmp/out" || fail "a number out of range was taken"
grep -q "hide obj: 'five' is not a number or all" "$tmp/out" || fail "a word was taken for a number"
cmp -s "$tmp/a.png" "$tmp/c.png" || fail "hide none did not give the picture back"
# --- 3 -----------------------------------------------------------------------------------------
cmp -s "$tmp/a.png" "$tmp/spawned.png" && fail "spawn changed nothing"
grep -q '  extra [0-9]* sprite=4 ' "$tmp/out" || fail "the sprite is not in the scene"
grep -q '  flow [0-9]* dots=[1-9][0-9]* owner=0 ' "$tmp/out" || fail "the flow is not in the scene"
grep -q 'spawn: no extra 99999' "$tmp/out" || fail "a sprite past the data was taken"
grep -q 'spawn: no flow 9999' "$tmp/out" || fail "a flow past the data was taken"
cmp -s "$tmp/a.png" "$tmp/d.png" || fail "the spawned parts, hidden, left something in the picture"
# --- 4 -----------------------------------------------------------------------------------------
grep -q 'freeze: the main thread held for 1 s' "$tmp/user/adeline.log" || fail "freeze <seconds> did not hold the thread"

pass
