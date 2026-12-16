"""Reads Unity sprite sheets (.png + .meta), animation clips (.anim) and AnimatorControllers."""
import os
import re
import struct

from .common import ROOT, num, read

# SpriteAlignment enum: Center, TopLeft, Top, TopRight, Left, Right, BottomLeft, Bottom, BottomRight, Custom.
ALIGNMENT_PIVOTS = {
    0: (0.5, 0.5), 1: (0.0, 1.0), 2: (0.5, 1.0), 3: (1.0, 1.0), 4: (0.0, 0.5),
    5: (1.0, 0.5), 6: (0.0, 0.0), 7: (0.5, 0.0), 8: (1.0, 0.0),
}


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
