---
type: architecture
project: G3MM4
status: maintained
summary: Descarga del modelo on-device (Gemma 4 E2B, 2,5 GB) al primer arranque en Android, con reanudación por HTTP Range, verificación SHA-256 y una ventana sobre el Lobby que no deja entrar a un caso sin modelo.
---

# Descarga del modelo

## Propósito

El modelo `gemma-4-E2B-it.litertlm` pesa 2,5 GB y no cabe en el APK. Hasta el 17-dic-2026 había que pasarlo con `adb push`, así que en un teléfono instalado a mano el LLM no hacía nada. Ahora la app lo descarga sola la primera vez, lo deja donde [[inference]] lo busca y no vuelve a pedirlo. En el PC (Ollama) nada de esto aparece.

## Cómo se ve

Una ventana sobre el Lobby (`Scenes/UI/Lobby/ModelDownloadPanel.tscn`, instancia `ModelDownloadPanel` en `LobbyCanvas`), con el marco de la ventana de módulos, botones de `Botones.png`, título en Cinzel y texto en Rajdhani. Es UI de G3MM4, en español (grupo `player_language`). En el mundo, el modelo es **el enlace de Marius**: Marius habla a través de Hollín, su cuervo-dron, y el enlace se graba en el cristal de G3MM4.

| Pantalla | Qué dice | Botones |
|---|---|---|
| Confirmar | que hay que descargar el enlace una vez, tamaño (del recurso), espacio libre, que conviene Wi-Fi | MÁS TARDE · DESCARGAR |
| Sin espacio | cuánto hace falta y cuánto queda (se revisa antes de cada inicio) | MÁS TARDE · REVISAR |
| Descargando | barra, `812 / 2.482 MB`, velocidad, tiempo restante; «Buscando la señal de Hollín…» al conectar y «Reintento N en S s…» tras un corte | CANCELAR · PAUSAR |
| En pausa | lo descargado se guarda | MÁS TARDE · REANUDAR |
| Verificando | barra del hash | — |
| Error | hash malo, sin red, servidor raro o disco | MÁS TARDE · REINTENTAR |
| Listo | «Marius ya puede hablarte» | CONTINUAR |

Los textos están en `godot/Data/ModelDownload/ModelDownloadTexts.tres` (con `{SIZE}`, `{FREE}`, `{NEED}`, `{ATTEMPT}`, `{SECONDS}`, `{ERROR}`), editables sin tocar código.

**Dónde vive el flujo y por qué.** En el Lobby, no en una escena previa: en el primer arranque la ventana sale sola, pero el jugador puede decir «más tarde» y mirar el Lobby. Si intenta entrar a un caso sin modelo, `LobbyUI` pregunta a `ModelGate` (`AllowsEnteringCase`), que reabre la ventana con «Sin el enlace no puedes entrar en un caso: nadie te contestaría.» delante. Los motores viven en las escenas de caso, así que al terminar la descarga el siguiente caso carga el modelo sin reiniciar la app.

## Contrato público

- [`ModelDownloadConfig`](../../godot/Game/ModelDownload/Data/ModelDownloadConfig.cs) (`IModelDownloadSpec`), recurso [`GemmaModelDownload.tres`](../../godot/Data/ModelDownload/GemmaModelDownload.tres): `Url` fijada al commit `ee5aff3c…` de `litert-community/gemma-4-E2B-it-litert-lm`, `RelativePath` (`Models/gemma-4-E2B-it.litertlm`, el mismo que `GemmaEngine.AndroidModelFileName`; un test lo comprueba), `SizeBytes` 2 481 831 936, `Sha256` `3bbd6af6…7415`, `FreeSpaceMarginBytes` (200 MB) y `MaxRetries` (8). Si cambia el modelo, cambian los cuatro juntos.
- [`ModelDownloadPanel`](../../godot/Game/ModelDownload/UI/ModelDownloadPanel.cs): `AllowsEnteringCase()`, `Launch()`, y para depurar `ForceOnDesktop` + `DesktopDir`.
- Core ([`godot/Core/ModelDownload/`](../../godot/Core/ModelDownload/)): `ModelDownloader.Run(ct)`, `IHttpRangeSource`, `ModelFiles`, `RangeResponseRules`, `RetryBackoff`, `TransferRateMeter`, `ModelDownloadFlow`, `ModelDownloadFormat`.

