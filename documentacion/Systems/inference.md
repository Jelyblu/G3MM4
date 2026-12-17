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

  `InferenceEngineBase.Active` es el último motor que entró al árbol entre los que siguen en él. Cada escena instancia `res://Scenes/System/GemmaEngine.tscn`.
- **`OnDeviceModel`** — [`godot/Game/Inference/OnDeviceModel.cs`](../../godot/Game/Inference/OnDeviceModel.cs), autoload `res://Scenes/System/OnDeviceModel.tscn`. Dueño del único modelo on-device de toda la partida (ver «Modelo compartido en el teléfono»). Se alcanza solo con `OnDeviceModel.Resolve(this)`. API: `Preload()`, `Retry()`, `Loader` (etapa, backend, tiempo, error), `WaitingCaption()`, `Hosts(engine)`; exports `ModelFile`, `Backend` (Auto = GPU y luego CPU), `TimeoutSeconds` (300), `PreloadOnStart`, `MarkerDir`, `Texts` ([`ModelLoadTexts.tres`](../../godot/Data/Inference/ModelLoadTexts.tres)). Fuera del teléfono no hace nada.
- **`ModelLoadStatus`** — [`godot/Scenes/UI/ModelLoadStatus.tscn`](../../godot/Scenes/UI/ModelLoadStatus.tscn): la tarjeta «ENLACE DE MARIUS» que dice qué hace la carga. Una en el Lobby (abajo a la derecha, se queda al terminar) y una por escena de caso (capa 230, arriba a la derecha, se va 4 s después de «listo»).
- **`ModelWait.ShouldWait(node, engine)`** — si una petición debe esperar al modelo en vez de rendirse: durante cualquier carga y, en el teléfono, también tras una carga fallida (REINTENTAR puede arreglarla).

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

En el teléfono (un solo modelo para todas las escenas):
OnDeviceModel (autoload) ── OnDeviceModelLoader (Core: etapas, tiempo, timeout, GPU → CPU)
    └── OnDeviceEngineCore ── AndroidLlmPluginClient ── LiteRtLmPlugin.kt
GemmaEngine de cada escena ──comparte──▶ ese OnDeviceEngineCore (no carga ni descarga nada)
ModelLoadStatus (Lobby y casos) y ThinkingIndicator ──leen──▶ OnDeviceModel
```

### Modelo compartido en el teléfono

Antes, cada escena de caso tenía su `GemmaEngine`, que cargaba el modelo al entrar y lo descargaba al salir. Ahora el autoload `OnDeviceModel` lo empieza a cargar en cuanto arranca el juego (si ya está descargado) o en cuanto termina la descarga (`ModelDownloadPanel` llama a `Preload()`), y lo conserva hasta cerrar la app. Cada `GemmaEngine` toma el `OnDeviceEngineCore` del autoload como suyo: su `State`, `IsGenerating` y las peticiones son las del modelo compartido, y los consumidores de `IInferenceEngine` no cambian. El nodo no lo configura, no lo descarga al liberarse (`InferenceEngineBase.CoreIsShared`) y su `LoadModelAsync` solo pide `Preload()`, que no hace nada si ya carga o está listo.

**Por qué un autoload y no una clase estática:** la carga necesita un nodo que viva entre escenas y haga `Tick` cada frame (etapas, timeout) en el hilo principal, que es donde el plugin emite sus señales. Es solo datos: la UI vive en cada escena (regla «nada de UI en nodos persistentes»).

**Etapas** (`OnDeviceLoadStage`): `Searching` (resolver el archivo) → `StartingEngine` (el plugin recibió la carga: señal `load_stage("engine")`) → `LoadingModel` (`Engine.initialize()`, señal `load_stage("model")`) → `Ready` o `Failed`. `NotInstalled` si el archivo no está (la ventana de descarga se ocupa). LiteRT-LM no da porcentaje, así que no hay barra: la tarjeta enseña la etapa y el tiempo (`m:ss`).

**Timeout:** si un backend no contesta en `TimeoutSeconds` (5 min, `AndroidLlmPluginClient.LoadTimeout`), la tarjeta pasa a «El enlace no respondió en 5 min» con REINTENTAR. La carga nativa sigue: si contesta tarde, cuenta. REINTENTAR con la carga aún en marcha vuelve a esperarla (no apila otra en el único hilo del plugin); el hilo de C# se rinde a los 30 min (`LoadWaitLimit`). Cada carga lleva un número (`load(loadId, …)` → `load_finished(loadId, …)`, protocolo 3): una respuesta tardía de una carga vieja se registra y se ignora.

**GPU colgada:** si el timeout salta en GPU, la llamada nativa sigue ocupando el único hilo del plugin y una carga en CPU esperaría detrás. Por eso no se intenta: la tarjeta dice «La GPU se quedó colgada… Reinicia el juego: la próxima vez arrancará por la CPU», el teléfono apunta la GPU como apagada (`OnDeviceSettings.GpuBlockedReason`) y USAR CPU o REINTENTAR solo vuelven a esperar, con el aviso «Reinicia el juego para probar con CPU». Si la llamada de GPU termina fallando, el camino automático sigue a CPU solo.

**CPU o GPU, y el interruptor del jugador:** ver «Decisiones vivas», 2026-12-17. `Auto` (por defecto) prueba GPU y, si su carga lanza un error, CPU. La tarjeta tiene siempre un botón USAR CPU / PROBAR GPU (también en la pantalla de error): cambia de backend y recarga ya, y se guarda en `user://llm/settings.cfg` (`OnDeviceSettingsStore`, escritura atómica). El teléfono apaga la GPU por su cuenta, con el motivo en la tarjeta («La GPU está apagada en este teléfono (…)»), cuando su carga falla, cuando se cuelga, cuando una respuesta en GPU sale vacía o con error (`GpuWatchLlm`: recarga en CPU al momento y lo dice, «La GPU falló al responder…») y cuando la app murió dentro de una llamada a GPU. PROBAR GPU lo olvida todo y vuelve a intentar. El `Backend` exportado en `OnDeviceModel.tscn` manda sobre el jugador si es `CPU`.

