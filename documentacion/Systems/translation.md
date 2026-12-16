---
type: architecture
project: G3MM4
status: maintained
summary: Minijuego de traducción — el jugador reordena palabras en español para descifrar una comunicación interceptada en inglés bajo presión de tiempo.
---

# Translation

## Propósito

Mecánica de "comunicaciones interceptadas" del GDD §5.4: G3MM4 recibe texto en inglés (fuente narrativa: corpos, bandas, terminales del mundo), y el jugador debe ordenar palabras en español para producir la traducción correcta antes de que un "Tracer" complete su cuenta atrás. Los distractores son errores pedagógicos deliberados (false friends, tiempos verbales incorrectos), no ruido aleatorio.

## Contrato público

- **`TranslationGameUI`** — MonoBehaviour ancla. Coordina el ciclo completo. Punto de entrada externo: `TranslateText(string sourceText)` — invocado por `TranslatableTextButton` cuando el jugador pincha "Traducir" sobre un texto del mundo.
- **`TranslationPuzzle`** — DTO plano (`source_text`, `correct_words[]`, `distractor_words[]`, `difficulty`, `topic_tag`). Ver [`TranslationPuzzle.cs`](../../Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPuzzle.cs).
- **`TranslatableTextBinder`** — escanea `TextMeshProUGUI` visibles cada 0.5s y les inyecta un botón "Traducir" al hacer hover. Frontera del sistema con el resto del UI del juego.

## Arquitectura interna

```
UI (Runtime/UI/)                              Domain (Runtime/)
──────────────────────────────                ─────────────────────────
TranslationGameUI (317 lines)                 TranslationPromptBuilder (static)
  └── coordinates:                                └── BuildFreeGeneration
      ├── TranslationCanvasVisibility               └── BuildFromSource
      │     └── CanvasGroup show/hide,              └── (retry reminder)
      │         defensive tree repair
      ├── TranslationTracerTimer                  TranslationPuzzleRequester
      │     └── countdown + fill color              └── prompt + IInferenceEngine +
      │                                                 retry ×3 + parse
      ├── TranslationAnswerEvaluator (static)
      │     └── compare + colorize tiles           TranslationPuzzleTextParser (static)
      │                                             └── plaintext protocol
      ├── WordDropZone (drag target)                    (SOURCE=/TRANSLATION=/DISTRACTORS=)
      └── WordTile (draggable tile)                └── consumed by Requester
```

**Contrato con Inference:** el sistema NO usa `GenerateStructuredAsync<TranslationPuzzle>` (schema-driven decoding), usa el flujo plaintext + parser custom. Razón: la salida estructurada nativa de Ollama produjo agrupaciones inconsistentes con modelos pequeños (`gemma4:e2b`) — el parser plaintext resultó más robusto en la práctica. Ver post-mortem abajo.

## Dependencias

- **Hacia arriba** (quién lo usa): sistema de UI de mundo — cualquier `TextMeshProUGUI` visible ≥ 8 caracteres recibe el botón "Traducir" automáticamente vía `TranslatableTextBinder`.
- **Hacia abajo**: [[inference]] vía `IInferenceEngine.GenerateResponseAsync` (respuesta plaintext, no estructurada).
- **Terceros**: TextMeshPro (etiquetas), UnityEngine.UI (Slider del Tracer, Button del Check/New).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `TranslationGameUI` | ✅ | 317 líneas tras split (era 671). Sigue por encima del ≤200 de AGENTS §3.3 — deuda menor, aceptada por concentración de wiring de Inspector. |
| `TranslationPromptBuilder` | ✅ | 96 líneas. Pure functions. |
| `TranslationPuzzleRequester` | ✅ | 72 líneas. Retry loop + parser. |
| `TranslationPuzzleTextParser` | ✅ | 137 líneas. Extrae `SOURCE=`/`TRANSLATION=`/`DISTRACTORS=`. |
| `TranslationCanvasVisibility` | ✅ | 96 líneas. Blinda el bug del MainPanel (ver post-mortem). |
| `TranslationTracerTimer` | ✅ | 68 líneas. Emite `TimeExpired`. |
| `TranslationAnswerEvaluator` | ✅ | 67 líneas. Static — sin estado. |
| `WordDropZone`, `WordTile` | ✅ | Drag & drop UI. |
| `TranslatableTextBinder`, `TranslatableTextButton` | ✅ | Auto-scan `TextMeshProUGUI` cada 0.5s y añadir botón hover. |
| Puzzle generado por prefabs, no código | 🟡 | La UI del decoder se crea vía `TranslationUISetup` (Editor tool que instancia con `new GameObject`). Viola AGENTS §2.2 — refactor pendiente a prefab guardado. |
| Prompts como PromptAsset override | ✅ | 2 slots opcionales en Inspector: `_freeGenerationPromptOverride`, `_fromSourcePromptOverride`. Default hardcoded como constantes `DefaultFreeGenerationTemplate`/`DefaultFromSourceTemplate` con placeholders `{Topic}` `{Difficulty}` `{WordTarget}` `{DistractorCount}` `{RetryReminder}` `{SourceText}`. Ver [[prompts]]. |
| Auto-scan de todos los TextMeshProUGUI en Update | 🟡 | `TranslatableTextBinder` escanea la escena cada 0.5s con `FindObjectsByType` — costoso si la escena crece. Refactor pendiente a suscripción por evento. |
| Dirección ES→EN | ✅ | `TranslationDirection` (`EnglishToSpanish` por defecto, `SpanishToEnglish`). `TranslateText(texto, dirección)` la fija; NEXT TARGET siempre genera EN→ES. El prompt propio es `DefaultFromSpanishTemplate` (ver post-mortem). Lo usa el botón HACKEAR del interrogatorio ([[interrogation]]). |
| Evento `PuzzleChecked` | ✅ | `(puzzle, dirección, acierto)` tras DECODE o al acabarse el tiempo. |
| Cleanup de suscripciones | ✅ | `OnDestroy` remueve `onClick` de check/new buttons + `TimeExpired` handler del tracer. |

