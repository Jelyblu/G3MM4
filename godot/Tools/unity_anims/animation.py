"""Writes transform clips as Animation .tres and controllers that play them as AnimationLibrary .tres."""
from .common import PIXELS_PER_UNIT_GODOT, fmt, godot_twin, res_path, unity_rel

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
