using Godot;
using G3MM4.Game.Shared;
using G3MM4.Game.Speech;
using G3MM4.Game.Speech.UI;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Every <see cref="ScanInterval"/> seconds, finds visible world labels and
    /// gives each one a "Traducir" hover button (<see cref="TranslateButtonScene"/>)
    /// that sends its text to the decoder, and, while English speech is available, an "Escuchar"
    /// one (<see cref="SpeakButtonScene"/>, see speech.md). Text in the player's language (G3MM4's own Spanish
    /// UI, GDD §3) is skipped: any node in <see cref="PlayerLanguageGroup"/> hides its subtree.
    /// </summary>
    [GlobalClass]
    public partial class TranslatableTextBinder : Node
    {
        [Export] public TranslationGameUI TranslationUi { get; set; }
        [Export] public float ScanInterval { get; set; } = 0.5f;
        [Export] public int MinimumCharacters { get; set; } = 8;
        [Export] public PackedScene TranslateButtonScene { get; set; }
        /// <summary>Empty: no «Escuchar» buttons from this binder.</summary>
        [Export] public PackedScene SpeakButtonScene { get; set; }

        /// <summary>Group for UI already in the player's language; nothing under it gets a button.</summary>
        public const string PlayerLanguageGroup = "player_language";

        private double _nextScanTime;

        public void Configure(TranslationGameUI translationUi) => TranslationUi = translationUi;

        public override void _Process(double delta)
        {
            if (!RequiredWire.Check(this, TranslationUi, nameof(TranslationUi))) return;

            double now = Time.GetTicksMsec() / 1000.0;
            if (now < _nextScanTime)
                return;

            _nextScanTime = now + Mathf.Max(0.1f, ScanInterval);
            BindVisibleTexts(GetTree().Root);
        }

        private void BindVisibleTexts(Node node)
        {
            foreach (Node child in NodeChildren.Of(node))
            {
                if (child is Control label && (child is Label || child is RichTextLabel) && CanBind(label))
                    EnsureButton(label);
                BindVisibleTexts(child);
            }
        }

        private void EnsureButton(Control label)
        {
            if (TranslateButtonScene == null) return;
            var button = label.GetNodeOrNull<TranslatableTextButton>(TranslatableTextButton.ButtonName);
            if (button == null)
            {
                button = TranslateButtonScene.Instantiate<TranslatableTextButton>();
                button.Name = TranslatableTextButton.ButtonName;
                label.AddChild(button);
            }
            button.Configure(TranslationUi);
            EnsureSpeakButton(label);
        }

        // Only added while a voice exists; a button already there hides itself if the voice goes.
        private void EnsureSpeakButton(Control label)
        {
            if (SpeakButtonScene == null || label.HasNode(SpeakTextButton.ButtonName)) return;
            if (SpeechService.Resolve(this)?.IsAvailable != true) return;
            var speak = SpeakButtonScene.Instantiate<SpeakTextButton>();
            speak.Name = SpeakTextButton.ButtonName;
            label.AddChild(speak);
        }

        private bool CanBind(Control label)
        {
            if (!label.IsVisibleInTree())
                return false;

            if (TranslationUi != null && TranslationUi.IsAncestorOf(label))
                return false;

            if (label.IsInGroup(PlayerLanguageGroup)) return false;
            for (Node n = label.GetParent(); n != null; n = n.GetParent())
            {
                if (n.IsInGroup(PlayerLanguageGroup)) return false;
                if (n is BaseButton || n is LineEdit || n is TextEdit || n is WordTile || n is WordDropZone
                    || n.IsInGroup(WordTile.DragPreviewGroup))
                    return false;
            }

            string text = TranslatableTextButton.TextOf(label);
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < MinimumCharacters)
                return false;

            return !text.StartsWith("//");
        }
    }
}
