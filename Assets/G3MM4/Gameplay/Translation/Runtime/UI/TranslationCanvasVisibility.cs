using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace G3MM4.Gameplay.Translation.Runtime.UI
{
    /// <summary>
    /// Owns show/hide semantics for the translation minigame UI. Uses
    /// <see cref="CanvasGroup.alpha"/> so children stay reachable (previous
    /// bug: someone had turned MainPanel off at the GameObject level, and
    /// enabling the Canvas didn't wake it back up). Also enforces defensive
    /// re-activation of the content subtree when made visible, respecting
    /// children whose visibility is managed by code (e.g. ResultPanel).
    /// </summary>
    public sealed class TranslationCanvasVisibility
    {
        private static readonly string[] SelfManagedChildren = { "ResultPanel" };

        private readonly Canvas _canvas;
        private readonly CanvasGroup _canvasGroup;
        private readonly Transform _repairRoot;

        public TranslationCanvasVisibility(Canvas canvas, GameObject fallbackHost)
        {
            _canvas = canvas;
            _repairRoot = _canvas != null ? _canvas.transform : fallbackHost.transform;
            _canvasGroup = EnsureCanvasGroup(canvas, fallbackHost);
        }

        public bool IsVisible
        {
            get
            {
                if (_canvasGroup != null) return _canvasGroup.alpha > 0.01f;
                if (_canvas != null) return _canvas.enabled && _canvas.gameObject.activeInHierarchy;
                return _repairRoot.gameObject.activeInHierarchy;
            }
        }

        /// <summary>True while the Canvas GameObject is enabled and active.</summary>
        public bool IsCanvasActive
        {
            get
            {
                if (_canvas == null) return _repairRoot.gameObject.activeInHierarchy;
                return _canvas.isActiveAndEnabled && _canvas.gameObject.activeInHierarchy;
            }
        }

        public void SetVisible(bool visible)
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = visible ? 1f : 0f;
                _canvasGroup.interactable   = visible;
                _canvasGroup.blocksRaycasts = visible;
            }
            if (_canvas != null) _canvas.enabled = visible;
            if (visible) RepairContentTree();
        }

        public void RepairContentTree()
        {
            for (int i = 0; i < _repairRoot.childCount; i++)
                ActivateBranch(_repairRoot.GetChild(i));
        }

        /// <summary>True when focus is in a text-input field — hotkeys should be ignored.</summary>
        public static bool IsTextInputFocused()
        {
            GameObject selected = EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null) return false;
            return selected.GetComponent<TMP_InputField>() != null
                || selected.GetComponent<InputField>() != null;
        }

        private static void ActivateBranch(Transform t)
        {
            if (Array.IndexOf(SelfManagedChildren, t.name) >= 0) return;
            // Templates are cloned by code and must stay off, or a stray "WORD" tile shows up.
            if (t.name.EndsWith("_Template", StringComparison.Ordinal)) return;
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            for (int i = 0; i < t.childCount; i++)
                ActivateBranch(t.GetChild(i));
        }

        private static CanvasGroup EnsureCanvasGroup(Canvas canvas, GameObject fallback)
        {
            GameObject host = canvas != null ? canvas.gameObject : fallback;
            var cg = host.GetComponent<CanvasGroup>();
            if (cg == null) cg = host.AddComponent<CanvasGroup>();
            return cg;
        }
    }
}
