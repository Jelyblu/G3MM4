---
type: guide
project: G3MM4
status: maintained
summary: Paso a paso para exportar el juego de Godot a Android y probar Gemma 4 E2B on-device (LiteRT-LM) en un teléfono con la escena AndroidInferenceTest (Hito 5).
---

# Prueba de inferencia en Android

## Propósito

Saber, en un teléfono real, si Gemma 4 E2B carga con LiteRT-LM, cuánto tarda en responder y cuánta memoria usa. Las escenas del juego ya usan `GemmaEngine`, que en Android corre LiteRT-LM y en el PC sigue usando Ollama, así que esta prueba valida el mismo camino que usa el juego.

## Qué hay en el repo

Todo en el proyecto Godot (`godot/`, rama `godot`):

- `Game/Inference/GemmaEngine` (+ `Scenes/System/GemmaEngine.tscn`) — motor del juego. Fuera de Android es un `OllamaEngine`; en Android (`OS.HasFeature("android")`) usa `OnDeviceEngineCore` sobre `AndroidLlmPluginClient`, que llama al plugin `G3MM4LiteRtLm` (`android/plugins/litertlm/…/LiteRtLmPlugin.kt`).
- `Game/Inference/Diagnostics/InferenceSmokeTest` — usa un `GemmaEngine`, mide la carga y tres respuestas en streaming (saludo corto en inglés, una línea de interrogatorio de Aegis-7 y una pista en español neutro) y muestra el reporte en pantalla, con nodos `Control` reales.
- `Game/Inference/Diagnostics/AndroidApiProbe` — pregunta al plugin (`classExists`/`classMethods`) qué clases y métodos de LiteRT-LM trae el APK. Si algo falla, esta lista dice qué ajustar en el plugin.
- `Core/Inference/Diagnostics/InferenceProbeReport` — arma el texto del reporte (con tests en `godot/Tests/Inference/`).
- Escena `res://Scenes/Test/AndroidInferenceTest.tscn`.
- Addon `addons/g3mm4_android_llm` (ya activado en `project.godot`): el export plugin que mete los AAR en el APK y el menú **Proyecto > Herramientas > G3MM4: Check Android Setup**, que revisa modelo, AAR compilado, preset de exportación (Gradle build, arm64, SDK mínimo) y que exista la escena. Solo lee, no cambia nada.

## Pasos

1. **Modelo.** El juego lo descarga solo al primer arranque ([[model-download]]): no hace falta hacer nada. Solo si quieres ahorrarte la descarga en el teléfono (o para esta prueba, ver paso 6), bájalo al PC: `gemma-4-E2B-it.litertlm` (2,5 GB) de Hugging Face, repo `litert-community/gemma-4-E2B-it-litert-lm`. Es Apache-2.0 y no pide aceptar licencia. **No lo pongas dentro de `godot/`**: todo lo que esté ahí entra al APK. `.gitignore` ya ignora `*.task` y `*.litertlm`.
2. **Plugin.** Compila el AAR de LiteRT-LM (JDK 17-21, Gradle 8.11; comando completo en «Exportar a Android», paso 1):

   ```
   gradle -p godot/android/plugins :litertlm:copyAarsToAddon
   ```

   MediaPipe es opcional: solo entra si compilas `:mediapipe:copyAarsToAddon` **y** marcas la opción `g3mm4/include_mediapipe` del preset de exportación Android.
3. En el editor de Godot, **Proyecto > Herramientas > G3MM4: Check Android Setup**. Todo debe salir en OK.
4. **Escena de la prueba.** Pon `res://Scenes/Test/AndroidInferenceTest.tscn` como escena principal (*Proyecto > Configuración del proyecto > Application > Run > Main Scene*) solo para esta prueba, y vuelve a `res://Scenes/Lobby.tscn` después. No commitees ese cambio.
5. **Exportar e instalar.** El preset `Android` de `godot/export_presets.cfg` ya trae **Use Gradle Build** y **arm64-v8a**; los comandos están en «Exportar a Android», más abajo. Instálalo (`adb install -r G3MM4-debug.apk`) y abre la app una vez para que se cree su carpeta.
6. **El modelo en el teléfono.** Esta escena de prueba no trae la ventana de descarga del Lobby. Dos caminos: instala antes el juego normal (escena principal `Lobby.tscn`), deja que descargue el enlace y luego instala esta prueba encima con `adb install -r` (mismo paquete, la carpeta se conserva); o cópialo con `adb` (opcional; `<paquete>` es el Unique Name del preset, `com.g3mm4.game`). `GemmaEngine` lo busca ahí antes que en `user://` y `res://`, y es donde lo deja la descarga:

   ```
   adb shell mkdir -p /sdcard/Android/data/<paquete>/files/Models
   adb push gemma-4-E2B-it.litertlm /sdcard/Android/data/<paquete>/files/Models/
   ```

   Si de todos modos el modelo está en `res://`, la app lo copia una vez a `user://` (almacenamiento interno) al primer arranque.
