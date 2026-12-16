using System;
using G3MM4.Interrogation;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// A clickable token tile in the help tokens panel.
    /// Shows the word, its grammar type, and inserts the word on click.
    /// </summary>
    [GlobalClass]
    public partial class HelpTokenTile : Button
    {
        [ExportGroup("References")]
        [Export] public Label WordLabel { get; set; }
        [Export] public Label TypeLabel { get; set; }
        [Export] public CanvasItem TypeBadge { get; set; }

        [ExportGroup("Type Colors")]
        [Export] public Color VerbColor { get; set; } = new Color(0.2f, 0.7f, 0.4f, 1f);
        [Export] public Color NounColor { get; set; } = new Color(0.3f, 0.5f, 0.9f, 1f);
        [Export] public Color AdjectiveColor { get; set; } = new Color(0.8f, 0.5f, 0.2f, 1f);
        [Export] public Color AdverbColor { get; set; } = new Color(0.7f, 0.3f, 0.7f, 1f);
        [Export] public Color PhraseColor { get; set; } = new Color(0.2f, 0.7f, 0.7f, 1f);
        [Export] public Color ConnectorColor { get; set; } = new Color(0.6f, 0.6f, 0.3f, 1f);

        /// <summary>Fired when the player clicks this token. Passes the word.</summary>
        public event Action<string> OnTokenClicked;

        private string _word;

        public string Word => _word;

        public override void _EnterTree() => Pressed += HandleClick;

        public override void _ExitTree() => Pressed -= HandleClick;

        /// <summary>Initializes the tile from a bare word (word bank), with a short badge.</summary>
        public void Setup(string word, string badge)
        {
            _word = word;
            if (WordLabel != null) WordLabel.Text = word;
            if (TypeLabel != null)
            {
                TypeLabel.Text = badge;
                TypeLabel.AddThemeColorOverride("font_color", ConnectorColor);
            }
            if (TypeBadge != null) TypeBadge.SelfModulate = ConnectorColor;
        }

        /// <summary>Initializes the tile from a HelpToken resource.</summary>
        public void Setup(IHelpToken token)
        {
            if (token == null) return;

            _word = token.Word;
            if (WordLabel != null) WordLabel.Text = token.Word;

            string typeAbbrev = token.TokenType switch
            {
                HelpTokenType.Verb => "VRB",
                HelpTokenType.Noun => "NOM",
                HelpTokenType.Adjective => "ADJ",
                HelpTokenType.Adverb => "ADV",
                HelpTokenType.Phrase => "PHR",
                HelpTokenType.Connector => "CNJ",
                _ => "???"
            };
            if (TypeLabel != null) TypeLabel.Text = typeAbbrev;

            Color typeColor = GetTypeColor(token.TokenType);
            if (TypeBadge != null) TypeBadge.SelfModulate = typeColor;
            if (TypeLabel != null) TypeLabel.AddThemeColorOverride("font_color", typeColor);
        }

        private Color GetTypeColor(HelpTokenType type) => type switch
        {
            HelpTokenType.Verb => VerbColor,
            HelpTokenType.Noun => NounColor,
            HelpTokenType.Adjective => AdjectiveColor,
            HelpTokenType.Adverb => AdverbColor,
            HelpTokenType.Phrase => PhraseColor,
            HelpTokenType.Connector => ConnectorColor,
            _ => Colors.Gray
        };

        private void HandleClick() => OnTokenClicked?.Invoke(_word);
    }
}
