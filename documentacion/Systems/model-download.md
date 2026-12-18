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

Una ventana sobre el Lobby (`Scenes/UI/Lobby/ModelDownloadPanel.tscn`, instancia `ModelDownloadPanel` en `LobbyCanvas`), con el marco de la ventana de módulos, botones de `Botones.png`, título en Cinzel y texto en Rajdhani. Es UI de G3MM4, en español (grupo `player_language`). En el mundo, el modelo es **el enlace de Marius**: Marius habla por el enlace de su cuervo-dron, y es el cuervo quien lleva y traduce la Lengua Ancestral (el cristal de G3MM4 está dañado y no la procesa). Los textos dicen «el cuervo», sin nombre, como los de [[thinking-indicator]]: el juego todavía no lo nombra (en la novela es Hollín).

| Pantalla | Qué dice | Botones |
|---|---|---|
| Confirmar | que hay que descargar el enlace una vez, tamaño (del recurso), espacio libre, que conviene Wi-Fi | MÁS TARDE · DESCARGAR |
| Sin espacio | cuánto hace falta y cuánto queda (se revisa antes de cada inicio; si Godot no sabe el espacio libre, devuelve 0, y eso cuenta como «no se sabe» y deja empezar) | MÁS TARDE · REVISAR |
| Descargando | barra, `812 / 2.482 MB`, velocidad, tiempo restante; «Buscando la señal del cuervo…» al conectar y «Reintento N en S s…» (cuenta atrás) tras un corte; pide dejar el juego abierto | CANCELAR · PAUSAR |
| En pausa | lo descargado se guarda | MÁS TARDE · REANUDAR |
| Verificando | barra del hash | — |
| Error | hash malo, sin red, servidor raro, disco, o cualquier otra excepción (con su tipo y mensaje en pantalla) | MÁS TARDE · REINTENTAR |
| Listo | «Marius ya puede hablarte» | CONTINUAR |

Todos los textos que ve el jugador, también las palabras del tiempo restante («quedan {TIME}», «calculando…», «{M} min»…), están en `godot/Data/ModelDownload/ModelDownloadTexts.tres` (con `{SIZE}`, `{FREE}`, `{NEED}`, `{ATTEMPT}`, `{SECONDS}`, `{ERROR}`), editables sin tocar código. En código solo quedan las unidades (MB, GB, MB/s).

**Dónde vive el flujo y por qué.** En el Lobby, no en una escena previa: en el primer arranque la ventana sale sola, pero el jugador puede decir «más tarde» y mirar el Lobby. Si intenta entrar a un caso sin modelo, `LobbyUI` pregunta a `ModelGate` (`AllowsEnteringCase`), que reabre la ventana con «Sin el enlace no puedes entrar en un caso: nadie te contestaría.» delante. Al terminar la descarga, el panel le pide al autoload `OnDeviceModel` que empiece a cargar el modelo en ese momento (`Preload()`), sin reiniciar la app y sin esperar a que el jugador entre a un caso; la tarjeta «ENLACE DE MARIUS» del Lobby enseña esa carga ([[inference]], «Modelo compartido en el teléfono»).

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
| 200 a una petición con Range (el servidor lo ignora) y `Content-Length` igual al tamaño fijado | truncar y escribir desde 0 |
| 200 a una petición con Range sin `Content-Length` | reintentar sin tocar el `.part` |
| 416 antes del final | reintentar sin tocar el `.part` |
| 206 desde otro byte | borrar el `.part` y reintentar |
| 416 con el `.part` completo | pasar a verificar |
| otro tamaño total en `Content-Range`/`Content-Length`, o más bytes de la cuenta | fallo «servidor cambió», sin reintento |
| 408, 429, 5xx, cortes, DNS, TLS, 30 s sin datos | reintentar con espera 1, 2, 4, 8, 16, 30 s |
| otro 4xx | fallo sin reintento |

Un corte después de recibir datos reinicia la cuenta de fallos; tras 8 reintentos sin un byte, el noveno fallo termina en «sin red». La espera se publica segundo a segundo, así que la pantalla cuenta hacia atrás. Un `.part` más grande que el archivo se borra antes de empezar. Si la app se cierra o Android la mata, el `.part` (vaciado a disco cada 64 MB y en cada cierre de conexión, así el último vaciado al pausar o cancelar es corto) queda, y el siguiente arranque reanuda solo. Si el jugador pulsó PAUSAR, se deja `<final>.paused` y el arranque pregunta antes (REANUDAR), para no gastar datos móviles por su cuenta.

**Verificar y colocar.** Antes de conectar se calcula el SHA-256 de un búfer vacío: si el teléfono no sabe hacer SHA-256, falla en el minuto 0 y no tras 2,5 GB. Con todos los bytes, SHA-256 del `.part`; si coincide, `File.Move` dentro de la misma carpeta (atómico) al nombre final. Si no coincide, o si el hash lanza una excepción, el `.part` se borra (si no, REINTENTAR volvería a hashear el mismo archivo y a fallar igual) y se ofrece REINTENTAR. Cualquier excepción inesperada termina en la pantalla de error con su tipo y mensaje. El nombre final nunca tiene un archivo a medias ni sin comprobar. Si PAUSAR o CANCELAR llegan justo después del último byte, el panel mira el disco y muestra «Listo».

**No repetir.** Instalado = el archivo final existe con el tamaño fijado. El hash se hizo una vez antes del rename, así que no se rehace en cada arranque; un modelo pasado con `adb push` con el tamaño correcto también vale.