7. Abre la app de nuevo. Cuando termine, toca **Copiar resultado** y pega el texto en el chat. Si la app se cierra sola, el log sale con `adb logcat -s godot`. Si la carga falla con «speaks protocol», el AAR está viejo: vuelve a compilarlo (paso 2). Desde el 2026-12-17 eso ya no debería llegar a un teléfono: la exportación falla antes (ver «El AAR del plugin y su protocolo»).

El modelo queda en el teléfono; no hace falta copiarlo otra vez.

El modelo lo carga **una vez** el autoload `OnDeviceModel` al arrancar la app, y todos los `GemmaEngine` lo comparten ([[inference]], «Modelo compartido en el teléfono»). En esta escena de prueba la carga también empieza sola; el reporte espera a que termine (también si la GPU falla y pasa a CPU).

## Exportar a Android

APK de depuración del juego en Godot, sin abrir el editor. Probado el 16-dic-2026 en el PC de Angi: la exportación sale bien, pero **no se ha probado en un teléfono ni en un emulador** (ver abajo).

**Herramientas** (todas en el home, sin sudo):

| Qué | Dónde |
|---|---|
| Plantillas de exportación 4.8 .NET (`Godot_v4.8-stable_mono_export_templates.tpz`, comprobado con `SHA512-SUMS.txt` del release) | `~/.local/share/godot/export_templates/4.8.stable.mono/` |
| JDK 17 (Temurin, por mise; el java del sistema es 27 y Gradle 8 no lo acepta) | `~/.local/share/mise/installs/java/temurin-17.0.21.1+2` |
| Gradle 8.11.1, solo para compilar el plugin | `~/.local/share/mise/installs/gradle/8.11.1/gradle-8.11.1/bin/gradle` |
| Android SDK: `platform-tools`, `platforms;android-35/36`, `build-tools;36.0.0` (plugin) y `36.1.0` (plantilla de Godot), `cmdline-tools;latest` (Godot lo exige) | `~/Android/Sdk` |
| Keystore de depuración (`androiddebugkey` / `android`) | `~/.android/debug.keystore` |

En `~/.config/godot/editor_settings-4.8.tres` van `export/android/android_sdk_path`, `java_sdk_path`, `debug_keystore` y `debug_keystore_user` apuntando ahí. El preset no lleva claves.

**El preset** `godot/export_presets.cfg` (se versiona) se llama `Android` y sale de los Player Settings de Unity:

- Gradle build activado: así entra el plugin `G3MM4LiteRtLm` (lo añade el export plugin del addon `g3mm4_android_llm`, que ya está activado en `project.godot`). MediaPipe queda fuera (`g3mm4/include_mediapipe=false`).
- Solo `arm64-v8a`, SDK mínimo 26, SDK objetivo por defecto de Godot (36; Unity tenía «el más alto instalado»), versión 1 / `1.0`, permiso `INTERNET`.
- Solo horizontal (`display/window/handheld/orientation=4`, «Sensor Landscape», `userLandscape` en el manifest, comprobado con `aapt`): gira entre los dos horizontales, nunca a vertical. La UI está pensada para 1920x1080 apaisado (decisión de Angi, 2026-12-17; antes era orientación libre, heredada de Unity).
- Pantalla completa inmersiva y de borde a borde (`screen/immersive_mode` y `screen/edge_to_edge`), como `androidStartInFullscreen` y `androidRenderOutsideSafeArea` de Unity: el juego dibuja también bajo el recorte de la cámara. Sin probar en un teléfono con muesca.
- Paquete `com.g3mm4.game`. **Es una decisión nuestra:** Unity no tenía id de Android, solo el de escritorio `com.DefaultCompany.2D-URP`, que no es válido en Android por el guion.
- Sin icono propio: Unity no tenía iconos asignados, así que sale el de Godot.
- Godot exige importar texturas ETC2/ASTC para Android: `rendering/textures/vram_compression/import_etc2_astc=true`.
- Fuera del APK (`exclude_filter`): `Tests/`, `Tools/`, `Core/obj/` y las escenas de `Scenes/Test/` (también `ModelDownloadCheck.tscn`) salvo `AndroidInferenceTest.tscn`, que es la prueba en el dispositivo. Los scripts C# de diagnóstico van igual dentro de `G3MM4.dll`. Una escena de prueba nueva se añade a esa lista.

