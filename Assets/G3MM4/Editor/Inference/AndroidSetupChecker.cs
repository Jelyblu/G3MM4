using System.Collections.Generic;
using System.IO;
using System.Linq;
using G3MM4.Gameplay.Inference.Runtime;
using UnityEditor;
using UnityEngine;

namespace G3MM4.Editor.Inference
{
    /// <summary>
    /// Lists what an Android build with on-device Gemma still needs, so a
    /// missing model or a wrong player setting shows up before a long build
    /// instead of as a crash on the phone. Read-only: it changes no setting.
    /// </summary>
    public static class AndroidSetupChecker
    {
        private const string GradleTemplate = "Assets/Plugins/Android/mainTemplate.gradle";
        private const string GradleDependency = "com.google.ai.edge.litertlm:litertlm-android";
        private const string BridgeSource = "Assets/Plugins/Android/LiteRtLmBridge.java";

        [MenuItem("G3MM4/Android/Check Android Setup")]
        public static void CheckFromMenu()
        {
            var lines = Check();
            bool allOk = lines.All(l => l.StartsWith("OK"));
            string body = string.Join("\n", lines);
            Debug.Log("[AndroidSetup]\n" + body);
            EditorUtility.DisplayDialog(allOk ? "Android listo" : "Android: falta algo", body, "Cerrar");
        }

        public static List<string> Check()
        {
            var lines = new List<string>();

            string model = Path.Combine(Application.streamingAssetsPath, GemmaEngine.DefaultAndroidModel);
            lines.Add(File.Exists(model)
                ? $"REVISAR: el modelo está en StreamingAssets ({new FileInfo(model).Length / (1024 * 1024)} MB) y entra al APK; es más rápido pasarlo con adb (ver guía)"
                : "OK el modelo no va en el APK; pásalo al teléfono con adb (ver guía)");

            string gradle = File.Exists(GradleTemplate) ? File.ReadAllText(GradleTemplate) : string.Empty;
            lines.Add(gradle.Contains(GradleDependency)
                ? "OK dependencia de LiteRT-LM en mainTemplate.gradle"
                : $"FALTA {GradleDependency} en mainTemplate.gradle");
            lines.Add(File.Exists(BridgeSource)
                ? "OK puente LiteRtLmBridge.java"
                : $"FALTA {BridgeSource}");

            lines.Add(PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP
                ? "OK IL2CPP" : "CAMBIAR Scripting Backend a IL2CPP");
            lines.Add((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0
                ? "OK ARM64" : "CAMBIAR Target Architectures: activar ARM64");
            lines.Add((int)PlayerSettings.Android.minSdkVersion >= 24
                ? $"OK SDK mínimo {(int)PlayerSettings.Android.minSdkVersion}" : "CAMBIAR SDK mínimo a 24 o más");
            lines.Add(File.Exists(AndroidInferenceTestSceneBuilder.ScenePath)
                ? "OK escena de prueba" : "FALTA la escena de prueba: G3MM4 > Test > Build Android Inference Test Scene");
            return lines;
        }
    }
}