**Marcadores de cierre** (en `user://llm/`): archivos que existen solo mientras dura algo arriesgado, para que el siguiente arranque sepa si la app murió dentro.
- `gpu_init`: lo pone y lo quita el plugin de Kotlin justo alrededor de `Engine.initialize()` en GPU (nada más: ni compartir, ni salir, ni pasar a segundo plano). Si está al arrancar, la GPU queda apagada hasta PROBAR GPU.
- `gpu_reply`: igual, alrededor de cada respuesta en GPU (`GpuWatchLlm`).
- `preload_running`: mientras la precarga está en marcha. Si dos arranques seguidos mueren con él puesto (`OnDeviceSettings.CrashLoopLimit`), el juego no vuelve a cargar solo: la tarjeta dice por qué y deja REINTENTAR, USAR CPU, COMPARTIR y COPIAR, y el Lobby sigue usable. Una precarga que termina (lista o con error) pone la cuenta a cero.
Los tres se retiran al pasar a segundo plano y vuelven al regresar (`CallMarker`): que Android cierre una app pausada no es un fallo. Un error de disco con los marcadores se registra y no para la carga.

**Lo que dicen las esperas:** mientras el modelo no está listo, el `ThinkingIndicator` cambia su texto por `WaitingCaption()` («El enlace del cuervo aún se está estableciendo · 0:42», «…está caído · reinténtalo en el aviso del enlace», o «…aún no está en este teléfono» si falta el archivo). Con el modelo caído o sin instalar, el comunicador contesta esa frase sin gastar una consulta (`ModelWait.IsDown`). El comentario de Marius y las preguntas del comunicador esperan al modelo (`DetectiveNarratorRequest`), la ayuda del interrogatorio también, el decodificador pone ese texto en su cabecera y espera, y el interrogatorio dice esa frase en vez de enviar. El informe del caso sigue usando el texto escrito del caso si el modelo no está listo. Una respuesta que no termina en 3 min (`AndroidLlmPluginClient.GenerationTimeout`) se cancela y falla, para que una llamada nativa colgada no deje el modelo ocupado toda la partida.

**Tarjeta:** en el Lobby va en la parte baja del panel CRISTAL DE MEMORIA, bajo las estadísticas, para no tapar el EXPEDIENTE; en los casos, arriba a la derecha en la capa 260, por encima de la tarjeta de inspección (240) y del decodificador (250), que remiten a ella. Un error de carga esperado (GPU → CPU, primer arranque sin modelo) se registra como aviso de una línea (`InferenceEngineCore.QuietLoadFailures`), no como error con traza.

