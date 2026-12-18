---
type: architecture
project: G3MM4
status: maintained
summary: Lectura en voz alta del texto del mundo en inglés con Flite (sintetizado dentro del juego, con efectos de audio por personaje) y las voces del sistema operativo como respaldo, con un botón «Escuchar» junto a «Traducir» y una voz propia para cada personaje (G3MM4, cada NPC).
---

# Speech

## Propósito

El jugador aprende inglés: oír cómo suena una línea ayuda tanto como entenderla. Este sistema lee en voz alta el texto del mundo en inglés (diálogo de los NPC, carteles, la ficha de inspección, la señal interceptada del decodificador). La voz la hace el propio juego con **Flite** (síntesis clásica, sin IA, sin red), y como el audio pasa por el `AudioServer` de Godot cada personaje tiene su bus con sus efectos: G3MM4 con un coro suave, Aegis-7 con el eco de una sala grande. Donde no hay librería de Flite (Windows, macOS, un clon que no la compiló) hablan las voces del sistema operativo, como antes. No lee nada solo: el jugador pulsa «Escuchar» y, mientras suena, el mismo botón dice «Detener».

## Contrato público

- **`SpeechService`** (`godot/Game/Speech/SpeechService.cs`) — autoload `res://Scenes/System/SpeechService.tscn`, siempre a través de `SpeechService.Resolve(this)` (como `OnDeviceModel`: no es `[GlobalClass]` porque una clase global no puede llamarse como un autoload). Una sola salida de voz para todo el juego: una línea nueva corta la anterior, en cualquier escena.
  - `IsAvailable`: hay una voz inglesa y `Enabled` está activo. Si es falso, no aparece ningún botón.
  - `Speak(text, voice = null)`: lee el texto con la voz de ese personaje (`VoiceProfile`; `null` = la voz por defecto), cortando lo que sonara, y devuelve el id de la frase, 0 si no dijo nada. `CurrentUtterance` (id de lo que suena, 0 en silencio), `Stop()`, `IsSpeaking`, `SpeakingText`. El botón guarda el id que arrancó: si coincide con `CurrentUtterance`, la voz es suya y tocar la para.
  - Evento `Changed`: cambió la disponibilidad (llegó o se fue la voz, `Enabled`) o lo que suena. Los botones lo escuchan; el binder pone los que falten en su siguiente pasada.
  - `Refresh()`: vuelve a buscar la voz (tras instalar una, o tras cambiar `Enabled`).
  - Exports: `Enabled` (interruptor global; cambiarlo en marcha calla la voz y avisa con `Changed`), `Rate` = 0,9 (un poco más lento que lo normal, para quien aprende), `Volume` = 80 (0–100), `PreferredLocale` = `en-US` (o `en-GB`), `MaxCharacters` = 600, `VoiceRetrySeconds` = 1, 3, 8 (ver «Voz»). `Rate` y `Volume` cambian en marcha.
  - Exports del motor (`SpeechService.Engine.cs`): `UseFlite` (apagado = voces del sistema aunque haya Flite), `VoicePlayer` (el `AudioStreamPlayer` hijo que reproduce las líneas de Flite; obligatorio), `DefaultVoice` (`Data/Speech/DefaultVoice.tres`: la voz de una línea sin personaje) y `DefaultBus` = `Voice`. `Engine` dice qué motor habla (`SpeechEngineKind.Synthesizer` u `OsVoices`).
  - `UseForDiagnostics(ITextToSpeech)` y `UseSynthesizerForDiagnostics(ISpeechSynthesizer)` (elige el motor como al arrancar, con ese Flite o ninguno), `Synthesis` y `LastBus`: solo para `Diagnostics/`.
