using G3MM4.Cases;

namespace G3MM4.Lobby
{
    /// <summary>
    /// The Spanish texts of the Lobby case card and case file, by availability. G3MM4's internal
    /// UI (GDD §3); case titles and briefings stay English because they are world text. Rich text
    /// is BBCode, the Godot form of the TMP tags Unity used.
    /// </summary>
    public static class LobbyCaseFileText
    {
        public const string EmptyTitle = "Ningún caso seleccionado";
        public const string EmptyEnterLabel = "ELIGE UN CASO";
        public const string LockedTitle = "Expediente sellado";
        public const string LockedCardTitle = "???";

        /// <summary>One short line on the case card; the requirement is spelled out in the case file.</summary>
        public static string CardStatus(CaseAvailability availability, string endingId)
        {
            switch (availability)
            {
                case CaseAvailability.Locked: return "BLOQUEADO";
                case CaseAvailability.Completed: return $"RESUELTO · {endingId}";
                case CaseAvailability.InProgress: return "EN CURSO";
                default: return "LISTO";
            }
        }

        public static string EnterLabel(CaseAvailability availability)
        {
            switch (availability)
            {
                case CaseAvailability.Completed: return "REPETIR";
                case CaseAvailability.InProgress: return "CONTINUAR";
                case CaseAvailability.Locked: return "BLOQUEADO";
                default: return "ENTRAR";
            }
        }

        /// <summary>A locked case shows its teaser in italics instead of the briefing.</summary>
        public static string Teaser(string lockedTeaser) =>
            string.IsNullOrWhiteSpace(lockedTeaser)
                ? "[i]Marius aún no ha abierto este expediente.[/i]"
                : "[i]" + lockedTeaser + "[/i]";

        public static string Status(CaseAvailability availability, string missing, string ending)
        {
            switch (availability)
            {
                case CaseAvailability.Locked:
                    return string.IsNullOrEmpty(missing)
                        ? "BLOQUEADO — resuelve antes los casos anteriores."
                        : $"BLOQUEADO — antes resuelve: {missing}.";
                case CaseAvailability.Completed:
                    return $"RESUELTO — final: {ending}. Repítelo para buscar otro desenlace.";
                case CaseAvailability.InProgress:
                    return "EN CURSO — retoma la investigación donde la dejaste.";
                default:
                    return "LISTO — pulsa ENTRAR para empezar.";
            }
        }
    }
}
