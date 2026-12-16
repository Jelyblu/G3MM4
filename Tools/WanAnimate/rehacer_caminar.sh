#!/usr/bin/env bash
# Rebuilds G3MM4's installed walk (GemmaWalckCicle.png) from the inputs saved in inputs/walk/.
# Needs ComfyUI running on :8188 (see README.md, "Setup"). Takes ~5 min on an RTX 5070.
# ComfyUI is read from $COMFYUI_DIR (default ~/ComfyUI).
# Usage: rehacer_caminar.sh [work dir=$COMFYUI_DIR/output/g3mm4/rebuild]  [--install]  (copies the sheet into Assets)
set -euo pipefail
HERE=$(cd "$(dirname "$0")" && pwd); REPO=$(cd "$HERE/../.." && pwd)
COMFY=${COMFYUI_DIR:-$HOME/ComfyUI}; export COMFYUI_DIR=$COMFY
WORK=$COMFY/output/g3mm4/rebuild; [[ -n "${1:-}" && "$1" != --install ]] && WORK=$1
PY=${PY:-$COMFY/.venv/bin/python}
OUT=$COMFY/output/g3mm4
mkdir -p "$WORK"; cd "$WORK"
curl -sf localhost:8188/system_stats >/dev/null || { echo "ComfyUI is not running on :8188"; exit 1; }

# 1. Poses: saved DWPose keypoints -> fixed (no left/right swaps, far arm rebuilt) -> one clean 2-step cycle.
#    (To re-detect them: $PY "$HERE/dwpose.py" "$HERE/inputs/walk/drive" walk)
MIRROR_ARM=1 $PY "$HERE/fixposes.py" "$HERE/inputs/walk/dwpose_kps.json" walk_pose 77 1.0
$PY "$HERE/gaitcycle.py" walk_pose.smoothed.json cycle_pose 77 18 1.2
# 2. Faces cut from the source frame each re-timed pose came from.
$PY "$HERE/facecrops.py" "$HERE/inputs/walk/drive" walk_pose.smoothed.json cycle_face 77 cycle_pose.times.json
# 3. Wan 2.2 Animate. Seed 7 gave the installed sheet; arm_identity.py must report PASS (near arm alternates).
cp "$HERE/refs/g3mm4_walk_ref.png" "$COMFY/input/g3mm4_walk_ref.png"
PROMPT=$(cat "$HERE/inputs/walk/prompt.txt")
for SEED in 7 21 33; do
  $PY "$HERE/animate.py" walk_rebuild g3mm4_walk_ref.png "$WORK/cycle_pose" "$WORK/cycle_face" "$PROMPT" $SEED 77
  if $PY "$HERE/arm_identity.py" "$OUT/anim_walk_rebuild_s${SEED}_" cycle_pose.smoothed.json | tee /dev/stderr | grep -q PASS; then break; fi
done
# 4. Sheet: 2nd lap, seamless loop, matte, fitted to the old pixel sheet's size and footing.
$PY "$HERE/pack.py" "$OUT/anim_walk_rebuild_s${SEED}_" "$REPO/Tools/PaintedAnimation/pixel/GemmaWalckCicle.png" walk_sheet.png
$PY "$HERE/preview.py" walk_sheet.png walk_strip.png walk.gif 14
echo "sheet: $WORK/walk_sheet.png (seed $SEED)"
if [[ " $* " == *" --install "* ]]; then
  cp walk_sheet.png "$REPO/Assets/Gemma/Graphics/Characters/G3MM4/GemmaWalckCicle.png"
  echo "installed. Recompute the walk pivot (head over the idle's head) and _moveSpeed: see documentacion/Systems/cases.md"
fi