- **`VoiceProfile`** (`godot/Game/Speech/Data/VoiceProfile.cs`, `[GlobalClass]` Resource; los `.tres` en `godot/Data/Speech/`) — cómo suena un personaje. Se edita en el inspector, en dos grupos:
  - **Flite** (el motor principal): `FliteVoice` (`slt`, `rms`, `awb` o `kal16`, las voces compiladas en la librería), `FlitePitchHz` (tono medio en Hz, el `int_f0_target_mean` de Flite; 0 = el de la voz), `FliteDurationStretch` (más de 1 = más lento, el `duration_stretch` de Flite, tal cual al `Rate` por defecto 0,9; otro `Rate` lo escala igual para todos) y `Bus` (el bus de `default_bus_layout.tres` con los efectos del personaje; vacío = `DefaultBus`). `ValidateData` falla si el bus no existe o la voz no está compilada.
  - **OS voice (fallback)**: `PreferredVoiceIds` (ids de voz del sistema, el mejor primero; los que el teléfono no tenga se saltan), `Pitch` (0,5–2, 1 = el tono de la voz; el suelo es 0,5 porque Android rechaza un tono de 0 o menos) y `RateScale` (multiplica el `Rate` del servicio).
  - `NPCProfile.Voice` (grupo *Identity*): la voz del NPC; vacío = la voz por defecto. `ValidateData` lo acepta vacío.
  - `G3MM4Voice.tres`: la de G3MM4, cableada en `InterrogationGameUI.PlayerVoice` (las dos `InterrogationUI.tscn`) y `CaseInterestInspectionUI.ScanVoice`. `MariusVoice.tres`: solo `CaseInterestInspectionUI.DetectiveVoice`, que es la voz de Marius (el comentario de la ficha es lo único suyo en inglés que se oye; `Marius.tres` no lleva `Voice` para que no haya dos fuentes). `Aegis7Voice.tres`: `Aegis-7.tres`. `Eidolon404Voice.tres` (sin ids, tono 1,05, velocidad ×0,9): `Eidolon-404.tres`. Las tres exportaciones de las escenas son obligatorias (`RequiredWire`).
- **`SpeakerVoice`** (`godot/Game/Speech/SpeakerVoice.cs`) — `Set(label, voice)` / `Of(label)`: marca quién dice el texto de una etiqueta (metadato `speaker_voice`). Lo pone quien rellena la etiqueta (la burbuja del chat, la ficha) y lo lee el botón al pulsarlo.
- **`SpeakTextButton`** (`godot/Game/Speech/UI/SpeakTextButton.cs`, escena `Scenes/UI/SpeakButton.tscn`) — el botón «Escuchar» / «Detener». `Source` (el texto; vacío = la etiqueta padre), `Voice` (vacío = la voz marcada en la etiqueta con `SpeakerVoice`, si no la de por defecto), `ShowOnHover` (como «Traducir»: aparece al pasar el puntero o tocar la línea), `Allowed` (falso lo oculta, p. ej. si el texto no es inglés), `StopIfSpeaking()`.
- **Core** (`godot/Core/Speech/`, sin Godot): `ITextToSpeech` (`Kind`, voces, `Speak(SpeechRequest)`, `Stop`, evento `UtteranceEnded`), `SpeechController` (una frase a la vez; `Speak(text, style)`), `EnglishVoicePicker` (la voz por defecto), `SpeechVoiceStyle` (ids preferidos, tono, multiplicador de velocidad y `Synth`: `SynthVoiceSettings` con voz, Hz, estiramiento y bus) y `VoiceStylePicker` (la voz de un personaje), `SpeechTextCleaner` (limpia el texto), `SpeechVoice`. El motor sintetizado: `SynthesizedSpeech` (un `ITextToSpeech` sobre un `ISpeechSynthesizer` y un `IPcmOutput`), `PcmClip` (muestras de 16 bits), `SpeechEngineChoice` (qué motor habla).
- **Game**: `FliteSynthesizer` (carga `libg3mm4_flite` con `NativeLibrary`, `Shared` es null si no está), `AudioPlayerOutput` (reproduce un `PcmClip` como `AudioStreamWav` en el bus del personaje), `DisplayServerSpeech` (las voces del sistema).

## Arquitectura interna

```
ChatBubble / CaseInterestInspectionUI ──SpeakerVoice.Set(label, VoiceProfile)──┐ (metadato en la etiqueta)
TranslatableTextBinder ──(SpeakButtonScene)──▶ SpeakTextButton ──Speak(text, voice)──▶ SpeechService (autoload)
TranslationUI.tscn: SourceArea/SpeakButton ─────┘                              │
                                                                    SpeechController (Core)
                                                                               │ ITextToSpeech (SpeechEngineChoice)
                                  ┌────────────────────────────────────────────┴───────────────────┐
              SynthesizedSpeech (Core) ── Task ──▶ FliteSynthesizer ─▶ libg3mm4_flite      DisplayServerSpeech
                      │ (hilo principal)                                                    (DisplayServer.Tts*)
              AudioPlayerOutput ─▶ VoicePlayer (AudioStreamPlayer) ─▶ bus del personaje ─▶ Voice ─▶ Master
```