**El AAR del plugin y su protocolo.** `copyAarsToAddon` lee el número de `protocolVersion()` en `LiteRtLmPlugin.kt` y lo pone en el nombre: `G3MM4LiteRtLm-p3-debug.aar`. El export plugin (`addons/g3mm4_android_llm/PluginAarCheck.cs`) pide el AAR del protocolo que espera el C# (`AndroidLlmPluginClient.ProtocolVersion`) y comprueba que sea más nuevo que todo `android/plugins/litertlm/src`. Si falta o está viejo, escribe `Export stopped: …` y la exportación falla en Gradle; **Proyecto > Herramientas > G3MM4: Check Android Setup** dice lo mismo. Al cambiar el Kotlin hay que recompilar el AAR antes de exportar; al cambiar la firma de un método o señal, subir el protocolo en los dos lados. La carpeta `bin/` no se versiona: una worktree o un clon nuevo tienen que compilarlo.

> [!bug] Un APK con el plugin viejo llegó al teléfono (2026-12-17)
> **Síntoma:** en el S24 Ultra de Angi la carga fallaba en 0,1 s, en GPU y en CPU: «The G3MM4LiteRtLm Android plugin speaks protocol 1, this build expects 3». El juego además marcó «GPU off on this phone».
> **Causa raíz:** el AAR se recompiló en la worktree del agente que subió el protocolo, pero `bin/` no está en git, así que el árbol principal exportó el AAR de las 13:47 (protocolo 1). Nada comparaba el AAR con el protocolo esperado antes de exportar. La marca de GPU salía de tratar cualquier fallo de carga en GPU como un fallo de la GPU.
> **Arreglo:** el protocolo va en el nombre del AAR y la exportación falla si no coincide o si el AAR es más viejo que el Kotlin (probado: con el AAR viejo, `Export stopped` y exit 1). `OnDeviceSettings.BlockGpu` no apaga la GPU por errores del build («speaks protocol», plugin ausente), y al arrancar `ForgetBuildProblemBlock` quita una marca así que dejó un APK anterior, para que el teléfono vuelva a probar la GPU solo. Tests en `OnDeviceBuildProblemTests`.
> **Verificado:** con `dexdump`, el APK nuevo trae `LiteRtLmPlugin.protocolVersion()` → `const/4 v0, #int 3`, y `shareText`. **Sin verificar:** la carga real en el teléfono con el AAR nuevo.

