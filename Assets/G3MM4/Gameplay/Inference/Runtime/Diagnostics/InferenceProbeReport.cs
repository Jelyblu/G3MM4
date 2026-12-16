using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace G3MM4.Gameplay.Inference.Runtime.Diagnostics
{
    /// <summary>Timing of one prompt in the device test.</summary>
    public sealed class InferenceProbeRun
    {
        public InferenceProbeRun(string name, double firstTokenSeconds, double totalSeconds, string response, string error)
        {
            Name = name ?? string.Empty;
            FirstTokenSeconds = firstTokenSeconds;
            TotalSeconds = totalSeconds;
            Response = response ?? string.Empty;
            Error = error ?? string.Empty;
        }

        public string Name { get; }
        /// <summary>Seconds until the first streamed token, or a negative value when none arrived.</summary>
        public double FirstTokenSeconds { get; }
        public double TotalSeconds { get; }
        public string Response { get; }
        public string Error { get; }
        public bool Succeeded => Error.Length == 0 && Response.Trim().Length > 0;

        public double CharsPerSecond => TotalSeconds > 0 ? Response.Length / TotalSeconds : 0;
    }

    /// <summary>
    /// Turns the device test results into the Spanish text shown on screen
    /// and copied into the log, so the person testing can paste it back.
    /// Plain strings only, so it can be unit-tested.
    /// </summary>
    public static class InferenceProbeReport
    {
        public const int SampleLength = 140;

        public static string Format(
            string engineName,
            string modelFile,
            double loadSeconds,
            string loadError,
            long memoryKb,
            IReadOnlyList<InferenceProbeRun> runs)
        {
            var sb = new StringBuilder();
            sb.Append("== Prueba de inferencia ==\n");
            sb.Append("Motor: ").Append(engineName).Append('\n');
            sb.Append("Modelo: ").Append(string.IsNullOrEmpty(modelFile) ? "(no aplica)" : modelFile).Append('\n');

            if (!string.IsNullOrEmpty(loadError))
            {
                sb.Append("Carga: FALLÓ tras ").Append(Seconds(loadSeconds)).Append('\n');
                sb.Append("Error: ").Append(loadError).Append('\n');
                return sb.ToString();
            }

            sb.Append("Carga: ").Append(Seconds(loadSeconds)).Append('\n');
            sb.Append("Memoria del proceso: ").Append(memoryKb > 0 ? $"{memoryKb / 1024} MB" : "no disponible").Append('\n');

            int ok = 0;
            foreach (var run in runs ?? new InferenceProbeRun[0])
            {
                sb.Append('\n').Append("[").Append(run.Name).Append("] ");
                if (!string.IsNullOrEmpty(run.Error))
                {
                    sb.Append("ERROR: ").Append(run.Error).Append('\n');
                    continue;
                }
                if (run.Succeeded) ok++;
                sb.Append("primer token ").Append(run.FirstTokenSeconds >= 0 ? Seconds(run.FirstTokenSeconds) : "sin tokens")
                  .Append(", total ").Append(Seconds(run.TotalSeconds))
                  .Append(", ").Append(run.CharsPerSecond.ToString("0.0", CultureInfo.InvariantCulture)).Append(" car/s\n");
                sb.Append("  > ").Append(Sample(run.Response)).Append('\n');
            }

            int total = runs != null ? runs.Count : 0;
            sb.Append('\n').Append("Resultado: ").Append(ok).Append('/').Append(total).Append(" respuestas correctas\n");
            return sb.ToString();
        }

        public static string Sample(string response)
        {
            string flat = (response ?? string.Empty).Replace('\n', ' ').Trim();
            return flat.Length <= SampleLength ? flat : flat.Substring(0, SampleLength) + "...";
        }

        private static string Seconds(double value) =>
            value.ToString("0.00", CultureInfo.InvariantCulture) + " s";
    }
}
