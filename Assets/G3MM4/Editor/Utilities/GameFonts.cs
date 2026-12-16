using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// The game's typefaces as TextMesh Pro assets: Cinzel for titles (inscribed
    /// capitals that match the gold filigree) and Rajdhani for everything read
    /// (technical, legible at small sizes). Both are OFL; licences sit next to the TTFs.
    /// </summary>
    public static class GameFonts
    {
        public const string Folder = "Assets/Gemma/Fonts";
        public const string Display = "Cinzel-Bold";
        public const string Body = "Rajdhani-Medium";
        public const string BodyStrong = "Rajdhani-SemiBold";
        public const string BodyBold = "Rajdhani-Bold";

        private static readonly string[] All = { Display, Body, BodyStrong, BodyBold };
        private const string Fallback = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("G3MM4/UI/Create Game Font Assets")]
        public static void CreateAll()
        {
            foreach (var name in All) Create(name);
            AssetDatabase.SaveAssets();
        }

        public static TMP_FontAsset Load(string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath(name));
            if (asset == null) asset = Create(name);
            return asset;
        }

        private static string AssetPath(string name) => $"{Folder}/{name} SDF.asset";

        private static TMP_FontAsset Create(string name)
        {
            var path = AssetPath(name);
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            var font = AssetDatabase.LoadAssetAtPath<Font>($"{Folder}/{name}.ttf");
            if (font == null)
            {
                Debug.LogError($"[GameFonts] Missing {Folder}/{name}.ttf");
                return null;
            }

            // Dynamic atlas: glyphs (accents, ñ, ¿¡) are added on first use instead of baked per charset.
            var asset = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            asset.name = $"{name} SDF";
            AssetDatabase.CreateAsset(asset, path);

            // The atlas and material live inside the font asset; without these sub-assets they are lost on reload.
            asset.atlasTextures[0].name = $"{name} Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTextures[0], asset);
            asset.material.name = $"{name} Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);

            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Fallback);
            if (fallback != null) asset.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { fallback };

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
