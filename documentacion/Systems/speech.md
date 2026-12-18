---
type: architecture
project: G3MM4
status: maintained
summary: Lectura en voz alta del texto del mundo en inglés con las voces del sistema operativo (TTS de Godot), con un botón «Escuchar» junto a «Traducir».
---

# Speech

## Propósito

El jugador aprende inglés: oír cómo suena una línea ayuda tanto como entenderla. Este sistema lee en voz alta el texto del mundo en inglés (diálogo de los NPC, carteles, la ficha de inspección, la señal interceptada del decodificador) con las voces que ya trae el sistema operativo, sin IA, sin dependencias nuevas y sin peso en el APK. No lee nada solo: el jugador pulsa «Escuchar» y, mientras suena, el mismo botón dice «Detener».

## Contrato público

- **`SpeechService`** (`godot/Game/Speech/SpeechService.cs`) — autoload `res://Scenes/System/SpeechService.tscn`, siempre a través de `SpeechService.Resolve(this)` (como `OnDeviceModel`: no es `[GlobalClass]` porque una clase global no puede llamarse como un autoload). Una sola salida de voz para todo el juego: una línea nueva corta la anterior, en cualquier escena.
  - `IsAvailable`: hay una voz inglesa y `Enabled` está activo. Si es falso, no aparece ningún botón.
  - `Speak(text)`: lee el texto (cortando lo que sonara) y devuelve el id de la frase, 0 si no dijo nada. `CurrentUtterance` (id de lo que suena, 0 en silencio), `Stop()`, `IsSpeaking`, `SpeakingText`. El botón guarda el id que arrancó: si coincide con `CurrentUtterance`, la voz es suya y tocar la para.
  - Evento `Changed`: cambió la disponibilidad (llegó o se fue la voz, `Enabled`) o lo que suena. Los botones lo escuchan; el binder pone los que falten en su siguiente pasada.
  - `Refresh()`: vuelve a buscar la voz (tras instalar una, o tras cambiar `Enabled`).
  - Exports: `Enabled` (interruptor global; cambiarlo en marcha calla la voz y avisa con `Changed`), `Rate` = 0,9 (un poco más lento que lo normal, para quien aprende), `Volume` = 80 (0–100), `PreferredLocale` = `en-US` (o `en-GB`), `MaxCharacters` = 600, `VoiceRetrySeconds` = 1, 3, 8 (ver «Voz»). `Rate` y `Volume` cambian en marcha.
  - `UseForDiagnostics(ITextToSpeech)`: solo para `Diagnostics/`.
- **`SpeakTextButton`** (`godot/Game/Speech/UI/SpeakTextButton.cs`, escena `Scenes/UI/SpeakButton.tscn`) — el botón «Escuchar» / «Detener». `Source` (el texto; vacío = la etiqueta padre), `ShowOnHover` (como «Traducir»: aparece al pasar el puntero o tocar la línea), `Allowed` (falso lo oculta, p. ej. si el texto no es inglés), `StopIfSpeaking()`.
- **Core** (`godot/Core/Speech/`, sin Godot): `ITextToSpeech` (voces, `Speak`, `Stop`, evento `UtteranceEnded`), `SpeechController` (una frase a la vez), `EnglishVoicePicker` (elige la voz), `SpeechTextCleaner` (limpia el texto), `SpeechVoice`.

## Arquitectura interna

```
TranslatableTextBinder ──(SpeakButtonScene)──▶ SpeakTextButton ──Toggle──▶ SpeechService (autoload)
TranslationUI.tscn: SourceArea/SpeakButton ─────┘                              │
                                                                    SpeechController (Core)
                                                                               │ ITextToSpeech
                                                          DisplayServerSpeech (DisplayServer.Tts*)
```