- **Motor.** Al arrancar, `SpeechEngineChoice` elige Flite si `UseFlite` está activo y la librería cargó con al menos una voz inglesa; si no, las voces del sistema. La decisión es una vez por arranque (y en `UseSynthesizerForDiagnostics`). `FliteSynthesizer.Candidates()` busca la librería en: Android arm64, `libg3mm4_flite.so` a secas (el cargador mira en `lib/arm64-v8a` del APK); Linux x86_64, `res://Tools/Flite/bin/linux-x86_64/` (el proyecto, en el editor o desde la terminal) y al lado del ejecutable exportado. Ninguna otra plataforma la busca. Un archivo que existe pero no carga o no registra voces deja un `WARNING` con el motivo; que no exista no deja nada, porque es el caso normal fuera de Linux y Android.
- **Flite, paso a paso.** `SpeechController` resuelve la línea para el motor que habla: con Flite, la voz es `FliteVoice` (si no está compilada, la que elija `EnglishVoicePicker` entre las de Flite), el tono `FlitePitchHz` y el estiramiento `FliteDurationStretch × 0,9 / Rate` (`SpeechController.ReferenceRate`), acotado a 0,25–4. `SynthesizedSpeech` sintetiza en un `Task` (Flite no es seguro entre hilos y sus ajustes viven en la voz compartida, así que `FliteSynthesizer` hace todas las llamadas bajo un mismo candado), y publica el resultado en el hilo principal con `CallDeferred`. Si mientras tanto llegó otra línea o se pulsó «Detener», la frase ya terminó (`UtteranceEnded` al momento) y el audio se tira al llegar: solo se oye la última; y si aún no le había tocado el turno en el hilo, ni se sintetiza (varios toques seguidos no hacen cola tras el candado). Si la síntesis lanza una excepción, la frase termina y la primera deja un `WARNING`. Tras liberar el servicio (al salir del juego) no se publica nada en el motor. `AudioPlayerOutput` arma un `AudioStreamWav` de 16 bits mono a la frecuencia de Flite (16 kHz), pone el bus del personaje en `VoicePlayer` y lo reproduce; su señal `finished` cierra la frase. Volumen: `Volume`/100 en dB sobre el reproductor.
- **Buses** (`godot/default_bus_layout.tres`, el de Godot por defecto: se edita en el panel Audio del editor). Todos mandan a `Voice`, que manda a `Master`, para poder bajar la voz entera sin tocar a nadie. `Voice` lleva un HardLimiter a −0,3 dB: los +2,28 dB de G3MM4 y Aegis-7 dejan, según una simulación sin la modulación del coro sobre las dos frases de `SpeechCheck`, picos de 0,68 y 0,42 a `Volume` 80, pero el coro y una frase más fuerte podrían pasar de 1. Los efectos copian los filtros de ffmpeg con que se hicieron las demos que eligió Angi (2026-12-18):

  | Bus | Efectos | Equivale a (ffmpeg) |
  |---|---|---|
  | `Voice` | ninguno (la voz por defecto) | — |
  | `VoiceG3MM4` | Chorus de 2 voces (retardos 25/40 ms, 0,25/0,4 Hz, profundidad 2/1,3 ms, niveles −8,9/−10,8 dB, seco 0,54, húmedo 1) + Amplify +2,28 dB | `chorus=0.6:0.9:25\|40:0.4\|0.32:0.25\|0.4:2\|1.3,volume=1.3` (seco = 0,6·0,9; cada voz = su caída·0,9) |
  | `VoiceAegis7` | Delay (seco 0,68; ecos a 40 ms −9,4 dB y 90 ms −11,9 dB; realimentación a 160 ms −15,4 dB) + LowPassFilter 5 kHz (12 dB/oct) + Amplify +2,28 dB | `aecho=0.8:0.85:40\|90\|160:0.4\|0.3\|0.2,lowpass=f=5000,volume=1.3`. El Delay de Godot tiene dos ecos y una realimentación: el tercer eco de ffmpeg es la realimentación, que además repite cada 160 ms muy por debajo (−30 dB la segunda vez): una cola de sala |
  | `VoiceEidolon404` | HighPass 200 Hz + LowPass 5,5 kHz (12 dB/oct) + Phaser suave (300–1600 Hz, 0,3 Hz, realimentación 0,2, profundidad 0,5) | elección propia sin demo: «una canción grabada demasiadas veces» (su ficha del lore) |
  | `VoiceMarius` | HighPass 300 Hz + LowPass 3,4 kHz (12 dB/oct) | elección propia sin demo: la banda de un comunicador, porque Marius siempre habla por él |

