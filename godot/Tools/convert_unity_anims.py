#!/usr/bin/env python3
"""Converts Unity sprite animations into Godot resources.

    python3 godot/Tools/convert_unity_anims.py          (from the repo root)

Reads every .anim and .controller under Assets/Gemma/Graphics and writes, mirroring the Unity path
under godot/Art:

* a SpriteFrames .tres per AnimatorController whose states play sprite clips. One animation per
  state, named after the state; the state's speed is baked into the animation fps. Frame order and
  timing come from the clip's keyframe times, so uneven keys keep their durations.
* a SpriteFrames .tres per sprite clip no controller uses, with one animation named after the clip.
* an Animation .tres per transform clip, and an AnimationLibrary .tres per controller that plays
  them. Unity units become pixels (x100, Y flipped); tangents become bezier handles.

Each frame is an AtlasTexture over the sheet. Unity draws a sprite around its pivot, Godot draws an
AnimatedSprite2D around the texture centre, so every frame gets a margin that puts its pivot at the
centre: frames with different pivots (Idle vs Walk) then line up as in Unity, and flip_h mirrors
around the pivot like SpriteRenderer.flipX.

The SpriteFrames carry metadata the scenes need and SpriteFrames itself cannot express:
  pixels_per_unit    node scale is 100 / pixels_per_unit (see "World scale" in PORTING.md)
  texture_filter     CanvasItem.texture_filter to set on the node (1 nearest, 2 linear)
  default_animation  the controller's default state, for AnimatedSprite2D.autoplay
  cycle_offsets      per state, the normalized time Unity enters it at

Idempotent: re-running rewrites the same files byte for byte.
"""

import os
import re
import sys

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from unity_anims.animation import animation_library, animation_resource  # noqa: E402
from unity_anims.common import UNITY_GRAPHICS, godot_twin, read, unity_rel, write  # noqa: E402
from unity_anims.sprite_frames import sprite_frames  # noqa: E402
from unity_anims.unity_assets import Clip, Sheet, guid_index, read_controller  # noqa: E402


def main():
    guids = guid_index()
    anims, controllers = [], []
    for base, _, files in os.walk(UNITY_GRAPHICS):
        for name in sorted(files):
            if name.endswith(".anim"):
                anims.append(os.path.join(base, name))
            elif name.endswith(".controller"):
                controllers.append(os.path.join(base, name))

    clips = {}
    for path in sorted(anims):
        guid = re.search(r"^guid: ([0-9a-f]+)", read(path + ".meta"), re.M).group(1)
        clips[guid] = Clip(path)

    sheets = {}
    for clip in clips.values():
        for _, _, guid in clip.keys:
            if guid not in sheets:
                sheets[guid] = Sheet(guids[guid])

    used = set()
    for path in sorted(controllers):
        name, states, default = read_controller(path)
        used.update(s.motion_guid for s in states)
        state_clips = [clips[s.motion_guid] for s in states]
        if all(c.is_sprite_clip for c in state_clips):
            meta = {"default": default.name,
                    "cycle_offsets": {s.name: s.cycle_offset for s in states if s.cycle_offset}}
            write(godot_twin(path, ".tres"), sprite_frames(
                [(s.name, clips[s.motion_guid], s.speed) for s in states], sheets, meta, unity_rel(path)))
        elif not any(c.is_sprite_clip for c in state_clips):
            for s in states:
                if s.speed != 1 or s.cycle_offset:
                    raise SystemExit(f"{path}: state {s.name} speed/offset not supported for transform clips")
            write(godot_twin(path, ".tres"), animation_library(path, states, clips, default))
        else:
            raise SystemExit(f"{path}: mixes sprite and transform clips")

    for guid, clip in sorted(clips.items(), key=lambda kv: kv[1].path):
        if not clip.is_sprite_clip:
            write(godot_twin(clip.path, ".tres"), animation_resource(clip))
        elif guid not in used:
            meta = {"default": clip.name, "cycle_offsets": {}}
            write(godot_twin(clip.path, ".tres"),
                  sprite_frames([(clip.name, clip, 1.0)], sheets, meta, unity_rel(clip.path)))


if __name__ == "__main__":
    main()
