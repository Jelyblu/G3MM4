using G3MM4.Game.Translation.UI;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// The "HACK" button beside the interrogation input. The player writes
    /// what they mean in Spanish, the decoder turns it into an English word
    /// puzzle, and a solved puzzle leaves the English line in the input,
    /// ready to send. Free and unlimited by design: it teaches, it doesn't
    /// cost anything. Sits on the button node itself.
    /// </summary>
    [GlobalClass]
    public partial class InterrogationHackButton : Button
    {
        [Export] public InterrogationGameUI Interrogation { get; set; }
        /// <summary>Decoder to open. Found in the scene (group <c>translation_game_ui</c>) when left empty.</summary>
        [Export] public TranslationGameUI Decoder { get; set; }
        /// <summary>Seconds the decoder stays open to show the result before closing on success.</summary>
        [Export] public float CloseDelay { get; set; } = 1.2f;

        private bool _waiting;
        private TranslationGameUI _subscribedDecoder;

        public override void _EnterTree()
        {
            Interrogation ??= FindInterrogation();
            Pressed += OnHack;
            VisibilityChanged += OnVisibilityChanged;
        }

        public override void _Ready() => SubscribeDecoder();

        public override void _ExitTree()
        {
            Pressed -= OnHack;
            VisibilityChanged -= OnVisibilityChanged;
            if (_subscribedDecoder != null && IsInstanceValid(_subscribedDecoder))
                _subscribedDecoder.PuzzleChecked -= OnPuzzleChecked;
            _subscribedDecoder = null;
            _waiting = false;
        }

        // Unity's OnDisable ran when the interrogation closed: a pending decode no longer fills the input.
        private void OnVisibilityChanged()
        {
            if (!IsVisibleInTree()) _waiting = false;
        }

        // The decoder may sit later in the tree than this button, so it is looked up once everything is ready.
        private void SubscribeDecoder()
        {
            if (Decoder == null || !IsInstanceValid(Decoder))
                Decoder = GetTree().GetFirstNodeInGroup(TranslationGameUI.Group) as TranslationGameUI;
            if (Decoder == null || Decoder == _subscribedDecoder) return;
            Decoder.PuzzleChecked += OnPuzzleChecked;
            _subscribedDecoder = Decoder;
        }

        private InterrogationGameUI FindInterrogation()
        {
            for (Node n = GetParent(); n != null; n = n.GetParent())
                if (n is InterrogationGameUI ui) return ui;
            return G3MM4.Game.Shared.SceneQuery.FindFirst<InterrogationGameUI>(GetTree());
        }

        private void OnHack()
        {
            SubscribeDecoder();
            var input = Interrogation != null ? Interrogation.InputField : null;
            if (input == null || Decoder == null) return;
            string spanish = input.Text.Trim();
            if (spanish.Length == 0)
            {
                Interrogation.ActivateInputField();
                return;
            }
            _waiting = true;
            Decoder.TranslateText(spanish, TranslationDirection.SpanishToEnglish);
        }

        private void OnPuzzleChecked(TranslationPuzzle puzzle, TranslationDirection direction, bool correct)
        {
            if (!_waiting || direction != TranslationDirection.SpanishToEnglish) return;
            if (!correct) return; // Stay waiting: the player can read the solution and press HACK again.
            _waiting = false;
            var input = Interrogation != null ? Interrogation.InputField : null;
            if (input != null && puzzle?.correct_words != null)
                input.Text = string.Join(" ", puzzle.correct_words);
            CloseDecoderSoon();
        }

        private async void CloseDecoderSoon()
        {
            // Realtime, as Unity's WaitForSecondsRealtime: ignores the time scale.
            await ToSignal(GetTree().CreateTimer(CloseDelay, true, false, true), SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this)) return;
            if (Decoder != null && IsInstanceValid(Decoder)) Decoder.SetVisible(false);
            if (Interrogation != null && IsInstanceValid(Interrogation)) Interrogation.ActivateInputField();
        }
    }
}
