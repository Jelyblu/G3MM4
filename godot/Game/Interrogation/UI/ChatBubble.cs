using G3MM4.Game.Speech;
using G3MM4.Game.Speech.Data;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// A single chat message bubble in the interrogation UI.
    /// Supports three roles: Player, NPC, and Grammar feedback.
    /// The background colour is the panel's self-modulate (its style box is white).
    /// </summary>
    [GlobalClass]
    public partial class ChatBubble : PanelContainer
    {
        public enum Role { Player, Npc, Grammar }

        [ExportGroup("References")]
        [Export] public CanvasItem Background { get; set; }
        [Export] public Label Label { get; set; }
        [Export] public Label RoleLabel { get; set; }

        [ExportGroup("Colors")]
        [Export] public Color PlayerBg { get; set; } = new Color(0.06f, 0.15f, 0.30f, 0.9f);
        [Export] public Color NpcBg { get; set; } = new Color(0.08f, 0.08f, 0.14f, 0.9f);
        [Export] public Color GrammarBg { get; set; } = new Color(0.25f, 0.18f, 0.05f, 0.9f);
        [Export] public Color PlayerText { get; set; } = new Color(0.6f, 0.9f, 1f, 1f);
        [Export] public Color NpcText { get; set; } = new Color(0.85f, 0.85f, 0.9f, 1f);
        [Export] public Color GrammarText { get; set; } = new Color(1f, 0.85f, 0.4f, 1f);
        [Export] public Color PlayerRole { get; set; } = new Color(0f, 0.7f, 1f, 0.6f);
        [Export] public Color NpcRole { get; set; } = new Color(0.5f, 0.5f, 0.6f, 0.6f);
        [Export] public Color GrammarRole { get; set; } = new Color(1f, 0.7f, 0.2f, 0.6f);

        public Role CurrentRole { get; private set; }

        /// <summary>The current text content of this bubble.</summary>
        public string Text => Label != null ? Label.Text : "";

        /// <summary>Initializes the bubble with a role, message text and the voice that reads it aloud (null: the default).</summary>
        public void Setup(Role role, string text, VoiceProfile voice = null)
        {
            CurrentRole = role;
            if (Label != null) Label.Text = text;
            SpeakerVoice.Set(Label, voice);

            switch (role)
            {
                case Role.Player: Apply(PlayerBg, PlayerText, "// YOU", PlayerRole); break;
                case Role.Npc: Apply(NpcBg, NpcText, "// NPC", NpcRole); break;
                case Role.Grammar: Apply(GrammarBg, GrammarText, "// GRAMMAR", GrammarRole); break;
            }
        }

        /// <summary>Appends text to the existing message (for streaming).</summary>
        public void AppendText(string token)
        {
            if (Label != null) Label.Text += token;
        }

        public void SetText(string text)
        {
            if (Label != null) Label.Text = text;
        }

        private void Apply(Color background, Color text, string role, Color roleColor)
        {
            if (Background != null) Background.SelfModulate = background;
            if (Label != null) Label.AddThemeColorOverride("font_color", text);
            if (RoleLabel != null)
            {
                RoleLabel.Text = role;
                RoleLabel.AddThemeColorOverride("font_color", roleColor);
            }
        }
    }
}
