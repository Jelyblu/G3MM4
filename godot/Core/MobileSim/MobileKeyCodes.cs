namespace G3MM4.MobileSim
{
    /// <summary>
    /// The keycode a physical keyboard would report with a typed character. Godot's Key values are
    /// the ASCII codes (letters as upper case); characters outside ASCII have no key, so they go
    /// with keycode 0 and travel only as Unicode, which is what text fields insert.
    /// </summary>
    public static class MobileKeyCodes
    {
        public static long ForCharacter(char c)
        {
            if (c >= 'a' && c <= 'z') return c - 32;
            if (c >= ' ' && c <= '~') return c;
            return 0;
        }
    }
}
