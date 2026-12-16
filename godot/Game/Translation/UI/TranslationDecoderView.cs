using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// The decoder's labels, buttons and result overlay: every text and colour
    /// change of <see cref="TranslationGameUI"/>, kept apart from the puzzle flow.
    /// World-facing decoder text stays in English, as in Unity.
    /// </summary>
    public sealed class TranslationDecoderView
    {
        private readonly TranslationGameUI _ui;

        public TranslationDecoderView(TranslationGameUI ui) => _ui = ui;

        public void Reset(string newPuzzleKey)
        {
            SetResultVisible(false);
            SetCheckEnabled(false);
            SetSource("READY FOR INTERCEPT");
            if (_ui.StatusLabel != null) _ui.StatusLabel.Text = $"Press {newPuzzleKey} to begin";
            if (_ui.TracerBar != null) _ui.TracerBar.Value = 1f;
        }

        public void ShowLoading()
        {
            SetResultVisible(false);
            SetCheckEnabled(false);
            SetSource("...");
            SetStatus("Decrypting intercepted transmission...", TranslationLabels.Cyan);
        }

        public void ShowPuzzle(TranslationPuzzle puzzle)
        {
            SetSource(puzzle.source_text ?? "???");
            SetStatus("Assemble the translation before trace complete", Colors.White);
        }

        public void SetStatus(string text, Color color) => TranslationLabels.Set(_ui.StatusLabel, text, color);

        public void SetCheckEnabled(bool enabled)
        {
            if (_ui.CheckBtn != null) _ui.CheckBtn.Disabled = !enabled;
        }

        public void ShowDecodeResult(bool allCorrect, string[] correctWords)
        {
            if (_ui.ResultPanel == null) return;
            SetResultVisible(true);
            string solution = correctWords != null ? string.Join(" ", correctWords) : "";
            if (allCorrect) SetResult("TRANSMISSION DECODED", TranslationLabels.Green, "");
            else SetResult("DECRYPTION FAILED", TranslationLabels.Red, $"Correct: {solution}");
        }

        public void ShowTimeout()
        {
            SetCheckEnabled(false);
            SetResultVisible(true);
            SetResult("ENCRYPTION TRACED - FAILED", TranslationLabels.Red, "Location compromised. Reset required.");
        }

        private void SetSource(string text)
        {
            if (_ui.SourceLabel != null) _ui.SourceLabel.Text = text;
        }

        private void SetResultVisible(bool visible)
        {
            if (_ui.ResultPanel != null) _ui.ResultPanel.Visible = visible;
        }

        private void SetResult(string result, Color resultColor, string solution)
        {
            TranslationLabels.Set(_ui.ResultLabel, result, resultColor);
            TranslationLabels.Set(_ui.SolutionLabel, solution, TranslationLabels.Gray);
        }
    }
}
