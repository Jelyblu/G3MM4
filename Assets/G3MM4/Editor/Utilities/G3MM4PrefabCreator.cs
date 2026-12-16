using G3MM4.Gameplay.Player.Runtime;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace G3MM4.Editor.Utilities
{
    /// <summary>
    /// Editor tool that builds (or updates) the G3MM4 character prefab:
    /// rigid body, capsule collider, sprite renderer under a "Visual"
    /// child, and the click-to-move controller wired to the animator.
    /// Animation clips are built by <see cref="G3MM4AnimationClipFactory"/>
    /// and the state machine by <see cref="G3MM4AnimatorControllerBuilder"/>.
    /// </summary>
    public static class G3MM4PrefabCreator
    {
        private const string CharacterDir = "Assets/Gemma/Graphics/Characters/G3MM4";
        private const string AnimationDir = CharacterDir + "/Animations";
        private const string PrefabDir = "Assets/Gemma/Prefabs/Characters";
        private const string PrefabPath = PrefabDir + "/G3MM4.prefab";
        private const string ControllerPath = AnimationDir + "/G3MM4.controller";
        private const string FootstepClipPath = "Assets/Gemma/Audio/SFX/audio-Pisadas-metalicas-lentas-contra-suelo-de-marmol-co.mp3";
        private const string NoFrictionPath = "Assets/Gemma/Physics/CharacterNoFriction.physicsMaterial2D";
        private const string ReflectionMaterialGuid = "a97c105638bdf8b4a8650670310a4cd3";

        [MenuItem("Gemma/Characters/Create G3MM4 Prefab")]
        public static void CreateOrUpdatePrefab()
        {
            EnsureFolder(AnimationDir);
            EnsureFolder(PrefabDir);

            AnimationClip idle0 = MakeClip("G3MM4_Idle0", "GemmaIdle0.png", 12f);
            MakeClip("G3MM4_Idle1", "GemmaIdle1.png", 12f);
            MakeClip("G3MM4_Idle2", "GemmaIdle2.png", 12f);
            AnimationClip walk = MakeClip("G3MM4_Walk", "GemmaWalckCicle.png", 14f);
            AnimationClip dance = MakeClip("G3MM4_Dance", "GemmaDance.png", 12f);

            AnimatorController controller = G3MM4AnimatorControllerBuilder.BuildAndSave(
                ControllerPath, idle0, walk, dance);
            SavePrefab(controller, idle0);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // ── Prefab assembly ─────────────────────────────────────────────

        private static AnimationClip MakeClip(string name, string textureFile, float frameRate) =>
            G3MM4AnimationClipFactory.CreateOrUpdate(
                name, $"{CharacterDir}/{textureFile}", $"{AnimationDir}/{name}.anim", frameRate);

        private static void SavePrefab(RuntimeAnimatorController controller, AnimationClip idleClip)
        {
            var root = new GameObject("G3MM4");
            try
            {
                ConfigureRigidbody(root);
                ConfigureCollider(root);

                var animator = ConfigureAnimator(root, controller);
                var renderer = CreateVisualChild(root, idleClip);
                var movement = root.AddComponent<ClickToMoveCharacterController>();
                ConfigureMovement(movement, animator, renderer);
                ConfigureFootsteps(root, movement);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void ConfigureRigidbody(GameObject root)
        {
            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 3f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            // Interpolation and a frictionless body keep the walk at exactly _moveSpeed with no 50 Hz
            // judder; with friction the body ran slower than the planted foot and the feet skated.
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath);
        }

        private static void ConfigureCollider(GameObject root)
        {
            var col = root.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Vertical;
            col.size = new Vector2(0.42f, 1.18f);
            col.offset = new Vector2(0f, 0.59f);
        }

        private static Animator ConfigureAnimator(GameObject root, RuntimeAnimatorController controller)
        {
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }

        private static SpriteRenderer CreateVisualChild(GameObject root, AnimationClip idleClip)
        {
            var visual = new GameObject(G3MM4AnimationClipFactory.VisualChildName);
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0.048f, 0.568f, 0f);

            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = G3MM4AnimationClipFactory.GetFirstSpriteFromClip(idleClip);
            renderer.sortingOrder = 10;
            CreateFloorReflection(root, renderer);
            return renderer;
        }

        // A mirrored, tinted copy of her sprite that reads as her reflection on the hotel's polished floor;
        // SpriteReflection keeps it on the same frame as the Visual.
        private static void CreateFloorReflection(GameObject root, SpriteRenderer source)
        {
            var shadow = new GameObject("GemmaShadow");
            shadow.transform.SetParent(root.transform, false);
            shadow.transform.localPosition = new Vector3(0.048f, -0.53f, 0f);
            shadow.transform.localScale = new Vector3(1f, -0.875f, 1f);
            var sr = shadow.AddComponent<SpriteRenderer>();
            sr.sprite = source.sprite;
            sr.color = new Color(0.239f, 0f, 0.263f, 0.851f);
            sr.sortingOrder = 10;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(
                AssetDatabase.GUIDToAssetPath(ReflectionMaterialGuid));
            if (mat != null) sr.sharedMaterial = mat;
            var mirror = new SerializedObject(shadow.AddComponent<SpriteReflection>());
            mirror.FindProperty("_source").objectReferenceValue = source;
            mirror.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── Runtime wiring ──────────────────────────────────────────────

        private static void ConfigureMovement(
            ClickToMoveCharacterController movement,
            Animator animator,
            SpriteRenderer spriteRenderer)
        {
            var so = new SerializedObject(movement);
            so.FindProperty("_groundMask").intValue = GetGroundMask();
            so.FindProperty("_movementMode").enumValueIndex = 0;
            so.FindProperty("_moveSpeed").floatValue = 1.96f;
            so.FindProperty("_stoppingDistance").floatValue = 0.08f;
            so.FindProperty("_flipSpriteToDirection").boolValue = true;
            so.FindProperty("_animator").objectReferenceValue = animator;
            so.FindProperty("_isMovingParameter").stringValue = G3MM4AnimatorControllerBuilder.MovingParameter;
            so.FindProperty("_spriteRenderer").objectReferenceValue = spriteRenderer;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(movement);
        }

        private static void ConfigureFootsteps(GameObject root, ClickToMoveCharacterController movement)
        {
            var source = root.GetComponent<AudioSource>() ?? root.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(FootstepClipPath);
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0.5f;
            source.priority = 112;
            source.dopplerLevel = 0f;

            var so = new SerializedObject(movement);
            so.FindProperty("_footstepAudioSource").objectReferenceValue = source;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(source);
            EditorUtility.SetDirty(movement);
        }

        // ── Utilities ───────────────────────────────────────────────────

        private static int GetGroundMask()
        {
            int layer = LayerMask.NameToLayer("Ground");
            return layer >= 0 ? 1 << layer : 0;
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
