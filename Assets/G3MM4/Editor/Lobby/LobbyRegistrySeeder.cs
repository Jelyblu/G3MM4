using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Lobby.Data;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Lobby
{
    /// <summary>
    /// Editor menu that creates or refreshes the canonical Lobby case
    /// registry at <c>Assets/Gemma/Data/Lobby/LobbyCaseRegistry.asset</c>.
    /// Reads Case01_VotosDeCristal, Case02_EcosEnLaCarne and
    /// Case03_RoboDistritoVapor from disk and
    /// wires them in play order. Idempotent — re-running preserves the
    /// asset's GUID (so the scene reference in Lobby.unity survives).
    /// </summary>
    public static class LobbyRegistrySeeder
    {
        internal const string Folder = "Assets/Gemma/Data/Lobby";
        internal const string AssetPath = Folder + "/LobbyCaseRegistry.asset";

        private const string Case01Path = "Assets/Gemma/Data/Cases/Case01_VotosDeCristal.asset";
        private const string Case02Path = "Assets/Gemma/Data/Cases/Case02_EcosEnLaCarne.asset";
        private const string Case03Path = "Assets/Gemma/Data/Cases/Case03_RoboDistritoVapor.asset";

        [MenuItem("G3MM4/Data/Seed Lobby Case Registry")]
        public static void Seed()
        {
            EnsureFolder();

            var existing = AssetDatabase.LoadAssetAtPath<LobbyCaseRegistry>(AssetPath);
            var registry = existing != null ? existing : ScriptableObject.CreateInstance<LobbyCaseRegistry>();
            bool created = existing == null;

            var so = new SerializedObject(registry);
            var cases = so.FindProperty("_cases");

            var case01 = AssetDatabase.LoadAssetAtPath<CaseData>(Case01Path);
            var case02 = AssetDatabase.LoadAssetAtPath<CaseData>(Case02Path);
            var case03 = AssetDatabase.LoadAssetAtPath<CaseData>(Case03Path);
            int slots = 0;
            if (case01 != null) slots++;
            if (case02 != null) slots++;
            if (case03 != null) slots++;

            cases.arraySize = slots;
            int i = 0;
            if (case01 != null)
            {
                var el = cases.GetArrayElementAtIndex(i++);
                el.FindPropertyRelative("CaseData").objectReferenceValue = case01;
                el.FindPropertyRelative("AlwaysAvailable").boolValue = true;   // Case01 is always the entry point.
            }
            if (case02 != null)
            {
                var el = cases.GetArrayElementAtIndex(i++);
                el.FindPropertyRelative("CaseData").objectReferenceValue = case02;
                el.FindPropertyRelative("AlwaysAvailable").boolValue = false;  // Gated by Case01 prerequisite.
            }
            if (case03 != null)
            {
                var el = cases.GetArrayElementAtIndex(i++);
                el.FindPropertyRelative("CaseData").objectReferenceValue = case03;
                el.FindPropertyRelative("AlwaysAvailable").boolValue = false;  // Gated by Case02 prerequisite.
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (created) AssetDatabase.CreateAsset(registry, AssetPath);
            else EditorUtility.SetDirty(registry);
            AssetDatabase.SaveAssets();

            Debug.Log($"[LobbyRegistrySeeder] {(created ? "created" : "updated")} at {AssetPath} with {slots} case(s). "
                    + $"Case01={(case01 != null ? "OK" : "MISSING")}, Case02={(case02 != null ? "OK" : "MISSING")}, "
                    + $"Case03={(case03 != null ? "OK" : "MISSING")}.");
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            if (!AssetDatabase.IsValidFolder("Assets/Gemma"))
                AssetDatabase.CreateFolder("Assets", "Gemma");
            if (!AssetDatabase.IsValidFolder("Assets/Gemma/Data"))
                AssetDatabase.CreateFolder("Assets/Gemma", "Data");
            var guid = AssetDatabase.CreateFolder("Assets/Gemma/Data", "Lobby");
            if (string.IsNullOrEmpty(guid))
                throw new System.IO.IOException($"CreateFolder failed for {Folder}");
        }
    }

    /// <summary>Auto-runs <see cref="LobbyRegistrySeeder.Seed"/> when
    /// Library/g3mm4_seed_lobby_registry.trigger exists. Wired the same way
    /// as the Case02 seeder so CI without an open Editor can invoke it.</summary>
    internal static class LobbyRegistrySeederAutoTrigger
    {
        private const string MarkerPath = "Library/g3mm4_seed_lobby_registry.trigger";

        [UnityEditor.Callbacks.DidReloadScripts]
        [InitializeOnLoadMethod]
        private static void CheckAndSeed()
        {
            var abs = System.IO.Path.GetFullPath(MarkerPath);
            if (!System.IO.File.Exists(abs)) return;
            try { LobbyRegistrySeeder.Seed(); }
            catch (System.Exception e) { Debug.LogError($"[LobbyRegistrySeederAutoTrigger] {e}"); }
            finally { try { System.IO.File.Delete(abs); } catch { } }
        }
    }
}
