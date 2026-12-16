using System;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Game.Cases.UI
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
        private Action<NPCProfile, bool> _cachedCloseHandler;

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
        public void Resolve(NPCProfile explicitProfile, InterrogationGameUI explicitUi, CaseController caseController, SceneTree tree)
        {
            _profile = explicitProfile ?? FindProfileInCase(caseController);
            _ui = explicitUi ?? FindInterrogationUI(_profile, tree);
        }

        // Idempotent: the cached delegate is the only handle used both to subscribe and unsubscribe.
        public void Subscribe(CaseController caseController)
        {
            if (_ui == null) return;
            Unsubscribe();
            _cachedCloseHandler = (npc, ok) => HandleClosed(npc, caseController);
            _ui.InterrogationClosed += _cachedCloseHandler;
        }

        public void Unsubscribe()
        {
            if (_ui == null || _cachedCloseHandler == null) return;
            if (GodotObject.IsInstanceValid(_ui)) _ui.InterrogationClosed -= _cachedCloseHandler;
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

        private void HandleClosed(NPCProfile npc, CaseController caseController)
        {
            if (!IsEidolon(npc)) return;

            _conversationCompleted = true;
            if (caseController != null && GodotObject.IsInstanceValid(caseController) && caseController.State.IsStarted)
                caseController.MarkNpcInterrogated(npc);

            ConversationCompleted?.Invoke();
        }

        private static NPCProfile FindProfileInCase(CaseController caseController)
        {
            var caseData = caseController != null ? caseController.CaseData ?? caseController.State.Case as CaseData : null;
            if (caseData?.Npcs == null) return null;

            foreach (var npc in caseData.Npcs)
            {
                if (npc != null && string.Equals(npc.NpcId, "eidolon_404", StringComparison.OrdinalIgnoreCase))
                    return npc;
            }
            return null;
        }

        private static InterrogationGameUI FindInterrogationUI(NPCProfile eidolonProfile, SceneTree tree)
        {
            var candidates = SceneQuery.FindAll<InterrogationGameUI>(tree);
            foreach (var ui in candidates)
            {
                if (ui != null && ui.NpcProfile != null && eidolonProfile != null &&
                    string.Equals(ui.NpcProfile.NpcId, eidolonProfile.NpcId, StringComparison.OrdinalIgnoreCase))
                    return ui;
            }
            return candidates.Count > 0 ? candidates[0] : null;
        }
    }
}
