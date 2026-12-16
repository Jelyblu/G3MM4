---
type: architecture
project: G3MM4
status: maintained
summary: Capa de inferencia LLM — abstracción única sobre Ollama (editor), LiteRT-LM (Android on-device, vía GemmaEngine), MediaPipe (alternativa) y Stub (pruebas de UI).
---

# Inference

## Propósito

Ejecutar prompts contra un LLM y devolver texto o DTOs tipados al gameplay. Encapsula tres runtimes diferentes (Ollama HTTP local, MediaPipe on-device Android, Stub enlatado) tras una interfaz común, de modo que cambiar de plataforma no altera una sola línea de gameplay.

## Contrato público

- **`IInferenceEngine`** — [`Assets/G3MM4/Gameplay/Inference/Runtime/IInferenceEngine.cs`](../../Assets/G3MM4/Gameplay/Inference/Runtime/IInferenceEngine.cs). Interfaz que todo sistema de gameplay usa. No importar tipos concretos (`OllamaEngine`, `MediaPipeEngine`) fuera de este módulo.

  ```csharp
  Task LoadModelAsync(string modelFileName, InferenceConfig config, IProgress<float> progress, CancellationToken ct);
  Task<string> GenerateResponseAsync(string prompt, CancellationToken ct);
  void GenerateResponseStreaming(string prompt, Action<string> onToken, Action<string> onComplete, Action<Exception> onError, CancellationToken ct);
  Task<T> GenerateStructuredAsync<T>(string prompt, string jsonSchema, CancellationToken ct);
  void ResetSession();
  void UnloadModel();
  ```

- **`InferenceConfig`** — [`Assets/G3MM4/Gameplay/Inference/Runtime/InferenceConfig.cs`](../../Assets/G3MM4/Gameplay/Inference/Runtime/InferenceConfig.cs). Struct con `MaxTokens`, `Temperature`, `TopK`, `RandomSeed`, `Backend`.
- **`ModelLoadState`** enum: `Unloaded | Loading | Ready | Failed`.
- **`AccelerationBackend`** enum: `Auto | CPU | GPU | NPU`.

## Arquitectura interna

```
IInferenceEngine (interfaz — la ven los sistemas de gameplay)
    └── InferenceEngineBase (abstract MonoBehaviour)
          ├── Threading: Task.Run + SynchronizationContext para marshallar callbacks al main thread
          ├── Carga de modelo: extracción StreamingAssets→persistentDataPath en Android; ruta directa en Editor/iOS
          ├── Streaming: token-a-token via callback en main thread
          ├── GenerateStructuredAsync<T>: fallback prompt-engineering + retry ×3 + parser JSON balanceado
          └── Bridge nativo abstracto: LoadModelNative / GenerateResponseNative / GenerateResponseStreamingNative / ResetSessionNative
                  ├── OllamaEngine       — HTTPClient contra localhost:11434; override de GenerateStructuredAsync usando `format:<schema>`
                  │     └── GemmaEngine  — motor de las escenas: Ollama en Editor, LiteRT-LM (LiteRtLmClient → LiteRtLmBridge.java) en Android
                  ├── MediaPipeEngine    — AndroidJavaObject (JNI) contra com.google.mediapipe.tasks.genai.llminference
                  └── StubEngine         — respuestas enlatadas para probar UI sin modelo
```

**Decisión clave: structured output diverge por engine.** Ollama tiene grammar-constrained decoding nativo (100% JSON válido). MediaPipe no lo expone en su API pública, así que `InferenceEngineBase.GenerateStructuredAsync` cae a *prompt engineering + parser + retry*. La interfaz es la misma; el gameplay no lo nota.

## DTOs estructurados en uso

