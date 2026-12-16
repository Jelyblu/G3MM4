---
type: architecture
project: G3MM4
status: maintained
summary: Modo Simulación (GDD §5.3) — el jugador ordena palabras en inglés para que el holograma del crimen se reproduzca; la gramática incorrecta muestra la versión absurda.
---

# Reconstruction

## Propósito

Es la mecánica de "reconstrucción de escena" del GDD §5.3. Con las pistas del caso, G3MM4 entra en Modo Simulación y el jugador ordena palabras en inglés para componer la frase que describe lo que pasó. La línea de simulación repite exactamente lo que el jugador armó, así que un orden incorrecto muestra la escena absurda ("the window broke the suspect"). Hay Tracer (tiempo), palabras virus (trampas) y un número de intentos por puzzle.

A diferencia de Translation, el contenido es **autoría, no LLM**: cada puzzle es un ScriptableObject con la frase objetivo. La evaluación es determinista y está cubierta por tests EditMode.

## Contrato público

- **`ReconstructionPuzzle`** (SO, menú `G3MM4/Data/Reconstruction Puzzle`) — frase objetivo, variantes aceptadas, palabras trampa, límite de tiempo, intentos (0 = ilimitados), texto de éxito, etiqueta gramatical y shards relacionados. Ver [`ReconstructionPuzzle.cs`](../../Assets/G3MM4/Gameplay/Reconstruction/Data/ReconstructionPuzzle.cs).
- **`ReconstructionGameUI`** (MonoBehaviour) — `Open(puzzle)`, `Close()`, `Check()`, `Retry()`; eventos `ReconstructionSucceeded` y `ReconstructionFailed`. Va en la raíz del canvas; `_panelRoot` es un hijo que se oculta en `Awake`.
- **`CaseObjective.ReconstructionPuzzle`** — un objetivo `ReconstructScene` de `CaseData` apunta a su puzzle.
- **`CaseReconstructionBinder`** (en Cases) — abre el puzzle cuando el objetivo actual es `ReconstructScene` (espera a que se cierren los paneles de `_waitWhileActive`, p. ej. el interrogatorio), completa el objetivo al acertar y muestra `_reopenButton` mientras el panel esté cerrado.

## Arquitectura interna

```
UI (Runtime/UI/)                         Dominio (Runtime/, sin MonoBehaviour)
──────────────────────────               ─────────────────────────────────────
ReconstructionGameUI                     ReconstructionTokenizer   (palabras, normalización, render)
  ├── ReconstructionTileBoard            ReconstructionBankBuilder (banco barajado con semilla)
  │     └── WordTile / WordDropZone      ReconstructionEvaluator   (aciertos por posición, trampas)
  │         (reutilizados de Translation) ReconstructionResult
  └── TranslationTracerTimer             ReconstructionFeedbackText (línea de simulación y veredicto)
```

El evaluador compara contra la frase objetivo y cada variante, elige la coincidencia exacta o la más cercana y marca en verde/rojo cada posición. Las palabras trampa usadas se listan en el veredicto. Tras un fallo las fichas quedan donde estaban para corregir; al agotar intentos o tiempo, `Retry` vuelve a barajar.

## Dependencias

- Hacia arriba: [[cases]] vía `CaseReconstructionBinder`.
- Hacia abajo: [[translation]] (`WordTile`, `WordDropZone`, `TranslationTracerTimer`), [[shards]] (`RuneShard` en `_relatedShards`).
- Terceros: TextMeshPro, UnityEngine.UI, Input System (tecla de cierre).

## Herramientas de editor

| Menú | Qué hace |
|---|---|
| `G3MM4/Data/Seed Reconstruction Puzzles` | Crea o actualiza `Assets/Gemma/Data/Reconstruction/` (tutorial del GDD y extracción de Case02). Idempotente. |
| `G3MM4/UI/Build Reconstruction UI Prefab` | Escribe `Assets/Gemma/Prefabs/UI/ReconstructionUI.prefab`. Necesita `WordTile.prefab` (lo crea `Gemma/Setup Translation UI`). |
| `G3MM4/Scenes/Build ReconstructionTest (safe)` / `REBUILD … (destructive)` | Escena `Assets/Gemma/Scenes/Test/ReconstructionTest.unity` con el panel abierto en el tutorial y botones para cada puzzle. Se niega si hay escenas sin guardar. |
| `G3MM4/Data/Seed Case02 (full)` | Ahora también siembra los puzzles y añade el objetivo `obj_reconstruct_extraction`. |

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Dominio (tokenizer, banco, evaluador, feedback) | ✅ | 26 tests EditMode. |
| `ReconstructionGameUI` + `ReconstructionTileBoard` | ✅ | 219 líneas en el UI, algo por encima del ≤200. |
| `CaseReconstructionBinder` | ✅ | |
| Prefab, seeder y escena de prueba | ✅ | Generados por menú; no se suben assets generados. |
| Integración en Case02Test | ✅ | Requiere volver a sembrar Case02 y reconstruir la escena. |
| Feedback visual del holograma (sprites/animación) | ⏳ | Hoy la "simulación" es una línea de texto. |
| Escalado gramatical por shards del loadout | ⏳ | Depende del sistema de loadout. |
| `CrimeReconstruction` DTO generado por LLM | ⏳ | No hace falta mientras los puzzles sean de autoría. |

## Decisiones vivas

- **2026-12-10** — Puzzles de autoría en vez de LLM. La gramática tiene una respuesta correcta y `gemma4:e2b` agrupa palabras de forma inconsistente (ver post-mortem de [[translation]]); el LLM queda para generar variantes más adelante.
- **2026-12-10** — En Case02 la reconstrucción va después de los interrogatorios y antes de la decisión. Antes de ellos, `CaseRelevantObjectGate` la saltaría al avanzar hasta `InterrogateNpc`.

## Post-mortems

> [!bug] Intercambio con tuplas en el barajado
> Mono `mcs` compiló mal `(a[i], a[j]) = (a[j], a[i])` en la verificación local y duplicó palabras.
> Se usa una variable temporal. Unity (Roslyn) no tiene ese fallo, pero así el código es igual en ambos.

## Referencias

- Código: `Assets/G3MM4/Gameplay/Reconstruction/`, `Assets/G3MM4/Editor/Reconstruction/`
- Diseño (GDD): [[GDD]]#5.3
- Caso: [[Case02/design]]
