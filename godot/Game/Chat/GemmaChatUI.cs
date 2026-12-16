using System;
using System.Collections.Generic;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Chat
{
    /// <summary>
    /// Minimal mobile-friendly chat UI. The layout lives in Scenes/UI/GemmaChat.tscn (Unity built
    /// it from code); each message is an instance of <see cref="BubbleScene"/>.
    /// </summary>
    public partial class GemmaChatUI : CanvasLayer
    {
        /// <summary>Fired when the user submits a message.</summary>
        public event Action<string> OnUserSubmit;

        /// <summary>Fired when the user taps the stop button during generation.</summary>
        public event Action OnStopRequested;

        [ExportGroup("Colors")]
        [Export] public Color UserBubbleColor { get; set; } = new Color(0.20f, 0.60f, 0.86f, 1f);
        [Export] public Color BotBubbleColor { get; set; } = new Color(0.22f, 0.22f, 0.24f, 1f);

        [ExportGroup("Nodes")]
        [Export] public PackedScene BubbleScene { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public ScrollContainer ScrollView { get; set; }
        [Export] public VBoxContainer Content { get; set; }
        [Export] public TextEdit InputField { get; set; }
        [Export] public Button SendButton { get; set; }
        [Export] public Button StopButton { get; set; }

        private readonly List<MessageEntry> _messages = new List<MessageEntry>();

        // Connected on entering the tree, not in _Ready, so a reparent keeps the buttons working.
        public override void _EnterTree()
        {
            SendButton.Pressed += OnSendClicked;
            StopButton.Pressed += OnStopClicked;
        }

        public override void _ExitTree()
        {
            SendButton.Pressed -= OnSendClicked;
            StopButton.Pressed -= OnStopClicked;
        }

        /// <summary>Adds a message bubble and returns its index.</summary>
        public int AddMessage(ChatRole role, string text)
        {
            var bubble = BubbleScene.Instantiate<PanelContainer>();
            bubble.Name = "Msg_" + _messages.Count;
            bubble.SelfModulate = role == ChatRole.User ? UserBubbleColor : BotBubbleColor;
            var label = bubble.GetNode<Label>("Text");
            label.Text = text;
            Content.AddChild(bubble);

            _messages.Add(new MessageEntry { Role = role, Text = text, Label = label, Bubble = bubble });
            ScrollToBottom();
            return _messages.Count - 1;
        }

        /// <summary>Appends streamed text to an existing message bubble.</summary>
        public void AppendToMessage(int index, string token)
        {
            if (index < 0 || index >= _messages.Count) return;
            var entry = _messages[index];
            entry.Text += token;
            if (IsInstanceValid(entry.Label)) entry.Label.Text = entry.Text;
            ScrollToBottom();
        }

        /// <summary>Marks a message as finished (no more tokens incoming).</summary>
        public void FinishMessage(int index) => ScrollToBottom();

        public void ClearMessages()
        {
            foreach (var m in _messages)
                if (IsInstanceValid(m.Bubble)) m.Bubble.QueueFree();
            _messages.Clear();
        }

        public void SetEngineState(ModelLoadState state, bool isGenerating)
        {
            switch (state)
            {
                case ModelLoadState.Unloaded:
                    StatusLabel.Text = "Modelo no cargado";
                    break;
                case ModelLoadState.Loading:
                    StatusLabel.Text = "Cargando modelo...";
                    break;
                case ModelLoadState.Ready:
                    StatusLabel.Text = isGenerating ? "Generando..." : "Gemma 4 lista";
                    break;
                case ModelLoadState.Failed:
                    StatusLabel.Text = "Error al cargar modelo";
                    break;
            }

            SendButton.Visible = !isGenerating;
            StopButton.Visible = isGenerating;
            InputField.Editable = state == ModelLoadState.Ready && !isGenerating;
        }

        private void OnSendClicked()
        {
            string text = InputField.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;
            InputField.Text = "";
            OnUserSubmit?.Invoke(text);
        }

        private void OnStopClicked() => OnStopRequested?.Invoke();

        // The new text is laid out next frame; scroll after that, as Unity forced a canvas update first.
        private void ScrollToBottom() => Callable.From(ScrollToEnd).CallDeferred();

        private void ScrollToEnd()
        {
            if (IsInstanceValid(ScrollView))
                ScrollView.ScrollVertical = (int)ScrollView.GetVScrollBar().MaxValue;
        }

        private sealed class MessageEntry
        {
            public ChatRole Role;
            public string Text;
            public Label Label;
            public PanelContainer Bubble;
        }
    }
}
