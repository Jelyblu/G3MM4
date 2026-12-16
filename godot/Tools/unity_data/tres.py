"""Writes Godot 4 text resources (.tres) in the format ResourceSaver produces."""
from .schema import FIELDS, SCRIPTS
from .unity_assets import AssetRef, SpriteRef


def gd_string(value: str) -> str:
    # Godot's writer escapes only backslashes and quotes; newlines and
    # non-ASCII text stay literal, so prompts survive byte for byte.
    return '"' + value.replace("\\", "\\\\").replace('"', '\\"') + '"'


class TresWriter:
    """Builds one .tres. `res_path_of(AssetRef|str texture)` maps Unity paths to res:// paths."""

    def __init__(self, godot_class, res_path_of):
        self.cls = godot_class
        self.res_path_of = res_path_of
        self.ext = {}       # (type, path) -> id
        self.subs = []      # (id, type, lines)
        self.sub_count = 0

    def _ext(self, kind, path):
        key = (kind, path)
        if key not in self.ext:
            stem = path.rsplit("/", 1)[-1].split(".")[0].replace(" ", "_")
            self.ext[key] = f"{len(self.ext) + 1}_{stem}"
        return f'ExtResource("{self.ext[key]}")'

    def _script(self, cls):
        return self._ext("Script", "res://" + SCRIPTS[cls])

    def _sub(self, type_name, lines, prefix):
        self.sub_count += 1
        sid = f"{prefix}_{self.sub_count}"
        self.subs.append((sid, type_name, lines))
        return f'SubResource("{sid}")'

    def _ref(self, ref):
        if ref is None:
            return "null"
        if isinstance(ref, AssetRef):
            return self._ext("Resource", self.res_path_of(ref))
        if isinstance(ref, SpriteRef):
            tex = self._ext("Texture2D", self.res_path_of(ref.texture_unity_path))
            if ref.region is None:
                return tex
            x, y, w, h = (_num(v) for v in ref.region)
            return self._sub("AtlasTexture", [f"atlas = {tex}", f"region = Rect2({x}, {y}, {w}, {h})"],
                             "AtlasTexture")
        raise TypeError(ref)

    def _properties(self, cls, values):
        lines = [f"script = {self._script(cls)}"]
        for unity_field, prop, kind, default in FIELDS[cls]:
            value = values.get(unity_field, default)
            text = self._value(kind, value)
            if text is not None:
                lines.append(f"{prop} = {text}")
        return lines

    def _value(self, kind, value):
        if kind == "str":
            return gd_string(value or "")
        if kind in ("int", "enum"):
            return str(int(value))
        if kind == "float":
            return repr(float(str(value).rstrip("fF")))
        if kind == "bool":
            return "true" if str(value) in ("1", "True", "true") else "false"
        if kind == "strs":
            return "PackedStringArray(" + ", ".join(gd_string(s or "") for s in value) + ")"
        if kind in ("ref", "sprite"):
            return None if value is None else self._ref(value)
        if kind.startswith("refs:"):
            items = ", ".join(self._ref(r) for r in value)
            return f"Array[{self._script(kind[5:])}]([{items}])"
        if kind.startswith("subs:"):
            sub_cls = kind[5:]
            items = ", ".join(self._sub("Resource", self._properties(sub_cls, v), sub_cls) for v in value)
            return f"Array[{self._script(sub_cls)}]([{items}])"
        raise ValueError(kind)

    def render(self, values) -> str:
        body = self._properties(self.cls, values)
        out = [f'[gd_resource type="Resource" script_class="{self.cls}" format=3]', ""]
        for (kind, path), eid in self.ext.items():
            out.append(f'[ext_resource type="{kind}" path="{path}" id="{eid}"]')
        out.append("")
        for sid, type_name, lines in self.subs:
            out.append(f'[sub_resource type="{type_name}" id="{sid}"]')
            out.extend(lines)
            out.append("")
        out.append("[resource]")
        out.extend(body)
        return "\n".join(out) + "\n"


def _num(v):
    return str(int(v)) if float(v).is_integer() else repr(float(v))
