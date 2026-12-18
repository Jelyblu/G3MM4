---
type: architecture
project: G3MM4
status: maintained
summary: UI de inspección de escena — muestra objeto escaneado con badge relevant/irrelevant, info del shard, y streamea comentario del detective Marius vía LLM con audio de tecleo.
---

# Detective Inspection

## Propósito

Cuando el jugador escanea un `CaseInterestObject2D` (útil o trash), abre una tarjeta full-screen que:

1. Muestra un preview del sprite del objeto.
2. Renderiza un badge de estado (verde `RELEVANT` o gris `IRRELEVANT`).
3. Lista información del shard (nombre, término inglés, dialecto interno, categoría, descripción).
4. **Streamea un comentario en carácter de Marius** (mentor detective de G3MM4) vía LLM, con audio de tecleo de fondo.

Es el punto donde el LLM entra al bucle de gameplay minuto-a-minuto, no solo en interrogatorios de alto nivel. Cada escaneo produce una micro-narrativa contextualizada.

## Contrato público

- **`CaseInterestInspectionUI`** ([`godot/Game/Cases/UI/CaseInterestInspectionUI.cs`](../../godot/Game/Cases/UI/CaseInterestInspectionUI.cs)) — `CanvasLayer` (capa 240) raíz de `godot/Scenes/UI/CaseInterestInspectionUI.tscn`. El decodificador que abre su botón «Traducir» va en la capa 250, encima de la ficha, y al cerrarlo la ficha sigue igual ([[translation]]). Entry points:
  ```csharp
  void Show(CaseInterestObject2D interestObject, bool shardWasNew);
  void Hide();   // oculta el CanvasLayer.Hide: llámalo a través de este tipo
  void ShowDetectiveMessage(string title, string information,
                            string detectiveComment, string status);
  ```
- **`DetectiveNarratorRequest`** — plain class que envuelve el streaming del LLM. Cancela requests en vuelo cuando se reasigna. Sincroniza el `TypingAudioLoop` con la vida del stream (start/stop en cada evento).
- **`DetectiveNarratorRequest`** también recibe un [[thinking-indicator]] opcional (`MariusWaiting` en la tarjeta): se ve desde que se pide el comentario, incluida la espera a que el motor quede libre, hasta el primer token, el final, un error o la cancelación.
- **`TypingAudioLoop`** — plain class sobre un `AudioStreamPlayer`, con `Start()` y `Stop()`. Randomiza pitch dentro de un rango en cada `Start()` para que no suene repetitivo.

## Arquitectura interna

```
CaseInterestInspectionUI (CanvasLayer, 159 lines)
  ├── Exports: Root, PhotoImage, BadgeImage,
  │            TitleLabel/BadgeLabel/InfoLabel/DetectiveLabel/StatusLabel,
  │            CloseButton, MariusWaiting ([[thinking-indicator]]),
  │            TypingAudioSource, TypingPitchRange,
  │            UsefulColor, TrashColor
  ├── Show(interestObject, shardWasNew)
  │     ├── ApplyPreviewSprite (from CaseInterestObject2D.PreviewSprite/Color)
  │     ├── ApplyLabels (title, badge, info, status)
  │     └── narrator.RequestStreaming(engine, interestObject.BuildDetectivePrompt(shardWasNew))
  └── Hide / al liberarse → narrator.Cancel() + typingAudio.Stop(); al salir del árbol solo para el tecleo

DetectiveNarratorRequest (144 lines) — owns:
  ├── Label _target                (el label del detective)
  ├── TypingAudioLoop _typingAudio (arranca con el primer token, no con la petición)
  ├── ThinkingIndicator _waiting   (visible hasta el primer token)
  └── CancellationTokenSource _cts

TypingAudioLoop (46 lines) — owns AudioStreamPlayer + Vector2 pitch range
```

