#!/usr/bin/env python3
"""Converts the Unity data assets of G3MM4 into Godot .tres resources.

Reads every Assets/Gemma/Data/**/*.asset, plus the content the Editor seeders
would create but that has no .asset in the repo (Case03, the detective
communicator config, the reconstruction puzzles), and writes godot/Data/
mirroring the Unity folders. Sprites referenced by the data are copied from
Assets/Gemma/Graphics/ to godot/Art/ when missing.

    python3 godot/Tools/convert_unity_data.py              # convert
    python3 godot/Tools/convert_unity_data.py --check-seeders
        # also compare Editor/Case02 seeder data with the committed Case02 assets
    python3 godot/Tools/convert_unity_data.py --register-case03
        # also add Case03 to the Lobby registry and its shards to the catalog.
        # Implied once godot/Scenes/Cases/Case03Test.tscn exists, so a plain
        # re-run keeps the registration (see unity_data/registration.py)

Needs PyYAML. Re-running is safe: output is deterministic.
"""
import argparse
import shutil
import sys
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))

from unity_data import seeders  # noqa: E402
from unity_data.registration import CASE03_SCENE, register_case03  # noqa: E402
from unity_data.tres import TresWriter  # noqa: E402
from unity_data.unity_assets import AssetRef, UnityProject  # noqa: E402

GODOT = Path(__file__).resolve().parent.parent
REPO = GODOT.parent
DATA = "Assets/Gemma/Data/"
GRAPHICS = "Assets/Gemma/Graphics/"


def res_path_of(target):
    if isinstance(target, AssetRef):
        rel = target.unity_path[len(DATA):] if target.unity_path.startswith(DATA) else None
        if rel is None or not rel.endswith(".asset"):
            raise ValueError(f"reference outside {DATA}: {target.unity_path}")
        return "res://Data/" + rel[: -len(".asset")] + ".tres"
    if not target.startswith(GRAPHICS):
        raise ValueError(f"texture outside {GRAPHICS}: {target}")
    rel = target[len(GRAPHICS):]
    dest = GODOT / "Art" / rel
    src = REPO / target
    if not dest.exists() or dest.read_bytes() != src.read_bytes():
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(src, dest)
    return "res://Art/" + rel


def collect(project):
    items = []
    for path in sorted((REPO / DATA).rglob("*.asset")):
        unity_path = str(path.relative_to(REPO))
        cls, values = project.load_asset(unity_path)
        items.append((unity_path, cls, values))
    _take_seeder_fields(items, seeders.case_seeder(REPO, "02"), SEEDER_OVER_ASSET)
    existing = {p for p, _, _ in items}
    seeded = seeders.case_seeder(REPO, "03") + seeders.detective_config(REPO) + seeders.reconstruction_puzzles(REPO)
    for unity_path, cls, values in seeded:
        if unity_path in existing:
            print(f"  keep committed asset over seeder: {unity_path}")
            continue
        items.append((unity_path, cls, values))
    return items


# Fields where the committed asset is older than its seeder. Case02's asset predates the
# reconstruction objective (obj_reconstruct_extraction, added 2026-12-10 per
# documentacion/Case02/design.md); a Unity build gets it from "Seed Case02 (full)", and Godot has
# no seeder to re-run, so the conversion is the only point where it can enter.
SEEDER_OVER_ASSET = {"Assets/Gemma/Data/Cases/Case02_EcosEnLaCarne.asset": ("_objectives",)}


def _take_seeder_fields(items, seeded, fields_by_path):
    by_path = {p: v for p, _, v in seeded}
    for unity_path, _, values in items:
        for field in fields_by_path.get(unity_path, ()):
            values[field] = by_path[unity_path][field]


def check_seeders(project):
    """Prints every field where the Case02 seeder disagrees with the committed asset."""
    drift = 0
    for unity_path, cls, seeded in seeders.case_seeder(REPO, "02"):
        if not (REPO / unity_path).exists():
            print(f"  seeder-only asset: {unity_path}")
            drift += 1
            continue
        _, actual = project.load_asset(unity_path)
        for field, want in seeded.items():
            have = actual.get(field)
            if _norm(want) != _norm(have):
                drift += 1
                print(f"  {unity_path} {field}:\n    seeder: {_short(want)}\n    asset:  {_short(have)}")
    print(f"Case02 seeder vs assets: {drift} difference(s).")


def _norm(v):
    if isinstance(v, list):
        return [_norm(x) for x in v]
    if isinstance(v, dict):
        return {k: _norm(x) for k, x in v.items()}
    if isinstance(v, (bool, int, float)) and not isinstance(v, str):
        return float(v)
    if isinstance(v, str):
        try:
            return float(v)
        except ValueError:
            return v
    return v


def _short(v):
    text = repr(v)
    return text if len(text) < 160 else text[:157] + "..."


def main():
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("--check-seeders", action="store_true")
    parser.add_argument("--register-case03", action="store_true")
    args = parser.parse_args()

    project = UnityProject(REPO)
    items = collect(project)
    if args.register_case03 or CASE03_SCENE.exists():
        register_case03(items)
    targets = {res_path_of(AssetRef(p)) for p, _, _ in items}
    for unity_path, cls, values in items:
        res = res_path_of(AssetRef(unity_path))
        text = TresWriter(cls, res_path_of).render(values)
        for line in text.splitlines():
            if line.startswith('[ext_resource type="Resource"'):
                ref = line.split('path="', 1)[1].split('"', 1)[0]
                if ref not in targets:
                    project.warnings.append(f"{unity_path}: points at {ref}, which is not converted")
        out = GODOT / res[len("res://"):]
        out.parent.mkdir(parents=True, exist_ok=True)
        out.write_text(text, encoding="utf-8", newline="\n")
    print(f"Wrote {len(items)} resources under {GODOT / 'Data'}.")
    for w in project.warnings:
        print(f"  WARNING {w}")
    if args.check_seeders:
        check_seeders(project)
    return 1 if project.warnings else 0


if __name__ == "__main__":
    sys.exit(main())
