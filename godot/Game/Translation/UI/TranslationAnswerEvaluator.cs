using System.Collections.Generic;
using G3MM4.Translation;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Checks a completed translation puzzle with <see cref="TranslationAnswerCheck"/>
    /// and colours the tiles in both zones as a side effect.
    /// </summary>
    public static class TranslationAnswerEvaluator
    {
        public static bool Evaluate(TranslationPuzzle puzzle, WordDropZone answerZone, WordDropZone bankZone)
        {
            if (puzzle?.correct_words == null || answerZone == null)
                return false;

            var correctWords = new List<string>(puzzle.correct_words);
            bool allCorrect = TranslationAnswerCheck.IsAnswerCorrect(answerZone.GetOrderedWords(), correctWords);
            Paint(answerZone, TranslationAnswerCheck.AnswerMatches(answerZone.GetOrderedWords(), correctWords));

            if (bankZone != null)
                Paint(bankZone, TranslationAnswerCheck.BankMatches(bankZone.GetOrderedWords(), correctWords));

            return allCorrect;
        }

        private static void Paint(WordDropZone zone, bool[] flags)
        {
            var tiles = zone.GetTiles();
            for (int i = 0; i < tiles.Count; i++)
                tiles[i].ShowResult(i < flags.Length && flags[i]);
        }
    }
}
