using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>Hotkeys and the world-text binder of the decoder, kept apart from its puzzle flow.</summary>
    public partial class TranslationGameUI
    {
        private const string TranslateButtonScenePath = "res://Scenes/UI/TranslateButton.tscn";

        public override void _UnhandledInput(InputEvent e)
        {
            if (e.IsActionPressed(CloseAction) && _visibility.IsVisible)
            {
                SetVisible(false);
                GetViewport().SetInputAsHandled();
            }
            else if (e.IsActionPressed(NewPuzzleAction) && ShouldHandleNewPuzzleHotkey())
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
                // Unity's AddComponent fallback worked because it built its button in code;
                // here the button is a scene, so the fallback has to load it to do anything.
                binder = new TranslatableTextBinder
                {
                    Name = nameof(TranslatableTextBinder),
                    TranslateButtonScene = GD.Load<PackedScene>(TranslateButtonScenePath),
                };
                AddChild(binder);
            }
            binder.Configure(this);
        }

        private bool ShouldHandleNewPuzzleHotkey() =>
            IsInsideTree() && _visibility.IsCanvasActive && !TranslationCanvasVisibility.IsTextInputFocused(GetViewport());
    }
}
