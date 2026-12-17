using System;
using System.Collections.Generic;
using G3MM4.Cases;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// Unlocks once every relevant (useful) interest object in the scene has been scanned
    /// and its shard is in the inventory: optionally advances the case to its interrogation
    /// objective and shows a completion card on the inspection UI.
    /// </summary>
    [GlobalClass]
    public partial class CaseRelevantObjectGate : Node
    {
        [ExportGroup("Case")]
        [Export] public CaseController CaseController { get; set; }
        [Export] public CaseInterestInspectionUI InspectionUi { get; set; }
        [Export] public bool AdvanceToInterrogationObjective { get; set; } = true;

        [ExportGroup("Completion Message")]
        [Export] public string Title { get; set; } = "Investigation Complete";
        [Export(PropertyHint.MultilineText)] public string Information { get; set; } = "All relevant objects have been scanned.";
        [Export] public string Status { get; set; } = "Talk to Aegis-7";

        private readonly List<CaseInterestObject2D> _relevantObjects = new List<CaseInterestObject2D>();

        public event Action Unlocked;

        public bool IsUnlocked { get; private set; }
        public int RelevantObjectCount => _relevantObjects.Count;

        // Unity's Awake/OnEnable saw every object of the scene; _Ready runs before later siblings
        // are ready, so the lookup waits for the deferred call, when the whole scene is in.
        public override void _EnterTree() => CallDeferred(MethodName.Enable);

        public override void _ExitTree() => UnsubscribeFromRelevantObjects();

        private void Enable()
        {
            if (!IsInsideTree()) return;
            ResolveReferences();
            CacheRelevantObjects();
            SubscribeToRelevantObjects();
            EvaluateProgress(false);
        }

        public void RefreshAndEvaluate(bool showMessage)
        {
            CacheRelevantObjects();
            SubscribeToRelevantObjects();
            EvaluateProgress(showMessage);
        }

        private void ResolveReferences()
        {
            CaseController = CaseController.Resolve(this, CaseController);
            InspectionUi ??= SceneQuery.FindFirst<CaseInterestInspectionUI>(GetTree());
        }

        private void CacheRelevantObjects()
        {
            UnsubscribeFromRelevantObjects();
            _relevantObjects.Clear();
            foreach (var interestObject in SceneQuery.FindAll<CaseInterestObject2D>(GetTree()))
                if (interestObject.IsUseful) _relevantObjects.Add(interestObject);
        }

        private void SubscribeToRelevantObjects()
        {
            UnsubscribeFromRelevantObjects();
            foreach (var interestObject in _relevantObjects)
                interestObject.Scanned += HandleInterestObjectScanned;
        }

        private void UnsubscribeFromRelevantObjects()
        {
            foreach (var interestObject in _relevantObjects)
                if (interestObject != null && IsInstanceValid(interestObject))
                    interestObject.Scanned -= HandleInterestObjectScanned;
        }

        private void HandleInterestObjectScanned(CaseInterestObject2D interestObject, bool shardWasNew)
        {
            EvaluateProgress(true);
        }

        private void EvaluateProgress(bool showMessage)
        {
            if (IsUnlocked || _relevantObjects.Count == 0)
                return;

            foreach (var interestObject in _relevantObjects)
                if (!IsRelevantObjectComplete(interestObject))
                    return;

            Unlock(showMessage);
        }

        private bool IsRelevantObjectComplete(CaseInterestObject2D interestObject)
        {
            if (interestObject == null || !IsInstanceValid(interestObject)
                || !interestObject.IsUseful || !interestObject.HasBeenScanned)
                return false;

            var shard = interestObject.RewardShard;
            if (shard == null || CaseController == null || !IsInstanceValid(CaseController))
                return true;

            return CaseController.Inventory.IsDiscovered(shard);
        }

        private void Unlock(bool showMessage)
        {
            IsUnlocked = true;

            if (AdvanceToInterrogationObjective)
                AdvanceToInterrogation();

            if (showMessage)
                ShowCompletionMessage();

            Unlocked?.Invoke();
        }

        private void AdvanceToInterrogation()
        {
            if (CaseController == null || !IsInstanceValid(CaseController) || !CaseController.State.IsStarted)
                return;

            int guard = 0;
            while (!CaseController.State.IsCompleted &&
                   CaseController.State.CurrentObjective.Type != CaseObjectiveType.InterrogateNpc &&
                   guard < 16)
            {
                CaseController.CompleteCurrentObjective();
                guard++;
            }
        }

        private void ShowCompletionMessage()
        {
            if (InspectionUi == null || !IsInstanceValid(InspectionUi))
                InspectionUi = SceneQuery.FindFirst<CaseInterestInspectionUI>(GetTree());

            InspectionUi?.ShowDetectiveMessage(Title, Information, string.Empty, Status);
        }
    }
}