## Arquitectura interna

```
LobbyUI ──AllowsEnteringCase──▶ ModelDownloadPanel (nodo, hilo principal)
                                  │ ModelDownloadFlow: pantalla y botones (Core)
                                  │ cada frame lee ModelDownloader.Snapshot
                                  ▼
                         Task.Run(ModelDownloader.Run)  (Core, hilo de trabajo)
                                  │ IHttpRangeSource
                                  ▼
                         GodotRangeHttpSource (HTTPClient de Godot, por sondeo)
```

**Dónde queda el archivo.** En Android, `/sdcard/Android/data/com.g3mm4.game/files/Models/gemma-4-E2B-it.litertlm`: la carpeta externa de la app que `ModelPathResolver` mira primero (`ModelPathResolver.AndroidFilesDir()`). No pide permisos de almacenamiento. Si Android no la diera, `user://`, que el resolvedor mira después.

**Reanudar.** Se descarga a `<final>.part`. Cada intento mide el `.part` y pide `Range: bytes=<tamaño>-` a la URL fijada, siguiendo de nuevo la redirección (302 a `us.aws.cdn.hf.co`, cuya URL firmada caduca). Qué hacer con la respuesta lo decide `RangeResponseRules`:

| Respuesta | Decisión |
|---|---|
| 206 con `Content-Range` desde el byte pedido y el total fijado | añadir al `.part` |
| 200 a una petición con Range (el servidor lo ignora) | truncar y escribir desde 0 |
| 206 desde otro byte, o 416 antes del final | borrar el `.part` y reintentar |
| 416 con el `.part` completo | pasar a verificar |
| otro tamaño total en `Content-Range`/`Content-Length`, o más bytes de la cuenta | fallo «servidor cambió», sin reintento |
| 408, 429, 5xx, cortes, DNS, TLS, 30 s sin datos | reintentar con espera 1, 2, 4, 8, 16, 30 s |
| otro 4xx | fallo sin reintento |

Un corte después de recibir datos reinicia la cuenta de fallos; 8 fallos seguidos sin un byte terminan en «sin red». Un `.part` más grande que el archivo se borra antes de empezar. Si la app se cierra o Android la mata, el `.part` (vaciado a disco en cada cierre de conexión) queda, y el siguiente arranque reanuda solo. Si el jugador pulsó PAUSAR, se deja `<final>.paused` y el arranque pregunta antes (REANUDAR), para no gastar datos móviles por su cuenta.

**Verificar y colocar.** Con todos los bytes, SHA-256 del `.part`; si coincide, `File.Move` dentro de la misma carpeta (atómico) al nombre final. Si no, se borra y se ofrece REINTENTAR. El nombre final nunca tiene un archivo a medias ni sin comprobar.

**No repetir.** Instalado = el archivo final existe con el tamaño fijado. El hash se hizo una vez antes del rename, así que no se rehace en cada arranque; un modelo pasado con `adb push` con el tamaño correcto también vale.

**Pantalla encendida.** Godot ya la mantiene encendida por defecto (`display/window/energy_saving/keep_screen_on`); el panel lo fuerza igual mientras descarga y lo deja como estaba al terminar.

## Dependencias

- Hacia arriba: [[lobby]] (`LobbyUI.ModelGate`).
- Hacia abajo: [[inference]] (`ModelPathResolver.AndroidFilesDir`, `GemmaEngine.AndroidModelFileName`), [[prompts]] (`PromptTemplateRenderer` para los textos).
- Terceros: Hugging Face (público, Apache-2.0, sin token). Android: el permiso `INTERNET`, que el preset ya tenía; no hace falta ningún otro.

