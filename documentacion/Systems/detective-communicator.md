---
type: architecture
project: G3MM4
status: maintained
summary: Comunicador del detective — ventana diegética donde Marius da el briefing del caso y responde un número limitado de preguntas por caso, en español neutro, vía LLM.
---

# Detective Communicator

## Propósito

Es la única línea de G3MM4 con Marius ([[GDD]] §2). Al empezar un caso abre el briefing (gratis) y después responde preguntas del jugador: qué hacer ahora, qué significa una palabra, cómo armar una pregunta en inglés. Cada pregunta cuesta una consulta y hay pocas por caso, porque el detective es "pedagogía, no muleta" ([[GDD]] §7).

## Contrato público

- **`DetectiveCommunicatorUI`** ([`godot/Game/Detective/UI/DetectiveCommunicatorUI.cs`](../../godot/Game/Detective/UI/DetectiveCommunicatorUI.cs) + `.Wiring.cs`) — nodo raíz de la escena `godot/Scenes/UI/DetectiveCommunicatorUI.tscn`. Exports: `CaseController`, `InferenceEngine`, `Config` y las referencias de la vista (`Window`, `Input` —un `LineEdit`—, `QuickButtons`…).
  ```csharp
  void Open();
  void Close();
  void OpenBriefing();                                   // gratis
  void Ask(DetectiveQuestionKind kind, string question); // cuesta 1 consulta
  int HintsRemaining { get; }
  ```
- **`DetectiveCommunicatorConfig`** (Resource, `godot/Data/Detective/DetectiveCommunicatorConfig.tres`; Core lee `IDetectiveCommunicatorConfig`) — consultas por caso (3), persona de Marius en inglés, líneas locales en español (sin consultas, modelo apagado, ocupado) y botones rápidos.
- **`DetectiveQuestionKind`** — `NextStep`, `Vocabulary`, `Grammar`, `Free`.
- **`DetectivePromptBuilder`** (Core) — clase estática pura. `BuildQuestion(ctx)` (`[DetectiveHint]`) y `BuildBriefing(ctx)` (`[MissionBriefing]`).
- **`DetectiveHintBudget`** (Core) — clase pura: `Remaining`, `Capacity`, `TryConsume()`, `Reset(capacity)`.

## Arquitectura interna

```
DetectiveCommunicatorUI (Control, Scenes/UI/DetectiveCommunicatorUI.tscn)
  ├── se enlaza a CaseController (export cableado en la escena; si falta, `CaseController.Resolve`, que avisa; espera async si aún no existe)
  │     CaseStarted      → reinicia el presupuesto
  │     ObjectiveChanged → si el objetivo es Briefing, abre el briefing
  ├── DetectiveHintBudget            (consultas del caso)
  ├── DetectiveContextCollector      (Core: caso, objetivo actual, shards descifrados)
  ├── DetectivePromptBuilder         (Core: prompt en inglés, respuesta en español neutro)
  ├── DetectiveNarratorRequest       (reutilizado de [[detective-inspection]])
  └── AnswerWaiting                  ([[thinking-indicator]] sobre la respuesta hasta la primera palabra)
```

El prompt se escribe en inglés porque el modelo lo sigue mejor, pero pide responder en **español neutro, sin regionalismos**, máximo 3 frases, dejando las palabras del mundo en inglés. Nunca incluye el campo `Truth` del caso, para que Marius no pueda revelar la solución.

La consulta solo se cobra cuando el pedido de verdad arranca: si el modelo no está listo o está ocupado, se muestra una línea local y no se gasta nada. Con el modelo apagado, el briefing muestra `CaseData.BriefingForCommunicator`: el briefing en español del caso (`BriefingSpanish`, [[GDD]] §3) o, si está vacío, el de inglés. Los casos 01 y 02 ya traen su versión en español.

El botón **ENTENDIDO** del briefing completa el objetivo `Briefing` (opción `CompleteBriefingOnAcknowledge`). Es compatible con `CaseRelevantObjectGate`, que de todas formas avanza hasta el interrogatorio.

## Cómo ponerlo en una escena

1. Instancia `res://Scenes/UI/DetectiveCommunicatorUI.tscn` en la escena del caso (trae su propio `CanvasLayer`).
2. En el Inspector, asigna `CaseController` (el de la escena) y, si quieres fijarlo, `InferenceEngine`; si no, lo busca con `InferenceEngineBase.Find`. `Config` ya apunta a `Data/Detective/DetectiveCommunicatorConfig.tres`.
3. Guarda la escena (es una edición pedida, no de cortesía).

Ya está en `Case01Test.tscn`, `Case02Test.tscn`, `Case03Test.tscn` y `Scenes/Test/CaseSystemsTest.tscn`. Esta última prueba el briefing sola: `godot --headless --path godot res://Scenes/Test/CaseSystemsTest.tscn -- --quit-when-done`.

