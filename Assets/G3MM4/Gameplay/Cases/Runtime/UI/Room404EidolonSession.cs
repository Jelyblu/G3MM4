using System;
using UnityEngine;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Interrogation.Runtime.UI;

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Encapsulates the Eidolon-404 companion conversation lifecycle inside
    /// the Room 404 scene: locating the NPC profile and interrogation UI,
    /// subscribing to <see cref="InterrogationGameUI.InterrogationClosed"/>,
    /// and tracking whether the conversation has been completed so the
    /// decision buttons can unlock. Plain class — owned by
    /// <see cref="Room404SceneController"/>.
    /// </summary>
    public sealed class Room404EidolonSession
    {
        private NPCProfile _profile;
        private InterrogationGameUI _ui;
        private bool _conversationCompleted;

        public event Action ConversationCompleted;

        public bool IsComplete(CaseController caseController)
        {
            if (_conversationCompleted) return true;
            if (caseController == null || _profile == null || !caseController.State.IsStarted)
                return false;
            return caseController.State.HasInterrogated(_profile);
        }

        public NPCProfile Profile => _profile;
        public InterrogationGameUI UI => _ui;

        /// <summary>Resolve profile + UI references from the current case and scene.</summary>
        public void Resolve(NPCProfile explicitProfile, InterrogationGameUI explicitUi, CaseController caseController)
        {
            _profile = explicitProfile != null ? explicitProfile : FindProfileInCase(caseController);
            _ui = explicitUi != null ? explicitUi : FindInterrogationUI(_profile);
        }

        public void Subscribe(CaseController caseController)
        {
            if (_ui == null) return;

            // Idempotent: remove the previously cached handler (if any)
            // before creating a new closure. The old code tried `-=` against
            // a freshly-allocated lambda, which never matches an existing
            // subscription because closures compare by Target identity —
            // that turned every re-Subscribe (e.g. every "Talk to Eidolon"
            // click) into a permanent handler leak on
            // InterrogationClosed. Now the cached delegate is the only
            // handle used both to subscribe AND unsubscribe.
            Unsubscribe();
            _cachedCloseHandler = (npc, ok) => HandleClosed(npc, caseController);
            _ui.InterrogationClosed += _cachedCloseHandler;
        }

        public void Unsubscribe()
        {
            if (_ui == null || _cachedCloseHandler == null) return;
            _ui.InterrogationClosed -= _cachedCloseHandler;
            _cachedCloseHandler = null;
        }

        public bool BeginConversation(CaseController caseController)
        {
            if (_profile == null || _ui == null) return false;
            Subscribe(caseController);
            _ui.BeginInterrogation(_profile);
            return true;
        }

        public bool IsEidolon(NPCProfile npc) =>
            npc != null && _profile != null &&
            string.Equals(npc.NpcId, _profile.NpcId, StringComparison.OrdinalIgnoreCase);

        private Action<NPCProfile, bool> _cachedCloseHandler;

        private void HandleClosed(NPCProfile npc, CaseController caseController)
        {
            if (!IsEidolon(npc)) return;

            _conversationCompleted = true;
            if (caseController != null && caseController.State.IsStarted)
                caseController.MarkNpcInterrogated(npc);

            ConversationCompleted?.Invoke();
        }

        private static NPCProfile FindProfileInCase(CaseController caseController)
        {
            CaseData caseData = caseController != null
                ? caseController.CaseData ?? caseController.State.Case : null;
            if (caseData?.Npcs == null) return null;

            foreach (var npc in caseData.Npcs)
            {
                if (npc != null && string.Equals(npc.NpcId, "eidolon_404", StringComparison.OrdinalIgnoreCase))
                    return npc;
            }
            return null;
        }

        private static InterrogationGameUI FindInterrogationUI(NPCProfile eidolonProfile)
        {
            var candidates = UnityEngine.Object.FindObjectsByType<InterrogationGameUI>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var ui in candidates)
            {
                if (ui != null && ui.NpcProfile != null && eidolonProfile != null &&
                    string.Equals(ui.NpcProfile.NpcId, eidolonProfile.NpcId, StringComparison.OrdinalIgnoreCase))
                    return ui;
            }
            return candidates.Length > 0 ? candidates[0] : null;
        }
    }
}