- **Voces de Flite por personaje** (valores de partida, para afinar en el inspector):

  | Personaje | `.tres` | Voz | Tono | Estiramiento | Bus |
  |---|---|---|---|---|---|
  | G3MM4 | `G3MM4Voice` | `slt` (mujer, EE. UU.) | 200 Hz | 0,95 | `VoiceG3MM4` |
  | Aegis-7 | `Aegis7Voice` | `rms` (hombre, EE. UU.) | 85 Hz | 1,2 | `VoiceAegis7` |
  | Eidolon-404 | `Eidolon404Voice` | `kal16` (difonos, algo mecánica: una IA de compañía remendada) | 110 Hz | 1,15 | `VoiceEidolon404` |
  | Marius | `MariusVoice` | `awb` (hombre, acento escocés: humano y mayor) | la suya | 1,0 | `VoiceMarius` |
  | Sin personaje (carteles, señal) | `DefaultVoice` | `slt` | la suya (más grave que G3MM4) | 1,0 | `Voice` (sin efectos) |

  Los de G3MM4 y Aegis-7 son los de las demos 4 y 3 que eligió Angi (`flite -voice … --setf int_f0_target_mean=… --setf duration_stretch=…`); la librería da exactamente esas muestras (comparado byte a byte con el `flite` de la línea de órdenes, en un proceso nuevo: las voces `cg` usan `rand()` para el ruido, así que la misma frase dos veces seguidas en el mismo proceso no da los mismos bytes, aunque suena igual).

- **Dónde aparecen los botones.** El `TranslatableTextBinder` de cada decodificador ya recorre las etiquetas en inglés para ponerles «Traducir»; ahora también les instancia `SpeakButton.tscn` (`SpeakButtonScene`) a la izquierda, con las mismas reglas: se salta el grupo `player_language`, los botones, los campos de texto y el propio decodificador. Solo lo añade si `IsAvailable`; un botón ya puesto se oculta si la voz desaparece. La señal del decodificador tiene su propio `SpeakButton` fijo en `SourceArea` (`ShowOnHover = false`), permitido solo con un puzzle EN→ES: en ES→EN la fuente es la frase en español del jugador, y una voz inglesa leyéndola enseñaría mal.
- **Voz.** `EnglishVoicePicker`: primero el locale preferido (`en_US` = `en-US`), luego el otro de los dos (`en-GB`/`en-US`), luego cualquier inglés (`en-AU`, `en`…). Dentro del mismo locale, una voz local antes que una de red (Android llama `…-network` a las que necesitan conexión), y a igualdad la de id menor, para que no dependa del orden de la lista. En Android el motor se conecta de forma asíncrona y al arrancar puede no dar voces: el servicio vuelve a preguntar a los 1, 3 y 8 s mientras no haya voz (pocas veces, porque cada consulta a un motor sin voces bloquea el hilo principal un rato) y otra vez al volver la app al primer plano. Sin voz inglesa no hay voz: el sistema queda no disponible (nunca una voz española leyendo inglés).
- **Quién habla.** El binder pone botones en etiquetas que encuentra por todo el árbol, así que no sabe quién dice cada una: lo sabe el código que la rellena, que la marca con `SpeakerVoice` (por eso el binder no cambió). El botón lee la marca al pulsar, así que una burbuja reutilizada o una ficha que cambia de texto siempre usan la voz actual. Qué se oye con qué voz:

  | Texto | Quién | Voz |
  |---|---|---|
  | Burbuja `// YOU` del interrogatorio (lo que escribe el jugador) | G3MM4 | `PlayerVoice` = `G3MM4Voice` |
  | Burbujas `// GRAMMAR` en inglés (correcciones y avisos del módulo de lenguaje: «Response interrupted.», «-- COOPERATION MAXED --»…) | módulo de G3MM4 | `PlayerVoice` = `G3MM4Voice` |
  | Burbujas `// GRAMMAR` en español («-- MÓDULOS ACTIVOS --», «-- MÓDULO USADO --», el aviso de espera del modelo en el teléfono) | sistema interno de G3MM4 | ninguna: van en `player_language` (`InterrogationChatView.Add(…, playerLanguage: true)`), sin «Traducir» ni «Escuchar» |
  | Burbuja `// NPC` | el NPC | `NpcProfile.Voice` (Aegis-7: `Aegis7Voice`; Eidolon-404: `Eidolon404Voice`; los de los casos 2 y 3, por defecto hasta que tengan una) |
  | Ficha de inspección: título, insignia (`RELEVANT`…), información y estado (también el mensaje de `CaseRelevantObjectGate`) | el escáner de G3MM4 | `ScanVoice` = `G3MM4Voice` |
  | Ficha de inspección: comentario | Marius | `DetectiveVoice` = `MariusVoice` |
  | Señal del decodificador (EN→ES), carteles y cualquier etiqueta sin marca | desconocido | por defecto |

  El comunicador de Marius está en `player_language` (responde en español), así que no tiene botones.
