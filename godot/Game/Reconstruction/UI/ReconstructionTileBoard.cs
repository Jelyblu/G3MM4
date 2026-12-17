using System.Collections.Generic;
using G3MM4.Game.Translation.UI;
using Godot;

namespace G3MM4.Game.Reconstruction.UI
{
    /// <summary>
    /// Owns the word tiles of one reconstruction: spawns them into the bank,
    /// reads the answer line, paints results and unlocks tiles for a retry.
    /// Reuses the Translation drag-and-drop tiles so both minigames feel the same.
    /// Not a node: owned by <see cref="ReconstructionGameUI"/>.
    /// </summary>
    public sealed class ReconstructionTileBoard
    {
        private readonly WordDropZone _answerZone;
        private readonly WordDropZone _bankZone;
        private readonly PackedScene _tileScene;
        private readonly List<WordTile> _tiles = new();

        public ReconstructionTileBoard(WordDropZone answerZone, WordDropZone bankZone, PackedScene tileScene)
        {
            _answerZone = answerZone;
            _bankZone = bankZone;
            _tileScene = tileScene;
        }

        /// <summary>Off while a verdict shows or the round is over: a tap then moves nothing.</summary>
        public bool Interactive { get; set; }

        public bool IsReady => _answerZone != null && _bankZone != null && _tileScene != null;

        public void Fill(IReadOnlyList<string> bankWords)
        {
            Clear();
            if (!IsReady || bankWords == null) return;

            foreach (string word in bankWords)
            {
                var tile = _tileScene.Instantiate<WordTile>();
                _bankZone.AddChild(tile);
                tile.Setup(word);
                tile.Tapped += OnTileTapped;
                _tiles.Add(tile);
            }
        }

        public List<string> AnswerWords() =>
            _answerZone != null ? _answerZone.GetOrderedWords() : new List<string>();

        public void PaintAnswer(bool[] positionMatches)
        {
            if (_answerZone == null) return;
            List<WordTile> tiles = _answerZone.GetTiles();
            for (int i = 0; i < tiles.Count; i++)
            {
                bool ok = positionMatches != null && i < positionMatches.Length && positionMatches[i];
                tiles[i].ShowResult(ok);
            }
        }

        /// <summary>Keeps every tile where it is but lets the player move it again.</summary>
        public void Unlock()
        {
            foreach (WordTile tile in AllTiles())
                tile.ResetVisual();
        }

        public void Clear()
        {
            foreach (WordTile tile in _tiles)
                if (GodotObject.IsInstanceValid(tile)) tile.Tapped -= OnTileTapped;
            _tiles.Clear();
            _answerZone?.Clear();
            _bankZone?.Clear();
        }

        // A tap moves the tile to the end of the other zone, for players without a precise drag (touch).
        private void OnTileTapped(WordTile tile)
        {
            if (!Interactive || !GodotObject.IsInstanceValid(tile)) return;
            tile.AcceptDrop(tile.GetParent() == _answerZone ? _bankZone : _answerZone);
        }

        private IEnumerable<WordTile> AllTiles()
        {
            if (_answerZone != null)
                foreach (WordTile t in _answerZone.GetTiles()) yield return t;
            if (_bankZone != null)
                foreach (WordTile t in _bankZone.GetTiles()) yield return t;
        }
    }
}
