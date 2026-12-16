using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace G3MM4.Editor.Case01
{
    /// <summary>
    /// Lights and post-processing for the hotel. The painting already has its own light; the
    /// 2D lights dim the room a little and push colour back where the art glows, so the
    /// characters and props pick up the same magenta, gold and teal as the backdrop.
    /// </summary>
    public static class Case01HotelAtmosphere
    {
        private const string ProfilePath = "Assets/Gemma/Rendering/Case01HotelVolume.asset";

        public static void Build(Transform root, Camera camera)
        {
            var lights = new GameObject("Lights").transform;
            lights.SetParent(root, false);
            var global = Light(lights, "GlobalLight", Light2D.LightType.Global, Vector3.zero,
                new Color(0.86f, 0.83f, 1f), 0.8f, 0f);
            // Positions follow the painting (Case01HotelLookBuilder lays it out at a fixed scale).
            Light(lights, "LotusNeon", Light2D.LightType.Point, new Vector3(-2.46f, 1.2f, 0f),
                new Color(1f, 0.35f, 0.9f), 1.1f, 4.5f);
            Light(lights, "ElevatorGold", Light2D.LightType.Point, new Vector3(5.4f, -1.2f, 0f),
                new Color(1f, 0.76f, 0.4f), 0.8f, 3.8f);
            Light(lights, "BarGlow", Light2D.LightType.Point, new Vector3(-9.2f, -1.9f, 0f),
                new Color(0.72f, 0.4f, 1f), 0.8f, 4f);
            Light(lights, "WindowCity", Light2D.LightType.Point, new Vector3(-6.2f, 0.4f, 0f),
                new Color(0.4f, 0.9f, 1f), 0.6f, 4f);
            global.transform.SetAsFirstSibling();

            var volume = new GameObject("PostProcessVolume", typeof(Volume)).GetComponent<Volume>();
            volume.transform.SetParent(root, false);
            volume.isGlobal = true;
            volume.sharedProfile = LoadOrCreateProfile();
        }

        private static Light2D Light(Transform parent, string name, Light2D.LightType type, Vector3 position,
            Color color, float intensity, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light2D>();
            light.lightType = type;
            light.color = color;
            light.intensity = intensity;
            if (type == Light2D.LightType.Point)
            {
                light.pointLightOuterRadius = radius;
                light.pointLightInnerRadius = radius * 0.15f;
                light.falloffIntensity = 0.7f;
            }
            return light;
        }

        // Created once: later tweaks in the Inspector survive re-running the builder.
        private static VolumeProfile LoadOrCreateProfile()
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (existing != null) return existing;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.65f);
            bloom.tint.Override(new Color(1f, 0.86f, 1f));

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.38f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(new Color(0.06f, 0f, 0.1f));

            var grade = profile.Add<ColorAdjustments>(true);
            grade.contrast.Override(12f);
            grade.saturation.Override(8f);

            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }
    }
}
