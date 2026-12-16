"""Paths and small helpers shared by the animation converter modules."""
import os
import re

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))
UNITY_GRAPHICS = os.path.join(ROOT, "Assets", "Gemma", "Graphics")
GODOT = os.path.join(ROOT, "godot")
ART = os.path.join(GODOT, "Art")
PIXELS_PER_UNIT_GODOT = 100.0


def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def num(text, key, default=None):
    m = re.search(rf"^\s*{key}: (-?[0-9.eE+-]+)\s*$", text, re.M)
    return float(m.group(1)) if m else default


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
