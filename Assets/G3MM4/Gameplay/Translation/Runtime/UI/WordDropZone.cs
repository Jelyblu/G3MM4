using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Translation.Runtime.UI
{
    /// <summary>
    /// Generic drop zone used for both the answer strip and the word bank.
    /// Accepts <see cref="WordTile"/> objects dragged onto it.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class WordDropZone : MonoBehaviour, IDropHandler
    {
        public void OnDrop(PointerEventData eventData)
        {
            var tile = eventData.pointerDrag?.GetComponent<WordTile>();
            if (tile == null) return;

            int idx = GetInsertIndex(eventData.position);
            tile.AcceptDrop(transform, idx);
        }

        public List<string> GetOrderedWords()
        {
            var words = new List<string>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var tile = transform.GetChild(i).GetComponent<WordTile>();
                if (tile != null) words.Add(tile.Word);
            }
            return words;
        }

        public List<WordTile> GetTiles()
        {
            var tiles = new List<WordTile>();
            for (int i = 0; i < transform.childCount; i++)
            {
                var tile = transform.GetChild(i).GetComponent<WordTile>();
                if (tile != null) tiles.Add(tile);
            }
            return tiles;
        }

        public void Clear()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);
        }

        private int GetInsertIndex(Vector2 screenPos)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var childPos = (transform.GetChild(i) as RectTransform).position;
                if (screenPos.x < childPos.x)
                    return i;
            }
            return transform.childCount;
        }
    }
}
