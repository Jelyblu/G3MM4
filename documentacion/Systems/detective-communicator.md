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

- **`DetectiveCommunicatorUI`** ([Runtime/UI/DetectiveCommunicatorUI.cs](../../Assets/G3MM4/Gameplay/Detective/Runtime/UI/DetectiveCommunicatorUI.cs)) — MonoBehaviour de la ventana.
  ```csharp
  void Open();
  void Close();
  void OpenBriefing();                                   // gratis
  void Ask(DetectiveQuestionKind kind, string question); // cuesta 1 consulta
  int HintsRemaining { get; }
  ```
- **`DetectiveCommunicatorConfig`** (ScriptableObject, menú `G3MM4/Data/Detective Communicator Config`) — consultas por caso (3), persona de Marius en inglés, líneas locales en español (sin consultas, modelo apagado, ocupado) y botones rápidos.
- **`DetectiveQuestionKind`** — `NextStep`, `Vocabulary`, `Grammar`, `Free`.
- **`DetectivePromptBuilder`** — clase estática pura. `BuildQuestion(ctx)` (`[DetectiveHint]`) y `BuildBriefing(ctx)` (`[MissionBriefing]`).
- **`DetectiveHintBudget`** — clase pura: `Remaining`, `Capacity`, `TryConsume()`, `Reset(capacity)`.

## Arquitectura interna

```
DetectiveCommunicatorUI (MonoBehaviour)
  ├── se enlaza a CaseController (campo, CaseController.Active o búsqueda)
  │     CaseStarted      → reinicia el presupuesto
  │     ObjectiveChanged → si el objetivo es Briefing, abre el briefing
  ├── DetectiveHintBudget            (consultas del caso)
  ├── DetectiveContextCollector      (caso, objetivo actual, shards descifrados)
  ├── DetectivePromptBuilder         (prompt en inglés, respuesta en español neutro)
  └── DetectiveNarratorRequest       (reutilizado de [[detective-inspection]])
```

El prompt se escribe en inglés porque el modelo lo sigue mejor, pero pide responder en **español neutro, sin regionalismos**, máximo 3 frases, dejando las palabras del mundo en inglés. Nunca incluye el campo `_truth` del caso, para que Marius no pueda revelar la solución.

La consulta solo se cobra cuando el pedido de verdad arranca: si el modelo no está listo o está ocupado, se muestra una línea local y no se gasta nada. Con el modelo apagado, el briefing muestra `CaseData.BriefingForCommunicator`: el briefing en español del caso (`_briefingSpanish`, [[GDD]] §3) o, si está vacío, el de inglés. Los casos 01 y 02 ya traen su versión en español.

El botón **ENTENDIDO** del briefing completa el objetivo `Briefing` (opción `_completeBriefingOnAcknowledge`). Es compatible con `CaseRelevantObjectGate`, que de todas formas avanza hasta el interrogatorio.

## Cómo ponerlo en una escena

1. `G3MM4 > Data > Seed Detective Communicator` (crea `Assets/Gemma/Data/Detective/DetectiveCommunicatorConfig.asset`).
2. `G3MM4 > UI > Build Detective Communicator Prefab` (crea `Assets/Gemma/Prefabs/UI/DetectiveCommunicatorUI.prefab`, con su propio canvas).
3. Abrir la escena del caso y usar `G3MM4 > UI > Add Detective Communicator to Open Scene`. Conecta el `CaseController` de la escena y agrega un `EventSystem` si falta. Solo marca la escena como modificada: guardarla es manual.

El paso 3 no toca los builders de escena, así que sirve para Case01, Case02 y escenas de prueba.

## Dependencias

- **Hacia arriba**: escenas de caso (se agrega con el menú del paso 3).
- **Hacia abajo**: [[cases]] (`CaseController`, `CaseData`, `RuneShardInventory`), [[inference]] (`InferenceEngineBase`), [[detective-inspection]] (`DetectiveNarratorRequest`, `TypingAudioLoop`), [[shards]] (`RuneShard.AncestralWord` / `BajoDialecto`).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Ventana, briefing y preguntas | ✅ | Falta verlo en pantalla dentro de Unity |
| Presupuesto de consultas por caso | ✅ | Tests EditMode |
| Prompts `DetectiveHint` / `MissionBriefing` | ✅ | Texto libre, sin DTO estructurado |
| Audio de tecleo | ⏳ | El prefab trae `AudioSource` sin clip |
| Costo en créditos o reputación | ⏳ | Hoy solo hay un límite de consultas |

## Decisiones vivas

- **2026-12-11** — `CaseData` tiene `_briefingSpanish` para el comunicador sin modelo. El campo `_briefing` sigue en inglés porque los prompts de NPC y de Marius lo usan como contexto. El Lobby todavía muestra el briefing en inglés, igual que el resto de su UI.
- **2026-12-10** — El comunicador responde en texto libre, no en JSON: es una respuesta corta para leer, no datos que el juego tenga que interpretar.
- **2026-12-10** — El costo es un límite de consultas por caso (3). Créditos o reputación quedan para cuando existan esos sistemas.
- **2026-12-10** — El prefab trae su propio canvas para poder agregarse a cualquier escena sin editar sus builders.

## Referencias

- Código: `Assets/G3MM4/Gameplay/Detective/`, `Assets/G3MM4/Editor/Detective/`
- Tests: `Assets/G3MM4/Tests/EditMode/DetectiveHintBudgetTests.cs`, `DetectivePromptBuilderTests.cs`
- Diseño: [[GDD]] §2, §3, §4 paso 1, §7
