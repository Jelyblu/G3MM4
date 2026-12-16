---
type: guide
project: G3MM4
status: maintained
summary: Paso a paso para probar Gemma 4 E2B on-device (LiteRT-LM) en un teléfono Android con la escena AndroidInferenceTest (Hito 5).
---

# Prueba de inferencia en Android

## Propósito

Saber, en un teléfono real, si Gemma 4 E2B carga con LiteRT-LM, cuánto tarda en responder y cuánta memoria usa. Las escenas del juego ya usan `GemmaEngine`, que en Android corre LiteRT-LM y en el Editor sigue usando Ollama, así que esta prueba valida el mismo camino que usa el juego. La escena de prueba no toca los Build Settings.

## Qué hay en el repo

- `Inference/Runtime/GemmaEngine` — motor del juego. En el Editor es `OllamaEngine` sin cambios; en Android usa `LiteRtLmClient`, que llama al puente Java `Assets/Plugins/Android/LiteRtLmBridge.java`.
- `Inference/Runtime/Diagnostics/InferenceSmokeTest` — agrega un `GemmaEngine`, mide la carga y tres respuestas en streaming (saludo corto en inglés, una línea de interrogatorio de Aegis-7 y una pista en español neutro) y muestra el reporte en pantalla.
- `Inference/Runtime/Diagnostics/AndroidApiProbe` — lista qué clases y métodos de LiteRT-LM y del puente trae el APK. Si algo falla, esta lista dice qué ajustar en `LiteRtLmBridge`.
- `InferenceProbeReport` — arma el texto del reporte (con tests EditMode).
- Menú **G3MM4 > Test > Build Android Inference Test Scene** → `Assets/Gemma/Scenes/Test/AndroidInferenceTest.unity`.
- Menú **G3MM4 > Android > Check Android Setup** — revisa modelo, dependencia de LiteRT-LM, puente Java, IL2CPP, ARM64, SDK mínimo y que exista la escena. Solo lee, no cambia nada.

## Pasos

1. **Modelo.** Descarga `gemma-4-E2B-it.litertlm` (unos 2,6 GB) de Hugging Face, repo `litert-community/gemma-4-E2B-it-litert-lm`. Es Apache-2.0 y no pide aceptar licencia. **No lo pongas en `StreamingAssets`**: entraría al APK y lo haría demasiado grande.
2. **Saca de `StreamingAssets` cualquier otro modelo pesado** (`.task`, `.tar.gz`): todo lo que esté ahí se mete en el APK.
3. En Unity: **G3MM4 > Test > Build Android Inference Test Scene**.
4. **G3MM4 > Android > Check Android Setup.** Todo debe salir en OK.
5. **File > Build Profiles > Android** (Switch Platform si hace falta). En la lista de escenas deja marcada solo `Test/AndroidInferenceTest` para esta prueba.
6. Conecta el teléfono con depuración USB y usa **Build And Run** una vez, para que se cree la carpeta de la app.
7. Copia el modelo al teléfono (cambia `<paquete>` por el Package Name de Player Settings):

   ```
   adb shell mkdir -p /sdcard/Android/data/<paquete>/files/Models
   adb push gemma-4-E2B-it.litertlm /sdcard/Android/data/<paquete>/files/Models/
   ```

8. Abre la app de nuevo. Cuando termine, toca **Copiar resultado** y pega el texto en el chat. Si la app se cierra sola, el log sale con `adb logcat -s Unity`.

Después de la prueba, vuelve a marcar las escenas del juego en Build Profiles. El modelo queda en el teléfono; no hace falta copiarlo otra vez.

## En el port a Godot

El port a Godot 4.8 (`godot/`, rama `godot`) hace la misma prueba con la escena `res://Scenes/Test/AndroidInferenceTest.tscn`. Los pasos que cambian:

1. **Plugin.** Compila el AAR de LiteRT-LM (JDK 17-21, Gradle 8.11):

   ```
   gradle -p godot/android/plugins :litertlm:copyAarsToAddon
   ```

   MediaPipe es opcional, como en Unity: solo entra si compilas `:mediapipe:copyAarsToAddon` **y** marcas la opción `g3mm4/include_mediapipe` del preset de exportación Android.
2. En el editor de Godot (el plugin **G3MM4 Android LLM** ya viene activado en `project.godot`), usa **Proyecto > Herramientas > G3MM4: Check Android Setup**. Todo debe salir en OK.
3. **Exportar.** El preset Android necesita **Use Gradle Build** y la arquitectura **arm64-v8a**. Pon `AndroidInferenceTest.tscn` como escena principal solo para esta prueba. Instala y abre la app una vez para que se cree su carpeta.
4. **Modelo.** La misma ruta que en Unity; `GemmaEngine` la busca antes que `user://` y `res://` (cambia `<paquete>` por el Unique Name del preset):

   ```
   adb shell mkdir -p /sdcard/Android/data/<paquete>/files/Models
   adb push gemma-4-E2B-it.litertlm /sdcard/Android/data/<paquete>/files/Models/
   ```

   No pongas el modelo en `godot/Models/`: entraría al APK. Si de todos modos está en `res://`, la app lo copia una vez a `user://` (almacenamiento interno) al primer arranque.
5. El reporte es el mismo. Si la app se cierra sola, el log sale con `adb logcat -s godot`. Si la carga falla con «speaks protocol», el AAR está viejo: vuelve a compilarlo (paso 1).

Solo puede haber **un motor on-device cargado a la vez** por plugin: el plugin guarda un único modelo nativo, y un segundo `GemmaEngine` que intente cargar falla con un error claro hasta que el primero se libere.

## Si el build de Gradle falla

`Assets/Plugins/Android/mainTemplate.gradle` es una plantilla vieja. Si Unity 6 marca errores en ella, en **Player Settings > Publishing Settings** desmarca y vuelve a marcar **Custom Main Gradle Template** para que Unity la regenere, y agrega en `dependencies` la línea:

```
implementation 'com.google.ai.edge.litertlm:litertlm-android:0.18.0'
```

## Cómo leer el reporte

| Línea | Qué significa |
|---|---|
| `Carga: FALLÓ` | El modelo no abrió. Si dice que no encuentra el archivo, revisa la ruta del `adb push`. Si la sección de la API muestra `FALTA`, la versión de LiteRT-LM cambió. |
| `primer token` | Lo que espera el jugador antes de ver la primera palabra. Para diálogo, ideal menos de 2 s. |
| `car/s` | Velocidad de escritura. Menos de ~15 car/s se siente lento en un interrogatorio. |
| `Memoria del proceso` | PSS de Android. En CPU, Gemma 4 E2B usa cerca de 1,7 GB; en teléfonos de 4 GB es riesgo de cierre. |
| `FALTA ...` en la API | Esa clase o método no existe en el APK (dependencia o puente). |

## Pendiente después de la prueba

- Por ahora corre en CPU. GPU necesita declarar `libOpenCL.so` y `libvndksupport.so` como librerías nativas opcionales en el manifest; se agrega si la CPU resulta lenta.
- MediaPipe (`MediaPipeEngine`) queda en el repo como alternativa, sin uso en las escenas.

## Referencias

- [[inference]] · [[TDD]] Hito 5
