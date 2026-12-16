using G3MM4.Gameplay.Shared.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace G3MM4.Editor.Case01
{
    /// <summary>
    /// Gives the Case 01 hotel scene the painted look of the Lobby: full-resolution rendering
    /// (no pixel-perfect downscale), painted backdrop with a parallax foreground, a camera that
    /// follows G3MM4, 2D lights, post-processing and the screen frame. Only touches objects it
    /// owns (HotelLook, CaseHUD) plus the camera, and hides the old pixel-art layers instead of
    /// deleting them, so it is safe to re-run.
    /// </summary>
    public static class Case01HotelLookBuilder
    {
        public const string ScenePath = "Assets/Gemma/Scenes/Test/Case01Test.unity";
        private const string ArtFolder = "Assets/Gemma/Graphics/Scenarios/Hotel/";
        private const string BackArt = ArtFolder + "HotelLobbyBack.png";
        private const string MidArt = ArtFolder + "HotelLobbyMid.png";
        private const string FrontArt = ArtFolder + "HotelLobbyFront.png";
        private const string RootName = "HotelLook";
        private static readonly string[] OldLayers = { "LH3Layers_0", "LHBG_0", "LHFront_0", "LHMID_0", "LHMID_2", "LHMID_3" };

        // Camera travel and the backdrop scale that covers it on screens up to ~21:9.
        private const float CameraMinX = -2.5f;
        private const float CameraMaxX = 1f;
        private const float DesignScale = 1.27f;
        private const float BackdropY = -0.75f;

        [MenuItem("G3MM4/Scenes/Case01 Apply Hotel Look (safe)")]
        public static void Apply()
        {
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty)
                {
                    Debug.LogError("[Case01HotelLook] Save or discard the open scenes first.");
                    return;
                }

            ImportArt();
            var scene = EditorSceneManager.GetActiveScene().path == ScenePath
                ? EditorSceneManager.GetActiveScene()
                : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            foreach (var name in OldLayers)
            {
                var layer = GameObject.Find(name);
                if (layer != null) layer.SetActive(false);
            }

            var root = new GameObject(RootName).transform;
            var camera = SetUpCamera();
            float midX = (CameraMinX + CameraMaxX) * 0.5f;
            Backdrop(root, "HotelLobby_Back", BackArt, new Vector3(midX, BackdropY, 5f), 0f, -20);
            // Three depths: the room (moves with the world), chandeliers in the air, columns up front.
            Backdrop(root, "HotelLobby_Mid", MidArt, new Vector3(midX, BackdropY + 0.9f, 2f), -0.12f, -10);
            Backdrop(root, "HotelLobby_Front", FrontArt, new Vector3(midX, BackdropY, -2f), -0.3f, 40);
            Case01HotelAtmosphere.Build(root, camera);
            Case01HotelProps.Place();
            Case01HotelHudBuilder.Build(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Case01HotelLook] Hotel look applied to " + ScenePath);
        }

        private static Camera SetUpCamera()
        {
            var camera = Camera.main;
            // The pixel-perfect camera rendered the whole scene at 314x173 and blew it up:
            // that was most of the blur. The art is painted now, so render at full resolution.
            var ppc = camera.GetComponent<PixelPerfectCamera>();
            if (ppc != null) ppc.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.02f, 0.06f, 1f);
            camera.GetComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            var follow = camera.GetComponent<CameraFollow2D>() ?? camera.gameObject.AddComponent<CameraFollow2D>();
            var so = new SerializedObject(follow);
            var player = GameObject.Find("G3MM4");
            so.FindProperty("_target").objectReferenceValue = player != null ? player.transform : null;
            so.FindProperty("_minX").floatValue = CameraMinX;
            so.FindProperty("_maxX").floatValue = CameraMaxX;
            so.ApplyModifiedPropertiesWithoutUndo();
            return camera;
        }

        private static void Backdrop(Transform root, string name, string art, Vector3 position, float follow, int order)
        {
            var go = new GameObject(name, typeof(SpriteRenderer));
            go.transform.SetParent(root, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * DesignScale;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(art);
            sr.sortingOrder = order;
            // Same lit sprite material as the characters, so the scene's 2D lights reach the backdrop.
            var reference = GameObject.Find("Visual");
            if (reference != null) sr.sharedMaterial = reference.GetComponent<SpriteRenderer>().sharedMaterial;
            var layer = go.AddComponent<ParallaxLayer2D>();
            var so = new SerializedObject(layer);
            so.FindProperty("_follow").floatValue = follow;
            so.FindProperty("_designScale").floatValue = DesignScale;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static readonly string[] CharacterSheets =
        {
            "Assets/Gemma/Graphics/Characters/G3MM4/GemmaIdle0.png", "Assets/Gemma/Graphics/Characters/G3MM4/GemmaIdle1.png",
            "Assets/Gemma/Graphics/Characters/G3MM4/GemmaIdle2.png", "Assets/Gemma/Graphics/Characters/G3MM4/GemmaWalckCicle.png",
            "Assets/Gemma/Graphics/Characters/G3MM4/GemmaDance.png", "Assets/Gemma/Graphics/Characters/Aegis/AegisIdle.png",
        };

        private static void ImportArt()
        {
            // The character sheets were repainted from the pixel-art frames at 2x resolution
            // (see documentacion/Systems/cases.md); bilinear keeps them painted, HQ keeps them clean.
            foreach (var path in CharacterSheets)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer == null) continue;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            foreach (var path in new[] { BackArt, MidArt, FrontArt })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                // Default compression smeared the old art into blocks; HQ keeps the painting clean.
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.alphaIsTransparency = path != BackArt;
                importer.SaveAndReimport();
            }
        }
    }
}
