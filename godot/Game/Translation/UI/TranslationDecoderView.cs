using G3MM4.Game.Shared.UI;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// The decoder's labels, buttons and result card: every text and colour change of
    /// <see cref="TranslationGameUI"/>, kept apart from the puzzle flow. The decoder is
    /// G3MM4's own tool, so its texts are Spanish (GDD §3); only the intercepted signal is English.
    /// </summary>
    public sealed class TranslationDecoderView
    {
        private static readonly Color Gold = new(1f, 0.78f, 0.36f);
        private static readonly Color Success = new(0.35f, 1f, 0.52f);
        private static readonly Color Failure = new(1f, 0.36f, 0.4f);
        private static readonly Color Body = new(0.9f, 0.91f, 0.96f);
        private static readonly Color Tip = new(0.45f, 0.9f, 1f, 0.8f);

        private readonly TranslationGameUI _ui;

        public TranslationDecoderView(TranslationGameUI ui) => _ui = ui;

        public void Reset()
        {
            SetWaiting(false);
            SetResultVisible(false);
            SetCheckEnabled(false);
            SetNewEnabled(true);
            SetSource("SIN SEÑAL", false);
            SetCaption(TranslationDirection.EnglishToSpanish);
            SetStatus("Pulsa NUEVA SEÑAL para interceptar una transmisión", TranslationLabels.Cyan);
            SetHint("", Tip);
            if (_ui.TracerBar != null) _ui.TracerBar.Value = 1f;
        }

        public void ShowLoading()
        {
            SetResultVisible(false);
            SetCheckEnabled(false);
            SetNewEnabled(false);
            // The waiting line in the signal box tells the wait; the header only names the state, so the two don't say it twice.
            SetSource(string.Empty, false);
            SetStatus("Señal entrante", TranslationLabels.Cyan);
            SetHint("", Tip);
            if (_ui.TracerBar != null) _ui.TracerBar.Value = 1f;
            SetWaiting(true);
        }

        /// <summary>The request ended without a puzzle: say so and leave NUEVA SEÑAL as the way forward.</summary>
        public void ShowLoadFailed(string message)
        {
            SetWaiting(false);
            SetResultVisible(false);
            SetCheckEnabled(false);
            SetNewEnabled(true);
            SetSource("SIN SEÑAL", false);
            SetStatus(message, TranslationLabels.Yellow);
        }

        public void ShowPuzzle(TranslationPuzzle puzzle, TranslationDirection direction)
        {
            SetWaiting(false);
            SetResultVisible(false);
            SetNewEnabled(true);
            SetSource(puzzle.source_text ?? "???", direction == TranslationDirection.EnglishToSpanish);
            SetCaption(direction);
            SetStatus((direction == TranslationDirection.SpanishToEnglish
                ? "Arma la frase en inglés antes de que te rastreen · "
                : "Arma la traducción antes de que te rastreen · ") + $"{_ui.MaxWrongAttempts} intentos", Body);
            SetHint(TranslationDecoderTexts.MoveTip, Tip);
        }

        /// <summary>DESCIFRAR with empty slots: nothing was spent, say what is missing.</summary>
        public void ShowIncomplete(int missing, int attemptsLeft) =>
            SetStatus(TranslationDecoderTexts.Missing(missing, attemptsLeft), TranslationLabels.Yellow);

        /// <summary>DESCIFRAR again on the board just checked: nothing was spent.</summary>
        public void ShowUnchanged(int attemptsLeft) =>
            SetStatus(TranslationDecoderTexts.Unchanged(attemptsLeft), TranslationLabels.Yellow);

        /// <summary>A wrong DESCIFRAR with attempts left: what the board now shows and how many tries remain.</summary>
        public void ShowHint(TranslationDecoderCheck check)
        {
            SetHint(TranslationDecoderTexts.Hint(check), Gold);
            SetStatus("Descifrado incompleto · " + TranslationDecoderTexts.Attempts(check.AttemptsLeft), TranslationLabels.Yellow);
        }

        public void SetStatus(string text, Color color) => TranslationLabels.Set(_ui.StatusLabel, text, color);

        public void SetCheckEnabled(bool enabled)
        {
            if (_ui.CheckBtn != null) _ui.CheckBtn.Disabled = !enabled;
        }

        /// <summary>The result card for an ended round, with only the ways forward the round allows.</summary>
        public void ShowResult(TranslationDecoderRound round, bool rightWordsWrongOrder)
        {
            SetCheckEnabled(false);
            SetHint("", Tip);
            SetNewEnabled(true);
            string solution = round.Puzzle?.correct_words != null ? string.Join(" ", round.Puzzle.correct_words) : "";
            switch (round.Phase)
            {
                case TranslationDecoderPhase.Decoded:
                    SetResult("SEÑAL DESCIFRADA", Success, solution, Gold);
                    SetStatus("Transmisión descifrada", Success);
                    break;
                case TranslationDecoderPhase.WrongAnswer:
                    SetResult("SEÑAL PERDIDA", Failure, TranslationDecoderTexts.LostDetail(solution, rightWordsWrongOrder), Body);
                    SetStatus(TranslationDecoderTexts.LostStatus, Failure);
                    break;
                case TranslationDecoderPhase.TracedOut:
                    SetResult("RASTREO COMPLETADO", Failure,
                        "Te localizaron antes de descifrar la señal. Reinténtalo o intercepta otra.", Body);
                    SetStatus("Rastreo completado", Failure);
                    break;
                default:
                    SetResultVisible(false);
                    return;
            }
            if (_ui.RetryBtn != null) _ui.RetryBtn.Visible = round.CanRetry;
            SetResultVisible(true);
        }

        /// <summary>The waiting line takes the signal box and the empty board dims behind it.</summary>
        private void SetWaiting(bool waiting)
        {
            if (waiting && _ui.SignalWaiting != null && GodotObject.IsInstanceValid(_ui.SignalWaiting)) _ui.SignalWaiting.ShowWaiting();
            else ThinkingIndicator.HideIfAlive(_ui.SignalWaiting);
            float alpha = waiting ? _ui.WaitingDimAlpha : 1f;
            foreach (var dimmed in _ui.WaitingDimmed)
                if (dimmed != null && GodotObject.IsInstanceValid(dimmed)) dimmed.Modulate = new Color(1f, 1f, 1f, alpha);
        }

        private void SetNewEnabled(bool enabled)
        {
            if (_ui.NewBtn != null) _ui.NewBtn.Disabled = !enabled;
        }

        private void SetCaption(TranslationDirection direction)
        {
            if (_ui.SourceCaption == null) return;
            _ui.SourceCaption.Text = direction == TranslationDirection.SpanishToEnglish ? "TU FRASE" : "SEÑAL INTERCEPTADA";
        }

        // A new signal silences the old one; only an English signal can be listened to (the voice is English, speech.md).
        private void SetSource(string text, bool english)
        {
            var speak = _ui.SourceSpeakButton;
            bool hasSpeak = speak != null && GodotObject.IsInstanceValid(speak);
            if (hasSpeak && _ui.SourceLabel?.Text != text) speak.StopIfSpeaking();
            if (_ui.SourceLabel != null) _ui.SourceLabel.Text = text;
            if (hasSpeak) speak.Allowed = english;
        }

        private void SetResultVisible(bool visible)
        {
            if (_ui.ResultPanel != null) _ui.ResultPanel.Visible = visible;
        }

        private void SetHint(string text, Color color) => TranslationLabels.Set(_ui.HintLabel, text, color);

        private void SetResult(string result, Color resultColor, string detail, Color detailColor)
        {
            TranslationLabels.Set(_ui.ResultLabel, result, resultColor);
            TranslationLabels.Set(_ui.SolutionLabel, detail, detailColor);
        }
    }
}
