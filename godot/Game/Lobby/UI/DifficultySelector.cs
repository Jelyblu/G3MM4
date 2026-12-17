using G3MM4.Interrogation;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// Three buttons in the Lobby that set how much help the player gets in interrogations. A node of
    /// the Lobby scene that looks up the <see cref="LobbyController"/> autoload, never part of it.
    /// </summary>
    [GlobalClass]
    public partial class DifficultySelector : Node
    {
        [Export] public BaseButton EasyButton { get; set; }
        [Export] public BaseButton MediumButton { get; set; }
        [Export] public BaseButton HardButton { get; set; }
        /// <summary>Optional line that explains the selected level.</summary>
        [Export] public Label DescriptionLabel { get; set; }

        [Export] public string EasyDescription { get; set; } = "FÁCIL — Gemma te propone tres frases y eliges una. Solo una es buena.";
        [Export] public string MediumDescription { get; set; } = "MEDIO — Armas tu frase tocando palabras de un banco.";
        [Export] public string HardDescription { get; set; } = "DIFÍCIL — Chat libre: escribes tú todo en inglés.";

        [ExportGroup("Frames")]
        /// <summary>Each button's frame image (Unity's Button.targetGraphic), repainted on selection.</summary>
        [Export] public Shared.UI.SlicedImage EasyFrame { get; set; }
        [Export] public Shared.UI.SlicedImage MediumFrame { get; set; }
        [Export] public Shared.UI.SlicedImage HardFrame { get; set; }
        /// <summary>Region of Botones.png for the chosen level (gold frame, like the Lobby's highlight).</summary>
        [Export] public Rect2 SelectedRegion { get; set; } = new(31, 414, 1024, 271);
        [Export] public Vector4I SelectedBorder { get; set; } = new(136, 91, 132, 92);
        /// <summary>Region of Botones.png for the other levels (cyan frame).</summary>
        [Export] public Rect2 IdleRegion { get; set; } = new(31, 104, 1024, 270);
        [Export] public Vector4I IdleBorder { get; set; } = new(139, 96, 139, 99);
        [Export] public Color SelectedColor { get; set; } = Colors.White;
        [Export] public Color IdleColor { get; set; } = new(0.55f, 0.6f, 0.7f, 1f);

        private LobbyController _controller;

        public override void _EnterTree()
        {
            if (EasyButton != null) EasyButton.Pressed += SelectEasy;
            if (MediumButton != null) MediumButton.Pressed += SelectMedium;
            if (HardButton != null) HardButton.Pressed += SelectHard;
            Bind();
        }

        public override void _ExitTree()
        {
            if (EasyButton != null && IsInstanceValid(EasyButton)) EasyButton.Pressed -= SelectEasy;
            if (MediumButton != null && IsInstanceValid(MediumButton)) MediumButton.Pressed -= SelectMedium;
            if (HardButton != null && IsInstanceValid(HardButton)) HardButton.Pressed -= SelectHard;
            if (_controller != null && IsInstanceValid(_controller)) _controller.StateChanged -= OnStateChanged;
            _controller = null;
        }

        public override void _Ready() => Bind();

        private void Bind()
        {
            if (_controller == null)
            {
                _controller = LobbyController.Resolve(this);
                if (_controller != null) _controller.StateChanged += OnStateChanged;
            }
            Refresh();
        }

        private void SelectEasy() => Select(InterrogationDifficulty.Easy);
        private void SelectMedium() => Select(InterrogationDifficulty.Medium);
        private void SelectHard() => Select(InterrogationDifficulty.Hard);

        private void Select(InterrogationDifficulty difficulty)
        {
            Bind();
            if (_controller == null) return;
            _controller.SetInterrogationDifficulty(difficulty);
            Refresh();
        }

        private void OnStateChanged(LobbyState _) => Refresh();

        private void Refresh()
        {
            var current = _controller != null && _controller.State != null
                ? _controller.State.interrogationDifficulty
                : InterrogationDifficulty.Hard;

            Paint(EasyFrame, current == InterrogationDifficulty.Easy);
            Paint(MediumFrame, current == InterrogationDifficulty.Medium);
            Paint(HardFrame, current == InterrogationDifficulty.Hard);

            if (DescriptionLabel != null && IsInstanceValid(DescriptionLabel))
                DescriptionLabel.Text = current switch
                {
                    InterrogationDifficulty.Easy => EasyDescription,
                    InterrogationDifficulty.Medium => MediumDescription,
                    _ => HardDescription
                };
        }

        private void Paint(Shared.UI.SlicedImage frame, bool selected)
        {
            if (frame == null || !IsInstanceValid(frame)) return;
            Shared.UI.ButtonColorTint.SetImageColor(frame, selected ? SelectedColor : IdleColor);
            frame.Region = selected ? SelectedRegion : IdleRegion;
            frame.Border = selected ? SelectedBorder : IdleBorder;
        }
    }
}
