using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// The "Traducir" button a <see cref="TranslatableTextBinder"/> puts on a
    /// world label (instanced from its scene, never built in code). Shows while
    /// the pointer is over the label and sends the label's text to the decoder.
    /// </summary>
    [GlobalClass]
    public partial class TranslatableTextButton : Button
    {
        public const string ButtonName = "TranslateButton";

        [Export] public TranslationGameUI TranslationUi { get; set; }

        private Control _label;

        public void Configure(TranslationGameUI translationUi) => TranslationUi = translationUi;

        public static string TextOf(Control label) => label switch
        {
            Label l => l.Text,
            RichTextLabel r => r.GetParsedText(),
            _ => ""
        };

        public override void _Ready() => Visible = false;

        public override void _EnterTree()
        {
            _label = GetParent() as Control;
            Pressed += OnTranslateClicked;
            MouseExited += OnPointerExit;
            if (_label != null)
            {
                // Unity set raycastTarget so the label receives hover.
                if (_label.MouseFilter == MouseFilterEnum.Ignore) _label.MouseFilter = MouseFilterEnum.Pass;
                _label.MouseEntered += OnPointerEnter;
                _label.MouseExited += OnPointerExit;
            }
        }

        public override void _ExitTree()
        {
            Pressed -= OnTranslateClicked;
            MouseExited -= OnPointerExit;
            if (_label != null && IsInstanceValid(_label))
            {
                _label.MouseEntered -= OnPointerEnter;
                _label.MouseExited -= OnPointerExit;
            }
        }

        private void OnPointerEnter() => Visible = true;

        // Moving from the label onto this button is not leaving it.
        private void OnPointerExit()
        {
            Vector2 mouse = GetGlobalMousePosition();
            bool over = (_label != null && _label.GetGlobalRect().HasPoint(mouse)) || (Visible && GetGlobalRect().HasPoint(mouse));
            if (!over) Visible = false;
        }

        private void OnTranslateClicked()
        {
            if (TranslationUi == null || !IsInstanceValid(TranslationUi))
                TranslationUi = GetTree().GetFirstNodeInGroup(TranslationGameUI.Group) as TranslationGameUI;

            if (TranslationUi == null || _label == null)
                return;

            string sourceText = TextOf(_label);
            if (string.IsNullOrWhiteSpace(sourceText))
                return;

            Visible = false;
            TranslationUi.TranslateText(sourceText);
        }
    }
}
