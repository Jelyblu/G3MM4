---
type: architecture
project: G3MM4
status: maintained
summary: Capa de inferencia LLM — abstracción única sobre Ollama (PC y editor), LiteRT-LM (Android on-device, vía GemmaEngine), MediaPipe (alternativa) y Stub (pruebas de UI). Port a Godot.
---

# Inference

## Propósito

Ejecutar prompts contra un LLM y devolver texto o DTOs tipados al gameplay. Encapsula varios runtimes (Ollama HTTP local, LiteRT-LM y MediaPipe on-device en Android vía plugins de Godot, Stub enlatado) tras una interfaz común, de modo que cambiar de plataforma no altera una sola línea de gameplay.

## Contrato público

- **`IInferenceEngine`** — [`godot/Core/Inference/IInferenceEngine.cs`](../../godot/Core/Inference/IInferenceEngine.cs) (namespace `G3MM4.Inference`, sin Godot). Interfaz que todo sistema de gameplay usa; los builders y requesters de Core la reciben y los tests la fingen. No importar tipos concretos (`OllamaEngine`, `MediaPipeEngine`) fuera de este módulo. Expone también `State`, `IsGenerating` y `LastError`.

  ```csharp
  Task LoadModelAsync(string modelFileName, InferenceConfig config, IProgress<float> progress, CancellationToken ct);
  Task<string> GenerateResponseAsync(string prompt, CancellationToken ct);
  void GenerateResponseStreaming(string prompt, Action<string> onToken, Action<string> onComplete, Action<Exception> onError, CancellationToken ct);
  Task<T> GenerateStructuredAsync<T>(string prompt, string jsonSchema, CancellationToken ct);
  void ResetSession();
  void UnloadModel();
  ```

- **`InferenceConfig`** — [`godot/Core/Inference/InferenceConfig.cs`](../../godot/Core/Inference/InferenceConfig.cs). Struct con `MaxTokens`, `Temperature`, `TopK`, `RandomSeed`, `Backend`. Los nodos exportan sus campos uno a uno (Godot no exporta structs).
- **`ModelLoadState`** enum: `Unloaded | Loading | Ready | Failed`.
- **`AccelerationBackend`** enum: `Auto | CPU | GPU | NPU`.
- **Cómo lo encuentra un nodo** (en lugar de `[RequireComponent]` + `GetComponent`):

  ```csharp
  [Export] public InferenceEngineBase InferenceEngine { get; set; }   // cablearlo en la escena cuando se pueda
  _engine = InferenceEngineBase.Find(this, InferenceEngine);           // el exportado, si no el ancestro más cercano, si no Active
  ```

  `InferenceEngineBase.Active` es el último motor que entró al árbol entre los que siguen en él. No hay autoload: cada escena instancia `res://Scenes/System/GemmaEngine.tscn`.

## Arquitectura interna

```
IInferenceEngine (interfaz de Core — la ven los sistemas de gameplay)
    ├── InferenceEngineCore (Core, sin Godot, con tests)
    │     ├── Threading: StreamingCallbackCoordinator publica callbacks en el SynchronizationContext de Godot (hilo principal)
    │     ├── Streaming: token a token por callback en el hilo principal
    │     ├── GenerateStructuredAsync<T>: fallback prompt + parser JSON balanceado + retry ×3 (StructuredOutputRetryLoop), DTOs con LenientJson
    │     └── Bridge nativo abstracto: LoadModelNative / GenerateResponseNative / GenerateResponseStreamingNative / ResetSessionNative
    │           ├── OllamaEngineCore   — HttpClient contra localhost:11434, NDJSON; override de GenerateStructuredAsync con `format:<schema>`
    │           ├── OnDeviceEngineCore — sobre IOnDeviceLlm (plugin Android)
    │           └── StubEngineCore     — respuestas enlatadas para probar UI sin modelo
    └── InferenceEngineBase (Game, abstract Node) — exports, Active/Find, reenvía IInferenceEngine al core
          ├── OllamaEngine
          │     └── GemmaEngine  — motor de las escenas: Ollama fuera del teléfono, LiteRT-LM en Android (OS.HasFeature("android"))
          ├── MediaPipeEngine    — plugin opcional MediaPipePlugin.kt
          └── StubEngine

Android: AndroidLlmPluginClient (C#) → plugins Godot v2 en godot/android/plugins/ (LiteRtLmPlugin.kt, MediaPipePlugin.kt)
Carga de modelo: ModelPathResolver — carpeta externa de la app, luego user://, luego res:// (copiándolo a user:// en un hilo aparte)
En Android el modelo llega a esa carpeta externa con la descarga del primer arranque ([[model-download]])
```

