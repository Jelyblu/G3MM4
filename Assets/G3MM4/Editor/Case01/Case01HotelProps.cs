using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Case01
{
    /// <summary>
    /// Re-seats the props that belong to the architecture (desk, door, elevator) on the painted
    /// hotel. Values are absolute, so re-running gives the same layout. Free-standing props on
    /// the floor keep their designer positions.
    /// </summary>
    public static class Case01HotelProps
    {
        // Measured on the painting at Case01HotelLookBuilder's layout scale.
        private const float DeskTop = -1.82f;
        private const float FloorFront = -3.78f;

        private static readonly (string name, Vector3 scale, float x, float y, bool seatOnY)[] Layout =
        {
            ("Interest_BOOKED_Terminal", new Vector3(0.17f, 0.22f, 0.37f), -3.4f, DeskTop, true),
            ("Interest_SERVICE_Bell", new Vector3(0.17f, 0.17f, 0.23f), -1f, DeskTop, true),
            // Over the arched hallway door that leads to the rooms.
            ("Interest_ROOM_DoorPlaque", new Vector3(0.25f, 0.22f, 1f), 2.07f, 0.35f, false),
            ("Interest_ILLEGAL_SignalCache", new Vector3(0.43f, 0.5f, 1f), 5.9f, FloorFront, true),
        };

        private const string PaintedFolder = "Assets/Gemma/Graphics/Scenarios/Hotel/Props/";

        public static void Place()
        {
            UsePaintedSprites();
            foreach (var (name, scale, x, y, seatOnY) in Layout)
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                var t = go.transform;
                t.localScale = scale;
                t.position = new Vector3(x, y, t.position.z);
                if (seatOnY)
                {
                    // Sprites pivot at different heights: put the bottom edge on the surface.
                    var bounds = go.GetComponent<SpriteRenderer>().bounds;
                    t.position += new Vector3(0f, y - bounds.min.y, 0f);
                }
                EditorUtility.SetDirty(t);
            }

            // The old floor strip is only a collider now; its flat sprite covered the painted floor.
            var ground = GameObject.Find("Ground");
            if (ground != null && ground.TryGetComponent<SpriteRenderer>(out var sr)) sr.enabled = false;
        }

        // Every prop was repainted from its pixel-art sprite (Props/<sprite name>.png at 2x).
        // Same pivot and twice the pixels per unit, so size and placement don't change.
        private static void UsePaintedSprites()
        {
            foreach (var renderer in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                var original = renderer.sprite;
                if (original == null || !original.texture.name.StartsWith("Items")) continue;
                string path = PaintedFolder + original.name + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = original.pixelsPerUnit * 2f;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height);
                importer.SetTextureSettings(settings);
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
                renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                EditorUtility.SetDirty(renderer);
            }
        }
    }
}
