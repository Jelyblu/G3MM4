using System;
using System.Collections.Generic;
using G3MM4.Gameplay.Cases.Runtime.UI;
using G3MM4.Gameplay.Shards.Data;
using G3MM4.Gameplay.Cases.Data;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime
{
    [DisallowMultipleComponent]
    public class CaseRelevantObjectGate : MonoBehaviour
    {
        [Header("Case")]
        [SerializeField] private CaseController _caseController;
        [SerializeField] private CaseInterestInspectionUI _inspectionUi;
        [SerializeField] private bool _advanceToInterrogationObjective = true;

        [Header("Completion Message")]
        [SerializeField] private string _title = "Investigation Complete";
        [TextArea(2, 4)]
        [SerializeField] private string _information = "All relevant objects have been scanned.";
        [SerializeField] private string _status = "Talk to Aegis-7";

        private readonly List<CaseInterestObject2D> _relevantObjects = new List<CaseInterestObject2D>();

        public event Action Unlocked;

        public bool IsUnlocked { get; private set; }
        public int RelevantObjectCount => _relevantObjects.Count;

        private void Awake()
        {
            ResolveReferences();
            CacheRelevantObjects();
        }

        private void OnEnable()
        {
            ResolveReferences();
            CacheRelevantObjects();
            SubscribeToRelevantObjects();
            EvaluateProgress(false);
        }

        private void OnDisable()
        {
            UnsubscribeFromRelevantObjects();
        }

        public void RefreshAndEvaluate(bool showMessage)
        {
            CacheRelevantObjects();
            SubscribeToRelevantObjects();
            EvaluateProgress(showMessage);
        }

        private void ResolveReferences()
        {
            if (_caseController == null)
                _caseController = FindFirstObjectByType<CaseController>();

            if (_inspectionUi == null)
                _inspectionUi = FindFirstObjectByType<CaseInterestInspectionUI>();
        }

        private void CacheRelevantObjects()
        {
            _relevantObjects.Clear();

            var objects = FindObjectsByType<CaseInterestObject2D>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            for (int i = 0; i < objects.Length; i++)
            {
                CaseInterestObject2D interestObject = objects[i];
                if (interestObject != null && interestObject.IsUseful)
                    _relevantObjects.Add(interestObject);
            }
        }

        private void SubscribeToRelevantObjects()
        {
            UnsubscribeFromRelevantObjects();

            for (int i = 0; i < _relevantObjects.Count; i++)
                _relevantObjects[i].Scanned += HandleInterestObjectScanned;
        }

        private void UnsubscribeFromRelevantObjects()
        {
            for (int i = 0; i < _relevantObjects.Count; i++)
            {
                if (_relevantObjects[i] != null)
                    _relevantObjects[i].Scanned -= HandleInterestObjectScanned;
            }
        }

        private void HandleInterestObjectScanned(CaseInterestObject2D interestObject, bool shardWasNew)
        {
            EvaluateProgress(true);
        }

        private void EvaluateProgress(bool showMessage)
        {
            if (IsUnlocked || _relevantObjects.Count == 0)
                return;

            for (int i = 0; i < _relevantObjects.Count; i++)
            {
                if (!IsRelevantObjectComplete(_relevantObjects[i]))
                    return;
            }

            Unlock(showMessage);
        }

        private bool IsRelevantObjectComplete(CaseInterestObject2D interestObject)
        {
            if (interestObject == null || !interestObject.IsUseful || !interestObject.HasBeenScanned)
                return false;

            RuneShard shard = interestObject.RewardShard;
            if (shard == null || _caseController == null || _caseController.Inventory == null)
                return true;

            return _caseController.Inventory.IsDiscovered(shard);
        }

        private void Unlock(bool showMessage)
        {
            IsUnlocked = true;

            if (_advanceToInterrogationObjective)
                AdvanceToInterrogationObjective();

            if (showMessage)
                ShowCompletionMessage();

            Unlocked?.Invoke();
        }

        private void AdvanceToInterrogationObjective()
        {
            if (_caseController == null || !_caseController.State.IsStarted)
                return;

            int guard = 0;
            while (!_caseController.State.IsCompleted &&
                   _caseController.State.CurrentObjective.Type != CaseObjectiveType.InterrogateNpc &&
                   guard < 16)
            {
                _caseController.CompleteCurrentObjective();
                guard++;
            }
        }

        private void ShowCompletionMessage()
        {
            if (_inspectionUi == null)
                _inspectionUi = FindFirstObjectByType<CaseInterestInspectionUI>();

            if (_inspectionUi != null)
                _inspectionUi.ShowDetectiveMessage(_title, _information, string.Empty, _status);
        }
    }
}
