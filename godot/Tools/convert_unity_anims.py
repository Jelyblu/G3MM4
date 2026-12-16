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
import struct
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
UNITY_GRAPHICS = os.path.join(ROOT, "Assets", "Gemma", "Graphics")
GODOT = os.path.join(ROOT, "godot")
ART = os.path.join(GODOT, "Art")
PIXELS_PER_UNIT_GODOT = 100.0

# SpriteAlignment enum: Center, TopLeft, Top, TopRight, Left, Right, BottomLeft, Bottom, BottomRight, Custom.
ALIGNMENT_PIVOTS = {
    0: (0.5, 0.5), 1: (0.0, 1.0), 2: (0.5, 1.0), 3: (1.0, 1.0), 4: (0.0, 0.5),
    5: (1.0, 0.5), 6: (0.0, 0.0), 7: (0.5, 0.0), 8: (1.0, 0.0),
}


# ── Unity asset reading ────────────────────────────────────────────────────

def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def guid_index():
    index = {}
    for base, _, files in os.walk(os.path.join(ROOT, "Assets")):
        for name in files:
            if not name.endswith(".meta"):
                continue
            meta = os.path.join(base, name)
            m = re.search(r"^guid: ([0-9a-f]{32})", read(meta), re.M)
            if m:
                index[m.group(1)] = meta[:-5]
    return index


def png_size(path):
    with open(path, "rb") as f:
        header = f.read(24)
    if header[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"{path} is not a PNG")
    return struct.unpack(">II", header[16:24])


def num(text, key, default=None):
    m = re.search(rf"^\s*{key}: (-?[0-9.eE+-]+)\s*$", text, re.M)
    return float(m.group(1)) if m else default


class Sheet:
    """A texture's sprites (rect in Godot's top-left pixel space and pivot), PPU and filter."""

    def __init__(self, png):
        meta = read(png + ".meta")
        self.png = png
        self.width, self.height = png_size(png)
        self.ppu = num(meta, "spritePixelsToUnits", 100.0)
        self.filter = int(num(meta, "filterMode", 1))
        self.sprites = {}
        sprites_block = meta.split("    sprites:", 1)
        if len(sprites_block) == 2:
            for entry in re.split(r"\n    - serializedVersion: 2\n", "\n" + sprites_block[1])[1:]:
                rect = {k: float(re.search(rf"^        {k}: (-?[0-9.]+)", entry, re.M).group(1))
                        for k in ("x", "y", "width", "height")}
                alignment = int(re.search(r"^      alignment: (\d+)", entry, re.M).group(1))
                pv = re.search(r"^      pivot: \{x: (-?[0-9.eE-]+), y: (-?[0-9.eE-]+)\}", entry, re.M)
                pivot = (float(pv.group(1)), float(pv.group(2))) if alignment == 9 else ALIGNMENT_PIVOTS[alignment]
                internal_id = re.search(r"^      internalID: (-?\d+)", entry, re.M).group(1)
                name = re.search(r"^      name: (.+)$", entry, re.M).group(1).strip()
                # Unity rects start at the bottom-left of the texture; Godot regions at the top-left.
                region = (rect["x"], self.height - rect["y"] - rect["height"], rect["width"], rect["height"])
                self.sprites[internal_id] = (name, region, pivot)

    def godot_filter(self):
        return 1 if self.filter == 0 else 2


class Clip:
    def __init__(self, path):
        text = read(path)
        self.path = path
        self.name = re.search(r"^  m_Name: (.+)$", text, re.M).group(1).strip()
        self.sample_rate = num(text, "m_SampleRate")
        self.stop_time = num(text, "m_StopTime")
        self.loop = num(text, "m_LoopTime", 0) == 1
        pptr = text.split("  m_PPtrCurves:", 1)[1].split("  m_SampleRate:", 1)[0]
        self.keys = [(float(t), fid, guid) for t, fid, guid in re.findall(
            r"- time: ([0-9.eE-]+)\n\s+value: \{fileID: (-?\d+), guid: ([0-9a-f]+), type: 3\}", pptr)]
        self.float_curves = self._editor_curves(text)

    @property
    def is_sprite_clip(self):
        return bool(self.keys)

    @staticmethod
    def _editor_curves(text):
        """m_EditorCurves keep one float curve per animated component (m_LocalPosition.x …)."""
        block = text.split("  m_EditorCurves:", 1)
        if len(block) < 2:
            return {}
        block = block[1].split("  m_EulerEditorCurves:", 1)[0]
        curves = {}
        for chunk in block.split("  - serializedVersion: 2\n    curve:")[1:]:
            attribute = re.search(r"^    attribute: (.+)$", chunk, re.M).group(1).strip()
            keys = re.findall(
                r"time: ([0-9.eE-]+)\n\s+value: ([0-9.eE-]+)\n\s+inSlope: ([0-9.eE-]+)\n\s+outSlope: ([0-9.eE-]+)",
                chunk)
            curves[attribute] = [tuple(float(v) for v in k) for k in keys]
        return curves


