using UnityEngine;

namespace G3MM4.Gameplay.Detective.Data
{
    /// <summary>
    /// One preset button of the communicator. Label and question are Spanish
    /// because the communicator is G3MM4's internal UI (GDD §3).
    /// </summary>
    [System.Serializable]
    public struct DetectiveQuickQuestion
    {
        [SerializeField] private string _label;
        [SerializeField] private string _question;
        [SerializeField] private DetectiveQuestionKind _kind;

        public string Label => _label;
        public string Question => _question;
        public DetectiveQuestionKind Kind => _kind;
    }
}
