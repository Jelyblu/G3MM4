using G3MM4.Editor.Utilities;
using G3MM4.Gameplay.Lobby.Data;
using G3MM4.Gameplay.Lobby.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace G3MM4.Editor.Lobby
{
    /// <summary>
    /// What makes the Lobby feel inhabited: music, Marius's typed greeting and the fade
    /// to black before a case loads. Called by <see cref="LobbySceneBuilder"/>.
    /// </summary>
    public static class LobbyAmbienceBuilder
    {
        public const string MariusLinesPath = "Assets/Gemma/Data/Lobby/MariusLobbyLines.asset";
        private const string TypingClip = "Assets/Gemma/Audio/SFX/audio-Maquina-de-escribir-ciberpunk-en-bucle-sonido-de-t.mp3";

        public static AudioSource BuildMusic(Scene scene)
        {
            var go = new GameObject("LobbyMusic", typeof(AudioSource));
            SceneManager.MoveGameObjectToScene(go, scene);
            var source = go.GetComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(LobbyStyle.MusicClip);
            source.loop = true;
            source.playOnAwake = true;
            source.volume = 0.4f;
            return source;
        }

        public static void BuildMarius(Transform canvasRoot, TextMeshProUGUI line)
        {
            var typing = canvasRoot.gameObject.AddComponent<AudioSource>();
            typing.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(TypingClip);
            typing.loop = true;
            typing.playOnAwake = false;
            typing.volume = 0.35f;

            var greeting = line.gameObject.AddComponent<MariusGreeting>();
            var so = new SerializedObject(greeting);
            so.FindProperty("_lines").objectReferenceValue = EnsureLines();
            so.FindProperty("_label").objectReferenceValue = line;
            so.FindProperty("_typingAudio").objectReferenceValue = typing;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static LobbyEnterTransition BuildTransition(Transform canvasRoot, AudioSource music)
        {
            var overlay = Room404UIFactory.CreatePanel(canvasRoot, "EnterTransition", Room404UIFactory.StretchFull());
            overlay.GetComponent<UnityEngine.UI.Image>().color = Color.black;
            overlay.gameObject.AddComponent<CanvasGroup>();

            var label = Room404UIFactory.CreateText(overlay, "Label",
                Room404UIFactory.Anchored(0f, 0.5f, 1f, 0.5f, 0f, 0f, -200f, 140f),
                "", 30, FontStyles.Bold, TextAlignmentOptions.Center);
            label.color = LobbyStyle.Cyan;
            label.characterSpacing = 6f;
            LobbyStyle.Display(label);

            var transition = overlay.gameObject.AddComponent<LobbyEnterTransition>();
            var so = new SerializedObject(transition);
            so.FindProperty("_label").objectReferenceValue = label;
            so.FindProperty("_music").objectReferenceValue = music;
            so.ApplyModifiedPropertiesWithoutUndo();
            return transition;
        }

        // Created once with a starting set; never overwritten, so edits in the Inspector survive rebuilds.
        private static MariusLineSet EnsureLines()
        {
            var existing = AssetDatabase.LoadAssetAtPath<MariusLineSet>(MariusLinesPath);
            if (existing != null) return existing;

            var set = ScriptableObject.CreateInstance<MariusLineSet>();
            AssetDatabase.CreateAsset(set, MariusLinesPath);
            var so = new SerializedObject(set);
            Fill(so, "_firstVisit",
                "Bienvenida al taller, chatarra. No toques los viales verdes.",
                "Tengo un caso que paga en cristal. Siéntate, preciosa, y escucha.");
            Fill(so, "_caseInProgress",
                "¿Otra vez aquí, chatarra? El Bastión no se va a investigar solo.",
                "Dejaste el caso a medias. Yo también lo hacía, y mira dónde acabé.",
                "El vino se acaba antes que mis casos. Vuelve al trabajo, preciosa.");
            Fill(so, "_afterCase",
                "Buen trabajo. No te acostumbres a oírmelo decir.",
                "Un caso cerrado. La ciudad no se ha enterado, pero yo sí.",
                "Hay un cliente nuevo esperando. Mala cara, buen dinero.");
            Fill(so, "_allCasesDone",
                "No queda nada en la mesa, chatarra. Por ahora.",
                "Se acabaron los casos. Disfruta del silencio; no dura.");
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return set;
        }

        private static void Fill(SerializedObject so, string field, params string[] lines)
        {
            var list = so.FindProperty(field);
            list.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) list.GetArrayElementAtIndex(i).stringValue = lines[i];
        }
    }
}
