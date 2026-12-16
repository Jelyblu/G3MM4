using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static G3MM4.Editor.Utilities.Room404UIFactory;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Builds the visual presence of Vesper in the Room 404 scene: the
    /// scattered LineRenderer "traces" that suggest a body under a
    /// blanket, and the status card that surfaces companion-link vitals.
    /// Kept separate from the room UI factory because the trace geometry
    /// is a one-off narrative asset, not reusable UI.
    /// </summary>
    public static class Room404VesperVisuals
    {
        private const string UiPortraitFramePath = "Assets/Gemma/Graphics/UI/MarcoPersonajes.png";
        private const string UiAiEmblemPath = "Assets/Gemma/Graphics/UI/EmblemaIA2.png";

        public static void CreateScenePresence()
        {
            var root = new GameObject("Vesper");
            root.transform.position = new Vector3(-2.05f, -0.55f, -0.05f);
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

            Color skin = new Color(1f, 0.55f, 0.82f, 0.82f);
            Color blanket = new Color(0.5f, 0.16f, 0.38f, 0.72f);
            Color signal = new Color(0.25f, 0.92f, 1f, 0.8f);

            CreateTraceLine(root.transform, "Vesper_HeadTrace",
                CreateEllipse(-0.72f, 0.27f, 0.22f, 0.16f, 28),
                skin, skin, 0.045f, loop: true);

            CreateTraceLine(root.transform, "Vesper_ShoulderTrace", new[]
            {
                new Vector3(-1.05f, 0.02f, 0f), new Vector3(-0.64f, 0.16f, 0f),
                new Vector3(-0.12f, 0.11f, 0f), new Vector3(0.58f, -0.04f, 0f),
                new Vector3(1.08f, -0.18f, 0f)
            }, skin, new Color(1f, 0.32f, 0.72f, 0.55f), 0.055f, loop: false);

            CreateTraceLine(root.transform, "Vesper_BlanketTrace", new[]
            {
                new Vector3(-1.18f, -0.18f, 0f), new Vector3(-0.58f, -0.32f, 0f),
                new Vector3(0.18f, -0.28f, 0f),  new Vector3(0.92f, -0.44f, 0f),
                new Vector3(1.24f, -0.62f, 0f)
            }, blanket, new Color(0.86f, 0.23f, 0.56f, 0.58f), 0.12f, loop: false);

            CreateTraceLine(root.transform, "Vesper_LinkPulse", new[]
            {
                new Vector3(0.58f, 0.28f, 0f), new Vector3(0.76f, 0.28f, 0f),
                new Vector3(0.84f, 0.42f, 0f), new Vector3(0.94f, 0.14f, 0f),
                new Vector3(1.04f, 0.28f, 0f), new Vector3(1.25f, 0.28f, 0f)
            }, signal, signal, 0.04f, loop: false);
        }

        public static void CreateStatusCard(Transform parent)
        {
            var panel = CreateSpritePanel(parent, "VesperPresence",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 386f, 24f, 334f, 384f),
                UiPortraitFramePath, "MarcoPersonajes_0",
                new Color(1f, 0.94f, 1f, 0.98f), Image.Type.Simple);

            var body = CreatePanel(panel, "VesperBody", StretchWithPadding(48f, 54f, 48f, 58f));
            body.GetComponent<Image>().color = new Color(0.018f, 0.014f, 0.026f, 0.78f);

            CreateSpriteImage(body, "SignalEmblem",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, -96f, 74f, 74f),
                UiAiEmblemPath, "EmblemaIA2_0",
                new Color(0.55f, 1f, 1f, 0.85f), true);

            var name = CreateText(body, "Name",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, 116f, 210f, 30f),
                "VESPER", 22, FontStyles.Bold, TextAlignmentOptions.Center);
            name.color = new Color(1f, 0.76f, 0.92f, 1f);

            var vitals = CreateText(body, "Vitals",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, 72f, 214f, 48f),
                "breathing: shallow\nlink: active", 14, FontStyles.Bold, TextAlignmentOptions.Center);
            vitals.color = new Color(0.62f, 0.94f, 1f, 1f);
            vitals.textWrappingMode = TextWrappingModes.Normal;

            CreateStatusChip(body, "VesperSignalChip",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, 28f, 184f, 30f),
                UiAiEmblemPath, "EmblemaIA2_0", "COMPANION LINK",
                new Color(0.64f, 1f, 1f, 1f));

            var pulse = CreatePanel(body, "PulseTrace",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, 4f, 204f, 3f));
            pulse.GetComponent<Image>().color = new Color(0.25f, 0.9f, 1f, 0.78f);

            var note = CreateText(body, "Note",
                Anchored(0.5f, 0.5f, 0.5f, 0.5f, 0f, -38f, 212f, 58f),
                "Silent. One hand still locked around the interface cable.",
                13, FontStyles.Normal, TextAlignmentOptions.Center);
            note.color = new Color(0.9f, 0.82f, 0.88f, 1f);
            note.textWrappingMode = TextWrappingModes.Normal;
        }

        // ── Internals ────────────────────────────────────────────────────

        private static void CreateTraceLine(
            Transform parent, string name, Vector3[] points,
            Color startColor, Color endColor, float width, bool loop)
        {
            var go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(parent, false);

            var line = go.GetComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = points.Length;
            line.SetPositions(points);
            line.loop = loop;
            line.startColor = startColor;
            line.endColor = endColor;
            line.startWidth = width;
            line.endWidth = width;
            line.numCapVertices = 8;
            line.numCornerVertices = 8;
            line.sortingOrder = -20;

            var mat = GetLineMaterial();
            if (mat != null) line.sharedMaterial = mat;
        }

        private static Vector3[] CreateEllipse(float cx, float cy, float rx, float ry, int segments)
        {
            var points = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float a = (Mathf.PI * 2f * i) / segments;
                points[i] = new Vector3(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry, 0f);
            }
            return points;
        }

        private static Material GetLineMaterial()
        {
            var mat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            if (mat != null) return mat;
            var shader = Shader.Find("Sprites/Default");
            return shader != null ? new Material(shader) : null;
        }
    }
}
