using Godot;
using G3MM4.Game.Shared;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Every <see cref="ScanInterval"/> seconds, finds visible world labels and
    /// gives each one a "Traducir" hover button (<see cref="TranslateButtonScene"/>)
    /// that sends its text to the decoder.
    /// </summary>
    [GlobalClass]
    public partial class TranslatableTextBinder : Node
    {
        [Export] public TranslationGameUI TranslationUi { get; set; }
        [Export] public float ScanInterval { get; set; } = 0.5f;
        [Export] public int MinimumCharacters { get; set; } = 8;
        [Export] public PackedScene TranslateButtonScene { get; set; }

        private double _nextScanTime;

        public void Configure(TranslationGameUI translationUi) => TranslationUi = translationUi;

        public override void _Process(double delta)
        {
            if (TranslationUi == null || !IsInstanceValid(TranslationUi))
                TranslationUi = GetTree().GetFirstNodeInGroup(TranslationGameUI.Group) as TranslationGameUI;

            double now = Time.GetTicksMsec() / 1000.0;
            if (TranslationUi == null || now < _nextScanTime)
                return;

            _nextScanTime = now + Mathf.Max(0.1f, ScanInterval);
            BindVisibleTexts(GetTree().Root);
        }

        private void BindVisibleTexts(Node node)
        {
            foreach (Node child in NodeChildren.Of(node))
            {
                if (child is Control label && (child is Label || child is RichTextLabel) && CanBind(label))
                    EnsureButton(label);
                BindVisibleTexts(child);
            }
        }

        private void EnsureButton(Control label)
        {
            if (TranslateButtonScene == null) return;
            var button = label.GetNodeOrNull<TranslatableTextButton>(TranslatableTextButton.ButtonName);
            if (button == null)
            {
                button = TranslateButtonScene.Instantiate<TranslatableTextButton>();
                button.Name = TranslatableTextButton.ButtonName;
                label.AddChild(button);
            }
            button.Configure(TranslationUi);
        }

        private bool CanBind(Control label)
        {
            if (!label.IsVisibleInTree())
                return false;

            if (TranslationUi != null && TranslationUi.IsAncestorOf(label))
                return false;

            for (Node n = label.GetParent(); n != null; n = n.GetParent())
            {
                if (n is BaseButton || n is LineEdit || n is TextEdit || n is WordTile || n is WordDropZone
                    || n.IsInGroup(WordTile.DragPreviewGroup))
                    return false;
            }

            string text = TranslatableTextButton.TextOf(label);
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < MinimumCharacters)
                return false;

            return !text.StartsWith("//");
        }
    }
}
