#if TOOLS
using System.Collections.Generic;
using System.Linq;
using G3MM4.Game.Inference;
using Godot;

namespace G3MM4.Addons.AndroidLlm
{
    /// <summary>
    /// Lists what an Android build with on-device Gemma still needs, so a missing model or a
    /// wrong export setting shows up before a long build instead of as a crash on the phone.
    /// Read-only: it changes no setting.
    /// </summary>
    public static class AndroidSetupChecker
    {
        private const string TestScene = "res://Scenes/Test/AndroidInferenceTest.tscn";

        public static void ShowReport()
        {
            var lines = Check();
            bool allOk = lines.All(l => l.StartsWith("OK"));
            string body = string.Join("\n", lines);
            GD.Print("[AndroidSetup]\n" + body);
            var dialog = new AcceptDialog { Title = allOk ? "Android listo" : "Android: falta algo", DialogText = body };
            dialog.Confirmed += dialog.QueueFree;
            dialog.Canceled += dialog.QueueFree;
            EditorInterface.Singleton.PopupDialogCentered(dialog);
        }

        public static List<string> Check()
        {
            var lines = new List<string>();

            string model = "res://" + GemmaEngine.DefaultAndroidModel;
            if (FileAccess.FileExists(model))
            {
                using var file = FileAccess.Open(model, FileAccess.ModeFlags.Read);
                lines.Add($"REVISAR: el modelo está en res:// ({file.GetLength() / (1024 * 1024)} MB) y entra al APK; es más rápido pasarlo con adb (ver documentacion/Systems/android-device-test.md, «Pasos», paso 6)");
            }
            else
            {
                lines.Add("OK el modelo no va en el APK: la app lo descarga sola al primer arranque (o pásalo con adb a /sdcard/Android/data/<paquete>/files/Models/; ver documentacion/Systems/model-download.md)");
            }

            string aarProblem = PluginAarCheck.Problem(debug: false);
            lines.Add(aarProblem == null
                ? $"OK plugin G3MM4LiteRtLm compilado (protocolo {G3MM4.Game.Inference.AndroidLlmPluginClient.ProtocolVersion})"
                : $"FALTA recompilar el plugin: {aarProblem}");
            string fliteProblem = FliteExportPlugin.Problem("android-arm64");
            lines.Add(fliteProblem == null
                ? "OK libg3mm4_flite para arm64 (la voz de los personajes)"
                : $"FALTA la librería de Flite: {fliteProblem}");

            var preset = FindAndroidPreset();
            if (preset == null)
            {
                lines.Add("FALTA un preset de exportación Android (Proyecto > Exportar)");
            }
            else
            {
                var (config, options) = preset.Value;
                lines.Add(config.GetValue(options, "gradle_build/use_gradle_build", false).AsBool()
                    ? "OK Gradle build" : "CAMBIAR: activar Use Gradle Build (los plugins lo necesitan)");
                lines.Add(config.GetValue(options, "architectures/arm64-v8a", false).AsBool()
                    ? "OK ARM64" : "CAMBIAR Architectures: activar arm64-v8a");
                string minSdk = config.GetValue(options, "gradle_build/min_sdk", "").AsString();
                lines.Add(string.IsNullOrEmpty(minSdk) || int.Parse(minSdk) >= 24
                    ? "OK SDK mínimo" : "CAMBIAR SDK mínimo a 24 o más");
            }

            lines.Add(ResourceLoader.Exists(TestScene)
                ? "OK escena de prueba" : $"FALTA la escena de prueba {TestScene}");
            return lines;
        }

        private static (ConfigFile Config, string OptionsSection)? FindAndroidPreset()
        {
            var config = new ConfigFile();
            if (config.Load("res://export_presets.cfg") != Error.Ok) return null;
            foreach (string section in config.GetSections())
            {
                if (section.EndsWith(".options")) continue;
                if (config.GetValue(section, "platform", "").AsString() == "Android")
                    return (config, section + ".options");
            }
            return null;
        }
    }
}
#endif