- **Voz de un personaje.** `VoiceStylePicker`: el primero de sus `PreferredVoiceIds` que el teléfono tenga como voz inglesa (se compara sin mayúsculas; un id de voz no inglesa se salta), y si no hay ninguno, la misma que elige `EnglishVoicePicker` (local antes que de red). Así cualquier personaje tiene voz si existe alguna inglesa, y en un teléfono con una sola voz el tono y la velocidad siguen distinguiéndolos. Velocidad final = `Rate` del servicio × `RateScale` (acotada a 0,1–10); tono = `Pitch` (0,5–2) directo a `DisplayServer.TtsSpeak`.
  - Valores de partida (para afinar en el inspector): G3MM4 tono 1,2, velocidad ×1; Aegis-7 tono 0,75, velocidad ×0,85; Marius tono 0,9, velocidad ×0,95. Los ids son de las voces de Google en Android: G3MM4 `en-us-x-tpf-local`, `en-us-x-sfg-local`, `en-gb-x-gba-local`; Aegis-7 `en-us-x-tpd-local`, `en-us-x-iom-local`, `en-gb-x-rjs-local`; Marius `en-gb-x-rjs-local`, `en-us-x-iol-local`. Cada teléfono trae otras (y Windows, macOS y Linux usan otro formato de id): los ids salen de `DisplayServer.TtsGetVoices()` (campo `id`).
