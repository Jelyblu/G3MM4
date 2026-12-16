using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Interrogation.Runtime.UI
{
    /// <summary>
    /// Owns the chat bubble stream inside the interrogation UI.
    /// Coordinates instantiation, layout rebuild, and scroll-to-bottom.
    /// Not a MonoBehaviour — driven by <see cref="InterrogationGameUI"/>
    /// which supplies references and calls it from Awake.
    /// </summary>
    public sealed class InterrogationChatView
    {
        private readonly ChatBubble _prefab;
        private readonly RectTransform _content;
        private readonly ScrollRect _scroll;
        private readonly MonoBehaviour _coroutineHost;
        private readonly List<ChatBubble> _bubbles = new List<ChatBubble>();

        public InterrogationChatView(
            ChatBubble prefab, RectTransform content, ScrollRect scroll, MonoBehaviour coroutineHost)
        {
            _prefab = prefab;
            _content = content;
            _scroll = scroll;
            _coroutineHost = coroutineHost;
        }

        /// <summary>Add a bubble in the given role; returns the instance or null if not configured.</summary>
        public ChatBubble Add(ChatBubble.Role role, string text)
        {
            if (_prefab == null || _content == null)
            {
                Debug.LogError("[InterrogationChatView] Chat bubble prefab or content reference is missing.");
                return null;
            }

            var bubble = Object.Instantiate(_prefab, _content);
            bubble.gameObject.SetActive(true);
            bubble.Setup(role, text);
            _bubbles.Add(bubble);

            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            Canvas.ForceUpdateCanvases();
            ScrollToBottom();

            if (_coroutineHost != null && _coroutineHost.isActiveAndEnabled)
                _coroutineHost.StartCoroutine(ScrollToBottomNextFrame());

            return bubble;
        }

        public void Clear()
        {
            for (int i = 0; i < _bubbles.Count; i++)
                if (_bubbles[i] != null) Object.Destroy(_bubbles[i].gameObject);
            _bubbles.Clear();
        }

        private void ScrollToBottom()
        {
            if (_scroll != null) _scroll.verticalNormalizedPosition = 0f;
        }

        private IEnumerator ScrollToBottomNextFrame()
        {
            yield return null;
            if (_content != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            Canvas.ForceUpdateCanvases();
            ScrollToBottom();
        }
    }
}
