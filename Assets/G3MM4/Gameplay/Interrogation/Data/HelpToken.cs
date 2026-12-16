using UnityEngine;

namespace G3MM4.Gameplay.Interrogation.Data
{
    /// <summary>
    /// Types of grammar tokens the player can collect and use during interrogation.
    /// </summary>
    public enum HelpTokenType
    {
        Verb,
        Noun,
        Adjective,
        Adverb,
        Phrase,
        Connector
    }

    /// <summary>
    /// A collectible grammar token that the player can use as a hint
    /// during the interrogation minigame.
    /// </summary>
    [CreateAssetMenu(fileName = "HelpToken", menuName = "G3MM4/Data/Help Token")]
    public class HelpToken : ScriptableObject
    {
        [Header("Token Data")]
        [Tooltip("The English word or phrase this token represents.")]
        [SerializeField] private string _word;

        [Tooltip("Grammar type of this token.")]
        [SerializeField] private HelpTokenType _tokenType;

        [Tooltip("Short description or usage hint shown in the UI.")]
        [TextArea(1, 3)]
        [SerializeField] private string _description;

        /// <summary>The English word or phrase.</summary>
        public string Word => _word;

        /// <summary>Grammar classification.</summary>
        public HelpTokenType TokenType => _tokenType;

        /// <summary>Short usage hint.</summary>
        public string Description => _description;
    }
}