## Decisiones vivas

- **2026-12-17** — La app descarga el modelo al primer arranque (Angi). `adb push` queda como atajo para desarrollo ([[android-device-test]]).
- **2026-12-17** — HTTPClient de Godot y no `System.Net.Http.HttpClient`. El de Godot trae su TLS (mbedTLS) y sus certificados, iguales en el editor y en el APK, y se probó contra Hugging Face. El TLS de .NET en Android pasa por los proveedores de Java, que una app de Godot no inicializa como una app .NET de Android; no se quiso descubrir en el teléfono si funciona. El cuerpo llega en trozos de 256 KB que se escriben directo a disco.
- **2026-12-17** — Instalado se decide por tamaño, sin marcador: el hash se comprueba antes del rename, y así un `adb push` también cuenta.

## Pruebas

- **Core (NUnit):** `dotnet test godot/Tests --filter ModelDownload`, con `FakeRangeSource` (`Tests/Support/`): redirección, cortes y reanudación, `.part` de una ejecución anterior, servidor que ignora Range, `.part` sobredimensionado, hash malo, servidor con otro archivo, 404 frente a 503, espera exponencial, cancelación, pantallas, formatos en español.
- **Escena** `res://Scenes/Test/ModelDownloadCheck.tscn` con un servidor local, `godot/Tools/model_download_test_server.py` (Range, `/redirect/…`, `/norange/…`, `drop=N&key=K` corta una vez, `rate=B` limita la velocidad). Recorre: confirmación con la config real (2,5 GB), la puerta, sin espacio, redirección + corte, app matada a media descarga y relanzada, pausa y relanzamiento, servidor sin Range, hash malo. Ejemplo:

  ```
  head -c 52428800 /dev/urandom > /tmp/x/model.bin
  python3 -I godot/Tools/model_download_test_server.py --file /tmp/x/model.bin --port 18765 --log /tmp/x/server.log &
  godot --headless --path godot res://Scenes/Test/ModelDownloadCheck.tscn -- --quit-when-done \
    --server=http://127.0.0.1:18765 --size=52428800 --sha=$(sha256sum /tmp/x/model.bin | cut -d' ' -f1) --log=/tmp/x/server.log
  ```

  Sale con 0 si todo pasa; `--shots-dir=/abs` guarda capturas (solo con ventana). Para el servidor por su PID al terminar. `--hf-check=/abs/out.bin` hace en cambio la única prueba contra Hugging Face: lee 3 MB desde el byte 1 000 000 por el mismo `GodotRangeHttpSource` (302 → CDN, 206, `Content-Range` con el total fijado).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Core (descarga, reglas, flujo) | ✅ | 52 tests |
| Panel y puerta del Lobby | ✅ | capturas a 1920×1080 en el PC |
| HTTPClient de Godot contra Hugging Face | ✅ | 3 MB por Range en el PC, iguales byte a byte a los de `curl` |
| En un teléfono | ⏳ | sin probar: no hay teléfono ni emulador ([[android-device-test]]) |

**Sin verificar:** todo en Android (TLS de Godot en el teléfono, la carpeta externa, el espacio libre que da `DirAccess.GetSpaceLeft`, que la descarga siga con la app en segundo plano o con la pantalla bloqueada, lo que tarde el SHA-256 de 2,5 GB en un teléfono), el toque en los botones y la ventana en vertical. La descarga completa de 2,5 GB no se hizo nunca. No hay servicio en primer plano: si Android mata la app en segundo plano, la descarga sigue en el siguiente arranque.

## Referencias

- Código: `godot/Core/ModelDownload/`, `godot/Game/ModelDownload/`; tests en `godot/Tests/ModelDownload/`
- [[inference]] · [[android-device-test]] · [[lobby]]
