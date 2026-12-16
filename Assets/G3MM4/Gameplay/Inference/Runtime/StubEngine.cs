using System;
using System.Threading;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Fake inference engine for Editor testing. Simulates token-by-token
    /// streaming with canned responses so the UI can be developed and
    /// tested without a real model or an Android device.
    /// </summary>
    public class StubEngine : InferenceEngineBase
    {
        protected override bool RequiresModelFile => false;

        [Header("Stub Settings")]
        [Tooltip("Simulated delay in ms between tokens")]
        [SerializeField] private int _tokenDelayMs = 45;

        private static readonly string[] _cannedResponses = new[]
        {
            "Hola, soy Gemma ejecutandose localmente en tu dispositivo. " +
            "Estoy lista para ayudarte con lo que necesites dentro del juego.",

            "El modelo Gemma 4 1B cuantizado a INT4 ocupa aproximadamente 500 MB " +
            "en memoria y puede generar alrededor de 15 tokens por segundo en un " +
            "dispositivo movil moderno con GPU Adreno o Mali.",

            "Para optimizar el rendimiento en dispositivos moviles, recomiendo " +
            "usar un contexto maximo de 1024 tokens y temperatura 0.7 para " +
            "respuestas mas coherentes en el juego.",

            "Puedo funcionar como NPC interactivo, sistema de hints, o " +
            "narrador dinamico. La inferencia corre en un hilo separado " +
            "para no afectar los FPS del juego."
        };

        private int _responseIndex;

        protected override void LoadModelNative(string absoluteModelPath, InferenceConfig config)
        {
            // Simulate load time.
            Thread.Sleep(300);
            Debug.Log($"[StubEngine] Simulated model load from: {absoluteModelPath}");
        }

        protected override void UnloadModelNative()
        {
            Debug.Log("[StubEngine] Model unloaded (stub).");
        }

        protected override string GenerateResponseNative(string prompt)
        {
            string response;
            if (prompt.Contains("TranslationPuzzle") || prompt.Contains("JSON") || prompt.Contains("jsonSchema"))
            {
                response = @"{
                  ""source_text"": ""This is a highly confidential corporate message."",
                  ""correct_words"": [""Este"", ""es"", ""un"", ""mensaje"", ""corporativo"", ""altamente"", ""confidencial.""],
                  ""distractor_words"": [""calle"", ""arma"", ""virus"", ""comer""],
                  ""difficulty"": ""medium"",
                  ""topic_tag"": ""corporate""
                }";
            }
            else
            {
                response = PickResponse();
            }
            // Simulate inference time.
            Thread.Sleep(response.Length * _tokenDelayMs / 4);
            return response;
        }

        protected override string GenerateResponseStreamingNative(
            string prompt,
            Action<string> onToken,
            CancellationToken ct)
        {
            string response = PickResponse();

            // Simulate token-by-token generation by splitting into words.
            string[] words = response.Split(' ');
            var sb = new System.Text.StringBuilder(response.Length);

            for (int i = 0; i < words.Length; i++)
            {
                ct.ThrowIfCancellationRequested();

                string token = (i > 0 ? " " : "") + words[i];
                sb.Append(token);
                onToken?.Invoke(token);

                Thread.Sleep(_tokenDelayMs);
            }

            return sb.ToString();
        }

        protected override void ResetSessionNative()
        {
            Debug.Log("[StubEngine] Session reset (stub).");
        }

        private string PickResponse()
        {
            string r = _cannedResponses[_responseIndex % _cannedResponses.Length];
            _responseIndex++;
            return r;
        }
    }
}