class State:
    def __init__(self, name, speed, cycle_offset, motion_guid):
        self.name, self.speed, self.cycle_offset, self.motion_guid = name, speed, cycle_offset, motion_guid


def read_controller(path):
    text = read(path)
    docs = re.split(r"^--- !u!(\d+) &(-?\d+)\n", text, flags=re.M)
    states, default_id, name = {}, None, None
    for i in range(1, len(docs), 3):
        class_id, file_id, body = docs[i], docs[i + 1], docs[i + 2]
        if class_id == "1102":
            motion = re.search(r"m_Motion: \{fileID: \d+, guid: ([0-9a-f]+)", body)
            states[file_id] = State(
                re.search(r"^  m_Name: (.+)$", body, re.M).group(1).strip(),
                num(body, "m_Speed", 1.0), num(body, "m_CycleOffset", 0.0),
                motion.group(1) if motion else None)
        elif class_id == "1107":
            default_id = re.search(r"m_DefaultState: \{fileID: (-?\d+)\}", body).group(1)
        elif class_id == "91":
            name = re.search(r"^  m_Name: (.+)$", body, re.M).group(1).strip()
    ordered = [states[k] for k in states]
    return name, ordered, states.get(default_id)


# ── Godot resource writing ─────────────────────────────────────────────────

def res_path(abs_path):
    return "res://" + os.path.relpath(abs_path, GODOT).replace(os.sep, "/")


def godot_twin(unity_path, ext):
    rel = os.path.relpath(unity_path, UNITY_GRAPHICS)
    return os.path.join(ART, os.path.splitext(rel)[0] + ext)


def unity_rel(path):
    return os.path.relpath(path, ROOT).replace(os.sep, "/")


def fmt(v):
    v = round(float(v), 6)
    return str(int(v)) + ".0" if v == int(v) else repr(v)


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print("wrote", os.path.relpath(path, ROOT))


def frame_durations(clip):
    """Unity holds each sprite key until the next one and the last until the clip's stop time."""
    times = [k[0] for k in clip.keys] + [clip.stop_time]
    durations = []
    for i in range(len(clip.keys)):
        # Unity stores key times as floats (0.071428575); round so 14 fps frames read 1.0, not 1.000001.
        d = round((times[i + 1] - times[i]) * clip.sample_rate, 4)
        if d <= 0:
            print(f"warning: {clip.name} frame {i} lasts 0 frames in Unity; kept as 0.001", file=sys.stderr)
            d = 0.001
        durations.append(d)
    return durations


def centred_margin(region, pivot):
    """Margin that pads the frame so its pivot lands on the texture centre."""
    _, _, w, h = region
    px, py = pivot[0] * w, (1.0 - pivot[1]) * h  # pivot in pixels from the frame's top-left
    half_w, half_h = max(px, w - px), max(py, h - py)
    left, top = half_w - px, half_h - py
    return (left, top, 2 * half_w - w, 2 * half_h - h)


def sprite_frames(animations, sheets, meta, source):
    """animations: [(name, clip, speed_multiplier)]."""
    ext, subs, anim_entries = [], [], []
    for name, clip, speed in animations:
        frames = []
        for (time, fid, guid), duration in zip(clip.keys, frame_durations(clip)):
            sheet = sheets[guid]
            if sheet.png not in ext:
                ext.append(sheet.png)
            sprite_name, region, pivot = sheet.sprites[fid]
            sub_id = f"AtlasTexture_{len(subs)}"
            subs.append(
                f'[sub_resource type="AtlasTexture" id="{sub_id}"]\n'
                f'atlas = ExtResource("{ext.index(sheet.png) + 1}")\n'
                f"region = Rect2({', '.join(fmt(v) for v in region)})\n"
                f"margin = Rect2({', '.join(fmt(v) for v in centred_margin(region, pivot))})\n"
                f"filter_clip = true\n")
            frames.append(f'{{\n"duration": {fmt(duration)},\n"texture": SubResource("{sub_id}")\n}}')
        anim_entries.append(
            f'{{\n"frames": [{", ".join(frames)}],\n"loop": {"true" if clip.loop else "false"},\n'
            f'"name": &"{name}",\n"speed": {fmt(round(clip.sample_rate * speed, 4))}\n}}')

    used = [sheets[k[2]] for _, clip, _ in animations for k in clip.keys]
    ppus = {s.ppu for s in used}
    filters = {s.godot_filter() for s in used}
    if len(ppus) != 1 or len(filters) != 1:
        raise SystemExit(f"{source}: sheets mix PPU {ppus} or filters {filters}; one node scale cannot fit them")

    header = f'[gd_resource type="SpriteFrames" load_steps={len(ext) + len(subs) + 1} format=3]\n\n'
    ext_lines = "".join(f'[ext_resource type="Texture2D" path="{res_path(godot_png(p))}" id="{i + 1}"]\n'
                        for i, p in enumerate(ext))
    offsets = ", ".join(f'"{k}": {fmt(v)}' for k, v in meta["cycle_offsets"].items())
    body = (f"[resource]\nanimations = [{', '.join(anim_entries)}]\n"
            f'metadata/unity_source = "{source}"\n'
            f"metadata/pixels_per_unit = {fmt(ppus.pop())}\n"
            f"metadata/texture_filter = {filters.pop()}\n"
            f'metadata/default_animation = &"{meta["default"]}"\n'
            f"metadata/cycle_offsets = {{{offsets}}}\n")
    return header + ext_lines + "\n" + "\n".join(subs) + "\n" + body


