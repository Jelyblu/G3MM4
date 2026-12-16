using System;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// Displays the cooperation level (0–1) on a slider and interpolates a
    /// three-stop color ramp on the fill. Kept as a plain class so
    /// <see cref="InterrogationGameUI"/> can hold one per encounter and
    /// call <see cref="SetLevel"/> after every LLM turn.
    /// </summary>
    public sealed class InterrogationCooperationBar
    {
        private readonly Godot.Range _bar;
        private readonly CanvasItem _fill;
        private readonly Label _label;
        private readonly Color _low, _mid, _high;

        public InterrogationCooperationBar(Godot.Range bar, CanvasItem fill, Label label, Color low, Color mid, Color high)
        {
            _bar = bar;
            _fill = fill;
            _label = label;
            _low = low;
            _mid = mid;
            _high = high;
        }

        public void SetLevel(float level)
        {
            level = Math.Clamp(level, 0f, 1f);
            if (_bar != null) _bar.Value = level;

            // The fill is white; its self-modulate plays the role of uGUI's Image.color.
            if (_fill != null)
            {
                _fill.SelfModulate = level < 0.4f
                    ? _low.Lerp(_mid, level / 0.4f)
                    : _mid.Lerp(_high, (level - 0.4f) / 0.6f);
            }

            if (_label != null)
            {
                int pct = (int)Math.Round(level * 100f);
                _label.Text = $"{pct}%";
            }
        }
    }
}
