"""Rebuilds the data the Unity Editor seeders would write but that has no .asset in the repo.

Each function returns [(unity_asset_path, godot_class, {unity_field: value})],
the same shape UnityProject.load_asset gives, so one writer handles both.
Only the fields a seeder sets are filled; the rest take the class defaults,
as on a freshly created ScriptableObject.
"""
import re
from pathlib import Path

from .csharp_literals import after, evaluate, string_consts
from .schema import enum_value
from .unity_assets import AssetRef

EDITOR = "Assets/G3MM4/Editor"


def _read(root: Path, rel):
    return (root / EDITOR / rel).read_text(encoding="utf-8")


def case_seeder(root: Path, n: str):
    """Shards, prompts, NPCs and the CaseData of Editor/Case<n>/ (n = '02', '03')."""
    folder = f"Case{n}"
    seeder = _read(root, f"{folder}/Case{n}Seeder.cs")
    shard_src = _read(root, f"{folder}/Case{n}SeederShardData.cs")
    npc_src = _read(root, f"{folder}/Case{n}SeederNpcData.cs")
    case_src = _read(root, f"{folder}/Case{n}SeederCaseData.cs")
    consts = string_consts(seeder)
    consts.update(string_consts(case_src, consts))
    out = []

    for d in after(shard_src, "All() =>"):
        values = {
            "_runeId": d["ShardId"], "_displayName": d["DisplayName"], "_ancestralWord": d["AncestralWord"],
            "_bajoDialecto": d["BajoDialecto"], "_category": enum_value(d["Category"]),
            "_grammarTag": d["GrammarTag"], "_topicTag": d["Topic"], "_factionTag": d["Faction"],
            "_description": d["Description"],
        }
        if "Rarity" in d:
            values["_rarity"] = enum_value(d["Rarity"])
        out.append((f"{consts['RunesFolder']}/{d['ShardId']}.asset", "RuneShard", values))

    for p in after(npc_src, "PromptDefs() =>"):
        out.append((f"{consts['PromptsFolder']}/{p['FileStem']}.asset", "PromptAsset", {
            "_promptId": p["PromptId"], "_purpose": p["Purpose"], "_template": p["Template"],
            "_dtoName": "InterrogationResponse", "_grammarFocus": p["GrammarFocus"],
        }))

    for d in after(npc_src, "NpcDefs() =>"):
        out.append((f"{consts['NpcsFolder']}/{d['FileStem']}.asset", "NPCProfile", {
            "_npcId": d["NpcId"], "_displayName": d["DisplayName"], "_role": enum_value(d["Role"]),
            "_factionTag": d["FactionTag"], "_disposition": enum_value(d["Disposition"]),
            "_startingCooperation": d["StartingCooperation"], "_grammarFocus": d["GrammarFocus"],
            "_shortBio": d["ShortBio"],
            "_systemPromptAsset": AssetRef(f"{consts['PromptsFolder']}/{d['PromptFileStem']}.asset"),
        }))

    case_path = consts.get("CaseAssetPath")
    if case_path is None:  # Case02 builds it inline: $"{CasesFolder}/Case02_X.asset"
        stem = re.search(r'var path = \$"\{CasesFolder\}/([^"]+)"', seeder).group(1)
        case_path = f"{consts['CasesFolder']}/{stem}"
    out.append((case_path, "CaseData", _case_values(root, case_src, consts)))
    return out


def _case_values(root, src, consts):
    values = {}
    for m in re.finditer(r'so\.FindProperty\("(_\w+)"\)\.(?:stringValue|enumValueIndex)\s*=', src):
        v = evaluate(src[m.end():], consts)
        values[m.group(1)] = enum_value(v) if "enumValueIndex" in m.group(0) else v
    for m in re.finditer(r'AssignIfEmpty\(so\.FindProperty\("(_\w+)"\),', src):
        values[m.group(1)] = evaluate(src[m.end():], consts)

    prereqs = after(src, "SetPrerequisitesStrict(so,", consts)
    for path in prereqs:
        if not (root / path).exists():
            raise FileNotFoundError(f"prerequisite {path} missing; the seeder would abort")
    values["_prerequisites"] = [AssetRef(p) for p in prereqs]

    for m in re.finditer(r'Set(Shard|Npc)Array\(so,\s*"(_\w+)",', src):
        stems = _stems(src, evaluate(src[m.end():], consts), consts)
        folder = consts["RunesFolder"] if m.group(1) == "Shard" else consts["NpcsFolder"]
        values[m.group(2)] = [AssetRef(f"{folder}/{s}.asset") for s in stems]

    objectives = _items_after(src, "PopulateObjectives(SerializedObject so)", consts)
    links_puzzle = "ReconstructionPuzzleSeeder.LoadCase02()" in src
    values["_objectives"] = [{
        "_objectiveId": o[0], "_type": enum_value(o[1]), "_title": o[2], "_description": o[3],
        "_reconstructionPuzzle": AssetRef("Assets/Gemma/Data/Reconstruction/Case02_Extraction.asset")
        if links_puzzle and o[1].endswith(".ReconstructScene") else None,
    } for o in objectives]
    values["_endings"] = [{"_endingId": e[0], "_title": e[1], "_summary": e[2]}
                          for e in _items_after(src, "PopulateEndings(SerializedObject so)", consts)]
    return values


def _stems(src, value, consts):
    if isinstance(value, list):
        return value
    return after(src, f"{value}() =>", consts)  # a call like AllShardStems()


def _items_after(src, method, consts):
    start = src.index(method)
    new = src.index("var items = new", start)
    return after(src, "[]", consts, new)


def detective_config(root: Path):
    src = _read(root, "Detective/DetectiveCommunicatorSeeder.cs")
    consts = string_consts(src)
    questions = after(src, "QuickQuestions =", consts)
    hints = after(src, 'so.FindProperty("_hintsPerCase").intValue =', consts)
    return [(consts["ConfigPath"], "DetectiveCommunicatorConfig", {
        "_hintsPerCase": hints,
        "_quickQuestions": [{"_label": q[0], "_question": q[1], "_kind": enum_value(q[2])} for q in questions],
    })]


def reconstruction_puzzles(root: Path):
    src = _read(root, "Reconstruction/ReconstructionPuzzleSeeder.cs")
    consts = string_consts(src)
    out = []
    for method in ("Def Tutorial() =>", "Def Case02() =>"):
        d = after(src, method, consts)
        shards = [f"{consts['Case02ShardsFolder']}/{s}.asset" for s in d["ShardStems"]]
        # The seeder skips shards that don't exist yet instead of leaving null slots.
        shards = [AssetRef(p) for p in shards if (root / p).exists()]
        out.append((d["Path"], "ReconstructionPuzzle", {
            "_puzzleId": d["Id"], "_title": d["Title"], "_instruction": d["Instruction"],
            "_targetSentence": d["Target"], "_acceptedVariants": d["Variants"], "_trapWords": d["Traps"],
            "_keepFirstWordCase": d["KeepFirstWordCase"], "_grammarTag": d["GrammarTag"],
            "_timeLimitSeconds": d["TimeLimit"], "_maxAttempts": d["MaxAttempts"],
            "_successText": d["SuccessText"], "_relatedShards": shards,
        }))
    return out
