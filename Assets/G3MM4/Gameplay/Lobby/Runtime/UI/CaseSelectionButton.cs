using System;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Lobby.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>
    /// One row of the Lobby case list. Rendering is driven by the
    /// <see cref="Bind"/> call from <see cref="LobbyUI"/>; the button
    /// itself only knows how to represent one case's state and emit
    /// a click event.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class CaseSelectionButton : MonoBehaviour
    {
        public struct State
        {
            public CaseData Case;
            public CaseAvailability Availability;
            public string EndingId;
            public string MissingPrerequisites;
            public bool IsSelected;
        }

        [Header("References")]
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _statusLabel;
        [SerializeField] private Image _lockIcon;
        [SerializeField] private Image _completedIcon;
        [SerializeField] private Image _selectedHighlight;

        [Header("Colors")]
        [SerializeField] private Color _lockedTint    = new Color(0.4f, 0.4f, 0.45f, 1f);
        [SerializeField] private Color _availableTint = new Color(0.9f, 0.95f, 1f, 1f);
        [SerializeField] private Color _completedTint = new Color(0.4f, 0.9f, 0.6f, 1f);

        public event Action<CaseData> SelectionRequested;

        private Button _button;
        private CaseData _case;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClick);
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(OnClick);
        }

        public void Bind(State state)
        {
            _case = state.Case;
            if (_case == null) return;

            bool locked = state.Availability == CaseAvailability.Locked;
            bool completed = state.Availability == CaseAvailability.Completed;
            bool inProgress = state.Availability == CaseAvailability.InProgress;

            if (_titleLabel != null) _titleLabel.text = locked ? "???" : _case.Title;
            if (_statusLabel != null)
            {
                // The requirement is spelled out in the case file; the card stays one short line.
                _statusLabel.text = locked ? "BLOQUEADO"
                    : completed  ? $"RESUELTO · {state.EndingId}"
                    : inProgress ? "EN CURSO"
                                 : "LISTO";
            }

            Color tint = locked      ? _lockedTint
                        : completed  ? _completedTint
                                     : _availableTint;
            if (_titleLabel != null) _titleLabel.color = tint;

            // A locked card is still clickable (teaser), so it reads as dormant through a dimmed plate.
            var plate = GetComponent<Image>();
            if (plate != null) plate.color = locked ? new Color(0.55f, 0.55f, 0.65f, 1f) : Color.white;
            if (_lockIcon != null) _lockIcon.gameObject.SetActive(locked);
            if (_completedIcon != null) _completedIcon.gameObject.SetActive(completed);
            if (_selectedHighlight != null) _selectedHighlight.gameObject.SetActive(state.IsSelected);

            // Locked cases stay selectable so the case file can show their teaser.
            if (_button != null) _button.interactable = true;
        }

        private void OnClick()
        {
            if (_case != null) SelectionRequested?.Invoke(_case);
        }
    }
}