def godot_png(unity_png):
    twin = os.path.join(ART, os.path.relpath(unity_png, UNITY_GRAPHICS))
    if not os.path.exists(twin):
        raise SystemExit(f"missing copied art {twin}")
    return twin


def bezier_track(index, path, keys, scale):
    """Unity Hermite keys (time, value, inSlope, outSlope) as Godot bezier points with handles at a third."""
    times, points = [], []
    for i, (t, v, in_slope, out_slope) in enumerate(keys):
        prev_dt = t - keys[i - 1][0] if i > 0 else 0.0
        next_dt = keys[i + 1][0] - t if i + 1 < len(keys) else 0.0
        times.append(fmt(t))
        points += [fmt(v * scale), fmt(-prev_dt / 3), fmt(-in_slope * scale * prev_dt / 3),
                   fmt(next_dt / 3), fmt(out_slope * scale * next_dt / 3)]
    return (f'tracks/{index}/type = "bezier"\ntracks/{index}/imported = false\ntracks/{index}/enabled = true\n'
            f'tracks/{index}/path = NodePath("{path}")\ntracks/{index}/interp = 1\n'
            f"tracks/{index}/loop_wrap = true\ntracks/{index}/keys = {{\n"
            f'"handle_modes": PackedInt32Array({", ".join("0" for _ in keys)}),\n'
            f'"points": PackedFloat32Array({", ".join(points)}),\n'
            f'"times": PackedFloat32Array({", ".join(times)})\n}}\n')


TRANSFORM_TRACKS = {"m_LocalPosition.x": (".:position:x", PIXELS_PER_UNIT_GODOT),
                    "m_LocalPosition.y": (".:position:y", -PIXELS_PER_UNIT_GODOT)}


def animation_resource(clip):
    tracks = []
    for attribute, keys in sorted(clip.float_curves.items()):
        if attribute == "m_LocalPosition.z":
            continue  # draw order in Godot is z_index/tree order, not depth
        if attribute not in TRANSFORM_TRACKS:
            raise SystemExit(f"{clip.name}: no Godot mapping for {attribute}")
        path, scale = TRANSFORM_TRACKS[attribute]
        tracks.append(bezier_track(len(tracks), path, keys, scale))
    return (f'[gd_resource type="Animation" format=3]\n\n[resource]\nresource_name = "{clip.name}"\n'
            f"length = {fmt(clip.stop_time)}\nloop_mode = {1 if clip.loop else 0}\n"
            + "".join(tracks) + f'metadata/unity_source = "{unity_rel(clip.path)}"\n')


def animation_library(controller_path, states, clips_by_guid, default):
    entries = [(s.name, clips_by_guid[s.motion_guid]) for s in states]
    ext = "".join(f'[ext_resource type="Animation" path="{res_path(godot_twin(c.path, ".tres"))}" id="{i + 1}"]\n'
                  for i, (_, c) in enumerate(entries))
    data = ", ".join(f'&"{name}": ExtResource("{i + 1}")' for i, (name, _) in enumerate(entries))
    return (f'[gd_resource type="AnimationLibrary" load_steps={len(entries) + 1} format=3]\n\n{ext}\n'
            f"[resource]\n_data = {{{data}}}\n"
            f'metadata/unity_source = "{unity_rel(controller_path)}"\n'
            f'metadata/default_animation = &"{default.name}"\n')


# ── Driver ─────────────────────────────────────────────────────────────────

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
