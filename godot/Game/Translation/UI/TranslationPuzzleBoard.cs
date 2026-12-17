using System;
using System.Collections.Generic;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// The decoder's board for one puzzle: a <see cref="WordSlot"/> per answer word and the
    /// shuffled answer and distractor tiles in the bank. Moving tiles between slots and the bank
    /// (drops, swaps, taps, the hint's reveal) is in <c>TranslationPuzzleBoard.Moves.cs</c>.
    /// Not a node: owned by <see cref="TranslationGameUI"/>.
    /// </summary>
    public sealed partial class TranslationPuzzleBoard
    {
        private static readonly Random Rng = new();

        private readonly WordDropZone _bankZone;
        private readonly Control _slotsZone;
        private readonly PackedScene _wordTileScene;
        private readonly PackedScene _wordSlotScene;
        private readonly List<WordSlot> _slots = new();
        private readonly List<WordTile> _tiles = new();

        public TranslationPuzzleBoard(WordDropZone bankZone, Control slotsZone, PackedScene wordTileScene, PackedScene wordSlotScene)
        {
            _bankZone = bankZone;
            _slotsZone = slotsZone;
            _wordTileScene = wordTileScene;
            _wordSlotScene = wordSlotScene;
        }

        /// <summary>The answer slots, in order.</summary>
        public IReadOnlyList<WordSlot> Slots => _slots;

        public void Clear()
        {
            foreach (var tile in _tiles)
                if (GodotObject.IsInstanceValid(tile)) tile.Tapped -= OnTileTapped;
            _tiles.Clear();
            _bankZone?.Clear();
            foreach (var slot in _slots)
            {
                if (!GodotObject.IsInstanceValid(slot)) continue;
                slot.TileDropped -= OnTileDropped;
                slot.GetParent()?.RemoveChild(slot);
                slot.QueueFree();
            }
            _slots.Clear();
        }

        public void Show(TranslationPuzzle puzzle)
        {
            PopulateAnswerSlots(puzzle);
            PopulateWordBank(puzzle);
        }

        /// <summary>The word in each slot, in order; an empty slot gives an empty string.</summary>
        public List<string> AnswerWords()
        {
            var words = new List<string>();
            foreach (var slot in _slots) words.Add(slot.Word);
            return words;
        }

        /// <summary>The round is over: every tile shows its verdict and locks (bank tiles are right when left out).</summary>
        public void PaintFinal(bool[] matches, IReadOnlyList<string> correct)
        {
            for (int i = 0; i < _slots.Count; i++)
                _slots[i].Tile?.ShowResult(i < matches.Length && matches[i]);
            if (_bankZone == null) return;
            var tiles = _bankZone.GetTiles();
            bool[] bank = TranslationAnswerCheck.BankMatches(_bankZone.GetOrderedWords(), correct);
            for (int i = 0; i < tiles.Count; i++) tiles[i].ShowResult(bank[i]);
        }

        private void PopulateAnswerSlots(TranslationPuzzle puzzle)
        {
            if (_slotsZone == null || _wordSlotScene == null || puzzle.correct_words == null) return;
            for (int i = 0; i < puzzle.correct_words.Length; i++)
            {
                var slot = _wordSlotScene.Instantiate<WordSlot>();
                slot.Name = $"Slot{i + 1}";
                slot.TileDropped += OnTileDropped;
                _slotsZone.AddChild(slot);
                _slots.Add(slot);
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
                tile.Tapped += OnTileTapped;
                _tiles.Add(tile);
            }
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