> [!bug] LiteRT-LM 0.18.0 no abre el modelo de Gemma 4 actual (2026-12-17)
> **Síntoma:** en el S24 Ultra, ya con el plugin de protocolo 3, la carga fallaba al crear el motor. GPU: «Failed to modify graph with delegate» (1,4 s). CPU: «external_weight_loader_litert.cc:639 Failed to open tflite_weights:tf_lite_embedder» (0,14 s). El archivo estaba entero.
> **Causa raíz:** el `.litertlm` fijado (commit `ee5aff3c` del 14-dic-2026 en Hugging Face) pasó a guardar los pesos del embedder en secciones `TFLiteWeights` externas («Use the externalized weights to allow running the same model in Web»). Ese formato necesita el cargador de LiteRT-LM 0.19.1 o posterior (issue google-ai-edge/LiteRT-LM#4860, que cita la respuesta en #4183); el plugin compilaba y el APK llevaba la 0.18.0.
> **Arreglo:** runtime 0.21.0 en `litertlm/build.gradle` y en el export plugin (`PluginAarCheck.LiteRtLmDependency`, que además hace fallar la exportación si los dos no coinciden). `EngineConfig` mantiene la misma firma (comprobado con `javap` en los dos AAR).
> **Verificado:** reproducido en el PC con `litert-lm-api` y el mismo archivo (SHA-256 `3bbd6af6…`): 0.18.0 da los dos errores del teléfono (CPU y GPU/WebGPU); 0.21.0 carga en 0,3 s (CPU) y 4,0 s (GPU) y responde. El APK lleva el `liblitertlm_jni.so` de 0.21.0 (mismo SHA-256 que el AAR de Maven). **Sin verificar:** la carga en el teléfono (la GPU del Adreno 750 usa OpenCL, no WebGPU).

**Comandos**, desde la raíz del repo:

```
# 1. Plugin LiteRT-LM (una vez, o cuando cambie el Kotlin)
JAVA_HOME=~/.local/share/mise/installs/java/temurin-17.0.21.1+2 ANDROID_HOME=~/Android/Sdk \
  ~/.local/share/mise/installs/gradle/8.11.1/gradle-8.11.1/bin/gradle -p godot/android/plugins :litertlm:copyAarsToAddon

# 2. APK de depuración (la primera vez instala la plantilla en godot/android/build, que no se versiona)
godot --headless --path godot --install-android-build-template --export-debug "Android" /ruta/G3MM4-debug.apk

# 3. Comprobar
~/Android/Sdk/build-tools/36.1.0/aapt dump badging /ruta/G3MM4-debug.apk | head -3
```

`--install-android-build-template` solo funciona junto a `--export-debug`/`--export-release`; solo no hace nada. La línea `ERROR: EditorSettings not instantiated yet … shutdown_adb_on_exit` al final es ruido del modo headless; lo que cuenta es el código de salida 0.

El APK pesa unos 166 MB (70 MB son `libgodot_android.so` y 22 MB `liblitertlm_jni.so`). Con Gradle build no hay `.pck`: los datos van sueltos en `assets/`, y los ensamblados .NET (`G3MM4.dll`, `GodotSharp.dll`) en `assets/.godot/mono/publish/arm64/`.

**El modelo** no va en el APK: el juego lo descarga al primer arranque a `/sdcard/Android/data/com.g3mm4.game/files/Models/` ([[model-download]]). `adb push` a esa carpeta sigue sirviendo como atajo (paso 6 de «Pasos»). Para eso basta el permiso `INTERNET`, que el preset ya trae: la carpeta externa de la app no pide permisos de almacenamiento.

**Sin verificar:**

- Que arranque en un dispositivo. No hay teléfono, y el emulador no se pudo usar: el PC no tiene `/dev/kvm` cargado (la CPU sí soporta virtualización, pero cargar el módulo pide sudo), y sin aceleración el emulador x86_64 no arranca, menos aún traduciendo un APK arm64.
- Que la exportación de C#/.NET a Android funcione en tiempo de ejecución: Godot la marca como experimental.
- Cómo queda la UI bajo la muesca con `edge_to_edge` (ningún canvas respeta el área segura, igual que en Unity).
- La carga del modelo con LiteRT-LM (en GPU y en CPU), el menú de compartir y el archivo `user://logs/godot.log` en el teléfono, la orientación en vertical (la UI está pensada para 1920x1080 apaisado) y la exportación release (necesita un keystore propio).

## Si el build de Gradle falla

- **El plugin no compila:** comprueba `JAVA_HOME` (JDK 17; el java del sistema, 27, no lo acepta Gradle 8) y `ANDROID_HOME`. Las dependencias del plugin están en `godot/android/plugins/litertlm/build.gradle`.
- **La exportación falla:** borra `godot/android/build/` (no se versiona) y exporta otra vez con `--install-android-build-template`. Revisa que el preset siga con **Use Gradle Build** activado: sin él el plugin no entra.

## Leer el registro del enlace

Todo lo que pasa con el modelo en el teléfono deja líneas con la etiqueta `[G3MM4 LLM]`:

| Línea | Qué dice |
|---|---|
| `device …, Android …, N cores, app 1.0` | el teléfono |
| `load requested: …, backends GPU → CPU, timeout 300 s` | empieza la carga y qué backends va a probar |
| `attempt 1/2: backend GPU` | backend que se está probando |
| `model path …/files/Models/gemma-4-E2B-it.litertlm, 2,481,831,936 bytes (2367 MB)` | ruta y tamaño del modelo |
| `native: load: …`, `native: load: initialized on GPU in 41234 ms` | lo mismo visto desde Kotlin (`Log.i` con la etiqueta `G3MM4LiteRtLm`) |
| `GPU load failed after 3.1 s: …` | la GPU no arrancó; sigue con CPU |
| `ready on GPU: this backend took 41.5 s, the whole load 42.0 s` | tiempo de carga |
| `timeout: the CPU load gave no answer in 300 s` | la carga pasó de 5 minutos (sigue corriendo) |
| `first reply (streamed, prompt 1834 chars): first token 0.84 s, 57 tokens, 18.2 tokens/s, …` | primer token y velocidad de la primera respuesta (y de cada una después: `reply N`) |
| `native: generate #N (stream, …): first token … ms, … tokens/s` | lo mismo medido en Kotlin |
| `the last run died inside a GPU call (the app closed inside GPU init): 1 preload(s) in a row, GPU off` | el arranque anterior murió dentro de `Engine.initialize()` en GPU (o de una respuesta en GPU): carga en CPU hasta PROBAR GPU |
| `held: 2 launches in a row closed while the model loaded` | dos arranques seguidos murieron precargando: esta vez espera a REINTENTAR |
| `GPU off on this phone (…): loading on CPU` / `settings: CPU only (…)` | la GPU está apagada (o el jugador eligió CPU) y por qué |
| `GPU load hung: the next launch starts on CPU …` | timeout en GPU: la tarjeta pide reiniciar |
| `the GPU reply came back empty: moving to CPU` | la GPU cargó pero no responde bien: recarga en CPU |
| `the player chose CPU` / `the player asked to try GPU again` / `reloading the model on CPU` | el interruptor de la tarjeta |
| `ignored a late answer to load N …` | respuesta tardía de una carga vieja, descartada |

**Con cable:** `adb logcat -s godot G3MM4LiteRtLm` (o solo `-s godot`, donde salen también las líneas `native:`).

**Sin cable (lo normal para Angi):** las mismas líneas van al archivo de log de Godot, que está activado también en el teléfono (`debug/file_logging/enable_file_logging=true` y `application/run/flush_stdout_on_print=true` en `project.godot`; Godot guarda `user://logs/godot.log` y rota los 5 últimos). Para mandarlas: la tarjeta «ENLACE DE MARIUS» (Lobby, o un caso mientras carga) tiene **COMPARTIR**, que abre el menú de compartir de Android (WhatsApp, correo…) con un informe de texto, y **COPIAR**, que lo deja en el portapapeles (también en el PC). El informe (`LlmReport`, máximo 48 000 caracteres, bajo el límite de un mensaje de WhatsApp) lleva una cabecera (versión, teléfono, Android, procesador, modelo y su tamaño, backend, etapa, error, ajustes del enlace), las últimas 240 líneas `[G3MM4 LLM]` (si no caben, se pierden las más viejas, nunca la cabecera) y el final de `godot.log` sin esas líneas repetidas. Si el arranque anterior murió cargando, añade también el final de su log rotado, que es donde está el fallo. Si COMPARTIR no logra abrir el menú, copia el informe y lo dice. La tarjeta tiene además **USAR CPU / PROBAR GPU** para cambiar de backend sin reinstalar (se guarda en `user://llm/settings.cfg`). En el Lobby la tarjeta se queda tras cargar («Enlace listo … (GPU, 0:42)»), así que también se puede compartir después de la primera respuesta.

## Cómo leer el reporte

| Línea | Qué significa |
|---|---|
| `Carga: FALLÓ` | El modelo no abrió. Si dice que no encuentra el archivo, no se descargó (abre el juego normal una vez) o la ruta del `adb push` está mal. Si la sección de la API muestra `FALTA`, la versión de LiteRT-LM cambió. |
| `primer token` | Lo que espera el jugador antes de ver la primera palabra. Para diálogo, ideal menos de 2 s. |
| `car/s` | Velocidad de escritura. Menos de ~15 car/s se siente lento en un interrogatorio. |
| `Memoria del proceso` | PSS de Android. En CPU, Gemma 4 E2B usa cerca de 1,7 GB; en teléfonos de 4 GB es riesgo de cierre. |
| `FALTA ...` en la API | Esa clase o método no existe en el APK (dependencia o puente). |

## Pendiente después de la prueba

- Medir en el teléfono GPU frente a CPU (las líneas `ready on …` y `first reply …`). Por defecto prueba GPU y cae a CPU; el manifest del plugin ya declara las librerías de OpenCL ([[inference]], «Decisiones vivas»).
- MediaPipe (`MediaPipeEngine`) queda en el repo como alternativa, sin uso en las escenas.

## Historia del port (diferencias con Unity)

- El puente Java `Assets/Plugins/Android/LiteRtLmBridge.java` y `mainTemplate.gradle` → plugin de Godot v2 en Kotlin (`godot/android/plugins/`), con sus dependencias declaradas por el export plugin del addon. Hace falta Gradle build.
- Los menús de Unity *G3MM4 > Test > Build Android Inference Test Scene* y *G3MM4 > Android > Check Android Setup* → la escena `AndroidInferenceTest.tscn` ya hecha y el menú *Proyecto > Herramientas > G3MM4: Check Android Setup*. IL2CPP no tiene equivalente.
- Build Profiles → el preset `Android` de `export_presets.cfg` (versionado). El paquete pasó a `com.g3mm4.game` porque Unity no tenía id de Android válido.
- `adb logcat -s Unity` → `adb logcat -s godot`.
- Un solo modelo on-device cargado a la vez (en Unity, un puente por motor).

## Referencias

- [[inference]] · [[model-download]] · [[TDD]] Hito 5
