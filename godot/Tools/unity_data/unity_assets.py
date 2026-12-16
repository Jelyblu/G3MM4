"""Reads Unity YAML assets and resolves their references through .meta GUIDs."""
import re
import struct
from dataclasses import dataclass
from pathlib import Path

import yaml

from .schema import FIELDS, UNITY_SCRIPT_CLASS


@dataclass(frozen=True)
class AssetRef:
    """Reference to another data asset, by its Unity path (Assets/...)."""
    unity_path: str


@dataclass(frozen=True)
class SpriteRef:
    """A texture, or a region of it (x, y, w, h in Godot's top-left space)."""
    texture_unity_path: str
    region: tuple = None


class UnityProject:
    def __init__(self, repo_root: Path):
        self.root = repo_root
        self.guid_to_path = {}
        for meta in (repo_root / "Assets").rglob("*.meta"):
            guid = _meta_guid(meta)
            if guid:
                self.guid_to_path[guid] = str(meta.relative_to(repo_root))[: -len(".meta")]
        self.script_class = {}
        for path in (repo_root / "Assets/G3MM4/Gameplay").glob("*/Data/*.cs"):
            if path.stem in UNITY_SCRIPT_CLASS:
                self.script_class[_meta_guid(Path(str(path) + ".meta"))] = UNITY_SCRIPT_CLASS[path.stem]
        self.warnings = []

    # ── assets ────────────────────────────────────────────────────────

    def load_asset(self, unity_path: str):
        """Returns (godot_class, {unity_field: python value with refs resolved})."""
        text = (self.root / unity_path).read_text(encoding="utf-8")
        text = re.sub(r"^%TAG.*$", "", text, flags=re.M)
        text = re.sub(r"^--- !u!.*$", "---", text, flags=re.M)
        # BaseLoader keeps every scalar a string, so text like "on" or "0.50"
        # can't be reinterpreted; types come from the schema instead.
        doc = yaml.load(text, Loader=yaml.BaseLoader)["MonoBehaviour"]
        cls = self.script_class.get(doc["m_Script"]["guid"])
        if cls is None:
            raise ValueError(f"{unity_path}: unknown script {doc['m_Script']}")
        return cls, self._convert(cls, doc, unity_path)

    def _convert(self, cls, doc, where):
        out = {}
        for unity_field, _, kind, _default in FIELDS[cls]:
            if unity_field not in doc:
                continue
            raw = doc[unity_field]
            if kind == "ref" or kind == "sprite":
                out[unity_field] = self.resolve(raw, where)
            elif kind.startswith("refs:"):
                out[unity_field] = [self.resolve(r, where) for r in (raw or [])]
            elif kind.startswith("subs:"):
                sub = kind[5:]
                out[unity_field] = [self._convert(sub, item, where) for item in (raw or [])]
            elif kind == "strs":
                out[unity_field] = list(raw or [])
            else:
                out[unity_field] = raw
        return out

    def resolve(self, ref, where):
        file_id = int(ref.get("fileID", "0"))
        if file_id == 0:
            return None
        path = self.guid_to_path.get(ref.get("guid"))
        if path is None:
            self.warnings.append(f"{where}: missing GUID {ref.get('guid')} -> null")
            return None
        if path.endswith(".asset"):
            return AssetRef(path)
        if path.lower().endswith(".png"):
            return self._sprite(path, file_id, where)
        self.warnings.append(f"{where}: unsupported reference to {path} -> null")
        return None

    def _sprite(self, texture_path, file_id, where):
        meta = yaml.load((self.root / (texture_path + ".meta")).read_text(encoding="utf-8"),
                         Loader=yaml.BaseLoader)["TextureImporter"]
        width, height = png_size(self.root / texture_path)
        sprites = (meta.get("spriteSheet") or {}).get("sprites") or []
        rect = None
        for sprite in sprites:
            if int(sprite.get("internalID", "0")) == file_id:
                rect = sprite["rect"]
        if rect is None:
            if file_id == 21300000 and meta.get("spriteMode") == "1":
                return SpriteRef(texture_path)
            self.warnings.append(f"{where}: sprite {file_id} not found in {texture_path} -> whole texture")
            return SpriteRef(texture_path)
        x, y = float(rect["x"]), float(rect["y"])
        w, h = float(rect["width"]), float(rect["height"])
        if (x, y, w, h) == (0, 0, width, height):
            return SpriteRef(texture_path)
        # Unity measures sprite rects from the bottom-left; Godot from the top-left.
        return SpriteRef(texture_path, (x, height - y - h, w, h))


def _meta_guid(meta: Path):
    try:
        with meta.open(encoding="utf-8") as f:
            for line in f:
                if line.startswith("guid:"):
                    return line.split(":", 1)[1].strip()
    except OSError:
        return None
    return None


def png_size(path: Path):
    with path.open("rb") as f:
        head = f.read(24)
    if head[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"{path} is not a PNG")
    return struct.unpack(">II", head[16:24])
