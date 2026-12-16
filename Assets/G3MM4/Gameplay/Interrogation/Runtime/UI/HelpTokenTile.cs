using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using G3MM4.Gameplay.Interrogation.Data;

namespace G3MM4.Gameplay.Interrogation.Runtime.UI
{
    /// <summary>
    /// A clickable token tile in the help tokens panel.
    /// Shows the word, its grammar type, and inserts the word on click.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class HelpTokenTile : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Image _background;
        [SerializeField] private TextMeshProUGUI _wordLabel;
        [SerializeField] private TextMeshProUGUI _typeLabel;
        [SerializeField] private Image _typeBadge;

        [Header("Type Colors")]
        [SerializeField] private Color _verbColor      = new Color(0.2f, 0.7f, 0.4f, 1f);
        [SerializeField] private Color _nounColor      = new Color(0.3f, 0.5f, 0.9f, 1f);
        [SerializeField] private Color _adjectiveColor = new Color(0.8f, 0.5f, 0.2f, 1f);
        [SerializeField] private Color _adverbColor    = new Color(0.7f, 0.3f, 0.7f, 1f);
        [SerializeField] private Color _phraseColor    = new Color(0.2f, 0.7f, 0.7f, 1f);
        [SerializeField] private Color _connectorColor = new Color(0.6f, 0.6f, 0.3f, 1f);

        /// <summary>Fired when the player clicks this token. Passes the word.</summary>
        public event Action<string> OnTokenClicked;

        private string _word;
        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(HandleClick);
        }

        /// <summary>Initializes the tile from a bare word (word bank), with a short badge.</summary>
        public void Setup(string word, string badge)
        {
            _word = word;
            if (_wordLabel != null) _wordLabel.text = word;
            if (_typeLabel != null)
            {
                _typeLabel.text = badge;
                _typeLabel.color = _connectorColor;
            }
            if (_typeBadge != null) _typeBadge.color = _connectorColor;
        }

        /// <summary>
        /// Initializes the tile from a HelpToken asset.
        /// </summary>
        public void Setup(HelpToken token)
        {
            if (token == null) return;

            _word = token.Word;

            if (_wordLabel != null)
                _wordLabel.text = token.Word;

            string typeAbbrev = token.TokenType switch
            {
                HelpTokenType.Verb      => "VRB",
                HelpTokenType.Noun      => "NOM",
                HelpTokenType.Adjective => "ADJ",
                HelpTokenType.Adverb    => "ADV",
                HelpTokenType.Phrase    => "PHR",
                HelpTokenType.Connector => "CNJ",
                _ => "???"
            };

            if (_typeLabel != null)
                _typeLabel.text = typeAbbrev;

            Color typeColor = GetTypeColor(token.TokenType);

            if (_typeBadge != null)
                _typeBadge.color = typeColor;

            if (_typeLabel != null)
                _typeLabel.color = typeColor;

            // Tooltip via description
            if (_wordLabel != null && !string.IsNullOrEmpty(token.Description))
                _wordLabel.text = $"{token.Word}";
        }

        private Color GetTypeColor(HelpTokenType type)
        {
            return type switch
            {
                HelpTokenType.Verb      => _verbColor,
                HelpTokenType.Noun      => _nounColor,
                HelpTokenType.Adjective => _adjectiveColor,
                HelpTokenType.Adverb    => _adverbColor,
                HelpTokenType.Phrase    => _phraseColor,
                HelpTokenType.Connector => _connectorColor,
                _ => Color.gray
            };
        }

        private void HandleClick()
        {
            OnTokenClicked?.Invoke(_word);
        }

        private void OnDestroy()
        {
            if (_button != null)
                _button.onClick.RemoveListener(HandleClick);
        }
    }
}