**Decisión clave: structured output diverge por engine.** Ollama tiene grammar-constrained decoding nativo (100% JSON válido). MediaPipe no lo expone en su API pública, así que `InferenceEngineBase.GenerateStructuredAsync` cae a *prompt engineering + parser + retry*. La interfaz es la misma; el gameplay no lo nota.

## DTOs estructurados en uso

| DTO | Sistema consumidor | Estado |
|---|---|---|
| [`InterrogationResponse`](../../godot/Core/Interrogation/InterrogationResponse.cs) | [[interrogation]] | ✅ |
| [`TranslationPuzzle`](../../godot/Core/Translation/TranslationPuzzle.cs) | [[translation]] | ✅ |
| `CrimeReconstruction` | Reconstrucción de escena generada por LLM (futuro; hoy son puzzles de autoría, ver [[reconstruction]]) | ⏳ propuesto en TDD |
| `CluePayload` | Escaneo de pistas (futuro) | ⏳ propuesto en TDD |
| `MissionBriefing`, `DetectiveHint` | [[detective-communicator]] | ✅ texto libre, sin DTO |

## Dependencias

- **Hacia arriba** (quién lo usa): [[interrogation]], [[translation]], `Game/Chat/GemmaChatManager`, [[cases]] (narrador de Marius), [[detective-communicator]].
- **Hacia abajo** (qué usa): `System.Net.Http.HttpClient` (Ollama), `Engine.GetSingleton` de los plugins Android (LiteRT-LM, MediaPipe), `System.Text.Json` vía `LenientJson` (parsing).
- **Terceros:**
  - Servidor **Ollama** local en `http://localhost:11434` con `gemma4:e2b` (PC y editor).
  - **LiteRT-LM** `com.google.ai.edge.litertlm:litertlm-android:0.18.0`, empaquetado en el plugin `G3MM4LiteRtLm` (`godot/android/plugins/litertlm/`), que el export plugin `addons/g3mm4_android_llm` añade al APK (necesita Gradle build).
  - Modelo `gemma-4-E2B-it.litertlm` en la carpeta externa de la app, `Models/` (se copia con `adb push`, no va en el APK). Ver [[android-device-test]].
  - **MediaPipe GenAI** (`tasks-genai` 0.10.24, plugin opcional `godot/android/plugins/mediapipe/`) solo si se compila su AAR y se marca `g3mm4/include_mediapipe` en el preset.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `IInferenceEngine` | ✅ | Mismos miembros y firmas que en Unity. |
| `InferenceEngineCore` + `InferenceEngineBase` | ✅ | La lógica, en el core sin motor (con tests `InferenceEngineCoreTests`); el nodo guarda los exports, `Active`/`Find` y descarga el modelo al liberarse (no al salir del árbol, así un reparent lo conserva). |
| `OllamaEngine` / `OllamaEngineCore` | ✅ | HTTP, streaming NDJSON, `format` y su fallback portados tal cual; `OllamaJson`, `OllamaRequestBuilder` (cuerpo fijado por tests), `OllamaErrors`. Verificado en vivo con `InferenceSmoke`. |
| `GemmaEngine` | 🟡 | Motor de todas las escenas (`Scenes/System/GemmaEngine.tscn`). En Android usa LiteRT-LM en CPU, una conversación nueva por petición, contexto de 4096 tokens y salida estructurada por prompt + retry. El camino Android compila pero **no está validado en dispositivo.** Un solo modelo on-device cargado a la vez (el plugin guarda uno). |
| `MediaPipeEngine` | ⚪ | Alternativa sin uso en escenas; plugin opcional. **No validado en dispositivo.** |
| Prueba en dispositivo | 🟡 | Escena `Scenes/Test/AndroidInferenceTest.tscn` (`InferenceSmokeTest`, `AndroidApiProbe`), menú *Proyecto > Herramientas > G3MM4: Check Android Setup*. Guía: [[android-device-test]]. |
| Prueba en PC | ✅ | `godot --headless --path godot res://Scenes/Test/InferenceSmoke.tscn`: petición simple, en streaming y estructurada contra Ollama; sale con 0 si las tres funcionan. |
| `StubEngine` | ✅ | Mismos textos y retardos. Ninguna escena lo usa; se pone en lugar del motor para probar UI sin modelo. |
| `GenerateStructuredAsync<T>` — Ollama override | ✅ | Usa `format: <JsonSchema>` — decoding garantizado por gramática. |
| `GenerateStructuredAsync<T>` — fallback base | ✅ | Prompt + parser + retry ×3. **Validación fuerte de DTOs pendiente** — `LenientJson`, como `JsonUtility`, no valida campos requeridos ni enums. Ver TDD §3.2. |