| DTO | Sistema consumidor | Estado |
|---|---|---|
| [`InterrogationResponse`](../../Assets/Gemma/Scripts/Interrogation/InterrogationResponse.cs) | [[interrogation]] | ✅ |
| [`TranslationPuzzle`](../../Assets/Gemma/Scripts/Translation/TranslationPuzzle.cs) | [[translation]] | ✅ |
| `CrimeReconstruction` | Reconstrucción de escena generada por LLM (futuro; hoy son puzzles de autoría, ver [[reconstruction]]) | ⏳ propuesto en TDD |
| `CluePayload` | Escaneo de pistas (futuro) | ⏳ propuesto en TDD |
| `MissionBriefing`, `DetectiveHint` | [[detective-communicator]] | ✅ texto libre, sin DTO |

## Dependencias

- **Hacia arriba** (quién lo usa): [[interrogation]], [[translation]], `Chat/GemmaChatManager`, futuros [[cases]], [[detective-communicator]].
- **Hacia abajo** (qué usa): `UnityEngine.Networking.UnityWebRequest` (Android extract), `System.Net.Http.HttpClient` (Ollama), `AndroidJavaObject` (MediaPipe), `UnityEngine.JsonUtility` (parsing).
- **Terceros:**
  - Servidor **Ollama** local en `http://localhost:11434` (Editor).
  - **LiteRT-LM** `com.google.ai.edge.litertlm:litertlm-android:0.18.0` vía `Assets/Plugins/Android/mainTemplate.gradle` (Android), con el puente `Assets/Plugins/Android/LiteRtLmBridge.java`.
  - Modelo `gemma-4-E2B-it.litertlm` en `persistentDataPath/Models/` (se copia con `adb push`, no va en el APK).
  - **MediaPipe GenAI** (opcional, comentado en `mainTemplate.gradle`) solo si se vuelve a usar `MediaPipeEngine`.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `IInferenceEngine` | ✅ | Estable |
| `InferenceEngineBase` | ✅ | 260 líneas tras split (era 442). Sigue sobre ≤200 pero cohesión clara: lifecycle + LoadModel + generación + native bridge decls. Delegó `StreamingAssetsResolver` (75) y `StructuredOutputRetryLoop` (133). |
| `OllamaEngine` | ✅ | 165 líneas tras split (era 348). Delegó a `OllamaJson` (117, escape + extract), `OllamaRequestBuilder` (67, generate + structured), `OllamaErrors` (52, HTTP → exceptions + format-fallback classifier). |
| `GemmaEngine` | 🟡 | Motor de todas las escenas y prefabs del juego. En Android usa LiteRT-LM en CPU, una conversación nueva por petición, contexto de 4096 tokens y salida estructurada por prompt + retry. **No validado en dispositivo.** |
| `MediaPipeEngine` | ⚪ | Alternativa sin uso en escenas. **No validado en dispositivo Android real** (Hito 5). Desde 2026-12: sesión nueva por petición, hilo JNI adjunto, opciones opcionales probadas una a una y listener de streaming resuelto por nombre al cargar. Helpers JNI en `MediaPipeJni`. |
| Prueba en dispositivo | 🟡 | Escena `AndroidInferenceTest` + `InferenceSmokeTest`, `AndroidApiProbe`, menú *Check Android Setup*. Guía: [[android-device-test]]. |
| `StubEngine` | ✅ | Restaurado en el refactor de Fase 2 desde commit `d699bf9^`. Respuestas enlatadas, 111 líneas. Usado por `Case01Test.unity` según [[TDD]] §7.1. |
| `GenerateStructuredAsync<T>` — Ollama override | ✅ | Usa `format: <JsonSchema>` — decoding garantizado por gramática. |
| `GenerateStructuredAsync<T>` — fallback base | ✅ | Prompt + parser + retry ×3. **Validación fuerte de DTOs pendiente** — `JsonUtility.FromJson<T>` no valida campos requeridos ni enums. Ver TDD §3.2. |

## Decisiones vivas