**Prompt**: viene de `CaseInterestObject2D.BuildDetectivePrompt(bool shardWasNew)` que a su vez usa `CaseInterestTextBuilder.BuildDetectivePrompt` (Core, con tests). Voz forzada de "Marius, cyberpunk noir, máximo 2 sentences, no menciona que es un modelo".

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `CaseInterestInspectionUI` | ✅ | 178 líneas. Verificado en vivo: escanear → shard → comentario de Marius en streaming (captura y `CaseSystemsTest.tscn`). |
| `DetectiveNarratorRequest` | ✅ | Streaming + cancellation + retry-safe. |
| `TypingAudioLoop` | ✅ | Pitch aleatorio para textura variable. |
| Prompt de Marius | ✅ | Template en `CaseInterestTextBuilder.DefaultDetectiveTemplate` con placeholders `{DisplayName}` `{Classification}` `{ShardLine}` `{NewShard}` `{ScanInformation}`. |
| Override por asset por objeto | ✅ | `CaseInterestObject2D.DetectivePromptOverride` (PromptAsset). Si asignado, sobrescribe el template default. |
| Voces distintas por NPC/mentor | 🟡 | Habilitado por override — cada objeto/mentor podría tener su asset. Falta crear los `.tres` y asignarlos. |
| Historial de comentarios | ⏳ | Cada escaneo empieza limpio. Migración a memoria conversacional pendiente. |

## Dependencias

- **Hacia arriba**: [[cases]] `CaseInterestObject2D.Show` → esta UI se activa.
- **Hacia abajo**: [[inference]] `IInferenceEngine.GenerateResponseStreaming`; nodos `Label`, `TextureRect`/`SlicedImage`, `Button` y `AudioStreamPlayer` de Godot.
- **Terceros**: ninguno.

## Detalles de comportamiento

- **Voces (2026-12-18):** exports `ScanVoice` (G3MM4: título, insignia, información y estado, que son su escaneo) y `DetectiveVoice` (la voz de Marius, la única: `Marius.tres` no lleva `Voice`; el comentario), cableados en la escena a `Data/Speech/G3MM4Voice.tres` y `MariusVoice.tres`. En `_Ready` marca esas etiquetas con `SpeakerVoice`, y el «Escuchar» que les pone el binder lee con esa voz ([[speech]]).
- Escena `CaseInterestInspectionUI.tscn`: contenedores `VBoxContainer`/`HBoxContainer`; los sprites 9-slice son `SlicedImage`; el texto que se ajusta, `AutoSizeLabel`; la cursiva, una `FontVariation` inclinada 0,35. El botón de cerrar tiñe con `ButtonColorTint`.
- `Info` y `DetectiveComment` no recortan el texto.
- La petición se cancela al liberar el nodo; salir del árbol solo detiene el tecleo.
- El loop del audio de tecleo vive en el stream importado (`loop=true`), no en el reproductor.
- **2026-12-17:** el cuadro del comentario no se queda vacío mientras Gemma genera: muestra el [[thinking-indicator]] «Marius estudia la pieza por los ojos del cuervo».
- Está en las tres escenas de caso, para que los escaneos y el mensaje de la puerta de cada caso se vean.
- Tras cada token y cada `await`, el narrador comprueba que el nodo siga vivo (`IsInstanceValid`).

## Decisiones vivas

- **2026-07-12** — Streaming en vez de blocking. Razón: comentario de Marius es prosa larga que se sentiría lenta si esperamos a que termine. Aparece letra-a-letra mientras suena el tecleo — 100× más inmersivo.
- **2026-07-12** — Audio de tecleo se randomiza pitch en cada Start. Alternativa: pitch fijo. Descartada porque secuencias de escaneos rápidos se volvían soporíferas.
- **2026-07-12** — El prompt por defecto está en código en `CaseInterestTextBuilder`; desde entonces cada objeto acepta un `PromptAsset` de override (ver arriba).

## Referencias

- Código: [`godot/Game/Cases/UI/CaseInterestInspectionUI.cs`](../../godot/Game/Cases/UI/CaseInterestInspectionUI.cs), escena `godot/Scenes/UI/CaseInterestInspectionUI.tscn`
- Prompt builder: [`CaseInterestTextBuilder.BuildDetectivePrompt`](../../godot/Core/Cases/CaseInterestTextBuilder.cs) (tests en `godot/Tests/Cases/`)
- Diseño: [[GDD]] §5.2 (Recolección de pistas) — el detective compañero como sistema de pistas integrado.
- Sistemas: [[inference]], [[cases]], [[detective-communicator]] (reutiliza `DetectiveNarratorRequest`)