## Decisiones vivas

- **2026-04-22** — Rechazado `llama.cpp` como runtime on-device. Habría dado grammar-constrained decoding en móvil, pero costo de integración JNI/C++ propio no justificado hasta validar que `gemma4:e2b` con prompt+retry es insuficiente en dispositivo real.
- **2026-12-10** — `MediaPipeEngine` abre una sesión nueva por petición: el juego siempre manda el prompt completo, así que reutilizar la sesión acumulaba prompts viejos hasta pasar `MaxTokens`. Las opciones que cambiaron de lugar entre versiones (temperatura, top-k, semilla) se intentan sin fallar si no existen.
- **2026-12-10** — Antes de conectar MediaPipe a las escenas del juego, se mide en dispositivo con [[android-device-test]]. Queda abierta la elección entre MediaPipe + Gemma 3 1B y LiteRT-LM + Gemma 4 E2B.
- **2026-12-11** — Runtime Android: LiteRT-LM con Gemma 4 E2B (elegido por Angi). `GemmaEngine` hereda de `OllamaEngine` para que escenas y prefabs conserven su configuración de Ollama; solo cambió el script. El modelo (2,6 GB) se copia al teléfono con `adb push` en vez de ir en el APK. CPU hasta declarar las librerías de OpenCL para GPU.
- **2026-12-17** — El teléfono descarga el modelo solo al primer arranque, a la carpeta externa que `ModelPathResolver` mira primero; `adb push` queda como atajo. Ver [[model-download]].
- **2026-04-22** — `format: schema` en Ollama con `pattern`, `enum`, `minItems/maxItems` para constraints hard. Combinado con few-shot examples en el prompt, elimina errores de tokenización con modelos pequeños.

## Historia del port (diferencias con Unity)

Del port a Godot (detalle en [`godot/PORTING-STATUS.md`](../../godot/PORTING-STATUS.md), filas de Inference, y en [`godot/PORTING.md`](../../godot/PORTING.md), «Inference access»):

