using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace G3MM4.Gameplay.Interrogation.Runtime.UI
{
    /// <summary>
    /// A single chat message bubble in the interrogation UI.
    /// Supports three roles: Player, NPC, and Grammar feedback.
    /// </summary>
    public class ChatBubble : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Image _background;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private TextMeshProUGUI _roleLabel;

        [Header("Colors")]
        [SerializeField] private Color _playerBg  = new Color(0.06f, 0.15f, 0.30f, 0.9f);
        [SerializeField] private Color _npcBg     = new Color(0.08f, 0.08f, 0.14f, 0.9f);
        [SerializeField] private Color _grammarBg = new Color(0.25f, 0.18f, 0.05f, 0.9f);

        [SerializeField] private Color _playerText  = new Color(0.6f, 0.9f, 1f, 1f);
        [SerializeField] private Color _npcText     = new Color(0.85f, 0.85f, 0.9f, 1f);
        [SerializeField] private Color _grammarText = new Color(1f, 0.85f, 0.4f, 1f);

        [SerializeField] private Color _playerRole  = new Color(0f, 0.7f, 1f, 0.6f);
        [SerializeField] private Color _npcRole     = new Color(0.5f, 0.5f, 0.6f, 0.6f);
        [SerializeField] private Color _grammarRole = new Color(1f, 0.7f, 0.2f, 0.6f);

        public enum Role { Player, Npc, Grammar }

        /// <summary>The current text content of this bubble.</summary>
        public string Text => _label != null ? _label.text : "";

        /// <summary>
        /// Initializes the bubble with a role and message text.
        /// </summary>
        public void Setup(Role role, string text)
        {
            if (_label != null) _label.text = text;

            switch (role)
            {
                case Role.Player:
                    if (_background != null) _background.color = _playerBg;
                    if (_label != null) _label.color = _playerText;
                    if (_roleLabel != null)
                    {
                        _roleLabel.text = "// YOU";
                        _roleLabel.color = _playerRole;
                    }
                    break;

                case Role.Npc:
                    if (_background != null) _background.color = _npcBg;
                    if (_label != null) _label.color = _npcText;
                    if (_roleLabel != null)
                    {
                        _roleLabel.text = "// NPC";
                        _roleLabel.color = _npcRole;
                    }
                    break;

                case Role.Grammar:
                    if (_background != null) _background.color = _grammarBg;
                    if (_label != null) _label.color = _grammarText;
                    if (_roleLabel != null)
                    {
                        _roleLabel.text = "// GRAMMAR";
                        _roleLabel.color = _grammarRole;
                    }
                    break;
            }
        }

        /// <summary>Appends text to the existing message (for streaming).</summary>
        public void AppendText(string token)
        {
            if (_label != null) _label.text += token;
        }

        public void SetText(string text)
        {
            if (_label != null)
                _label.text = text;
        }
    }
}
