using UnityEngine;
using UnityEngine.UI;
using TMPro;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Lobby.Data;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>
    /// Three buttons in the Lobby that set how much help the player gets in
    /// interrogations. Lives on the Lobby Canvas and looks up the persistent
    /// <see cref="LobbyController"/>, so it never sits on a DontDestroyOnLoad object.
    /// </summary>
    public class DifficultySelector : MonoBehaviour
    {
        [SerializeField] private Button _easyButton;
        [SerializeField] private Button _mediumButton;
        [SerializeField] private Button _hardButton;

        [Tooltip("Optional line that explains the selected level.")]
        [SerializeField] private TextMeshProUGUI _descriptionLabel;

        [SerializeField] private string _easyDescription = "FÁCIL — Gemma te propone tres frases y eliges una. Solo una es buena.";
        [SerializeField] private string _mediumDescription = "MEDIO — Armas tu frase tocando palabras de un banco.";
        [SerializeField] private string _hardDescription = "DIFÍCIL — Chat libre: escribes tú todo en inglés.";

        [Tooltip("Frame for the chosen level (gold Botones frame, like the Lobby's highlight).")]
        [SerializeField] private Sprite _selectedSprite;
        [Tooltip("Frame for the other levels (cyan Botones frame).")]
        [SerializeField] private Sprite _idleSprite;
        [SerializeField] private Color _selectedColor = Color.white;
        [SerializeField] private Color _idleColor = new Color(0.55f, 0.6f, 0.7f, 1f);

        private LobbyController _controller;

        private void OnEnable()
        {
            if (_easyButton != null) _easyButton.onClick.AddListener(SelectEasy);
            if (_mediumButton != null) _mediumButton.onClick.AddListener(SelectMedium);
            if (_hardButton != null) _hardButton.onClick.AddListener(SelectHard);
            Bind();
        }

        private void OnDisable()
        {
            if (_easyButton != null) _easyButton.onClick.RemoveListener(SelectEasy);
            if (_mediumButton != null) _mediumButton.onClick.RemoveListener(SelectMedium);
            if (_hardButton != null) _hardButton.onClick.RemoveListener(SelectHard);
            if (_controller != null) _controller.StateChanged -= OnStateChanged;
            _controller = null;
        }

        private void Start() => Bind();

        private void Bind()
        {
            if (_controller == null)
            {
                _controller = LobbyController.Active;
                if (_controller != null) _controller.StateChanged += OnStateChanged;
            }
            Refresh();
        }

        private void SelectEasy() => Select(InterrogationDifficulty.Easy);
        private void SelectMedium() => Select(InterrogationDifficulty.Medium);
        private void SelectHard() => Select(InterrogationDifficulty.Hard);

        private void Select(InterrogationDifficulty difficulty)
        {
            Bind();
            if (_controller == null) return;
            _controller.SetInterrogationDifficulty(difficulty);
            Refresh();
        }

        private void OnStateChanged(LobbyState _) => Refresh();

        private void Refresh()
        {
            var current = _controller != null && _controller.State != null
                ? _controller.State.interrogationDifficulty
                : InterrogationDifficulty.Hard;

            Paint(_easyButton, current == InterrogationDifficulty.Easy);
            Paint(_mediumButton, current == InterrogationDifficulty.Medium);
            Paint(_hardButton, current == InterrogationDifficulty.Hard);

            if (_descriptionLabel != null)
                _descriptionLabel.text = current switch
                {
                    InterrogationDifficulty.Easy => _easyDescription,
                    InterrogationDifficulty.Medium => _mediumDescription,
                    _ => _hardDescription
                };
        }

        private void Paint(Button button, bool selected)
        {
            if (button == null || button.targetGraphic == null) return;
            button.targetGraphic.color = selected ? _selectedColor : _idleColor;
            if (button.targetGraphic is Image image)
            {
                var sprite = selected ? _selectedSprite : _idleSprite;
                if (sprite != null) image.sprite = sprite;
            }
        }
    }
}