**Diagnóstico:** ver [[android-device-test]], «Leer el registro del enlace».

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
  - **LiteRT-LM** `com.google.ai.edge.litertlm:litertlm-android:0.21.0` (la versión que ejecuta el teléfono la fija `PluginAarCheck.LiteRtLmDependency`; la exportación falla si `litertlm/build.gradle` compila contra otra), empaquetado en el plugin `G3MM4LiteRtLm` (`godot/android/plugins/litertlm/`), que el export plugin `addons/g3mm4_android_llm` añade al APK (necesita Gradle build).
  - Modelo `gemma-4-E2B-it.litertlm` en la carpeta externa de la app, `Models/` (se copia con `adb push`, no va en el APK). Ver [[android-device-test]].
  - **MediaPipe GenAI** (`tasks-genai` 0.10.24, plugin opcional `godot/android/plugins/mediapipe/`) solo si se compila su AAR y se marca `g3mm4/include_mediapipe` en el preset.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `IInferenceEngine` | ✅ | Mismos miembros y firmas que en Unity. |
| `InferenceEngineCore` + `InferenceEngineBase` | ✅ | La lógica, en el core sin motor (con tests `InferenceEngineCoreTests`); el nodo guarda los exports, `Active`/`Find` y descarga el modelo al liberarse (no al salir del árbol, así un reparent lo conserva). |
| `OllamaEngine` / `OllamaEngineCore` | ✅ | HTTP, streaming NDJSON, `format` y su fallback portados tal cual; `OllamaJson`, `OllamaRequestBuilder` (cuerpo fijado por tests), `OllamaErrors`. Verificado en vivo con `InferenceSmoke`. |
| `GemmaEngine` | 🟡 | Motor de todas las escenas (`Scenes/System/GemmaEngine.tscn`). En Android comparte el modelo de `OnDeviceModel` (LiteRT-LM, GPU con respaldo en CPU), una conversación nueva por petición, contexto de 4096 tokens y salida estructurada por prompt + retry. El camino Android compila pero **no está validado en dispositivo.** |
| `OnDeviceModel` + `ModelLoadStatus` | 🟡 | Precarga al arrancar, etapas, timeout, GPU → CPU (al cargar y al responder), GPU colgada, USAR CPU / PROBAR GPU guardado, marcadores de cierre y freno tras dos cierres seguidos, REINTENTAR, COMPARTIR/COPIAR. Tests de Core (`OnDeviceModelLoaderTests`, `OnDeviceRecoveryTests`, `ModelLoadStatusTextTests`, `GenerationTimerTests`) y `res://Scenes/Test/ModelPreloadCheck.tscn` con un runtime falso. **Sin probar en un teléfono.** |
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
- **2026-12-17** — Un solo modelo on-device para toda la partida, cargado al arrancar por el autoload `OnDeviceModel` (Angi: «¿que se empiece a cargar desde que inicia la partida?»), y una tarjeta que enseña la carga.
- **2026-12-17** — Backend por defecto: GPU con respaldo en CPU. La ficha del modelo (`litert-community/gemma-4-E2B-it-litert-lm`) mide el **mismo** `gemma-4-E2B-it.litertlm` en los dos backends en un S26 Ultra: prefill 3808 frente a 557 tokens/s, primer token 0,3 frente a 1,8 s, decode 52 frente a 47 tokens/s y 676 frente a 1733 MB de memoria de CPU. Los prompts del juego son largos (interrogatorio, decodificador), así que manda el prefill, y menos memoria de CPU es menos riesgo de que Android cierre la app. `gemma-4-E2B-it-gpu.litertlm` es el modelo para Web (LiteRT-LM.js), no para Android: la descarga fijada no cambia. GPU necesita OpenCL: el manifest del plugin declara `libOpenCL.so`, `libOpenCL-pixel.so`, `libOpenCL-car.so` y `libvndksupport.so` como `uses-native-library` opcionales. Si en un teléfono concreto la CPU va mejor, `Backend = CPU` en `OnDeviceModel.tscn`.
- **2026-12-17** — Tras la revisión de la precarga: el jugador siempre tiene una salida en la tarjeta (USAR CPU / PROBAR GPU, guardado); ninguna decisión del teléfono sobre la GPU es permanente (PROBAR GPU la borra); un fallo de GPU al cargar o al responder pasa a CPU solo, y una GPU colgada pide reiniciar en vez de encolar la CPU detrás. Un fallo de carga en GPU por otra causa (archivo dañado) también apaga la GPU: se acepta, porque PROBAR GPU está a un toque.
- **2026-04-22** — `format: schema` en Ollama con `pattern`, `enum`, `minItems/maxItems` para constraints hard. Combinado con few-shot examples en el prompt, elimina errores de tokenización con modelos pequeños.

## Historia del port (diferencias con Unity)

Del port a Godot (detalle en [`godot/PORTING-STATUS.md`](../../godot/PORTING-STATUS.md), filas de Inference, y en [`godot/PORTING.md`](../../godot/PORTING.md), «Inference access»):

