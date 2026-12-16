using System.Collections.Generic;
using G3MM4.Gameplay.Translation.Runtime.UI;
using UnityEngine;

namespace G3MM4.Gameplay.Reconstruction.Runtime.UI
{
    /// <summary>
    /// Owns the word tiles of one reconstruction: spawns them into the bank,
    /// reads the answer line, paints results and unlocks tiles for a retry.
    /// Reuses the Translation drag-and-drop tiles so both minigames feel the same.
    /// Not a MonoBehaviour — owned by <see cref="ReconstructionGameUI"/>.
    /// </summary>
    public sealed class ReconstructionTileBoard
    {
        private readonly WordDropZone _answerZone;
        private readonly WordDropZone _bankZone;
        private readonly WordTile _tilePrefab;
        private readonly Canvas _canvas;

        public ReconstructionTileBoard(WordDropZone answerZone, WordDropZone bankZone, WordTile tilePrefab, Canvas canvas)
        {
            _answerZone = answerZone;
            _bankZone = bankZone;
            _tilePrefab = tilePrefab;
            _canvas = canvas;
        }

        public bool IsReady => _answerZone != null && _bankZone != null && _tilePrefab != null;

        public void Fill(IReadOnlyList<string> bankWords)
        {
            Clear();
            if (!IsReady || bankWords == null) return;

            foreach (string word in bankWords)
            {
                WordTile tile = Object.Instantiate(_tilePrefab, _bankZone.transform);
                tile.gameObject.SetActive(true);
                tile.Setup(word, _canvas);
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
            if (_answerZone != null) _answerZone.Clear();
            if (_bankZone != null) _bankZone.Clear();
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
