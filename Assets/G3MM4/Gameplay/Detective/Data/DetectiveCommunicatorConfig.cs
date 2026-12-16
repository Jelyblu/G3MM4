using UnityEngine;

namespace G3MM4.Gameplay.Detective.Data
{
    /// <summary>
    /// Tunables for the detective communicator: how many hints a case
    /// allows, Marius' persona, the canned lines shown without the LLM and
    /// the quick-question buttons. One shared asset for every case.
    /// </summary>
    [CreateAssetMenu(fileName = "DetectiveCommunicatorConfig", menuName = "G3MM4/Data/Detective Communicator Config")]
    public class DetectiveCommunicatorConfig : ScriptableObject
    {
        public const string DefaultPersona =
            "You are Marius, G3MM4's detective mentor. G3MM4 is a robot detective learning English. " +
            "You talk to G3MM4 only through a secure communicator, with a calm cyberpunk noir voice.";

        [Header("Budget")]
        [Tooltip("Questions the player can ask per case. The briefing summary is free.")]
        [Min(0)]
        [SerializeField] private int _hintsPerCase = 3;

        [Header("Persona (English, sent to the LLM)")]
        [TextArea(3, 6)]
        [SerializeField] private string _persona = DefaultPersona;

        [Header("Local lines (Spanish, shown without the LLM)")]
        [SerializeField] private string _outOfHintsLine =
            "Marius: Ya no te quedan consultas en este caso. Confía en tus módulos y en lo que escaneaste.";
        [SerializeField] private string _offlineLine =
            "Marius no responde: el modelo de lenguaje todavía no está listo.";
        [SerializeField] private string _busyLine =
            "Marius está ocupado. Espera a que termine la respuesta anterior.";

        [Header("Quick questions")]
        [SerializeField] private DetectiveQuickQuestion[] _quickQuestions = new DetectiveQuickQuestion[0];

        public int HintsPerCase => Mathf.Max(0, _hintsPerCase);
        public string Persona => string.IsNullOrWhiteSpace(_persona) ? DefaultPersona : _persona;
        public string OutOfHintsLine => _outOfHintsLine;
        public string OfflineLine => _offlineLine;
        public string BusyLine => _busyLine;
        public DetectiveQuickQuestion[] QuickQuestions => _quickQuestions ?? new DetectiveQuickQuestion[0];
    }
}
