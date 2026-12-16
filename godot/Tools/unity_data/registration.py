"""Registers Case03 in the Lobby registry and the shard catalog, as LobbyRegistrySeeder and
ShardLoadoutSeeder do once its asset exists.

The committed registry and catalog predate Case03, and Unity never generated Case03Test. The
conversion registers Case03 when --register-case03 is passed or the Godot scene exists, so a
registry entry never offers a case that cannot load.
"""
from pathlib import Path

from .unity_assets import AssetRef

CASE03_SCENE = Path(__file__).resolve().parents[2] / "Scenes" / "Cases" / "Case03Test.tscn"

REGISTRY = "Assets/Gemma/Data/Lobby/LobbyCaseRegistry.asset"
CATALOG = "Assets/Gemma/Data/Shards/RuneShardCatalog.asset"
CASE03 = "Assets/Gemma/Data/Cases/Case03_RoboDistritoVapor.asset"
SHARDS_ROOT = "Assets/Gemma/Data/RuneShards/"


def register_case03(items):
    by_path = {p: v for p, _, v in items}
    if CASE03 not in by_path:
        raise SystemExit(f"--register-case03: {CASE03} was not converted")

    cases = by_path[REGISTRY]["_cases"]
    if not any(entry["CaseData"].unity_path == CASE03 for entry in cases):
        # Gated by its Case02 prerequisite, like the seeder's AlwaysAvailable = false.
        cases.append({"CaseData": AssetRef(CASE03), "AlwaysAvailable": "0"})

    by_path[CATALOG]["_shards"] = catalog_shards(items)


def catalog_shards(items):
    """Every RuneShard under RuneShards/, sorted by RuneId ordinal (ShardLoadoutSeeder.SeedCatalog)."""
    shards = [(values["_runeId"], path) for path, cls, values in items
              if cls == "RuneShard" and path.startswith(SHARDS_ROOT)]
    # Python compares str by code point, which is string.CompareOrdinal for these ASCII ids.
    return [AssetRef(path) for _, path in sorted(shards)]