## Dependencias

- **Hacia arriba**: escenas de caso (se instancia como en «Cómo ponerlo en una escena»).
- **Hacia abajo**: [[cases]] (`CaseController`, `CaseData`, `RuneShardInventory`), [[inference]] (`InferenceEngineBase`), [[detective-inspection]] (`DetectiveNarratorRequest`, `TypingAudioLoop`), [[shards]] (`IRuneShard.AncestralWord` / `BajoDialecto`).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Ventana, briefing y preguntas | ✅ | Briefing sin modelo verificado en pantalla (captura); una pregunta en vivo al LLM no se ha ejercitado. |
| Presupuesto de consultas por caso | ✅ | Tests en `godot/Tests/Detective/` |
| Prompts `DetectiveHint` / `MissionBriefing` | ✅ | Texto libre, sin DTO estructurado |
| Espera visible | ✅ | Mientras Marius genera, `AnswerWaiting` dice «Enlace del cuervo abierto · Marius piensa su respuesta» ([[thinking-indicator]]). Se va con el primer token, un error, al cerrar o con una línea local. |
| Audio de tecleo | ⏳ | La escena trae su `AudioStreamPlayer` sin clip |
| Costo en créditos o reputación | ⏳ | Hoy solo hay un límite de consultas |

## Detalles de comportamiento

- El recurso y la escena ya están hechos y se instancian a mano; Case01, Case02 y Case03 lo traen puesto.
- El inicio espera, diferido, a `CaseController.Resolve` (ver [[cases]], «Cómo llega cada nodo a su `CaseController`»).
- Entrada de texto: `LineEdit` (el placeholder no va en cursiva: un `LineEdit` tiene una sola fuente).
- **Estética (2026-12-16):** la ventana usa la misma estética que el Lobby: marco dorado de `ContenedoresDeColores.png` con sombra interior, título «COMUNICADOR» en Cinzel, la pregunta en cursiva cian (como la línea de Marius del Lobby), ENTENDIDO y MARIUS con el botón dorado de `Botones.png`, las preguntas rápidas en cian y ENVIAR y la X en morado, todos con `UIHoverScale` y sonido de clic. Los textos se autoajustan con `AutoSizeLabel`.
- **Teclado en pantalla (2026-12-17):** un `KeyboardAvoider` (hijo de la raíz de `DetectiveCommunicatorUI.tscn`, `Target = Root/Window`, `Field = Root/Window/InputField`) sube la ventana mientras el teclado del teléfono taparía el campo: a 1920×1080 sube 340 px (campo de y 870–918 a 530–578), lo que deja la ventana justo en el borde superior. Ver [[mobile-sim]]. Sin probar en un teléfono: si la ventana de Godot en Android se superpone o se encoge con el teclado, y en qué unidades da la altura `DisplayServer.VirtualKeyboardGetHeight()` (se supone píxeles de pantalla).
- `DetectiveContextCollector` recibe caso, estado, inventario y config en vez del controlador, así que tiene tests.
- **El informe bloquea el escenario (2026-12-16):** mientras el informe del caso espera a ENTENDIDO, un `BriefingBlocker` (ColorRect a pantalla completa con `mouse_filter = Stop`, detrás de la ventana) oscurece y bloquea el escenario, y se oculta la X: así no se investiga con el informe sin leer, ni sale la tarjeta de un objeto encima del comunicador. Preguntar a Marius durante el informe no quita ENTENDIDO, que es la única salida. Si el objetivo de informe se completa por otra vía (panel de depuración, la puerta de objetos relevantes), el bloqueo se quita. Para que el informe salga antes que nada, los tres casos arrancan al cargar (`StartOnAwake`).

## Decisiones vivas

- **2026-12-11** — `CaseData` tiene `BriefingSpanish` para el comunicador sin modelo. El campo `Briefing` sigue en inglés porque los prompts de NPC y de Marius lo usan como contexto. El Lobby todavía muestra el briefing en inglés, igual que el resto de su UI.
- **2026-12-10** — El comunicador responde en texto libre, no en JSON: es una respuesta corta para leer, no datos que el juego tenga que interpretar.
- **2026-12-10** — El costo es un límite de consultas por caso (3). Créditos o reputación quedan para cuando existan esos sistemas.
- **2026-12-10** — La ventana trae su propio canvas para poder agregarse a cualquier escena.

## Referencias

- Código: `godot/Game/Detective/`, `godot/Core/Detective/`, escena `godot/Scenes/UI/DetectiveCommunicatorUI.tscn`
- Tests: `godot/Tests/Detective/` (`DetectiveHintBudgetTests`, `DetectivePromptBuilderTests`, `DetectiveContextCollectorTests`)
- Diseño: [[GDD]] §2, §3, §4 paso 1, §7
