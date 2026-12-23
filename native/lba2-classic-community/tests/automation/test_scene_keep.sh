#!/usr/bin/env bash
# A scene walked back into goes on as it was left with scene_keep, and starts afresh without it (#538).
#
# The original clears the scene left at every seam and reads the next from the scene file, so a
# couple of steps over an outdoor edge and back put its people back at their authored start.
# SOURCES/SCENEKEEP.CPP keeps the last N left and resumes one while nothing its scripts started from
# has changed.
#
#   1. Citadel Island's 42, over its south edge into 49 and back, object 4 walking about in it: off,
#      it is back at its start; on, it is where it was left, and game variable 165, which 49 sets and
#      42 clears as it starts (the sewer plate's scenery), is 42's again; on with the chapter changed
#      meanwhile, afresh.
#   2. The Desert's 56 and 57: the travelling merchant's round (game variable 80) went on in 57, so
#      the object that stands for him in 56 starts where it says, alone, and 56 resumes.
#   3. A door, 42 into 3 and out: only with scene_keep_indoors.
#   4. 42, 49, the house 9, 49, 42 with one scene kept: the doors take no slot, so 42 resumes.
TESTNAME=scene_keep
. "$(dirname "$0")/lib.sh"
precheck

START_X=20548 # object 4's authored start in 42
START_Z=5639

tmp="$(mktemp -d)"
fails=""

run() { # out-file, rules, args... : one run from a new game
    local out="$1" rules="$2" dir
    shift 2
    dir="$(mktemp -d)"
    LBA2_USER_DIR="$dir" ctl_headless --fixed-dt 20 \
        --exec "$rules; skipmodals 1; godmode 1; cubetrace 1" "$@" >"$out" 2>&1
    rm -rf "$dir"
}

trace() { # out-file -> cubetrace's lines on one
    grep '^\[INFO\] \[cube\]' "$1" | sed 's/^\[INFO\] //' | tr -d '\r' | tr '\n' ' '
}

trip() { # name, rules, console line while in 49 -> "<object 4 from where left> <from its start> <resumed>"
    local out="$tmp/$1.txt" away=()
    [ -z "$3" ] || away=(--exec-at 210 "$3")
    run "$out" "$2" --exec-at 5 "cube 42" --exec-at 90 "behaviour 1" \
        --exec-at 100 "teleport 9844 260 31300 0" --exec-at 130 "input up 60" \
        --exec-at 134 "dumpstate $(engine_path "$tmp/left.json")" \
        "${away[@]}" \
        --exec-at 220 "teleport 9844 400 1100 2048" --exec-at 240 "input up 60" \
        --exec-at 310 "dumpstate $(engine_path "$tmp/back.json")" --exec-at 311 "vargame 165" \
        --tick 315 --exit
    python3 -c "
import json, math, sys
a = json.load(open(sys.argv[1] + '/left.json', errors='replace')); b = json.load(open(sys.argv[1] + '/back.json', errors='replace'))
p = [o for o in a['actors'] if o['index'] == 4][0]; q = [o for o in b['actors'] if o['index'] == 4][0]
print(int(math.hypot(q['x'] - p['x'], q['z'] - p['z'])),
      int(math.hypot(q['x'] - int(sys.argv[2]), q['z'] - int(sys.argv[3]))), end=' ')
" "$(engine_path "$tmp")" "$START_X" "$START_Z" 2>/dev/null
    grep -q "scene 42 resumed as it was left" "$out" && echo 1 || echo 0
    rm -f "$tmp/left.json" "$tmp/back.json"
}

while IFS='|' read -r name rules away; do
    got="$(trip "$name" "$rules" "$away" | tr -d '\r')"
    read -r dist fromstart resumed <<<"$got"
    case "$(trace "$tmp/$name.txt")" in
    *": 42 -> 49 "*": 49 -> 42 "*) ;;
    *)
        fails="$fails
  $name: wanted Twinsen in 42, through 49 and back in 42, got: $(trace "$tmp/$name.txt")"
        continue
        ;;
    esac
    if [ "$name" = on ]; then
        [ "$resumed" = 1 ] && [ "$dist" -lt 2500 ] && [ "$fromstart" -gt 1000 ] || fails="$fails
  $name: wanted 42 resumed, object 4 near where it was left and away from its start, got '$got'"
        grep -q "game variable 165, which it sets as it starts, back to 0" "$tmp/$name.txt" || fails="$fails
  $name: wanted 42's own game variable 165 put back; $(trace "$tmp/$name.txt")"
    else
        [ "$resumed" = 0 ] || fails="$fails
  $name: wanted 42 started afresh, got '$got'"
    fi
done <<'ARMS'
off|scene_keep 0|
on|scene_keep 1|
chapter|scene_keep 1|vargame 253 2
ARMS

run "$tmp/desert.txt" "scene_keep 1" --exec-at 5 "cube 56" --exec-at 90 "behaviour 1" \
    --exec-at 100 "teleport 16350 4000 31500 0" --exec-at 190 "input up 90" \
    --exec-at 400 "teleport 16350 4000 1100 2048" --exec-at 490 "input up 90" \
    --tick 620 --exit
case "$(trace "$tmp/desert.txt")" in
*"scene 56: object 3 alone starts afresh"*"scene 56 resumed"*) ;;
*) fails="$fails
  desert: wanted 56 resumed and the merchant alone started afresh, got: $(trace "$tmp/desert.txt")" ;;
esac

for ind in 0 1; do
    run "$tmp/door$ind.txt" "scene_keep 1; scene_keep_indoors $ind" --exec-at 5 "cube 42" \
        --exec-at 60 "teleport 17852 250 7900 2048" --exec-at 70 "input up 80" \
        --exec-at 200 "teleport 7100 1024 15600" \
        --tick 260 --exit
    got="$(trace "$tmp/door$ind.txt")"
    case "$ind$got" in
    *": 42 -> 3 "*": 3 -> 42 "*) ;;
    *)
        fails="$fails
  door, scene_keep_indoors $ind: wanted 42 into 3 and back out, got: $got"
        continue
        ;;
    esac
    case "$ind$got" in
    0*resumed* | 1*) [[ "$ind$got" == 1*"scene 42 resumed"* ]] || fails="$fails
  door, scene_keep_indoors $ind: got: $got" ;;
    esac
done

run "$tmp/route.txt" "scene_keep 1; scene_keep_indoors 0" --exec-at 5 "cube 42" --exec-at 50 "behaviour 1" \
    --exec-at 60 "teleport 9844 260 31300 0" --exec-at 80 "input up 60" \
    --exec-at 180 "teleport 27900 400 2700 3072" --exec-at 190 "input up 60" \
    --exec-at 300 "teleport 6300 768 4600 1024" --exec-at 310 "input up 60" \
    --exec-at 420 "teleport 9844 400 1100 2048" --exec-at 440 "input up 60" \
    --tick 520 --exit
case "$(trace "$tmp/route.txt")" in
*": 42 -> 49 "*": 49 -> 9 "*": 9 -> 49 "*": 49 -> 42 "*"scene 42 resumed"*) ;;
*) fails="$fails
  42, 49, house 9, 49, 42 with one scene kept: wanted that route and 42 resumed, got: $(trace "$tmp/route.txt")" ;;
esac
rm -rf "$tmp"

[ -z "$fails" ] || fail "a scene walked back into:$fails"
pass "42 resumes across its edge with scene_keep, its own variable put back, and starts afresh without it or in another chapter; the merchant's round goes on; a door resumes only with scene_keep_indoors and takes no outdoor scene's place"