- La lógica de los motores vive en Core (`InferenceEngineCore`, `OllamaEngineCore`, `OnDeviceEngineCore`, `StubEngineCore`) y tiene tests; el nodo solo la envuelve.
- `GetComponent`/`FindFirstObjectByType` → `InferenceEngineBase.Find(this, exportado)`. No hay autoload de inferencia.
- Coroutines y `UnityWebRequest` → `async`/`await` con `HttpClient`. Tras cada `await` hay que comprobar `IsInstanceValid(this)`.
- `JsonUtility` → `LenientJson` (`System.Text.Json` imitando a JsonUtility). Diferencias: un string con `null` o de tipo equivocado queda `null`, no vacío; los enums aceptan su nombre como texto; un JSON mal formado lanza `JsonException` (el mensaje `Error:` del reintento es el de System.Text.Json). Capturar `Exception`.
- Android: el puente Java/JNI (`LiteRtLmBridge.java`, `MediaPipeJni`) → plugins Kotlin de Godot v2 llamados desde `AndroidLlmPluginClient`. MediaPipe se fija a `tasks-genai` 0.10.24 al compilar en vez de resolver métodos por nombre.
- `StreamingAssetsResolver` → `ModelPathResolver` (`res://`, `user://` y la carpeta externa de la app).
- Un solo motor on-device cargado a la vez (Unity: un puente por motor).
- El menú *Gemma > Setup Guide* no existe: sus pasos están en PORTING.md, «Setup guide».
- **Cancelar una petición a Ollama no corta la conexión** (Unity sí la cortaba). Cortarla mientras Ollama responde puede dejar colgado su runner (ver el post-mortem de abajo). En Godot la cancelación libera el motor en el acto (`IsGenerating` pasa a `false`, no llegan más tokens ni `onComplete`) y la respuesta se sigue leyendo hasta el final y se descarta (`OllamaStreamReader`, `OllamaHttp.AwaitOrAbandon`). Coste: Ollama termina de generar lo cancelado (un comentario de Marius, 1–3 s; el tope es `num_predict` = `MaxTokens`), y la petición siguiente espera en la cola de Ollama ese tiempo. El on-device (Android) no cambia: allí el motor sigue ocupado hasta que el runtime para.
- Todos los `OllamaEngineCore` comparten un `HttpClient` que no se libera nunca (descargar o liberar el motor no corta lo abandonado). El timeout es por petición (`TimeoutSeconds`, aplica desde la siguiente) y, si salta, avisa con un `TimeoutException` que dice cómo recuperar Ollama. El vaciado silencioso de 2 s que hace .NET al soltar una respuesta a medias está apagado: si una conexión se cierra (solo por timeout), se cierra al momento.
- Una petición en streaming cancelada antes de que su tarea arranque no envía nada y deja el motor libre (en Unity, y en el port hasta el 16-dic-2026, el flag `IsGenerating` podía quedarse en `true` para siempre).
- Si la respuesta en streaming termina justo cuando llega la cancelación, gana la cancelación igual: `IsGenerating` ya está en `false` (o su cambio ya está encolado en el hilo principal) cuando vuelve `Cancel()`, y `onComplete` no se llama. `StreamingCallbackCoordinator` cierra la petición y encola su resultado bajo un mismo candado (hasta el 17-dic-2026 eran dos pasos y la cancelación podía colarse en medio).
- `DetectiveNarratorRequest` arranca la petición un turno del hilo principal más tarde. El último escaneo de cada caso enseña la tarjeta y, en la misma llamada, el mensaje del gate, que la cancela: Unity la mandaba y la cancelaba ~1 ms después; aquí no llega a salir.

## Post-mortems

> [!bug] `CancelJustAfterStart_NeverDropsAConnection` fallaba a veces con la máquina cargada (2026-12-17, Godot)
> **Síntoma:** `Assert.IsFalse(engine.IsGenerating)` justo después de `cts.Cancel()` daba `true` en ~1 de cada 3 ejecuciones con compilaciones en paralelo, y nunca con la máquina quieta.
> **Causa raíz:** con carga, el `Task.Delay` de 0–15 ms del test se alarga y la respuesta falsa (25 ms) termina antes de la cancelación. `StreamingCallbackCoordinator` marcaba la petición como cerrada (`Interlocked.Exchange`) y *después* publicaba el `IsGenerating = false`. Un `Cancel()` que caía entre los dos pasos veía la petición cerrada, no hacía nada y volvía con el motor aún ocupado. No era solo del test: en el juego el mismo hueco podía hacer que una petición nueva lanzada tras cancelar fallara con «already in progress», y `onComplete` llegaba después de cancelar.
> **Fix:** cerrar y encolar el resultado van bajo un candado compartido con el callback de cancelación, y `onComplete` no se llama si el token ya está cancelado (como los tokens). El test sigue igual de estricto.
> **Verificado:** con 96 procesos ocupando la CPU (24 núcleos), el test repetido 25 veces por ejecución: el código anterior falló en 2 de 30 ejecuciones y el nuevo en 0 de 60; la suite completa (`dotnet test godot/Tests`, 379 tests) pasó 40 de 40 veces con la misma carga. Test nuevo: `StreamingCallbackCoordinatorTests.CancelAsTheAnswerEnds_ClearsTheFlagWithoutCompleting`. **No verificado:** en el juego con Ollama real ni en Android (el cambio es del coordinador común, también lo usa el on-device).