- **2026-04-22** — Rechazado `llama.cpp` como runtime on-device. Habría dado grammar-constrained decoding en móvil, pero costo de integración JNI/C++ propio no justificado hasta validar que `gemma4:e2b` con prompt+retry es insuficiente en dispositivo real.
- **2026-12-10** — `MediaPipeEngine` abre una sesión nueva por petición: el juego siempre manda el prompt completo, así que reutilizar la sesión acumulaba prompts viejos hasta pasar `MaxTokens`. Las opciones que cambiaron de lugar entre versiones (temperatura, top-k, semilla) se intentan sin fallar si no existen.
- **2026-12-10** — Antes de conectar MediaPipe a las escenas del juego, se mide en dispositivo con [[android-device-test]]. Queda abierta la elección entre MediaPipe + Gemma 3 1B y LiteRT-LM + Gemma 4 E2B.
- **2026-12-11** — Runtime Android: LiteRT-LM con Gemma 4 E2B (elegido por Angi). `GemmaEngine` hereda de `OllamaEngine` para que escenas y prefabs conserven su configuración de Ollama; solo cambió el script. El modelo (2,6 GB) se copia al teléfono con `adb push` en vez de ir en el APK. CPU hasta declarar las librerías de OpenCL para GPU.
- **2026-04-22** — `format: schema` en Ollama con `pattern`, `enum`, `minItems/maxItems` para constraints hard. Combinado con few-shot examples en el prompt, elimina errores de tokenización con modelos pequeños.

## Post-mortems

> [!bug] OllamaEngine streaming: cancelación no observada durante stalls (2026-07-13)
> **Causa raíz:** `StreamReader.ReadLine()` en `GenerateResponseStreamingNative` es blocking sync sobre NetworkStream y no observa CancellationToken. El `ct.ThrowIfCancellationRequested()` en el header del loop solo se ejecuta entre tokens — si Ollama se cuelga mid-token (network hiccup, model paging), el thread quedaba parked en ReadLine hasta el próximo byte o el timeout de HttpClient (default 120s).
> **Fix:** `ct.Register(() => stream.Dispose())` para que Cancel() force una IOException/ObjectDisposedException en el ReadLine bloqueado. `try/catch` dentro del loop las captura cuando `ct.IsCancellationRequested` y sale limpio; otras excepciones (IO real) siguen propagando. Final `ThrowIfCancellationRequested` asegura que el propio método propague la cancelación al caller.
> **Descubierto por:** workflow adversarial (w1us715v0) — dimensión threading-async, verificado independientemente.
> **Cobertura:** el fix no tiene test EditMode automatizado — validación manual requerida (parar generación mid-stream y verificar que el thread muere en <1s). Riesgo mitigado: MediaPipeEngine (Android) no comparte esta ruta.

> [!bug] TranslationGameUI: click en "Traducir" no mostraba nada (2026-07-12)
> **Causa raíz:** `MainPanel` (contenedor visual) estaba `SetActive(false)` a nivel de GameObject. `TranslationGameUI.SetVisible(true)` solo hacía `_canvas.enabled = true` — encendía el canvas pero el único hijo visible seguía apagado.
> **Fix aplicado:**
> 1. Migrado `SetVisible` de `SetActive`/`canvas.enabled` a `CanvasGroup.alpha` para que hijos siempre queden reachable.
> 2. Añadido `RepairContentTree()` defensivo en `Awake` que reactiva descendientes que hayan quedado inactivos, respetando los "self-managed" (`ResultPanel`, `WordTile_Template`).
> **Verificación:** confirmado con `script-execute` que MainPanel estaba inactivo antes del fix; reactivación programática funcionó. **No probado end-to-end en Play Mode** en esta sesión.

## Referencias

- Código: [`Assets/G3MM4/Gameplay/Inference/Runtime/`](../../Assets/G3MM4/Gameplay/Inference/Runtime/)
- Diseño global: [[TDD]] §3.1, §3.2, §4.1
- Sistemas consumidores: [[interrogation]], [[translation]]
- Reglas de agentes: [[AGENTS-unity-base]] §3.3 (límite ≤200), §8 (Input System, no mezclar legacy)