- La lógica de los motores vive en Core (`InferenceEngineCore`, `OllamaEngineCore`, `OnDeviceEngineCore`, `StubEngineCore`) y tiene tests; el nodo solo la envuelve.
- `GetComponent`/`FindFirstObjectByType` → `InferenceEngineBase.Find(this, exportado)`. No hay autoload de inferencia.
- Coroutines y `UnityWebRequest` → `async`/`await` con `HttpClient`. Tras cada `await` hay que comprobar `IsInstanceValid(this)`.
- `JsonUtility` → `LenientJson` (`System.Text.Json` imitando a JsonUtility). Diferencias: un string con `null` o de tipo equivocado queda `null`, no vacío; los enums aceptan su nombre como texto; un JSON mal formado lanza `JsonException` (el mensaje `Error:` del reintento es el de System.Text.Json). Capturar `Exception`.
- Android: el puente Java/JNI (`LiteRtLmBridge.java`, `MediaPipeJni`) → plugins Kotlin de Godot v2 llamados desde `AndroidLlmPluginClient`. MediaPipe se fija a `tasks-genai` 0.10.24 al compilar en vez de resolver métodos por nombre.
- `StreamingAssetsResolver` → `ModelPathResolver` (`res://`, `user://` y la carpeta externa de la app).
- Un solo modelo on-device para toda la partida, en el autoload `OnDeviceModel` (Unity: un puente por motor, que cargaba y descargaba con cada escena).
- El menú *Gemma > Setup Guide* no existe: sus pasos están en PORTING.md, «Setup guide».
- **Cancelar una petición a Ollama no corta la conexión** (Unity sí la cortaba). Cortarla mientras Ollama responde puede dejar colgado su runner (ver el post-mortem de abajo). En Godot la cancelación libera el motor en el acto (`IsGenerating` pasa a `false`, no llegan más tokens ni `onComplete`) y la respuesta se sigue leyendo hasta el final y se descarta (`OllamaStreamReader`, `OllamaHttp.AwaitOrAbandon`). Coste: Ollama termina de generar lo cancelado (un comentario de Marius, 1–3 s; el tope es `num_predict` = `MaxTokens`), y la petición siguiente espera en la cola de Ollama ese tiempo. El on-device (Android) no cambia: allí el motor sigue ocupado hasta que el runtime para.
- Todos los `OllamaEngineCore` comparten un `HttpClient` que no se libera nunca (descargar o liberar el motor no corta lo abandonado). El timeout es por petición (`TimeoutSeconds`, aplica desde la siguiente) y, si salta, avisa con un `TimeoutException` que dice cómo recuperar Ollama. El vaciado silencioso de 2 s que hace .NET al soltar una respuesta a medias está apagado: si una conexión se cierra (solo por timeout), se cierra al momento.
- Una petición en streaming cancelada antes de que su tarea arranque no envía nada y deja el motor libre (en Unity, y en el port hasta el 16-dic-2026, el flag `IsGenerating` podía quedarse en `true` para siempre).
- Si la respuesta en streaming termina justo cuando llega la cancelación, gana la cancelación igual: `IsGenerating` ya está en `false` (o su cambio ya está encolado en el hilo principal) cuando vuelve `Cancel()`, y `onComplete` no se llama. `StreamingCallbackCoordinator` cierra la petición y encola su resultado bajo un mismo candado (hasta el 17-dic-2026 eran dos pasos y la cancelación podía colarse en medio).
- `DetectiveNarratorRequest` arranca la petición un turno del hilo principal más tarde. El último escaneo de cada caso enseña la tarjeta y, en la misma llamada, el mensaje del gate, que la cancela: Unity la mandaba y la cancelaba ~1 ms después; aquí no llega a salir.

## Post-mortems

