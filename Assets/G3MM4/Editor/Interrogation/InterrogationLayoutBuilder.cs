using G3MM4.Editor.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Editor.Interrogation
{
    /// <summary>
    /// Builds the chat scroll area, the tokens panel, and the input bar
    /// (input field + send/stop buttons) for the Interrogation UI. Kept
    /// separate from <see cref="InterrogationHeaderBuilder"/> so each
    /// section's geometry lives in one focused file.
    /// </summary>
    public static class InterrogationLayoutBuilder
    {
        public struct ChatHandles
        {
            public ScrollRect ScrollRect;
            public RectTransform Content;
        }

        public struct InputBarHandles
        {
            public TMP_InputField Input;
            public Button SendButton;
            public Button StopButton;
        }

        public static ChatHandles BuildChatArea(RectTransform panelRT)
        {
            var chatArea = new GameObject("ChatScroll", typeof(RectTransform),
                typeof(ScrollRect), typeof(Image), typeof(Mask));
            chatArea.transform.SetParent(panelRT, false);
            var caRT = chatArea.GetComponent<RectTransform>();
            caRT.anchorMin = new Vector2(0, 0); caRT.anchorMax = new Vector2(1, 1);
            caRT.offsetMin = new Vector2(15, 190); caRT.offsetMax = new Vector2(-15, -90);

            chatArea.GetComponent<Image>().color = new Color(0.015f, 0.02f, 0.04f, 0.8f);
            chatArea.GetComponent<Mask>().showMaskGraphic = true;
            var outline = chatArea.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0.7f, 1f, 0.1f);
            outline.effectDistance = new Vector2(1, -1);

            var content = new GameObject("Content", typeof(RectTransform),
                typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(chatArea.transform, false);
            var ccRT = content.GetComponent<RectTransform>();
            ccRT.anchorMin = new Vector2(0, 1); ccRT.anchorMax = new Vector2(1, 1);
            ccRT.pivot = new Vector2(0.5f, 1); ccRT.sizeDelta = new Vector2(0, 0);

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
            vlg.spacing = 8; vlg.padding = new RectOffset(10, 10, 10, 10);

            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = chatArea.GetComponent<ScrollRect>();
            scrollRect.content = ccRT;
            scrollRect.horizontal = false;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            return new ChatHandles { ScrollRect = scrollRect, Content = ccRT };
        }

        public static Transform BuildTokensPanel(RectTransform panelRT)
        {
            var label = EditorUIFactory.CreateText("TokensLabel", panelRT, "// AVAILABLE TOKENS", 12,
                new Color(0.5f, 0.35f, 1f, 0.5f), FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            label.GetComponent<TextMeshProUGUI>().raycastTarget = false;
            var tsRT = label.GetComponent<RectTransform>();
            tsRT.anchorMin = new Vector2(0, 0); tsRT.anchorMax = new Vector2(1, 0);
            tsRT.pivot = new Vector2(0.5f, 0); tsRT.anchoredPosition = new Vector2(0, 155);
            tsRT.sizeDelta = new Vector2(-60, 18);

            var panel = EditorUIFactory.CreateUIElement("TokensPanel", panelRT, new Color(0.02f, 0.025f, 0.055f, 0.7f));
            var tpRT = panel.GetComponent<RectTransform>();
            tpRT.anchorMin = new Vector2(0, 0); tpRT.anchorMax = new Vector2(1, 0);
            tpRT.pivot = new Vector2(0.5f, 0); tpRT.anchoredPosition = new Vector2(0, 85);
            tpRT.sizeDelta = new Vector2(-30, 65);

            var outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.5f, 0.3f, 1f, 0.12f);
            outline.effectDistance = new Vector2(1, -1);

            var grid = panel.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(120, 40);
            grid.spacing = new Vector2(6, 4);
            grid.padding = new RectOffset(10, 10, 5, 5);
            grid.childAlignment = TextAnchor.MiddleLeft;
            return panel.transform;
        }

        public static InputBarHandles BuildInputBar(RectTransform panelRT)
        {
            var bar = EditorUIFactory.CreateUIElement("InputBar", panelRT, new Color(0.04f, 0.05f, 0.09f, 0.95f));
            var ibRT = bar.GetComponent<RectTransform>();
            ibRT.anchorMin = new Vector2(0, 0); ibRT.anchorMax = new Vector2(1, 0);
            ibRT.pivot = new Vector2(0.5f, 0); ibRT.anchoredPosition = new Vector2(0, 15);
            ibRT.sizeDelta = new Vector2(-30, 55);

            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = true; hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true; hlg.childForceExpandWidth = false;
            hlg.spacing = 8; hlg.padding = new RectOffset(10, 10, 6, 6);

            var input = BuildInputField(ibRT);
            var send = BuildToolbarButton(ibRT, "SendButton", "> SEND", new Color(0f, 0.6f, 0.35f, 1f), 130);
            var stop = BuildToolbarButton(ibRT, "StopButton", "STOP", new Color(0.7f, 0.15f, 0.2f, 1f), 100);
            stop.gameObject.SetActive(false);

            return new InputBarHandles { Input = input, SendButton = send, StopButton = stop };
        }

        public static TextMeshProUGUI BuildFooter(RectTransform panelRT)
        {
            var footer = EditorUIFactory.CreateText("Footer", panelRT,
                "SYS://GEMMA-4.INTERROGATOR  |  STATUS: ONLINE  |  AES-256", 10,
                new Color(0.25f, 0.3f, 0.4f, 0.4f), FontStyles.Normal, TextAlignmentOptions.Center);
            var f = footer.GetComponent<TextMeshProUGUI>();
            f.raycastTarget = false;
            var fRT = f.rectTransform;
            fRT.anchorMin = new Vector2(0, 0); fRT.anchorMax = new Vector2(1, 0);
            fRT.pivot = new Vector2(0.5f, 0); fRT.sizeDelta = new Vector2(0, 14);
            return f;
        }

        // ── Internals ────────────────────────────────────────────────────

        private static TMP_InputField BuildInputField(RectTransform parent)
        {
            var go = new GameObject("InputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.06f, 0.07f, 0.12f, 1f);
            go.AddComponent<LayoutElement>().flexibleWidth = 1;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(go.transform, false);
            var vpRT = viewport.GetComponent<RectTransform>();
            EditorUIFactory.Stretch(vpRT);
            vpRT.offsetMin = new Vector2(10, 0);
            vpRT.offsetMax = new Vector2(-10, 0);

            var textGo = EditorUIFactory.CreateText("Text", vpRT, "", 16,
                new Color(0.85f, 0.9f, 1f, 1f), FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            EditorUIFactory.Stretch(textGo.GetComponent<RectTransform>());
            var text = textGo.GetComponent<TextMeshProUGUI>();

            var phGo = EditorUIFactory.CreateText("Placeholder", vpRT, "Write in English...", 16,
                new Color(0.4f, 0.5f, 0.6f, 0.5f), FontStyles.Italic, TextAlignmentOptions.MidlineLeft);
            EditorUIFactory.Stretch(phGo.GetComponent<RectTransform>());
            var placeholder = phGo.GetComponent<TextMeshProUGUI>();

            var input = go.GetComponent<TMP_InputField>();
            input.textViewport = vpRT;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.fontAsset = text.font;
            return input;
        }

        private static Button BuildToolbarButton(RectTransform parent, string name, string label, Color color, float width)
        {
            var go = EditorUIFactory.CreateUIElement(name, parent, color);
            go.AddComponent<LayoutElement>().preferredWidth = width;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            var lblGo = EditorUIFactory.CreateText("Label", go.transform, label, 16, Color.white,
                FontStyles.Bold, TextAlignmentOptions.Center);
            EditorUIFactory.Stretch(lblGo.GetComponent<RectTransform>());
            return btn;
        }
    }
}
