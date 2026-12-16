using System.Collections.Generic;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Lobby.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>
    /// UI controller for the Lobby scene: renders the case list from the
    /// registry, shows a briefing preview of the currently-selected case,
    /// and surfaces global stats (shards discovered, NPCs interrogated).
    /// Wires the "Enter Case" button to
    /// <see cref="LobbyController.EnterCase"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class LobbyUI : MonoBehaviour
    {
        [Header("Case list")]
        [Tooltip("Container into which CaseSelectionButton instances are spawned. A GridLayoutGroup or VerticalLayoutGroup is expected here.")]
        [SerializeField] private RectTransform _caseListContainer;

        [Tooltip("Prefab used to render each case entry. Must have a CaseSelectionButton component at its root.")]
        [SerializeField] private CaseSelectionButton _caseButtonPrefab;

        [Header("Case file")]
        [SerializeField] private LobbyCaseFileView _caseFile;
        [SerializeField] private Button _enterButton;
        [Tooltip("Optional fade to black before the case scene loads.")]
        [SerializeField] private LobbyEnterTransition _transition;

        [Header("Stats")]
        [SerializeField] private LobbyStatsPanel _statsPanel;

        private LobbyController _controller;
        private CaseData _selected;
        private readonly List<CaseSelectionButton> _spawned = new List<CaseSelectionButton>();

        // ── Lifecycle ────────────────────────────────────────────────────

        private void OnEnable()
        {
            _controller = LobbyController.Active;
            if (_controller == null)
            {
                // The LobbyController hasn't Awoken yet (scene startup order) —
                // wait a frame and try again.
                StartCoroutine(BindWhenControllerAvailable());
                return;
            }
            BindController();
        }

        private System.Collections.IEnumerator BindWhenControllerAvailable()
        {
            while (_controller == null)
            {
                yield return null;
                _controller = LobbyController.Active;
            }
            BindController();
        }

        private void BindController()
        {
            if (_enterButton != null) _enterButton.onClick.AddListener(OnEnterCaseClicked);
            _controller.StateChanged += HandleStateChanged;
            RebuildCaseList();
            HandleStateChanged(_controller.State);
        }

        private void OnDisable()
        {
            if (_enterButton != null) _enterButton.onClick.RemoveListener(OnEnterCaseClicked);
            if (_controller != null) _controller.StateChanged -= HandleStateChanged;
            foreach (var b in _spawned) if (b != null) b.SelectionRequested -= HandleCaseSelected;
        }

        // ── Wiring ───────────────────────────────────────────────────────

        private void RebuildCaseList()
        {
            if (_caseListContainer == null || _caseButtonPrefab == null || _controller.Registry == null)
                return;

            for (int i = 0; i < _caseListContainer.childCount; i++)
                Destroy(_caseListContainer.GetChild(i).gameObject);
            _spawned.Clear();

            foreach (var entry in _controller.Registry.Cases)
            {
                if (entry.CaseData == null) continue;
                var btn = Instantiate(_caseButtonPrefab, _caseListContainer);
                btn.gameObject.SetActive(true);
                btn.SelectionRequested += HandleCaseSelected;
                _spawned.Add(btn);
            }
            RefreshCaseButtons();

            if (_selected == null)
            {
                foreach (var entry in _controller.Registry.Cases)
                    if (entry.CaseData != null) { HandleCaseSelected(entry.CaseData); break; }
            }
        }

        private void RefreshCaseButtons()
        {
            int i = 0;
            foreach (var entry in _controller.Registry.Cases)
            {
                if (entry.CaseData == null || i >= _spawned.Count) continue;
                var buttonState = new CaseSelectionButton.State
                {
                    Case = entry.CaseData,
                    Availability = _controller.EvaluateAvailability(entry.CaseData),
                    EndingId = _controller.EndingFor(entry.CaseData),
                    MissingPrerequisites = _controller.DescribeMissingPrerequisites(entry.CaseData),
                    IsSelected = _selected != null && entry.CaseData == _selected
                };
                _spawned[i].Bind(buttonState);
                i++;
            }
        }

        private void HandleCaseSelected(CaseData caseData)
        {
            _selected = caseData;
            RefreshCaseButtons();
            RefreshBriefing();
        }

        private void RefreshBriefing()
        {
            if (_caseFile == null) return;
            if (_selected == null) { _caseFile.ShowEmpty(); return; }
            _caseFile.Show(_selected, _controller.EvaluateAvailability(_selected),
                _controller.DescribeMissingPrerequisites(_selected), _controller.EndingFor(_selected));
        }

        private void HandleStateChanged(LobbyState state)
        {
            RefreshCaseButtons();
            RefreshBriefing();
            _statsPanel?.Render(state);
        }

        private void OnEnterCaseClicked()
        {
            if (_selected == null) return;
            var target = _selected;
            if (_transition == null) { _controller.EnterCase(target); return; }
            _transition.Play(target.Title, () =>
            {
                if (!_controller.EnterCase(target)) _transition.Cancel();
            });
        }
    }
}
