using System.Linq;
using G3MM4.Translation;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// The decoder's hint and attempt lines (Spanish: G3MM4's own UI, GDD §3). Lore: the crow carries
    /// the Lengua Ancestral, so it marks and places fragments; the damaged crystal only stores the
    /// sequence the crow transcribed, which is why another order of the right words is refused.
    /// No line claims an order is valid or names a language, so they read the same in EN→ES and ES→EN.
    /// </summary>
    public static class TranslationDecoderTexts
    {
        public const string MoveTip = "Toca un fragmento para colocarlo o devolverlo al banco; arrástralo para cambiarlo de casilla.";

        public static string Attempts(int left) =>
            left == 1 ? "último intento antes de perder la señal" : $"quedan {left} intentos";

        public static string Missing(int missing, int attemptsLeft) =>
            (missing == 1 ? "Falta 1 fragmento por colocar" : $"Faltan {missing} fragmentos por colocar") + " · " + Attempts(attemptsLeft);

        public static string Unchanged(int attemptsLeft) =>
            "Mueve algún fragmento antes de volver a descifrar · " + Attempts(attemptsLeft);

        public static string Hint(TranslationDecoderCheck check)
        {
            bool reveal = check.RevealIndex >= 0;
            int right = check.Matches.Count(m => m);
            int wrong = check.Matches.Length - right - (reveal ? 1 : 0);
            string text;
            if (check.RightWordsWrongOrder)
            {
                text = "Tus fragmentos son los correctos, pero el cristal dañado solo los guarda en el orden en que los transcribió el cuervo.";
                if (right > 0) text += " Los verdes ya están en su sitio.";
            }
            else
            {
                text = right > 0 ? "El cuervo fija en verde los fragmentos que encajan." : "Ningún fragmento encaja todavía en su casilla.";
                if (wrong > 0) text += " Los rojos no van ahí: muévelos.";
            }
            if (reveal) text += " El cuervo coloca además uno que faltaba y lo fija.";
            return text;
        }

        public static string LostDetail(string solution, bool rightWordsWrongOrder) => rightWordsWrongOrder
            ? $"Tenías los fragmentos correctos, en otro orden. El cuervo los transcribió así: {solution}"
            : $"Traducción correcta: {solution}";

        public const string LostStatus = "Se agotaron los intentos y la señal se perdió";
    }
}
