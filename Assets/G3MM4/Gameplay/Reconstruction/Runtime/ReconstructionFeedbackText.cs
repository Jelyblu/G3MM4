using System.Collections.Generic;

namespace G3MM4.Gameplay.Reconstruction.Runtime
{
    /// <summary>
    /// Text for the simulation panel. Verdicts are G3MM4's internal voice
    /// (Spanish, GDD §3); the replayed sentence stays in English because it
    /// is the world's language.
    /// </summary>
    public static class ReconstructionFeedbackText
    {
        public static string BuildSimulationLine(IReadOnlyList<string> playerWords)
        {
            string sentence = ReconstructionTokenizer.Render(playerWords);
            return sentence.Length == 0
                ? "SIMULACIÓN: sin datos. Arrastra palabras a la línea."
                : $"SIMULACIÓN: \"{sentence}\"";
        }

        public static string BuildVerdict(ReconstructionResult result, string successText, int attemptsLeft)
        {
            if (result == null)
                return "Simulación sin evaluar.";

            if (result.IsCorrect)
            {
                return string.IsNullOrWhiteSpace(successText)
                    ? "Simulación estable. La escena se reproduce sin errores."
                    : $"Simulación estable. {successText}";
            }

            string verdict = $"La simulación falla: {result.MatchedPositions}/{result.ExpectedLength} palabras en su sitio.";

            if (result.TrapWordsUsed.Length > 0)
                verdict += $" Palabras virus detectadas: {string.Join(", ", result.TrapWordsUsed)}.";

            if (attemptsLeft > 0)
                verdict += $" Intentos restantes: {attemptsLeft}.";
            else if (attemptsLeft == 0)
                verdict += " Sin intentos: la simulación colapsó.";

            return verdict;
        }

        public static string BuildTimeoutVerdict() =>
            "La escena se degradó antes de terminar la reconstrucción. Pulsa Reiniciar para volver a escanearla.";
    }
}
