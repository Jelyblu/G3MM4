namespace G3MM4.MobileSim
{
    /// <summary>
    /// The on-screen keyboard's modes and what each key press emits: one-shot shift that a quick
    /// second tap locks (as on Gboard), the letters / ?123 layer and Spanish accent composition
    /// (accent key once = ´, twice = ¨, then a vowel).
    /// </summary>
    public sealed class MobileKeyboardState
    {
        public double DoubleTapSeconds { get; set; } = 0.35;

        public MobileShiftMode Shift { get; private set; }
        public MobileKeyboardLayer Layer { get; private set; }
        public MobileAccentMode Accent { get; private set; }

        private double _lastShiftTap = double.NegativeInfinity;

        /// <summary>Back to lower-case letters, as a freshly opened keyboard.</summary>
        public void Reset()
        {
            Shift = MobileShiftMode.Off;
            Layer = MobileKeyboardLayer.Letters;
            Accent = MobileAccentMode.None;
            _lastShiftTap = double.NegativeInfinity;
        }

        public MobileKeyOutput Press(MobileKey key, double nowSeconds)
        {
            switch (key.Kind)
            {
                case MobileKeyKind.Character: return TypeCharacter(key.Text);
                case MobileKeyKind.Space: return TypeSpace();
                case MobileKeyKind.Backspace:
                    if (Accent == MobileAccentMode.None) return new MobileKeyOutput(MobileKeyOutputKind.Backspace);
                    Accent = MobileAccentMode.None;
                    return MobileKeyOutput.Nothing;
                case MobileKeyKind.Enter:
                    Accent = MobileAccentMode.None;
                    return new MobileKeyOutput(MobileKeyOutputKind.Enter);
                case MobileKeyKind.Shift:
                    TapShift(nowSeconds);
                    return MobileKeyOutput.Nothing;
                case MobileKeyKind.Layer:
                    Layer = Layer == MobileKeyboardLayer.Letters ? MobileKeyboardLayer.Symbols : MobileKeyboardLayer.Letters;
                    Accent = MobileAccentMode.None;
                    return MobileKeyOutput.Nothing;
                case MobileKeyKind.Accent:
                    Accent = Accent switch
                    {
                        MobileAccentMode.None => MobileAccentMode.Acute,
                        MobileAccentMode.Acute => MobileAccentMode.Diaeresis,
                        _ => MobileAccentMode.None
                    };
                    return MobileKeyOutput.Nothing;
                case MobileKeyKind.Hide:
                    return new MobileKeyOutput(MobileKeyOutputKind.Hide);
                default:
                    return MobileKeyOutput.Nothing;
            }
        }

        /// <summary>Whether a modifier key shows as engaged (shift on or locked, accent pending, ?123 open).</summary>
        public bool IsEngaged(MobileKey key) => key.Kind switch
        {
            MobileKeyKind.Shift => Shift != MobileShiftMode.Off,
            MobileKeyKind.Accent => Accent != MobileAccentMode.None,
            MobileKeyKind.Layer => Layer == MobileKeyboardLayer.Symbols,
            _ => false
        };

        public string LabelFor(MobileKey key, MobileKeyLabels labels) => key.Kind switch
        {
            MobileKeyKind.Character => ApplyCase(key.Text),
            MobileKeyKind.Space => labels.Space,
            MobileKeyKind.Backspace => labels.Backspace,
            MobileKeyKind.Enter => labels.Enter,
            MobileKeyKind.Shift => Shift == MobileShiftMode.Locked ? labels.ShiftLocked : labels.Shift,
            MobileKeyKind.Layer => Layer == MobileKeyboardLayer.Letters ? labels.ToSymbols : labels.ToLetters,
            MobileKeyKind.Accent => Accent == MobileAccentMode.Diaeresis ? "¨" : "´",
            MobileKeyKind.Hide => labels.Hide,
            _ => key.Text
        };

        private void TapShift(double now)
        {
            bool quickSecondTap = Shift == MobileShiftMode.Once && now - _lastShiftTap <= DoubleTapSeconds;
            Shift = Shift switch
            {
                MobileShiftMode.Off => MobileShiftMode.Once,
                MobileShiftMode.Once => quickSecondTap ? MobileShiftMode.Locked : MobileShiftMode.Off,
                _ => MobileShiftMode.Off
            };
            _lastShiftTap = now;
        }

        private MobileKeyOutput TypeCharacter(string text)
        {
            if (string.IsNullOrEmpty(text)) return MobileKeyOutput.Nothing;
            string composed = Compose(text, Accent);
            Accent = MobileAccentMode.None;
            string typed = ApplyCase(composed);
            if (Shift == MobileShiftMode.Once && Layer == MobileKeyboardLayer.Letters) Shift = MobileShiftMode.Off;
            return MobileKeyOutput.Typed(typed);
        }

        // A dead accent followed by space types the accent itself, as on a Spanish physical keyboard.
        private MobileKeyOutput TypeSpace()
        {
            var pending = Accent;
            Accent = MobileAccentMode.None;
            return MobileKeyOutput.Typed(pending switch
            {
                MobileAccentMode.Acute => "´",
                MobileAccentMode.Diaeresis => "¨",
                _ => " "
            });
        }

        private string ApplyCase(string text) =>
            Layer == MobileKeyboardLayer.Letters && Shift != MobileShiftMode.Off ? text.ToUpperInvariant() : text;

        /// <summary>A vowel after the accent key; anything else drops the accent and types as is.</summary>
        public static string Compose(string text, MobileAccentMode accent)
        {
            if (accent == MobileAccentMode.None || text.Length != 1) return text;
            const string plain = "aeiouAEIOU";
            int i = plain.IndexOf(text[0]);
            if (i < 0) return text;
            if (accent == MobileAccentMode.Acute) return "áéíóúÁÉÍÓÚ"[i].ToString();
            return text[0] is 'u' ? "ü" : text[0] is 'U' ? "Ü" : text;
        }
    }
}
