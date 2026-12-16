using System;
using System.Collections.Generic;
using G3MM4.Gameplay.Translation.Runtime;

namespace G3MM4.Gameplay.Translation.Runtime.UI
{
    /// <summary>
    /// Case-insensitive checker for a completed translation puzzle. Compares
    /// the player's ordered tokens against the puzzle's <c>correct_words</c>,
    /// colours the tiles in both zones, and returns whether the answer was
    /// correct. No Unity dependencies beyond <see cref="WordTile"/>.
    /// </summary>
    public static class TranslationAnswerEvaluator
    {
        /// <summary>
        /// Evaluate the answer and paint the tiles as a side effect.
        /// </summary>
        public static bool Evaluate(
            TranslationPuzzle puzzle,
            WordDropZone answerZone,
            WordDropZone bankZone)
        {
            if (puzzle?.correct_words == null || answerZone == null)
                return false;

            List<string> playerWords = answerZone.GetOrderedWords();
            var correctWords = new List<string>(puzzle.correct_words);

            bool allCorrect = IsAnswerCorrect(playerWords, correctWords);
            PaintAnswerTiles(answerZone, correctWords);

            if (bankZone != null)
                PaintRemainingBankTiles(bankZone, correctWords);

            return allCorrect;
        }

        private static bool IsAnswerCorrect(List<string> player, List<string> correct)
        {
            if (player.Count != correct.Count) return false;
            for (int i = 0; i < player.Count; i++)
            {
                if (!string.Equals(player[i], correct[i], StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }

        private static void PaintAnswerTiles(WordDropZone answerZone, List<string> correctWords)
        {
            var answerTiles = answerZone.GetTiles();
            for (int i = 0; i < answerTiles.Count; i++)
            {
                bool match = i < correctWords.Count &&
                    string.Equals(answerTiles[i].Word, correctWords[i], StringComparison.OrdinalIgnoreCase);
                answerTiles[i].ShowResult(match);
            }
        }

        private static void PaintRemainingBankTiles(WordDropZone bankZone, List<string> correctWords)
        {
            var correctSet = new HashSet<string>(correctWords, StringComparer.OrdinalIgnoreCase);
            foreach (var tile in bankZone.GetTiles())
                tile.ShowResult(!correctSet.Contains(tile.Word));
        }
    }
}