> [!bug] Ollama deja de contestar tras cancelar una petición (2026-12-16, Godot; Unity está expuesto igual)
> **Causa raíz:** un fallo de Ollama 0.40.19, no del juego. Si el cliente corta una petición mientras Ollama la responde (justo al salir el primer token, o en mitad del streaming), a veces el runner no suelta su cerrojo: toda petición posterior acaba en `aborting completion request due to client closing the connection` tras esperar el timeout del juego (120 s), y cada intento renueva el keep-alive de 5 minutos. Medido por el revisor: ~2 cuelgues en ~380 cortes a mitad de stream con un cliente Python, y uno en el flow test de Case03, que cerraba las tarjetas 26 ms después de pedir el comentario. Unity cierra la conexión igual al cerrar una tarjeta, así que también está expuesto; Android no (usa LiteRT-LM).
> **Fix (Godot):** el juego ya no corta nunca una petición a Ollama al cancelarla: libera el motor y lee la respuesta hasta el final para descartarla (ver «Historia del port»). Además el comentario de Marius arranca un turno más tarde, así que el gate del último escaneo ya no manda una petición para cancelarla al momento.
> **Recuperar un Ollama colgado:** `ollama stop gemma4:e2b` (o esperar 5 minutos sin pedirle nada). El timeout de cada petición ahora lo sugiere en su mensaje.
> **Verificado:** tests de Core contra un servidor falso que detecta cortes (`OllamaCancelTests`, fallan con el código anterior); una sonda contra el Ollama real que cancela peticiones a los 0–60 ms y a mitad de stream y comprueba que cada petición siguiente contesta; los flow tests de los tres casos con Ollama. **No verificado:** si una versión más nueva de Ollama lo corrige, ni si se ha reportado aguas arriba. Unity no se ha tocado.

> [!bug] OllamaEngine streaming: cancelación no observada durante stalls (2026-07-13, Unity; el arreglo se portó a `OllamaEngineCore`)
> **Causa raíz:** `StreamReader.ReadLine()` en `GenerateResponseStreamingNative` es blocking sync sobre NetworkStream y no observa CancellationToken. El `ct.ThrowIfCancellationRequested()` en el header del loop solo se ejecuta entre tokens — si Ollama se cuelga mid-token (network hiccup, model paging), el thread quedaba parked en ReadLine hasta el próximo byte o el timeout de HttpClient (default 120s).
> **Fix:** `ct.Register(() => stream.Dispose())` para que Cancel() force una IOException/ObjectDisposedException en el ReadLine bloqueado. `try/catch` dentro del loop las captura cuando `ct.IsCancellationRequested` y sale limpio; otras excepciones (IO real) siguen propagando. Final `ThrowIfCancellationRequested` asegura que el propio método propague la cancelación al caller.
> **Descubierto por:** workflow adversarial (w1us715v0) — dimensión threading-async, verificado independientemente.
> **Cobertura:** el fix no tiene test automatizado — validación manual requerida (parar generación mid-stream y verificar que el thread muere en <1s). Riesgo mitigado: MediaPipeEngine (Android) no comparte esta ruta.

> [!bug] TranslationGameUI: click en "Traducir" no mostraba nada (2026-07-12, Unity; en Godot `TranslationCanvasVisibility` usa `CanvasLayer.Visible` y conserva la reparación)
> **Causa raíz:** `MainPanel` (contenedor visual) estaba `SetActive(false)` a nivel de GameObject. `TranslationGameUI.SetVisible(true)` solo hacía `_canvas.enabled = true` — encendía el canvas pero el único hijo visible seguía apagado.
> **Fix aplicado:**
> 1. Migrado `SetVisible` de `SetActive`/`canvas.enabled` a `CanvasGroup.alpha` para que hijos siempre queden reachable.
> 2. Añadido `RepairContentTree()` defensivo en `Awake` que reactiva descendientes que hayan quedado inactivos, respetando los "self-managed" (`ResultPanel`, `WordTile_Template`).
> **Verificación:** confirmado con `script-execute` que MainPanel estaba inactivo antes del fix; reactivación programática funcionó. **No probado end-to-end en Play Mode** en esta sesión.

## Referencias

- Código: [`godot/Core/Inference/`](../../godot/Core/Inference/) y [`godot/Game/Inference/`](../../godot/Game/Inference/); plugins en `godot/android/plugins/`
- Tests: `godot/Tests/Inference/`
- Unity (solo en el historial de git, hasta `b339a14`): `Assets/G3MM4/Gameplay/Inference/Runtime/`
- Diseño global: [[TDD]] §3.1, §3.2, §4.1
- Sistemas consumidores: [[interrogation]], [[translation]]
- Reglas de agentes: [[AGENTS-godot-base]] §3.3 (límite ≤200), §6.2 (ciclo de vida, `IsInstanceValid` tras `await`)