- **Dónde aparecen los botones.** El `TranslatableTextBinder` de cada decodificador ya recorre las etiquetas en inglés para ponerles «Traducir»; ahora también les instancia `SpeakButton.tscn` (`SpeakButtonScene`) a la izquierda, con las mismas reglas: se salta el grupo `player_language`, los botones, los campos de texto y el propio decodificador. Solo lo añade si `IsAvailable`; un botón ya puesto se oculta si la voz desaparece. La señal del decodificador tiene su propio `SpeakButton` fijo en `SourceArea` (`ShowOnHover = false`), permitido solo con un puzzle EN→ES: en ES→EN la fuente es la frase en español del jugador, y una voz inglesa leyéndola enseñaría mal.
- **Voz.** `EnglishVoicePicker`: primero el locale preferido (`en_US` = `en-US`), luego el otro de los dos (`en-GB`/`en-US`), luego cualquier inglés (`en-AU`, `en`…). Dentro del mismo locale, una voz local antes que una de red (Android llama `…-network` a las que necesitan conexión), y a igualdad la de id menor, para que no dependa del orden de la lista. En Android el motor se conecta de forma asíncrona y al arrancar puede no dar voces: el servicio vuelve a preguntar a los 1, 3 y 8 s mientras no haya voz (pocas veces, porque cada consulta a un motor sin voces bloquea el hilo principal un rato) y otra vez al volver la app al primer plano. Sin voz inglesa no hay voz: el sistema queda no disponible (nunca una voz española leyendo inglés).
- **Texto.** `SpeechTextCleaner`: quita BBCode en minúsculas (`[b]`, `[color=…]`; deja `[REDACTED]`, que es texto del mundo), `*`, `_`, `~` y `` ` `` de énfasis, junta los espacios y corta a `MaxCharacters` por el final de una frase si hay una en la segunda mitad, si no por una palabra.
- **Estado.** `SpeechController` numera cada frase; el fin de una frase ya sustituida se ignora, así un «cancelada» tardío de la plataforma no apaga la nueva. Al salir del árbol un botón calla su texto, y también cuando su texto deja de verse (`VisibilityChanged`): el interrogatorio y la ficha de inspección se cierran ocultándose, no liberándose. Cerrar el decodificador calla la señal.
- **Hilos.** Las plataformas avisan del fin de una frase desde su propio hilo; Godot ya los publica diferidos, y `DisplayServerSpeech` vuelve a diferirlos (`CallDeferred`) para que lleguen siempre al hilo principal.

## Dependencias

- Hacia arriba (quién lo usa): [[translation]] (el binder y la señal del decodificador); a través del binder, [[interrogation]] (diálogo del NPC) y [[detective-inspection]] (texto inglés de la ficha).
- Hacia abajo: el `DisplayServer` de Godot (`TtsGetVoices`, `TtsSpeak`, `TtsStop`, `TtsSetUtteranceCallback`).
- Terceros: ninguno nuevo. `project.godot` necesita `audio/general/text_to_speech=true` (Godot no arranca el TTS sin él).

### Notas por plataforma

- **Android:** usa el `TextToSpeech` del sistema. Desde Android 11 una app solo ve los servicios que declara: el plugin de exportación (`addons/g3mm4_android_llm/AndroidLlmEditorPlugin.cs`, `_GetAndroidManifestElementContents`) añade al manifest `<queries>` con la acción `android.intent.action.TTS_SERVICE`; sin eso no aparece ningún motor. Comprobado con `aapt dump xmltree` en un APK de depuración (2026-12-18). Hace falta un motor TTS con voz inglesa (normalmente «Servicios de voz de Google», que viene en casi todos los teléfonos; en Ajustes → Accesibilidad → Salida de texto a voz). Sin voz inglesa, no hay botón.
- **Linux:** speech-dispatcher y una voz (p. ej. `espeak-ng`). Sin el demonio (`speech-dispatcher` en el `PATH` o su socket en `$XDG_RUNTIME_DIR/speech-dispatcher/`) el juego ni lo intenta: Godot sin él escribe `ERROR: Parameter "synth" is null` en cada llamada. Ojo: Arch instala `libspeechd` aparte del demonio, así que la librería sola no basta.
- **Windows** (SAPI) y **macOS/iOS** (AVSpeechSynthesizer): integrados en el sistema.
- **Headless:** sin TTS; el servicio queda no disponible y no escribe nada.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Core: `EnglishVoicePicker`, `SpeechTextCleaner`, `SpeechController` | ✅ | Tests en `godot/Tests/Speech/` (falso en `Tests/Support/FakeTextToSpeech.cs`). |
| `SpeechService`, `DisplayServerSpeech` | ✅ | Sin oírlo en ninguna plataforma (ver abajo). |
| `SpeakTextButton` en el binder y en la señal | ✅ | `Scenes/Test/SpeechCheck.tscn` (sin Ollama, sobre `ScriptedTextToSpeech`, mudo): botón en inglés y no en `player_language`, tocar lee el texto limpio, tocar otra vez para, otro texto lo sustituye, el fin de la frase devuelve «Escuchar», la señal sin puzzle no tiene botón, sin voz inglesa no hay botones y ocultar el panel de la línea la calla. `DecoderFromCardCheck` comprueba que una señal EN→ES lo permite. |
| Ajuste para el jugador | ⏳ | Solo el export `Enabled` del autoload. No hay opción en el menú ni se guarda nada. |

## Decisiones vivas

- **2026-12-18** — Voces del sistema (`DisplayServer.Tts*`) y no un modelo: cero peso, sin IA y sin dependencias; la calidad depende del teléfono.
- **2026-12-18** — Autoload con `Resolve(this)`: hay una sola salida de voz para todo el juego, como el modelo de `OnDeviceModel`.
- **2026-12-18** — El botón vive con «Traducir» (mismo binder, mismas reglas de idioma): todo texto que se puede traducir se puede oír, y nada en `player_language`. Nunca lee solo.
- **2026-12-18** — Velocidad 0,9 por defecto: un poco más lenta para quien aprende.

## Post-mortems

> [!bug] `Parameter "synth" is null` en cada arranque con ventana en Linux (2026-12-18)
> **Causa:** con `text_to_speech` activo, Godot en Linux anuncia la función TTS aunque no haya demonio de speech-dispatcher; entonces no tiene sintetizador y `TtsGetVoices` escribe ese `ERROR`. En el PC de Angi está `libspeechd` (la librería) pero no el demonio.
> **Arreglo:** `DisplayServerSpeech.IsSupported` en Linux exige además el programa `speech-dispatcher` o su socket.
> **Verificado:** `SpeechCheck` con ventana (`godot-pruebas`) sale sin ese `ERROR`. **Sin verificar:** un Linux con speech-dispatcher instalado.

## Sin verificar

- **No se ha oído ninguna voz real.** El PC de desarrollo no tiene speech-dispatcher y no se instalaron paquetes; todo lo comprobado pasa por el altavoz falso. Falta probar en Android (motor de Google con voz inglesa), en Windows y en un Linux con `espeak-ng`.
- Que el aviso de fin de frase llegue en cada plataforma (si una no lo manda, el botón se queda en «Detener» hasta que se toque).
- El toque real en el teléfono (el botón aparece con el «hover» que Godot emula al tocar, como «Traducir»).

## Referencias

- Código: `godot/Core/Speech/`, `godot/Game/Speech/`; tests en `godot/Tests/Speech/`; comprobación `godot/Scenes/Test/SpeechCheck.tscn`.
- [[translation]] · [[android-device-test]] · [[eventos]]
