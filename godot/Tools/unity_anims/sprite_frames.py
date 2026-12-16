"""Writes SpriteFrames .tres for sprite clips and the controller states that play them."""
import os
import sys

from .common import ART, UNITY_GRAPHICS, fmt, res_path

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
