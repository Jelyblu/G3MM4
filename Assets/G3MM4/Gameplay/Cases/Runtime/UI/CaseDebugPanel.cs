using System.Linq;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Cases.Data;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    public class CaseDebugPanel : MonoBehaviour
    {
        [SerializeField] private CaseController _controller;
        [SerializeField] private bool _visible = true;

        private Vector2 _scroll;

        private void Awake()
        {
            if (_controller == null)
                _controller = GetComponent<CaseController>();
            if (_controller == null)
                _controller = FindFirstObjectByType<CaseController>();
        }

        private void Update()
        {
            if (WasTogglePressed())
                _visible = !_visible;
        }

        private static bool WasTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.F2);
#else
            return false;
#endif
        }

        private void OnGUI()
        {
            if (!_visible || _controller == null)
                return;

            GUILayout.BeginArea(new Rect(16, 16, 430, Screen.height - 32), GUI.skin.box);
            _scroll = GUILayout.BeginScrollView(_scroll);

            DrawHeader();
            DrawCurrentObjective();
            DrawShardControls();
            DrawNpcControls();
            DrawEndingControls();
            DrawProgressControls();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawHeader()
        {
            var caseData = _controller.CaseData;
            GUILayout.Label("Case Debug Panel", GUI.skin.box);

            if (caseData == null)
            {
                GUILayout.Label("No CaseData assigned.");
                return;
            }

            GUILayout.Label(caseData.Title);
            GUILayout.Label($"ID: {caseData.CaseId} | Difficulty: {caseData.Difficulty}");

            if (!_controller.State.IsStarted)
            {
                if (GUILayout.Button("Start Case"))
                    _controller.StartCase();
            }
            else
            {
                GUILayout.Label(_controller.State.IsCompleted ? "Status: Completed" : "Status: Running");
            }
        }

        private void DrawCurrentObjective()
        {
            if (!_controller.State.IsStarted)
                return;

            GUILayout.Space(8);
            GUILayout.Label("Current Objective", GUI.skin.box);

            var objective = _controller.State.CurrentObjective;
            GUILayout.Label($"{_controller.State.CurrentObjectiveIndex + 1}. {objective.Title}");
            GUILayout.Label(objective.Type.ToString());
            GUILayout.TextArea(objective.Description);
        }

        private void DrawShardControls()
        {
            var caseData = _controller.CaseData;
            if (!_controller.State.IsStarted || caseData?.AvailableShards == null)
                return;

            GUILayout.Space(8);
            GUILayout.Label("Rune Shards", GUI.skin.box);

            for (int i = 0; i < caseData.AvailableShards.Length; i++)
            {
                RuneShard shard = caseData.AvailableShards[i];
                if (shard == null)
                    continue;

                bool discovered = _controller.State.HasDiscovered(shard);
                GUILayout.BeginHorizontal();
                GUILayout.Label(discovered ? "[x]" : "[ ]", GUILayout.Width(28));
                GUILayout.Label($"{shard.AncestralWord} -> {shard.BajoDialecto}");
                GUI.enabled = !discovered;
                if (GUILayout.Button("Discover", GUILayout.Width(86)))
                    _controller.DiscoverShard(shard);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        private void DrawNpcControls()
        {
            var caseData = _controller.CaseData;
            if (!_controller.State.IsStarted || caseData?.Npcs == null)
                return;

            GUILayout.Space(8);
            GUILayout.Label("NPCs", GUI.skin.box);

            foreach (NPCProfile npc in caseData.Npcs.Where(n => n != null))
            {
                bool interrogated = _controller.State.HasInterrogated(npc);
                GUILayout.BeginHorizontal();
                GUILayout.Label(interrogated ? "[x]" : "[ ]", GUILayout.Width(28));
                GUILayout.Label($"{npc.DisplayName} ({npc.Role})");
                GUI.enabled = !interrogated;
                if (GUILayout.Button("Interrogate", GUILayout.Width(96)))
                    _controller.MarkNpcInterrogated(npc);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        private void DrawEndingControls()
        {
            var caseData = _controller.CaseData;
            if (!_controller.State.IsStarted || caseData?.Endings == null)
                return;

            GUILayout.Space(8);
            GUILayout.Label("Endings", GUI.skin.box);

            for (int i = 0; i < caseData.Endings.Length; i++)
            {
                CaseEnding ending = caseData.Endings[i];
                bool selected = _controller.State.SelectedEndingId == ending.EndingId;
                GUILayout.BeginHorizontal();
                GUILayout.Label(selected ? "[x]" : "[ ]", GUILayout.Width(28));
                GUILayout.Label(ending.Title);
                if (GUILayout.Button("Select", GUILayout.Width(72)))
                    _controller.SelectEnding(i);
                GUILayout.EndHorizontal();
            }
        }

        private void DrawProgressControls()
        {
            if (!_controller.State.IsStarted)
                return;

            GUILayout.Space(8);
            GUILayout.Label("Progress", GUI.skin.box);
            GUILayout.Label($"Discovered shards: {_controller.State.DiscoveredShardIds.Count}");
            GUILayout.Label($"Completed objectives: {_controller.State.CompletedObjectiveIds.Count}");
            GUILayout.Label($"Interrogated NPCs: {_controller.State.InterrogatedNpcIds.Count}");
            GUILayout.Label($"Selected ending: {(_controller.State.SelectedEndingId == "" ? "(none)" : _controller.State.SelectedEndingId)}");

            GUI.enabled = !_controller.State.IsCompleted;
            if (GUILayout.Button("Complete Current Objective"))
                _controller.CompleteCurrentObjective();
            GUI.enabled = true;
        }
    }
}
