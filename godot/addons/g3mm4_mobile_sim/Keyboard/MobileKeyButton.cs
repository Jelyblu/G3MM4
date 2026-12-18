using System;
using G3MM4.MobileSim;
using Godot;

namespace G3MM4.Addons.MobileSim.Keyboard
{
    /// <summary>
    /// One key, instanced from MobileKey.tscn. Never takes focus, so a tap leaves the text field
    /// focused, and fires on press like a phone key rather than on release like a desktop button.
    /// </summary>
    public partial class MobileKeyButton : Button
    {
        [Export] public StyleBox SpecialStyle { get; set; }
        [Export] public StyleBox EngagedStyle { get; set; }

        public event Action<MobileKey> Tapped;

        public MobileKey Key { get; private set; }

        private StyleBox _normalStyle;

        public override void _EnterTree() => Pressed += OnPressed;

        public override void _ExitTree() => Pressed -= OnPressed;

        public void Setup(MobileKey key)
        {
            Key = key;
            _normalStyle ??= GetThemeStylebox("normal");
            SizeFlagsStretchRatio = key.Width;
            Name = key.Kind == MobileKeyKind.Character ? $"Key_{(int)key.Text[0]:X}" : $"Key_{key.Kind}";
        }

        public void Refresh(MobileKeyboardState state, MobileKeyLabels labels)
        {
            Text = state.LabelFor(Key, labels);
            StyleBox style = state.IsEngaged(Key) ? EngagedStyle
                : Key.Kind != MobileKeyKind.Character && Key.Kind != MobileKeyKind.Space ? SpecialStyle
                : _normalStyle;
            if (style != null) AddThemeStyleboxOverride("normal", style);
        }

        private void OnPressed() => Tapped?.Invoke(Key);
    }
}
