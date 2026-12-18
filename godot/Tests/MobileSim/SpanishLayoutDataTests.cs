using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using G3MM4.MobileSim;
using G3MM4.Tests.Support;
using NUnit.Framework;

namespace G3MM4.Tests.MobileSim
{
    /// <summary>The shipped Spanish layout parses and has every key the simulator promises.</summary>
    public class SpanishLayoutDataTests
    {
        private static List<MobileKey> Keys(string property)
        {
            string path = Path.Combine(TresFile.DataRoot(), "..", "addons", "g3mm4_mobile_sim", "Keyboard", "SpanishLayout.tres");
            string line = File.ReadAllLines(path, Encoding.UTF8).Single(l => l.StartsWith(property + " = "));
            var rows = Regex.Matches(line, "\"((?:[^\"\\\\]|\\\\.)*)\"").Select(m => m.Groups[1].Value.Replace("\\\"", "\""));
            return rows.SelectMany(MobileKeyboardLayoutParser.ParseRow).ToList();
        }

        [Test]
        public void Letters_HaveTheSpanishLettersAndEveryControlKey()
        {
            var keys = Keys("LetterRows");
            var chars = keys.Where(k => k.Kind == MobileKeyKind.Character).Select(k => k.Text).ToList();
            foreach (string c in "abcdefghijklmnopqrstuvwxyzñ,.".Select(c => c.ToString()))
                Assert.Contains(c, chars);
            foreach (var kind in new[] { MobileKeyKind.Shift, MobileKeyKind.Backspace, MobileKeyKind.Space, MobileKeyKind.Enter, MobileKeyKind.Layer, MobileKeyKind.Accent, MobileKeyKind.Hide })
                Assert.IsTrue(keys.Any(k => k.Kind == kind), $"letters layer lacks {kind}");
        }

        [Test]
        public void Symbols_HaveDigitsAndSpanishPunctuation()
        {
            var chars = Keys("SymbolRows").Where(k => k.Kind == MobileKeyKind.Character).Select(k => k.Text).ToList();
            foreach (string c in "0123456789@¿?¡!\"".Select(c => c.ToString()))
                Assert.Contains(c, chars);
            Assert.IsTrue(Keys("SymbolRows").Any(k => k.Kind == MobileKeyKind.Layer), "no way back to letters");
        }
    }
}
