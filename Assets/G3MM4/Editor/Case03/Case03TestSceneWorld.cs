using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace G3MM4.Editor.Case03
{
    /// <summary>
    /// Builds the 2D world of Case03Test: parallax backdrop, the 5
    /// scannable <see cref="CaseInterestObject2D"/> laid out across
    /// "Steam District · Seven Cauldrons Foundry", and the 3
    /// <see cref="CaseGuardInterrogationTarget2D"/> for Nim (foreground
    /// left, weigh station), Cinder Vale (mid-right, slag gate), and
    /// Foreman Holloway (right, furnace office — gated behind the scan
    /// objectives).
    ///
    /// Uses the same character sprite atlas as Case01 for the NPC
    /// placeholders (colored square + labelled) — real portraits ship
    /// later; the mechanics are identical to Case01's Aegis flow.
    /// </summary>
    internal static class Case03TestSceneWorld
    {
        // build tag v4 — force compile
        private const string BgBackPath  = "Assets/Gemma/Graphics/Scenarios/LHBG.png";
        private const string BgMidPath   = "Assets/Gemma/Graphics/Scenarios/LHMID.png";
        private const string BgFrontPath = "Assets/Gemma/Graphics/Scenarios/LHFront.png";
        private const string InterestSquarePath = "Assets/Gemma/Graphics/Interactables/InterestObject_Square.png";

        public static void Build(Scene scene, CaseData caseData, Case03TestSceneSystems systems)
        {
            var worldRoot = new GameObject("World");
            SceneManager.MoveGameObjectToScene(worldRoot, scene);

            BuildBackdrop(worldRoot.transform);
            BuildInterestObjects(worldRoot.transform, caseData, systems);
            BuildInterrogationTargets(worldRoot.transform, caseData, systems);
        }

        // ── Backdrop (parallax layers, tinted "furnace glow") ─────────

        private static void BuildBackdrop(Transform root)
        {
            var backdrop = new GameObject("Backdrop");
            backdrop.transform.SetParent(root, false);
            SpawnBackgroundLayer(backdrop.transform, "BG_Back",  BgBackPath,  z: 5f,
                tint: new Color(0.55f, 0.40f, 0.28f, 1f), scale: 1.0f);
            SpawnBackgroundLayer(backdrop.transform, "BG_Mid",   BgMidPath,   z: 3f,
                tint: new Color(0.46f, 0.32f, 0.22f, 1f), scale: 1.0f);
            SpawnBackgroundLayer(backdrop.transform, "BG_Front", BgFrontPath, z: 1f,
                tint: new Color(0.36f, 0.24f, 0.16f, 0.9f), scale: 1.0f);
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
            ("case03_ledger",            new Vector2(-4.3f, -1.6f), "Brass-bound ledger"),
            ("case03_discrepancy",       new Vector2(-3.1f, -2.1f), "Scale ticket"),
            ("case03_must_have",         new Vector2(-1.6f, -1.4f), "Chalk note on the scale"),
            ("case03_serial_number",     new Vector2( 0.9f, -1.7f), "Chassis plate"),
            ("case03_slag_gate",         new Vector2( 2.3f, -1.3f), "Cart tracks at the slag gate"),
            ("case03_shatter_manifest",  new Vector2( 3.6f, -1.9f), "Sealed manifest"),
        };

        private static void BuildInterestObjects(Transform root, CaseData caseData, Case03TestSceneSystems systems)
        {
            var container = new GameObject("Interest_Objects");
            container.transform.SetParent(root, false);

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(InterestSquarePath);
            Debug.Log($"[Case03TestSceneWorld] BuildInterestObjects start; sprite loaded={(sprite != null)}, caseData.AvailableShards={caseData.AvailableShards?.Length ?? -1}");
            int spawned = 0;
            foreach (var (shardId, pos, display) in SCANS)
            {
                try
                {
                    var shard = FindShard(caseData, shardId);
                    if (shard == null)
                    {
                        Debug.LogWarning($"[Case03TestSceneWorld] shard '{shardId}' missing from Case03 asset — skipping interest object '{display}'.");
                        continue;
                    }
                    SpawnInterestObject(container.transform, shard, sprite, pos, display, systems);
                    spawned++;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[Case03TestSceneWorld] SpawnInterestObject('{shardId}') threw: {e}");
                }
            }
            Debug.Log($"[Case03TestSceneWorld] BuildInterestObjects done; spawned {spawned}/{SCANS.Length}.");
        }

        private static void SpawnInterestObject(Transform parent, RuneShard shard, Sprite sprite,
                                                Vector2 pos, string display, Case03TestSceneSystems systems)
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

        private static void BuildInterrogationTargets(Transform root, CaseData caseData, Case03TestSceneSystems systems)
        {
            var container = new GameObject("Interrogation_Targets");
            container.transform.SetParent(root, false);
            Debug.Log($"[Case03TestSceneWorld] BuildInterrogationTargets start; caseData.Npcs={caseData.Npcs?.Length ?? -1}, interrogationUi={(systems.InterrogationUI != null)}");

            try
            {
                SpawnGuard(container.transform, caseData, systems, "case03_nim_tallow",
                    pos: new Vector2(-5.5f, 0.6f), tint: new Color(0.85f, 0.80f, 0.65f, 1f),
                    requireGate: false, gateName: "Nim");

                SpawnGuard(container.transform, caseData, systems, "case03_cinder_vale",
                    pos: new Vector2(4.8f, 1.1f), tint: new Color(0.80f, 0.25f, 0.22f, 1f),
                    requireGate: false, gateName: "Cinder");

                SpawnGuard(container.transform, caseData, systems, "case03_brask_holloway",
                    pos: new Vector2(2.7f, 1.9f), tint: new Color(1f, 0.70f, 0.30f, 1f),
                    requireGate: true, gateName: "Holloway");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Case03TestSceneWorld] BuildInterrogationTargets threw: {e}");
            }
        }

        private static void SpawnGuard(Transform parent, CaseData caseData, Case03TestSceneSystems systems,
                                        string npcId, Vector2 pos, Color tint,
                                        bool requireGate, string gateName)
        {
            var npc = FindNpc(caseData, npcId);
            if (npc == null)
            {
                Debug.LogWarning($"[Case03TestSceneWorld] NPC '{npcId}' missing — skipping.");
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
                SerializedFields.SetObject(target, "_relevantObjectGate", systems.HollowayGate);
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
