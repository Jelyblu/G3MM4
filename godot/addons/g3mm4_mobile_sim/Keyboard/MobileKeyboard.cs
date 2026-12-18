using System;
using System.Collections.Generic;
using G3MM4.Game.Shared;
using G3MM4.MobileSim;
using Godot;

namespace G3MM4.Addons.MobileSim.Keyboard
{
    /// <summary>
    /// The on-screen keyboard (MobileKeyboard.tscn): rows instanced from the layout resource, the
    /// key logic in <see cref="MobileKeyboardState"/>, and the keys sent as real key events. It
    /// covers the bottom of the screen without resizing the game.
    /// </summary>
    public partial class MobileKeyboard : CanvasLayer
    {
        [Export] public MobileKeyboardLayout Layout { get; set; }
        [Export] public PackedScene RowScene { get; set; }
        [Export] public PackedScene KeyScene { get; set; }
        [Export] public Control Panel { get; set; }
        [Export] public Container LetterRows { get; set; }
        [Export] public Container SymbolRows { get; set; }

        /// <summary>Share of the screen height the keyboard covers; an Android keyboard in landscape takes about 45%.</summary>
        [Export(PropertyHint.Range, "0.2,0.7,0.01")] public float HeightFraction { get; set; } = 0.45f;

        public event Action HideRequested;
        /// <summary>Height the keyboard covers, in viewport units: on show, on hide (0) and when it resizes while up.</summary>
        public event Action<float> CoveredHeightChanged;

        public MobileKeyboardState State { get; } = new MobileKeyboardState();
        public bool IsShown => Panel != null && Panel.Visible;
        public float CoveredHeight => IsShown ? Panel.Size.Y : 0f;

        private readonly List<MobileKeyButton> _keys = new();
        private MobileKeyLabels _labels = new MobileKeyLabels();

        public override void _EnterTree()
        {
            foreach (var key in _keys)
                if (IsInstanceValid(key)) key.Tapped += OnKeyTapped;
            if (Panel != null) Panel.Resized += OnPanelResized;
        }

        public override void _Ready()
        {
            RequiredWire.Check(this, Panel, nameof(Panel));
            RequiredWire.Check(this, Layout, nameof(Layout));
            if (Panel == null || Layout == null) return;
            Panel.AnchorTop = 1f - HeightFraction;
            Panel.OffsetTop = 0f;
            _labels = Layout.Labels();
            BuildRows(LetterRows, Layout.LetterRows);
            BuildRows(SymbolRows, Layout.SymbolRows);
            Panel.Visible = false;
            RefreshKeys();
        }

        public override void _ExitTree()
        {
            foreach (var key in _keys)
                if (IsInstanceValid(key)) key.Tapped -= OnKeyTapped;
            if (Panel != null && IsInstanceValid(Panel)) Panel.Resized -= OnPanelResized;
        }

        public void SetShown(bool shown)
        {
            if (Panel == null || shown == Panel.Visible) return;
            if (shown) State.Reset();
            Panel.Visible = shown;
            RefreshKeys();
            CoveredHeightChanged?.Invoke(CoveredHeight);
        }

        private void OnPanelResized()
        {
            if (IsShown) CoveredHeightChanged?.Invoke(CoveredHeight);
        }

        /// <summary>The key button that types <paramref name="text"/> or is of <paramref name="kind"/>, on the visible layer.</summary>
        public MobileKeyButton FindKey(MobileKeyKind kind, string text = "")
        {
            var rows = State.Layer == MobileKeyboardLayer.Letters ? LetterRows : SymbolRows;
            foreach (var key in _keys)
                if (key.Key.Kind == kind && (kind != MobileKeyKind.Character || key.Key.Text == text) && rows.IsAncestorOf(key))
                    return key;
            return null;
        }

        private void BuildRows(Container parent, string[] rows)
        {
            if (parent == null || RowScene == null || KeyScene == null) return;
            foreach (Node child in NodeChildren.Of(parent)) { parent.RemoveChild(child); child.QueueFree(); }
            foreach (string row in rows)
            {
                var rowNode = RowScene.Instantiate<Container>();
                parent.AddChild(rowNode);
                foreach (var key in MobileKeyboardLayoutParser.ParseRow(row))
                {
                    var button = KeyScene.Instantiate<MobileKeyButton>();
                    button.Setup(key);
                    rowNode.AddChild(button);
                    button.Tapped += OnKeyTapped;
                    _keys.Add(button);
                }
            }
        }

        private void OnKeyTapped(MobileKey key)
        {
            var output = State.Press(key, Time.GetTicksMsec() / 1000.0);
            RefreshKeys();
            if (output.Kind == MobileKeyOutputKind.Hide) { HideRequested?.Invoke(); return; }
            // Deferred so the key events reach the field after this click has finished its own dispatch.
            if (output.Kind != MobileKeyOutputKind.None) Callable.From(() => MobileKeyInjector.Send(output)).CallDeferred();
        }

        private void RefreshKeys()
        {
            if (LetterRows != null) LetterRows.Visible = State.Layer == MobileKeyboardLayer.Letters;
            if (SymbolRows != null) SymbolRows.Visible = State.Layer == MobileKeyboardLayer.Symbols;
            foreach (var key in _keys) key.Refresh(State, _labels);
        }
    }
}
