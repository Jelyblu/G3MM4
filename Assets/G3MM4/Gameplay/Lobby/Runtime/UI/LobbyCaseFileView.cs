using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Lobby.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>
    /// The Lobby's case file: cover, title, briefing, status and the enter button's label.
    /// A locked case shows a darkened cover and its teaser instead of the briefing, so the
    /// player sees something is waiting without learning what it is.
    /// </summary>
    public class LobbyCaseFileView : MonoBehaviour
    {
        [SerializeField] private Image _cover;
        [SerializeField] private GameObject _lockedMark;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _briefing;
        [SerializeField] private TextMeshProUGUI _status;
        [SerializeField] private Button _enterButton;
        [SerializeField] private TextMeshProUGUI _enterLabel;
        [SerializeField] private Color _lockedCoverTint = new Color(0.22f, 0.2f, 0.3f, 1f);

        public void ShowEmpty()
        {
            SetCover(null, false);
            Set(_title, "Ningún caso seleccionado");
            Set(_briefing, "");
            Set(_status, "");
            Set(_enterLabel, "ELIGE UN CASO");
            if (_enterButton != null) _enterButton.interactable = false;
        }

        public void Show(CaseData data, CaseAvailability availability, string missing, string ending)
        {
            bool locked = availability == CaseAvailability.Locked;
            SetCover(data.CoverArt, locked);
            Set(_title, locked ? "Expediente sellado" : data.Title);
            Set(_briefing, locked ? Teaser(data) : data.Briefing);
            Set(_status, StatusFor(availability, missing, ending));
            Set(_enterLabel, availability == CaseAvailability.Completed ? "REPETIR"
                           : availability == CaseAvailability.InProgress ? "CONTINUAR"
                           : locked ? "BLOQUEADO" : "ENTRAR");
            if (_enterButton != null) _enterButton.interactable = !locked;
        }

        private static string Teaser(CaseData data) =>
            string.IsNullOrWhiteSpace(data.LockedTeaser)
                ? "<i>Marius aún no ha abierto este expediente.</i>"
                : "<i>" + data.LockedTeaser + "</i>";

        private static string StatusFor(CaseAvailability availability, string missing, string ending)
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

        private void SetCover(Sprite sprite, bool locked)
        {
            if (_cover != null)
            {
                _cover.sprite = sprite;
                _cover.enabled = sprite != null;
                _cover.color = locked ? _lockedCoverTint : Color.white;
            }
            if (_lockedMark != null) _lockedMark.SetActive(locked);
        }

        private static void Set(TMP_Text label, string text)
        {
            if (label != null) label.text = text;
        }
    }
}
