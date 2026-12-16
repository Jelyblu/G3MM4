using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Interrogation.Runtime.UI
{
    /// <summary>
    /// Displays the cooperation level (0–1) on a slider and interpolates a
    /// three-stop color ramp on the fill. Kept as a plain class so
    /// <see cref="InterrogationGameUI"/> can hold one per encounter and
    /// call <see cref="SetLevel"/> after every LLM turn.
    /// </summary>
    public sealed class InterrogationCooperationBar
    {
        private readonly Slider _bar;
        private readonly Image _fill;
        private readonly TextMeshProUGUI _label;
        private readonly Color _low, _mid, _high;

        public InterrogationCooperationBar(
            Slider bar, Image fill, TextMeshProUGUI label,
            Color low, Color mid, Color high)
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
            level = Mathf.Clamp01(level);
            if (_bar != null) _bar.value = level;

            if (_fill != null)
            {
                _fill.color = level < 0.4f
                    ? Color.Lerp(_low,  _mid,  level / 0.4f)
                    : Color.Lerp(_mid,  _high, (level - 0.4f) / 0.6f);
            }

            if (_label != null)
            {
                int pct = Mathf.RoundToInt(level * 100f);
                _label.text = $"{pct}%";
            }
        }
    }
}