> [!bug] En el teléfono los mensajes de Gemma no salían nunca y no se veía nada mientras esperaba (2026-12-17, Godot; reporte de Angi desde su teléfono)
> **Síntoma:** el modelo se descargó bien, pero en el juego no aparecía ningún texto del LLM ni ninguna señal de espera. Sin cable ni logcat: las causas salen de leer el código.
> **Causas encontradas:**
> 1. La carga empezaba al entrar a un caso: cada escena tenía su `GemmaEngine`, que cargaba los 2,5 GB al estar lista. En CPU eso son decenas de segundos o minutos, justo cuando el jugador ya está pidiendo cosas.
> 2. Una petición hecha mientras cargaba se tiraba en silencio: `DetectiveNarratorRequest` (comentario de Marius en la tarjeta y respuestas del comunicador) veía `State != Ready`, vaciaba el texto y volvía sin enseñar nada. La ayuda del interrogatorio fallaba tras su espera de 30 s, el interrogatorio contestaba en inglés «Inference engine is Loading» y el decodificador decía que el cuervo «atiende otro enlace».
> 3. Cada cambio de escena descargaba el modelo (`NotificationPredelete` → `UnloadModel` → `close`) y la siguiente lo volvía a cargar: Case01 → Room 404 → Lobby → caso empezaba de cero cada vez.
> 4. Memoria: el plugin creaba e inicializaba el `Engine` nuevo antes de cerrar el viejo (dos modelos a la vez en RAM, riesgo de que Android mate la app) y no cerraba un `Engine` cuyo `initialize()` fallaba.
> 5. Una escena liberada a mitad de carga desconectaba `load_finished`: el hilo esperaba los 5 minutos enteros y el plugin terminaba cargando un modelo sin dueño, con la carga de la escena siguiente en cola detrás en su único hilo.
> 6. Solo CPU (`Auto` iba a CPU y faltaban las entradas de OpenCL): prefill lento con los prompts largos del juego.
> 7. Un timeout o un fallo de carga solo iba al log (`GD.PushError`): en pantalla, nada.
>
> **Descartado (comprobado):** la ruta (la descarga y `ModelPathResolver` usan la misma `AndroidFilesDir()`), `Message.toString()` de LiteRT-LM 0.18.0 (devuelve el texto de sus contenidos; visto con `javap -c`) y el orden de los argumentos de `EngineConfig` (firma comprobada en el AAR).
> **Fix:** modelo compartido en el autoload `OnDeviceModel`, cargado al arrancar o al terminar la descarga y nunca descargado al cambiar de escena; las peticiones esperan al modelo y dicen por qué (`ModelWait`, `ThinkingIndicator`); tarjeta de carga con etapas, tiempo, motivo y REINTENTAR; GPU con respaldo en CPU y manifest de OpenCL; el plugin cierra el modelo viejo antes de cargar y el fallido al fallar; líneas `[G3MM4 LLM]` en logcat y en el archivo de log, que el jugador puede compartir.
> **Verificado:** tests de Core, `ModelPreloadCheck` (headless y en ventana, con capturas) con un runtime falso que carga lento, falla, agota el tiempo y responde; los flow tests de escritorio con Ollama siguen pasando; el AAR compila y el APK exporta. **No verificado:** nada de esto en un teléfono (tiempos reales, GPU en su modelo de teléfono, el menú de compartir, el log en `user://logs`).

> [!bug] La primera versión de la precarga podía dejar al jugador sin salida (2026-12-17, revisión de Fable antes de probar en el teléfono)
> **Causas:** (1) una GPU que carga pero responde vacío o con error dejaba el modelo «listo» y mudo; (2) el marcador de GPU cubría toda la carga, así que salir del juego, pasar a segundo plano o compartir el registro a mitad de carga apagaba la GPU para siempre, sin forma de volver desde el juego; (3) si la precarga tumbaba la app, cada arranque la repetía y volvía a caer antes de llegar a COMPARTIR; (4) tras un timeout en GPU, la carga en CPU se encolaba detrás de la llamada colgada en el único hilo del plugin, y una respuesta tardía de la carga vieja podía tomarse por la nueva. Además: tarjeta del Lobby encima del EXPEDIENTE y la de los casos debajo de la inspección y del decodificador.
> **Fix:** `OnDeviceSettings` (elección del jugador, GPU apagada con motivo, cierres seguidos) con el botón USAR CPU / PROBAR GPU; `GpuWatchLlm` pasa a CPU ante una respuesta mala en GPU; marcadores `gpu_init` (solo `Engine.initialize()`, en Kotlin), `gpu_reply` y `preload_running`, retirados en segundo plano; freno tras dos cierres seguidos; `loadId` en la carga; GPU colgada → aviso de reiniciar y CPU al siguiente arranque; timeout de respuesta de 3 min. El informe añade los ajustes y, si el arranque anterior murió, el final de su log.
> **Verificado:** tests de Core (`OnDeviceRecoveryTests` y los nuevos de `OnDeviceModelLoaderTests`) y `ModelPreloadCheck` ampliado (interruptor, respuesta vacía en GPU, GPU colgada, marcador de `gpu_init`, freno tras dos cierres, segundo plano), headless y en ventana. **No verificado:** en un teléfono; en especial que `onMainPause`/`onMainResume` del plugin y `NotificationApplicationPaused` lleguen como se espera.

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
