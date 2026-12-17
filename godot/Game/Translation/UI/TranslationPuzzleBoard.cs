using System;
using System.Collections.Generic;
using G3MM4.Translation;
using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Fills the decoder for one puzzle: an empty slot per answer word behind
    /// the answer strip, and the shuffled answer and distractor tiles in the bank.
    /// Not a node: owned by <see cref="TranslationGameUI"/>.
    /// </summary>
    public sealed class TranslationPuzzleBoard
    {
        private static readonly Random Rng = new();

        private readonly WordDropZone _answerZone;
        private readonly WordDropZone _bankZone;
        private readonly Control _answerSlotsZone;
        private readonly PackedScene _wordTileScene;
        private readonly PackedScene _wordSlotScene;

        public TranslationPuzzleBoard(WordDropZone answerZone, WordDropZone bankZone, Control answerSlotsZone,
            PackedScene wordTileScene, PackedScene wordSlotScene)
        {
            _answerZone = answerZone;
            _bankZone = bankZone;
            _answerSlotsZone = answerSlotsZone;
            _wordTileScene = wordTileScene;
            _wordSlotScene = wordSlotScene;
        }

        public void Clear()
        {
            _answerZone?.Clear();
            _bankZone?.Clear();
            ClearSlots();
        }

        public void Show(TranslationPuzzle puzzle)
        {
            PopulateAnswerSlots(puzzle);
            PopulateWordBank(puzzle);
        }

        private void PopulateAnswerSlots(TranslationPuzzle puzzle)
        {
            if (_answerSlotsZone == null || _wordSlotScene == null || puzzle.correct_words == null)
                return;

            ClearSlots();
            for (int i = 0; i < puzzle.correct_words.Length; i++)
                _answerSlotsZone.AddChild(_wordSlotScene.Instantiate());
        }

        private void ClearSlots()
        {
            if (_answerSlotsZone == null) return;
            foreach (Node child in NodeChildren.Of(_answerSlotsZone))
            {
                _answerSlotsZone.RemoveChild(child);
                child.QueueFree();
            }
        }

        private void PopulateWordBank(TranslationPuzzle puzzle)
        {
            if (_bankZone == null) return;
            if (_wordTileScene == null)
            {
                GD.PushWarning("[TranslationGameUI] WordTile scene is missing!");
                return;
            }

            var allWords = new List<string>();
            if (puzzle.correct_words != null) allWords.AddRange(puzzle.correct_words);
            if (puzzle.distractor_words != null) allWords.AddRange(puzzle.distractor_words);
            Shuffle(allWords);

            foreach (var word in allWords)
            {
                var tile = _wordTileScene.Instantiate<WordTile>();
                _bankZone.AddChild(tile);
                tile.Setup(word);
            }
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }
    }
}
