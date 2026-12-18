using System;
using System.Collections.Generic;
using G3MM4.Game.Speech.Data;
using G3MM4.Game.Translation.UI;
using G3MM4.Game.Shared.UI;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// Owns the chat bubble stream inside the interrogation UI.
    /// Coordinates instantiation and scroll-to-bottom. Not a node — driven by
    /// <see cref="InterrogationGameUI"/>, which supplies the references.
    /// The scroll waits for the scroll bar to learn the new content height.
    /// The pending-reply indicator is a node of the content wired in the scene; it is moved below
    /// the last bubble while the NPC's answer is generated and is never freed by <see cref="Clear"/>.
    /// </summary>
    public sealed class InterrogationChatView
    {
        private readonly PackedScene _bubbleScene;
        private readonly Container _content;
        private readonly ScrollContainer _scroll;
        private readonly ThinkingIndicator _pending;
        private readonly List<ChatBubble> _bubbles = new List<ChatBubble>();
        private bool _scrollPending;

        public InterrogationChatView(PackedScene bubbleScene, Container content, ScrollContainer scroll,
            ThinkingIndicator pending)
        {
            _bubbleScene = bubbleScene;
            _content = content;
            _scroll = scroll;
            _pending = pending;
            if (_scroll != null) _scroll.GetVScrollBar().Changed += OnScrollRangeChanged;
        }

        public IReadOnlyList<ChatBubble> Bubbles => _bubbles;

        /// <summary>Who speaks a bubble of each role, so «Escuchar» reads it in that voice; null or a null answer is the default voice.</summary>
        public Func<ChatBubble.Role, VoiceProfile> VoiceOf { get; set; }

        /// <summary>
        /// Add a bubble in the given role; returns the instance or null if not configured.
        /// <paramref name="playerLanguage"/>: G3MM4's internal Spanish line, so no «Traducir» or «Escuchar» (GDD §3).
        /// </summary>
        public ChatBubble Add(ChatBubble.Role role, string text, bool playerLanguage = false)
        {
            if (_bubbleScene == null || _content == null || !GodotObject.IsInstanceValid(_content))
            {
                GD.PushError("[InterrogationChatView] Chat bubble scene or content reference is missing.");
                return null;
            }

            var bubble = _bubbleScene.Instantiate<ChatBubble>();
            if (playerLanguage) bubble.AddToGroup(TranslatableTextBinder.PlayerLanguageGroup);
            _content.AddChild(bubble);
            bubble.Visible = true;
            bubble.Setup(role, text, playerLanguage ? null : VoiceOf?.Invoke(role));
            _bubbles.Add(bubble);

            _scrollPending = true;
            ScrollToBottom();
            return bubble;
        }

        /// <summary>Shows the pending-reply line under the last bubble, naming who is about to answer.</summary>
        public void ShowPending(string speaker)
        {
            if (_pending == null || !GodotObject.IsInstanceValid(_pending)) return;
            if (_pending.GetParent() == _content) _content.MoveChild(_pending, -1);
            _pending.ShowWaiting(speaker);
            _scrollPending = true;
            ScrollToBottom();
        }

        public void HidePending() => ThinkingIndicator.HideIfAlive(_pending);

        public void Clear()
        {
            HidePending();
            foreach (var bubble in _bubbles)
                if (GodotObject.IsInstanceValid(bubble)) bubble.QueueFree();
            _bubbles.Clear();
        }

        private void OnScrollRangeChanged()
        {
            if (!_scrollPending) return;
            _scrollPending = false;
            ScrollToBottom();
        }

        private void ScrollToBottom()
        {
            if (_scroll == null || !GodotObject.IsInstanceValid(_scroll)) return;
            var bar = _scroll.GetVScrollBar();
            _scroll.ScrollVertical = (int)bar.MaxValue;
        }
    }
}
