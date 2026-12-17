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

        private const string MoveTip = "Toca un fragmento para colocarlo o devolverlo al banco; arrástralo para cambiarlo de casilla.";

        private readonly TranslationGameUI _ui;

        public TranslationDecoderView(TranslationGameUI ui) => _ui = ui;

        public void Reset()
        {
            SetWaiting(false);
            SetResultVisible(false);
            SetCheckEnabled(false);
            SetNewEnabled(true);
            SetSource("SIN SEÑAL");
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
            SetSource(string.Empty);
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
            SetSource("SIN SEÑAL");
            SetStatus(message, TranslationLabels.Yellow);
        }

        public void ShowPuzzle(TranslationPuzzle puzzle, TranslationDirection direction)
        {
            SetWaiting(false);
            SetResultVisible(false);
            SetNewEnabled(true);
            SetSource(puzzle.source_text ?? "???");
            SetCaption(direction);
            SetStatus(direction == TranslationDirection.SpanishToEnglish
                ? "Arma la frase en inglés antes de que te rastreen"
                : "Arma la traducción antes de que te rastreen", Body);
            SetHint(MoveTip, Tip);
        }

        /// <summary>DESCIFRAR with empty slots: nothing was spent, say what is missing.</summary>
        public void ShowIncomplete(int missing) =>
            SetStatus(missing == 1 ? "Falta 1 fragmento por colocar" : $"Faltan {missing} fragmentos por colocar", TranslationLabels.Yellow);

        /// <summary>A wrong DESCIFRAR with attempts left: what the board now shows and how many tries remain.</summary>
        public void ShowHint(TranslationDecoderCheck check)
        {
            string marks = check.RightWordsWrongOrder
                ? "Tus fragmentos son los correctos, pero el cristal dañado solo reconoce el orden de la señal original. Los verdes ya están en su sitio."
                : "El cuervo fija en verde los fragmentos que encajan. Los rojos no van ahí: muévelos.";
            string reveal = check.RevealIndex >= 0 ? " Además rescata un fragmento de la Lengua Ancestral y lo fija en su casilla." : "";
            SetHint(marks + reveal, Gold);
            SetStatus(check.AttemptsLeft == 1
                ? "Descifrado incompleto · último intento antes de perder la señal"
                : $"Descifrado incompleto · quedan {check.AttemptsLeft} intentos", TranslationLabels.Yellow);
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
            SetNewEnabled(true);
            string solution = round.Puzzle?.correct_words != null ? string.Join(" ", round.Puzzle.correct_words) : "";
            switch (round.Phase)
            {
                case TranslationDecoderPhase.Decoded:
                    SetResult("SEÑAL DESCIFRADA", Success, solution, Gold);
                    SetStatus("Transmisión descifrada", Success);
                    break;
                case TranslationDecoderPhase.WrongAnswer:
                    // The check compares with one translation: a valid order of the right words is not called wrong.
                    SetResult("SEÑAL PERDIDA", Failure, rightWordsWrongOrder
                        ? $"Tu orden también puede valer en español, pero el cristal esperaba: {solution}"
                        : $"Traducción correcta: {solution}", Body);
                    SetStatus("El cristal no pudo fijar la señal", Failure);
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

        private void SetSource(string text)
        {
            if (_ui.SourceLabel != null) _ui.SourceLabel.Text = text;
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
