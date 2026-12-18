using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>Buttons, hotkeys and the world-text binder of the decoder, kept apart from its puzzle flow.</summary>
    public partial class TranslationGameUI
    {
        private const string TranslateButtonScenePath = "res://Scenes/UI/TranslateButton.tscn";
        private const string SpeakButtonScenePath = "res://Scenes/UI/SpeakButton.tscn";

        /// <summary>
        /// Hides the decoder and drops what it was doing: a request still running is orphaned (its
        /// reply is ignored), the board, the tracer and the round are cleared.
        /// </summary>
        public void Close()
        {
            _request++;
            _pending = null;
            _cts?.Cancel();
            _tracer.Stop();
            _round.Abandon();
            _board?.Clear();
            if (_board != null) _board.Interactive = false;
            _view?.Reset();
            SourceSpeakButton?.StopIfSpeaking();
            SetVisible(false);
        }

        private void ConnectButtons()
        {
            if (CheckBtn != null) CheckBtn.Pressed += OnCheck;
            if (NewBtn != null) NewBtn.Pressed += OnNewPuzzle;
            if (ResultNewBtn != null) ResultNewBtn.Pressed += OnNewPuzzle;
            if (RetryBtn != null) RetryBtn.Pressed += OnRetry;
            if (CloseBtn != null) CloseBtn.Pressed += Close;
            if (ResultCloseBtn != null) ResultCloseBtn.Pressed += Close;
        }

        private void DisconnectButtons()
        {
            if (CheckBtn != null && IsInstanceValid(CheckBtn)) CheckBtn.Pressed -= OnCheck;
            if (NewBtn != null && IsInstanceValid(NewBtn)) NewBtn.Pressed -= OnNewPuzzle;
            if (ResultNewBtn != null && IsInstanceValid(ResultNewBtn)) ResultNewBtn.Pressed -= OnNewPuzzle;
            if (RetryBtn != null && IsInstanceValid(RetryBtn)) RetryBtn.Pressed -= OnRetry;
            if (CloseBtn != null && IsInstanceValid(CloseBtn)) CloseBtn.Pressed -= Close;
            if (ResultCloseBtn != null && IsInstanceValid(ResultCloseBtn)) ResultCloseBtn.Pressed -= Close;
        }

        // Escape is read before every _UnhandledInput: the decoder sits above the panel that
        // opened it, so it must close first instead of that panel closing underneath.
        public override void _ShortcutInput(InputEvent e)
        {
            if (!e.IsActionPressed(CloseAction) || !_visibility.IsCanvasActive) return;
            Close();
            GetViewport().SetInputAsHandled();
        }

        public override void _UnhandledInput(InputEvent e)
        {
            if (e.IsActionPressed(NewPuzzleAction) && ShouldHandleNewPuzzleHotkey())
            {
                OnNewPuzzle();
                GetViewport().SetInputAsHandled();
            }
        }

        private void EnsureTextBinder()
        {
            TranslatableTextBinder binder = null;
            foreach (Node child in NodeChildren.Of(this))
                if (child is TranslatableTextBinder b) binder = b;
            if (binder == null)
            {
                // The button is a scene, so the fallback has to load it to do anything.
                binder = new TranslatableTextBinder
                {
                    Name = nameof(TranslatableTextBinder),
                    TranslateButtonScene = GD.Load<PackedScene>(TranslateButtonScenePath),
                    SpeakButtonScene = GD.Load<PackedScene>(SpeakButtonScenePath),
                };
                AddChild(binder);
            }
            binder.Configure(this);
        }

        private bool ShouldHandleNewPuzzleHotkey() =>
            IsInsideTree() && _visibility.IsCanvasActive && !TranslationCanvasVisibility.IsTextInputFocused(GetViewport());
    }
}
