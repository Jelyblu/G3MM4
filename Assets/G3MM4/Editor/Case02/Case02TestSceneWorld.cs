using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace G3MM4.Editor.Case02
{
    /// <summary>
    /// Builds the 2D world of Case02Test: parallax backdrop, the 5
    /// scannable <see cref="CaseInterestObject2D"/> laid out across
    /// "Sector 7 · Silk Loom exterior", and the 3
    /// <see cref="CaseGuardInterrogationTarget2D"/> for Ori-8 (foreground
    /// left), Kade (mid-right, La Válvula door), and Dr. Solace (right,
    /// Silk Loom entrance — gated behind the scan objectives).
    ///
    /// Uses the same character sprite atlas as Case01 for the NPC
    /// placeholders (colored square + labelled) — real portraits ship
    /// later; the mechanics are identical to Case01's Aegis flow.
    /// </summary>
    internal static class Case02TestSceneWorld
    {
        // build tag v4 — force compile
        private const string BgBackPath  = "Assets/Gemma/Graphics/Scenarios/LHBG.png";
        private const string BgMidPath   = "Assets/Gemma/Graphics/Scenarios/LHMID.png";
        private const string BgFrontPath = "Assets/Gemma/Graphics/Scenarios/LHFront.png";
        private const string InterestSquarePath = "Assets/Gemma/Graphics/Interactables/InterestObject_Square.png";

        public static void Build(Scene scene, CaseData caseData, Case02TestSceneSystems systems)
        {
            var worldRoot = new GameObject("World");
            SceneManager.MoveGameObjectToScene(worldRoot, scene);

            BuildBackdrop(worldRoot.transform);
            BuildInterestObjects(worldRoot.transform, caseData, systems);
            BuildInterrogationTargets(worldRoot.transform, caseData, systems);
        }

        // ── Backdrop (parallax layers, tinted "clinic dusk") ─────────

        private static void BuildBackdrop(Transform root)
        {
            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(root, false);
            SpawnBackgroundLayer(backdrop.transform, "BG_Back",  BgBackPath,  z: 5f,
                tint: new Color(0.35f, 0.42f, 0.55f, 1f), scale: 1.0f);
            SpawnBackgroundLayer(backdrop.transform, "BG_Mid",   BgMidPath,   z: 3f,
                tint: new Color(0.28f, 0.34f, 0.44f, 1f), scale: 1.0f);
            SpawnBackgroundLayer(backdrop.transform, "BG_Front", BgFrontPath, z: 1f,
                tint: new Color(0.22f, 0.26f, 0.35f, 0.9f), scale: 1.0f);
        }

        private static void SpawnBackgroundLayer(Transform parent, string name, string spritePath, float z, Color tint, float scale)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = -Mathf.RoundToInt(z * 10f);  // farther back = lower order
        }

        // ── Interest objects (scannable shards) ──────────────────────

        private static readonly (string shardId, Vector2 pos, string display)[] SCANS = new[]
        {
            ("case02_consent",        new Vector2(-4.3f, -1.6f), "Discarded consent"),
            ("case02_waiver",         new Vector2(-3.1f, -2.1f), "Torn waiver page"),
            ("case02_scalpel",        new Vector2( 0.4f, -1.3f), "Surgical scalpel"),
            ("case02_vitals",         new Vector2( 1.6f, -1.7f), "Vitals monitor"),
            ("case02_protocol_delta", new Vector2( 3.2f, -1.2f), "Protocol Delta record"),
        };

        private static void BuildInterestObjects(Transform root, CaseData caseData, Case02TestSceneSystems systems)
        {
            var container = new GameObject("Interest_Objects");
            container.transform.SetParent(root, false);

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(InterestSquarePath);
            Debug.Log($"[Case02TestSceneWorld] BuildInterestObjects start; sprite loaded={(sprite != null)}, caseData.AvailableShards={caseData.AvailableShards?.Length ?? -1}");
            int spawned = 0;
            foreach (var (shardId, pos, display) in SCANS)
            {
                try
                {
                    var shard = FindShard(caseData, shardId);
                    if (shard == null)
                    {
                        Debug.LogWarning($"[Case02TestSceneWorld] shard '{shardId}' missing from Case02 asset — skipping interest object '{display}'.");
                        continue;
                    }
                    SpawnInterestObject(container.transform, shard, sprite, pos, display, systems);
                    spawned++;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[Case02TestSceneWorld] SpawnInterestObject('{shardId}') threw: {e}");
                }
            }
            Debug.Log($"[Case02TestSceneWorld] BuildInterestObjects done; spawned {spawned}/{SCANS.Length}.");
        }

        private static void SpawnInterestObject(Transform parent, RuneShard shard, Sprite sprite,
                                                Vector2 pos, string display, Case02TestSceneSystems systems)
        {
            var go = new GameObject($"Interest_{shard.name}",
                typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(CaseInterestObject2D));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * 0.85f;

            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.9f, 0.9f, 1f, 0.98f);
            sr.sortingOrder = 10;

            var interest = go.GetComponent<CaseInterestObject2D>();
            SerializedFields.SetObject(interest, "_caseController", systems.Controller);
            SerializedFields.SetObject(interest, "_inspectionUi", systems.InspectionUI);
            SerializedFields.SetObject(interest, "_rewardShard", shard);
            SerializedFields.SetString(interest, "_displayName", display);
            SerializedFields.SetString(interest, "_caseInformation",
                $"Ancestral-English fragment recovered. Shard: [{shard.DisplayName}].");
            // Kind = Useful (enum index 1)
            var so = new SerializedObject(interest);
            var kind = so.FindProperty("_kind");
            if (kind != null) kind.enumValueIndex = (int)CaseInterestObjectKind.Useful;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RuneShard FindShard(CaseData caseData, string shardId)
        {
            if (caseData.AvailableShards == null) return null;
            foreach (var s in caseData.AvailableShards)
                if (s != null && s.RuneId == shardId) return s;
            return null;
        }

        // ── Interrogation targets (NPC guards) ───────────────────────

        private static void BuildInterrogationTargets(Transform root, CaseData caseData, Case02TestSceneSystems systems)
        {
            var container = new GameObject("Interrogation_Targets");
            container.transform.SetParent(root, false);
            Debug.Log($"[Case02TestSceneWorld] BuildInterrogationTargets start; caseData.Npcs={caseData.Npcs?.Length ?? -1}, interrogationUi={(systems.InterrogationUI != null)}");

            try
            {
                SpawnGuard(container.transform, caseData, systems, "case02_ori_8",
                    pos: new Vector2(-5.5f, 0.6f), tint: new Color(0.55f, 0.85f, 1f, 1f),
                    requireGate: false, gateName: "Ori-8");

                SpawnGuard(container.transform, caseData, systems, "case02_kade_filament",
                    pos: new Vector2(4.8f, 1.1f), tint: new Color(1f, 0.75f, 0.4f, 1f),
                    requireGate: false, gateName: "Kade");

                SpawnGuard(container.transform, caseData, systems, "case02_dr_solace_verrin",
                    pos: new Vector2(2.7f, 1.9f), tint: new Color(0.85f, 0.4f, 0.55f, 1f),
                    requireGate: true, gateName: "Dr Solace");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Case02TestSceneWorld] BuildInterrogationTargets threw: {e}");
            }
        }

        private static void SpawnGuard(Transform parent, CaseData caseData, Case02TestSceneSystems systems,
                                        string npcId, Vector2 pos, Color tint,
                                        bool requireGate, string gateName)
        {
            var npc = FindNpc(caseData, npcId);
            if (npc == null)
            {
                Debug.LogWarning($"[Case02TestSceneWorld] NPC '{npcId}' missing — skipping.");
                return;
            }
            var go = new GameObject($"Guard_{gateName}",
                typeof(SpriteRenderer), typeof(BoxCollider2D), typeof(CaseGuardInterrogationTarget2D));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = new Vector3(1.2f, 1.6f, 1f);

            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(InterestSquarePath);
            sr.color = tint;
            sr.sortingOrder = 20;

            var col = go.GetComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);

            var target = go.GetComponent<CaseGuardInterrogationTarget2D>();
            SerializedFields.SetObject(target, "_npcProfile", npc);
            SerializedFields.SetObject(target, "_interrogationUI", systems.InterrogationUI);
            SerializedFields.SetObject(target, "_inspectionUiToClose", systems.InspectionUI);
            SerializedFields.SetBool(target, "_requireGateUnlock", requireGate);
            if (requireGate)
                SerializedFields.SetObject(target, "_relevantObjectGate", systems.SolaceGate);
        }

        private static NPCProfile FindNpc(CaseData caseData, string npcId)
        {
            if (caseData.Npcs == null) return null;
            foreach (var n in caseData.Npcs)
                if (n != null && n.NpcId == npcId) return n;
            return null;
        }
    }
}