- **Texto.** `SpeechTextCleaner`: quita BBCode en minúsculas (`[b]`, `[color=…]`; deja `[REDACTED]`, que es texto del mundo), `*`, `_`, `~` y `` ` `` de énfasis, junta los espacios y corta a `MaxCharacters` por el final de una frase si hay una en la segunda mitad, si no por una palabra.
- **Estado.** `SpeechController` numera cada frase; el fin de una frase ya sustituida se ignora, así un «cancelada» tardío de la plataforma no apaga la nueva. Al salir del árbol un botón calla su texto, y también cuando su texto deja de verse (`VisibilityChanged`): el interrogatorio y la ficha de inspección se cierran ocultándose, no liberándose. Cerrar el decodificador calla la señal.
- **Hilos.** Las plataformas avisan del fin de una frase desde su propio hilo; Godot ya los publica diferidos, y `DisplayServerSpeech` vuelve a diferirlos (`CallDeferred`) para que lleguen siempre al hilo principal.

## Dependencias

- Hacia arriba (quién lo usa): [[translation]] (el binder y la señal del decodificador); a través del binder, [[interrogation]] (diálogo del NPC) y [[detective-inspection]] (texto inglés de la ficha). Referencian `Game.Speech` para las voces: `NPCProfile.Voice`, `ChatBubble`/`InterrogationChatView`/`InterrogationGameUI.PlayerVoice` ([[interrogation]]) y `CaseInterestInspectionUI` ([[detective-inspection]]); `Tools/ValidateData` acepta `Voice` vacío.
- Hacia abajo: `libg3mm4_flite` (por `NativeLibrary`), el `AudioServer` (buses de `default_bus_layout.tres`), y como respaldo el `DisplayServer` de Godot (`TtsGetVoices`, `TtsSpeak`, `TtsStop`, `TtsSetUtteranceCallback`).
- Terceros: **Flite** (festvox/flite, CMU; licencia tipo BSD, en `godot/Tools/Flite/COPYING-flite.txt`) con sus voces `cmu_us_slt`, `cmu_us_rms`, `cmu_us_awb` y `cmu_us_kal16`, compilados dentro de la librería. `project.godot` necesita `audio/general/text_to_speech=true` (Godot no arranca el TTS sin él).

### Librería nativa (`godot/Tools/Flite/`)

- `g3mm4_flite.c`: el puente en C. Exporta solo `g3mm4_flite_abi` (versión de esta lista de llamadas, hoy **1**; `FliteSynthesizer.Abi` tiene que coincidir o el juego avisa y usa las voces del sistema: **súbela en los dos sitios** al cambiar una llamada), `g3mm4_flite_init` (registra las voces; devuelve cuántas), `g3mm4_flite_voice_count`/`_voice_name`, `g3mm4_flite_synth(texto, voz, f0, estiramiento, &muestras, &frecuencia)` (devuelve el número de muestras de 16 bits mono) y `g3mm4_flite_free`. Todo lo demás de Flite queda oculto (`--exclude-libs`). Un error interno de Flite llama a `exit()` salvo que haya `cst_errjmp`: el puente lo pone con `setjmp` alrededor de la síntesis, así que un error devuelve −2 (y pierde la memoria de esa frase) en vez de cerrar el juego.
- `build_flite.sh [linux-x86_64] [android-arm64]`: clona festvox/flite en el commit fijado (`FLITE_COMMIT`, el mismo con que se hicieron las demos) en `~/.cache/g3mm4/flite-build` (`G3MM4_FLITE_WORK`), lo configura sin audio, compila **en serie** (los makefiles de Flite se rompen con `-j`) solo las librerías que se enlazan y deja `bin/<plataforma>/libg3mm4_flite.so`. Android usa el NDK más nuevo de `~/Android/Sdk/ndk` (o `ANDROID_NDK_HOME`), API 24, alineado a 16 KB. Unos 25 s por plataforma.
- `bin/` no se versiona (como los AAR). El export plugin (`addons/g3mm4_android_llm/FliteExportPlugin.cs`) mete la de arm64 en el APK (`lib/arm64-v8a/`, comprobado con `unzip -l`) y la de Linux al lado del ejecutable; si la de Android falta o es más vieja que `g3mm4_flite.c`/`build_flite.sh`, la exportación falla con el arreglo en el nombre, como un AAR viejo. «Check Android Setup» la revisa.
- Para añadir una voz: añadirla a `voices[]` en `g3mm4_flite.c`, a `VOICES` en el script, a `FliteSynthesizer.BuiltInVoices` y al `PropertyHint.Enum` de `VoiceProfile.FliteVoice`. Cada voz pesa 4–8 MB.
- Pesa 17 MB (arm64) / 18 MB (x86_64) sin comprimir; el APK va sin comprimir las librerías (`compress_native_libraries=false`), así que crece 17 MB (10 MB comprimida en una descarga).

### Notas por plataforma

- **Flite:** Linux x86_64 (proyecto y exportación) y Android arm64. Windows, macOS, iOS y Linux arm hablan con las voces del sistema (lo de abajo). Headless también habla con Flite: el `AudioServer` usa el driver mudo y la señal `finished` llega igual.
- **Android (respaldo):** usa el `TextToSpeech` del sistema. Desde Android 11 una app solo ve los servicios que declara: el plugin de exportación (`addons/g3mm4_android_llm/AndroidLlmEditorPlugin.cs`, `_GetAndroidManifestElementContents`) añade al manifest `<queries>` con la acción `android.intent.action.TTS_SERVICE`; sin eso no aparece ningún motor. Comprobado con `aapt dump xmltree` en un APK de depuración (2026-12-18). Hace falta un motor TTS con voz inglesa (normalmente «Servicios de voz de Google», que viene en casi todos los teléfonos; en Ajustes → Accesibilidad → Salida de texto a voz). Sin voz inglesa, no hay botón.
- **Linux:** speech-dispatcher y una voz (p. ej. `espeak-ng`). Sin el demonio (`speech-dispatcher` en el `PATH` o su socket en `$XDG_RUNTIME_DIR/speech-dispatcher/`) el juego ni lo intenta: Godot sin él escribe `ERROR: Parameter "synth" is null` en cada llamada. Ojo: Arch instala `libspeechd` aparte del demonio, así que la librería sola no basta.
- **Windows** (SAPI) y **macOS/iOS** (AVSpeechSynthesizer): integrados en el sistema.
- **Headless:** sin TTS del sistema; con la librería de Flite el servicio está disponible (y los «Escuchar» aparecen en las pruebas headless).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Core: `EnglishVoicePicker`, `SpeechTextCleaner`, `SpeechController` | ✅ | Tests en `godot/Tests/Speech/` (falso en `Tests/Support/FakeTextToSpeech.cs`). |
| `SpeechService`, `DisplayServerSpeech` | ✅ | Sin oírlo en ninguna plataforma (ver abajo). |
| `SpeakTextButton` en el binder y en la señal | ✅ | `Scenes/Test/SpeechCheck.tscn` (sin Ollama, sobre `ScriptedTextToSpeech`, mudo): botón en inglés y no en `player_language`, tocar lee el texto limpio, tocar otra vez para, otro texto lo sustituye, el fin de la frase devuelve «Escuchar», la señal sin puzzle no tiene botón, sin voz inglesa no hay botones y ocultar el panel de la línea la calla. `DecoderFromCardCheck` comprueba que una señal EN→ES lo permite. |
| Voz por personaje (`VoiceProfile`, `SpeakerVoice`, `VoiceStylePicker`) | ✅ | Tests de Core en `VoiceStylePickerTests` y `SpeechControllerTests`. `SpeechCheck`: la línea del NPC (perfil de Aegis-7) suena con su id preferido, su tono y su velocidad; la de G3MM4, sin sus ids en el falso, cae a la voz por defecto con su tono; las dos difieren en voz, tono y velocidad; el cartel sin marca usa la voz por defecto; sobre un `InterrogationChatView` real, una línea de sistema en español no lleva voz ni botones y una corrección en inglés lleva «Escuchar» con la voz de G3MM4. `DecoderFromCardCheck`: la ficha marca su escaneo con `ScanVoice` y el comentario con `DetectiveVoice`. `Case01FlowTest` (también con `--force-interrogation`, en la sesión de Eidolon-404; con Aegis-7 solo en vivo): en el chat real las burbujas YOU y GRAMMAR llevan la voz de G3MM4, las del NPC la de su perfil, y las líneas de sistema en español no llevan voz ni botones. |
| Flite (`FliteSynthesizer`, `SynthesizedSpeech`, `AudioPlayerOutput`, buses) | ✅ | Tests de Core en `SynthesizedSpeechTests` (síntesis fuera del hilo, bus del personaje, una línea sustituida o parada mientras se sintetiza no suena, sin audio termina, elección de motor) y `SpeechControllerTests` (voz, tono, estiramiento y bus de Flite). `SpeechCheck`, con la librería real: las cuatro voces registran, la línea de G3MM4 (`slt`) y la de Aegis-7 (`rms`) dan audio, al pulsar «Escuchar» suenan en `VoiceG3MM4` y `VoiceAegis7`, los buses llevan los efectos de arriba y mandan a `Voice`, tocar otra vez para, el fin del clip devuelve «Escuchar», y sin librería hablan las voces del sistema. `--pcm-dir=/abs` guarda el PCM de Flite de cada uno (antes de los efectos). Sin la librería (clon sin compilarla, Windows) escribe `SKIP` y solo comprueba el respaldo; con `--require-flite` falta la librería = falla. |
| Ajuste para el jugador | ⏳ | Solo el export `Enabled` del autoload. No hay opción en el menú ni se guarda nada. |

## Decisiones vivas

- **2026-12-18** — Voces del sistema (`DisplayServer.Tts*`) y no un modelo: cero peso, sin IA y sin dependencias; la calidad depende del teléfono. *Superada el mismo día por la de Flite (abajo); queda como respaldo.*
- **2026-12-18** — **Flite como motor principal**, sintetizado dentro del juego. Con las voces del sistema el audio no pasa por Godot, así que no se le pueden poner efectos, y cada teléfono suena distinto. Se descartaron espeak-ng y Piper (GPL: obligarían a liberar el juego bajo GPL), y los modelos neuronales (peso, memoria y CPU que ya usa Gemma en el teléfono). Flite es tipo BSD, no neuronal, sin red, rápido y pesa 17 MB con cuatro voces. Angi eligió las voces y efectos de G3MM4 y Aegis-7 oyendo demos (`slt` con coro, `rms` con eco de sala grande); Eidolon-404 y Marius son propuesta sin oír. Las voces del sistema quedan de respaldo donde no hay librería.
- **2026-12-18** — La librería no se versiona: se compila con `godot/Tools/Flite/build_flite.sh` desde un commit fijado de Flite (como el AAR de LiteRT-LM con Gradle). Meter el código de Flite en el repo eran 81 MB de C y datos de voz sin cambios.
- **2026-12-18** — Un `AudioStreamPlayer` para todos con el bus cambiado a cada línea, y no uno por personaje: solo suena una línea a la vez. Los buses viven en `default_bus_layout.tres` (recursos reales, editables en el panel Audio), no se crean desde código.
- **2026-12-18** — Autoload con `Resolve(this)`: hay una sola salida de voz para todo el juego, como el modelo de `OnDeviceModel`.
- **2026-12-18** — El botón vive con «Traducir» (mismo binder, mismas reglas de idioma): todo texto que se puede traducir se puede oír, y nada en `player_language`. Nunca lee solo.
- **2026-12-18** — Velocidad 0,9 por defecto: un poco más lenta para quien aprende.
- **2026-12-18** — Una voz por personaje (`VoiceProfile`): G3MM4 no debe sonar como Aegis-7. Los ids de voz cambian en cada teléfono, así que son una lista de deseos con caída a la voz por defecto; tono y velocidad son los que distinguen siempre. Quien habla se marca en la etiqueta (`SpeakerVoice`), no en el binder, porque solo quien rellena la etiqueta sabe de quién es. Solo voces inglesas: G3MM4 también habla en inglés (sus líneas del interrogatorio, su escaneo en la ficha), y eso suena con su voz.

## Post-mortems

> [!bug] `Parameter "synth" is null` en cada arranque con ventana en Linux (2026-12-18)
> **Causa:** con `text_to_speech` activo, Godot en Linux anuncia la función TTS aunque no haya demonio de speech-dispatcher; entonces no tiene sintetizador y `TtsGetVoices` escribe ese `ERROR`. En el PC de Angi está `libspeechd` (la librería) pero no el demonio.
> **Arreglo:** `DisplayServerSpeech.IsSupported` en Linux exige además el programa `speech-dispatcher` o su socket.
> **Verificado:** `SpeechCheck` con ventana (`godot-pruebas`) sale sin ese `ERROR`. **Sin verificar:** un Linux con speech-dispatcher instalado.

## Sin verificar

- **Nada de Flite se ha oído desde el juego.** Las comprobaciones miran las muestras, el bus y los efectos, no el sonido. Que los efectos de Godot suenen como los de ffmpeg de las demos (sobre todo el eco de Aegis-7, con la realimentación en vez de un tercer eco) hay que oírlo en el editor y en el teléfono. Eidolon-404 y Marius no se han oído ni en demo.
- **Flite en un teléfono:** que el cargador encuentre `libg3mm4_flite.so` por su nombre en el APK, cuánto tarda en sintetizar una línea larga en el procesador del teléfono (en el PC, 600 caracteres, unos 35 s de voz, tardan 0,5 s con `slt`/`rms`/`awb` y 0,02 s con `kal16`; el teléfono será varias veces más lento, y mientras sintetiza el botón ya dice «Detener» sin sonar) y que el estiramiento con el `Rate` funcione igual.
- **Las voces del sistema (respaldo) no se han oído.** El PC de desarrollo no tiene speech-dispatcher; todo lo comprobado pasa por el altavoz falso. Falta probar en Windows y en un teléfono con `UseFlite` apagado.
- Que el aviso de fin de frase llegue en cada plataforma (si una no lo manda, el botón se queda en «Detener» hasta que se toque).
- Cómo suenan de verdad las voces de personaje: ni los ids de Google (`en-us-x-tpf-local`…) ni que el tono y la velocidad se noten se han oído en un teléfono. Si un id no existe se cae a la voz por defecto, sin aviso.
- El toque real en el teléfono (el botón aparece con el «hover» que Godot emula al tocar, como «Traducir»).

## Referencias

- Código: `godot/Core/Speech/`, `godot/Game/Speech/`; tests en `godot/Tests/Speech/`; comprobación `godot/Scenes/Test/SpeechCheck.tscn`; librería nativa `godot/Tools/Flite/`; buses `godot/default_bus_layout.tres`.
- Flite: https://github.com/festvox/flite
- [[translation]] · [[android-device-test]] · [[eventos]]
