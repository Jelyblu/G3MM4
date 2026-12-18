using System;
using System.Collections.Generic;
using System.Globalization;

namespace G3MM4.MobileSim
{
    /// <summary>
    /// Reads a layout row written as text, so the layout resource stays editable by hand:
    /// keys separated by spaces, special keys in braces with an optional width,
    /// e.g. <c>{shift:1.5} z x c v b n m {backspace:1.5}</c>.
    /// </summary>
    public static class MobileKeyboardLayoutParser
    {
        private static readonly Dictionary<string, MobileKeyKind> Specials = new(StringComparer.OrdinalIgnoreCase)
        {
            ["space"] = MobileKeyKind.Space,
            ["backspace"] = MobileKeyKind.Backspace,
            ["enter"] = MobileKeyKind.Enter,
            ["shift"] = MobileKeyKind.Shift,
            ["layer"] = MobileKeyKind.Layer,
            ["accent"] = MobileKeyKind.Accent,
            ["hide"] = MobileKeyKind.Hide
        };

        public static List<MobileKey> ParseRow(string row)
        {
            var keys = new List<MobileKey>();
            if (string.IsNullOrWhiteSpace(row)) return keys;
            foreach (string token in row.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                keys.Add(ParseToken(token));
            return keys;
        }

        public static MobileKey ParseToken(string token)
        {
            bool special = token.Length > 2 && token[0] == '{' && token[^1] == '}';
            if (!special) return MobileKey.Char(token);

            string body = token.Substring(1, token.Length - 2);
            float width = 1f;
            int colon = body.IndexOf(':');
            if (colon >= 0)
            {
                float.TryParse(body.Substring(colon + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out width);
                if (width <= 0f) width = 1f;
                body = body.Substring(0, colon);
            }
            if (!Specials.TryGetValue(body, out var kind))
                throw new FormatException($"Unknown special key '{token}'");
            return new MobileKey(kind, "", width);
        }
    }
}
