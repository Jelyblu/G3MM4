using UnityEngine;

namespace G3MM4.Gameplay.Lobby.Data
{
    /// <summary>
    /// What Marius says when G3MM4 walks into the Lobby, by situation. Lines are
    /// detective comms, so they are in Spanish (GDD §3). One is picked at random.
    /// </summary>
    [CreateAssetMenu(menuName = "G3MM4/Data/Lobby/Marius Line Set", fileName = "MariusLobbyLines")]
    public class MariusLineSet : ScriptableObject
    {
        [Tooltip("No case started yet.")]
        [SerializeField, TextArea(1, 3)] private string[] _firstVisit;
        [Tooltip("The last case entered is still open.")]
        [SerializeField, TextArea(1, 3)] private string[] _caseInProgress;
        [Tooltip("At least one case closed and more waiting.")]
        [SerializeField, TextArea(1, 3)] private string[] _afterCase;
        [Tooltip("Every registered case is closed.")]
        [SerializeField, TextArea(1, 3)] private string[] _allCasesDone;

        public string[] FirstVisit => _firstVisit;
        public string[] CaseInProgress => _caseInProgress;
        public string[] AfterCase => _afterCase;
        public string[] AllCasesDone => _allCasesDone;
    }
}
