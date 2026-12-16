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

- **`CaseInterestInspectionUI`** ([Runtime/UI/CaseInterestInspectionUI.cs](../../Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseInterestInspectionUI.cs)) — MonoBehaviour de tarjeta. Entry points:
  ```csharp
  void Show(CaseInterestObject2D interestObject, bool shardWasNew);
  void Hide();
  void ShowDetectiveMessage(string title, string information,
                            string detectiveComment, string status);
  ```
- **`DetectiveNarratorRequest`** — plain class que envuelve el streaming del LLM. Cancela requests en vuelo cuando se reasigna. Sincroniza el `TypingAudioLoop` con la vida del stream (start/stop en cada evento).
- **`TypingAudioLoop`** — plain class con `Start()` y `Stop()`. Randomiza pitch dentro de un rango en cada `Start()` para que no suene repetitivo.

## Arquitectura interna

```
CaseInterestInspectionUI (MonoBehaviour, 157 lines)
  ├── SerializeFields: _root, _photoImage, _badgeImage,
  │                    _titleLabel/_badgeLabel/_infoLabel/_detectiveLabel/_statusLabel,
  │                    _closeButton, _typingAudioSource, _pitchRange,
  │                    _usefulColor, _trashColor
  ├── Show(interestObject, shardWasNew)
  │     ├── ApplyPreviewSprite (from CaseInterestObject2D.PreviewSprite/Color)
  │     ├── ApplyLabels (title, badge, info, status)
  │     └── narrator.RequestStreaming(engine, interestObject.BuildDetectivePrompt(shardWasNew))
  └── Hide/OnDisable/OnDestroy → narrator.Cancel() + typingAudio.Stop()

DetectiveNarratorRequest (78 lines) — owns:
  ├── TextMeshProUGUI _target      (el label del detective)
  ├── TypingAudioLoop _typingAudio
  └── CancellationTokenSource _cts

TypingAudioLoop (42 lines) — owns AudioSource + Vector2 pitch range
```

**Prompt**: viene de `CaseInterestObject2D.BuildDetectivePrompt(bool shardWasNew)` que a su vez usa `CaseInterestTextBuilder.BuildDetectivePrompt`. Voz forzada de "Marius, cyberpunk noir, máximo 2 sentences, no menciona que es un modelo".

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `CaseInterestInspectionUI` | ✅ | 157 líneas tras split. |
| `DetectiveNarratorRequest` | ✅ | Streaming + cancellation + retry-safe. |
| `TypingAudioLoop` | ✅ | Pitch aleatorio para textura variable. |
| Prompt de Marius | ✅ | Template en `CaseInterestTextBuilder.DefaultDetectiveTemplate` con placeholders `{DisplayName}` `{Classification}` `{ShardLine}` `{NewShard}` `{ScanInformation}`. |
| Override por asset por objeto | ✅ | `CaseInterestObject2D._detectivePromptOverride` (PromptAsset). Si asignado, sobrescribe el template default. |
| Voces distintas por NPC/mentor | 🟡 | Habilitado por override — cada objeto/mentor podría tener su asset. Falta crear los assets .asset y asignarlos. |
| Historial de comentarios | ⏳ | Cada escaneo empieza limpio. Migración a memoria conversacional pendiente. |

## Dependencias

- **Hacia arriba**: [[cases]] `CaseInterestObject2D.Show` → esta UI se activa.
- **Hacia abajo**: [[inference]] `IInferenceEngine.GenerateResponseStreaming`, TextMeshPro para labels, `UnityEngine.UI` para Image/Button, `UnityEngine.AudioSource` para tecleo.
- **Terceros**: ninguno.

## Decisiones vivas

- **2026-07-12** — Streaming en vez de blocking. Razón: comentario de Marius es prosa larga que se sentiría lenta si esperamos a que termine. Aparece letra-a-letra mientras suena el tecleo — 100× más inmersivo.
- **2026-07-12** — Audio de tecleo se randomiza pitch en cada Start. Alternativa: pitch fijo. Descartada porque secuencias de escaneos rápidos se volvían soporíferas.
- **2026-07-12** — El prompt es 100% hardcoded en `CaseInterestTextBuilder`. Decisión temporal — pendiente migrar a `PromptAsset` como parte del [[TDD]] §Hito 3.

## Referencias

- Código: [`Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseInterestInspectionUI.cs`](../../Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseInterestInspectionUI.cs)
- Prompt builder: [`CaseInterestTextBuilder.BuildDetectivePrompt`](../../Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestTextBuilder.cs)
- Diseño: [[GDD]] §5.2 (Recolección de pistas) — el detective compañero como sistema de pistas integrado.
- Sistemas: [[inference]], [[cases]], [[detective-communicator]] (reutiliza `DetectiveNarratorRequest`)
