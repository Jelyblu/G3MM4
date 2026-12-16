using System;

namespace G3MM4.Detective
{
    /// <summary>Default values and read rules of the communicator config.</summary>
    public static class DetectiveCommunicatorDefaults
    {
        public const string Persona =
            "You are Marius, G3MM4's detective mentor. G3MM4 is a robot detective learning English. " +
            "You talk to G3MM4 only through a secure communicator, with a calm cyberpunk noir voice.";

        public const int HintsPerCase = 3;

        public const string OutOfHintsLine =
            "Marius: Ya no te quedan consultas en este caso. Confía en tus módulos y en lo que escaneaste.";
        public const string OfflineLine =
            "Marius no responde: el modelo de lenguaje todavía no está listo.";
        public const string BusyLine =
            "Marius está ocupado. Espera a que termine la respuesta anterior.";

        public static int ClampHints(int hintsPerCase) => Math.Max(0, hintsPerCase);

        public static string PersonaOrDefault(string persona) =>
            string.IsNullOrWhiteSpace(persona) ? Persona : persona;
    }
}
