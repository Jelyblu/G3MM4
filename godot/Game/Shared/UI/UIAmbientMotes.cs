using Godot;

namespace G3MM4.Game.Shared.UI
{
    /// <summary>
    /// Faint motes of light drifting upwards across its rect: ambient life for menu screens without a
    /// particle system. Unity spawned an Image per mote; here they are drawn directly, which is the
    /// same picture without generating UI nodes at runtime.
    /// </summary>
    [GlobalClass]
    public partial class UIAmbientMotes : Control
    {
        [Export] public Texture2D Sprite { get; set; }
        [Export] public int Count { get; set; } = 28;
        [Export] public Vector2 SizeRange { get; set; } = new(6f, 18f);
        [Export] public Vector2 SpeedRange { get; set; } = new(10f, 32f);
        [Export(PropertyHint.Range, "0,1")] public float MaxAlpha { get; set; } = 0.35f;
        [Export] public Color[] Colors { get; set; } =
        {
            new(0.75f, 0.5f, 1f), new(0.45f, 0.9f, 1f), new(1f, 0.78f, 0.36f),
        };

        private Vector2[] _positions;
        private float[] _sizes, _speed, _phase;
        private Color[] _tints;
        private UnscaledClock _clock;
        private readonly RandomNumberGenerator _random = new();

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            ProcessMode = ProcessModeEnum.Always;
            _positions = new Vector2[Count];
            _sizes = new float[Count];
            _speed = new float[Count];
            _phase = new float[Count];
            _tints = new Color[Count];
            for (int i = 0; i < Count; i++) Respawn(i, _random.Randf());
            _clock.Tick();
        }

        // heightFraction 0 is the bottom edge: Godot's Y grows downwards, Unity's upwards.
        private void Respawn(int i, float heightFraction)
        {
            _sizes[i] = _random.RandfRange(SizeRange.X, SizeRange.Y);
            _positions[i] = new Vector2(_random.RandfRange(0f, Size.X), Mathf.Lerp(Size.Y, 0f, heightFraction));
            _speed[i] = _random.RandfRange(SpeedRange.X, SpeedRange.Y);
            _phase[i] = _random.RandfRange(0f, 10f);
            _tints[i] = Colors.Length > 0 ? Colors[_random.RandiRange(0, Colors.Length - 1)] : new Color(1, 1, 1);
        }

        public override void _Process(double delta)
        {
            if (_positions == null) return;
            float dt = _clock.Tick(), now = Time.GetTicksMsec() / 1000f;
            for (int i = 0; i < _positions.Length; i++)
            {
                var p = _positions[i];
                p.Y -= _speed[i] * dt;
                p.X += Mathf.Sin(now * 0.6f + _phase[i]) * 6f * dt;
                _positions[i] = p;
                _tints[i].A = MaxAlpha * (0.5f + 0.5f * Mathf.Sin(now * 1.3f + _phase[i]));
                if (p.Y < 0f) Respawn(i, 0f);
            }
            QueueRedraw();
        }

        public override void _Draw()
        {
            if (_positions == null || Sprite == null) return;
            for (int i = 0; i < _positions.Length; i++)
            {
                var size = new Vector2(_sizes[i], _sizes[i]);
                DrawTextureRect(Sprite, new Rect2(_positions[i] - size * 0.5f, size), false, _tints[i]);
            }
        }
    }
}