## Decisiones vivas

- **2026-07-12** — Migrado de `GenerateStructuredAsync<TranslationPuzzle>` (Ollama `format:schema`) a **plaintext protocol** (`SOURCE=`/`TRANSLATION=`/`DISTRACTORS=` líneas + parser). El structured output nativo agrupó los tokens de forma inconsistente con `gemma4:e2b` (arrays con oraciones enteras en un elemento). El plaintext protocol es más robusto con modelos pequeños.
- **2026-07-12** — `Difficulty` y `TopicTag` viven como nested enums en `TranslationGameUI`. Consumidores (parser, prompt builder) los referencian como `TranslationGameUI.Difficulty`. Migrar a tipos raíz de Runtime queda pendiente cuando otro sistema los necesite.

## Post-mortems

> [!bug] Click en "Traducir" no mostraba nada (2026-07-12)
> Ver [[inference]] §Post-mortems — mismo bug, primer análisis. El fix defensivo vive en `TranslationCanvasVisibility.RepairContentTree()` y se ejecuta en `Awake` + antes de cada `SetVisible(true)`. Reproducibilidad: si un colaborador desactiva `MainPanel` a mano en el Editor, `SetVisible(true)` lo reactiva la próxima vez que corra Play.

> [!bug] ES→EN traducía otra frase inventada (2026-12-11)
> **Causa:** el primer prompt ES→EN copiaba la forma del EN→ES: la frase iba al final como `SOURCE=<frase>` dentro de la plantilla de salida, con un «Topic tag». `gemma4:e2b` lo tomó como hueco que rellenar y devolvió una frase militar sin relación («The reconnaissance team arrived at the meeting point.» para «¿Quién entró en la habitación 404?»).
> **Arreglo:** `DefaultFromSpanishTemplate` pone la frase primero, etiquetada `Spanish:`, sin tema, y solo pide `TRANSLATION=` y `DISTRACTORS=` (el parser ya toma el origen de la petición).
> **Verificado:** 6 de 6 traducciones correctas contra Ollama con dos frases, y la partida completa en Play Mode (HACKEAR → decodificar → la frase en inglés queda en el campo). El prompt EN→ES se probó igual y no tenía el fallo, así que no se tocó.

> [!bug] Una ficha «WORD» suelta en el centro del decodificador (2026-12-11)
> **Causa:** `TranslationCanvasVisibility.RepairContentTree()` reactiva todo el árbol del Canvas al mostrarse, y eso incluía `WordTile_Template`, la plantilla apagada que se clona por código.
> **Arreglo:** el recorrido salta los nodos cuyo nombre termina en `_Template`. De paso, las casillas de respuesta del prefab `PrototypeUI/TranslationUI` pasaron de 130×48 a 110×34, porque con más de 7 palabras la segunda fila tapaba «AVAILABLE TOKENS».
> **Verificado:** Play Mode en Case01Test, sin ficha suelta. No se probó la escena `TranslationTest` a mano.

## Referencias

- Código: [`Assets/G3MM4/Gameplay/Translation/`](../../Assets/G3MM4/Gameplay/Translation/)
- Diseño: [[GDD]] §5.4 (Translation Puzzle — comunicaciones interceptadas)
- Contrato LLM: [[inference]]
- Reglas de agentes: [[AGENTS-unity-base]] §3.3 (≤200 líneas), §2.2 (UI editable por diseñadores)