**Pantalla encendida.** Godot ya la mantiene encendida por defecto (`display/window/energy_saving/keep_screen_on`); el panel lo fuerza igual mientras descarga y lo deja como estaba al terminar.

## Dependencias

- Hacia arriba: [[lobby]] (`LobbyUI.ModelGate`).
- Hacia abajo: [[inference]] (`ModelPathResolver.AndroidFilesDir`, `GemmaEngine.AndroidModelFileName`), [[prompts]] (`PromptTemplateRenderer` para los textos).
- Terceros: Hugging Face (público, Apache-2.0, sin token). Android: el permiso `INTERNET`, que el preset ya tenía; no hace falta ningún otro.

## Decisiones vivas

- **2026-12-17** — La app descarga el modelo al primer arranque. `adb push` queda como atajo para desarrollo ([[android-device-test]]).
- **2026-12-17** — HTTPClient de Godot y no `System.Net.Http.HttpClient`. El de Godot trae su TLS (mbedTLS) y sus certificados, el mismo código en el editor y en el APK, y se probó contra Hugging Face desde Godot. El TLS de .NET en Android usa otra pila (la nativa de .NET sobre los proveedores de Android), que la plantilla Gradle sí carga pero que nadie ha probado aquí; con el de Godot, lo probado en el PC es lo mismo que corre en el teléfono. El cuerpo llega en trozos de 256 KB que se escriben directo a disco.
- **2026-12-17** — **Abierto:** un `.part` sin marca de pausa reanuda solo al abrir el juego, también con datos móviles (por ejemplo si Android mató la app en segundo plano). La alternativa es mostrar siempre «En pausa» con REANUDAR tras un cierre. Hoy reanuda solo.
- **2026-12-17** — Textos: «el cuervo», sin nombre, y el cuervo lleva la lengua (no el cristal), como decidió [[thinking-indicator]]. Propuesta; se cambian en el `.tres`.
- **2026-12-17** — Instalado se decide por tamaño, sin marcador: el hash se comprueba antes del rename, y así un `adb push` también cuenta.

## Pruebas

- **Core (NUnit):** `dotnet test godot/Tests --filter ModelDownload`, con `FakeRangeSource` (`Tests/Support/`): redirección, cortes y reanudación, `.part` de una ejecución anterior, servidor que ignora Range, `.part` sobredimensionado, hash malo, hash que lanza (borra el `.part` y el reintento empieza de cero), excepción inesperada con su tipo, servidor con otro archivo, 404 frente a 503, espera exponencial con cuenta atrás, cancelación, pantallas, formatos.
- **Escena** `res://Scenes/Test/ModelDownloadCheck.tscn` con un servidor local, `godot/Tools/model_download_test_server.py` (Range, `/redirect/…`, `/norange/…`, `drop=N&key=K` corta una vez, `rate=B` limita la velocidad). Recorre: confirmación con la config real (2,5 GB), la puerta, sin espacio, redirección + corte, app matada a media descarga y relanzada, pausa y relanzamiento, servidor sin Range, hash malo. Ejemplo:

  ```
  head -c 52428800 /dev/urandom > /tmp/x/model.bin
  python3 -I godot/Tools/model_download_test_server.py --file /tmp/x/model.bin --port 18765 --log /tmp/x/server.log &
  SERVER=$!
  godot --headless --path godot res://Scenes/Test/ModelDownloadCheck.tscn -- --quit-when-done \
    --server=http://127.0.0.1:18765 --size=52428800 --sha=$(sha256sum /tmp/x/model.bin | cut -d' ' -f1) --log=/tmp/x/server.log
  kill $SERVER
  ```

  Sale con 0 si todo pasa; `--shots-dir=/abs` guarda capturas (solo con ventana). Las claves `key=` llevan un sufijo por ejecución, así que el mismo servidor sirve para varias. `--hf-check=/abs/out.bin` hace en cambio la única prueba contra Hugging Face: lee 3 MB desde el byte 1 000 000 por el mismo `GodotRangeHttpSource` (302 → CDN, 206, `Content-Range` con el total fijado).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Core (descarga, reglas, flujo) | ✅ | 55 tests |
| Panel y puerta del Lobby | ✅ | capturas a 1920×1080 en el PC |
| HTTPClient de Godot contra Hugging Face | ✅ | 3 MB por Range en el PC, iguales byte a byte a los de `curl` |
| En un teléfono | 🟡 | en un Samsung S24 Ultra (17-dic-2026) el juego descargó el modelo entero; el resto de casos de Android, sin probar ([[android-device-test]]) |

**Sin verificar** en Android, aparte de esa descarga en el S24 Ultra: el espacio libre que da `DirAccess.GetSpaceLeft`, que la descarga siga con la app en segundo plano o con la pantalla bloqueada, que el SHA-256 de .NET funcione en el teléfono —si no, la autoprueba lo dice en pantalla antes de descargar—, lo que tarde con 2,5 GB en otras redes, otros teléfonos, el toque en los botones y la ventana en vertical. No hay servicio en primer plano: si Android mata la app en segundo plano, la descarga sigue en el siguiente arranque.

## Referencias

- Código: `godot/Core/ModelDownload/`, `godot/Game/ModelDownload/`; tests en `godot/Tests/ModelDownload/`
- [[inference]] · [[android-device-test]] · [[lobby]]
