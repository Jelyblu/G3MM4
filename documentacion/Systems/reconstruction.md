---
type: architecture
project: G3MM4
status: maintained
summary: Modo Simulación (GDD §5.3) — el jugador ordena palabras en inglés para que el holograma del crimen se reproduzca; la gramática incorrecta muestra la versión absurda.
---

# Reconstruction

## Propósito

Es la mecánica de "reconstrucción de escena" del GDD §5.3. Con las pistas del caso, G3MM4 entra en Modo Simulación y el jugador ordena palabras en inglés para componer la frase que describe lo que pasó. La línea de simulación repite exactamente lo que el jugador armó, así que un orden incorrecto muestra la escena absurda ("the window broke the suspect"). Hay Tracer (tiempo), palabras virus (trampas) y un número de intentos por puzzle.

A diferencia de Translation, el contenido es **autoría, no LLM**: cada puzzle es un recurso `.tres` con la frase objetivo. La evaluación es determinista, vive en Core y está cubierta por tests.

## Contrato público

- **`ReconstructionPuzzle`** (Resource `[GlobalClass]`, `.tres` en `godot/Data/Reconstruction/`; Core lee `IReconstructionPuzzle`) — frase objetivo, variantes aceptadas, palabras trampa, límite de tiempo, intentos (0 = ilimitados), texto de éxito, etiqueta gramatical y shards relacionados. Ver [`ReconstructionPuzzle.cs`](../../godot/Game/Reconstruction/Data/ReconstructionPuzzle.cs).
- **`ReconstructionGameUI`** (`CanvasLayer`, capa 70; escena `godot/Scenes/UI/ReconstructionUI.tscn`) — `Open(IReconstructionPuzzle)` (y `OpenPuzzle(ReconstructionPuzzle)` para conectar señales), `Close()`, `Check()`, `Retry()`; eventos `ReconstructionSucceeded` y `ReconstructionFailed`. `PanelRoot` es un hijo que se oculta al arrancar; cierra con la acción `ui_cancel`.
- **`CaseObjective.ReconstructionPuzzle`** — un objetivo `ReconstructScene` de `CaseData` apunta a su puzzle.
- **`CaseReconstructionBinder`** (en Cases) — abre el puzzle cuando el objetivo actual es `ReconstructScene` (espera a que se oculten los nodos de `WaitWhileVisible`, p. ej. el interrogatorio), completa el objetivo al acertar y muestra `ReopenButton` mientras el panel esté cerrado. Sus decisiones están en Core (`CaseReconstructionRules`, con tests).

## Arquitectura interna

```
UI (godot/Game/Reconstruction/UI/)       Dominio (godot/Core/Reconstruction/, sin Godot)
──────────────────────────               ─────────────────────────────────────
ReconstructionGameUI                     ReconstructionTokenizer   (palabras, normalización, render)
  ├── ReconstructionTileBoard            ReconstructionBankBuilder (banco barajado con semilla)
  │     └── WordTile.tscn / WordDropZone ReconstructionEvaluator   (aciertos por posición, trampas)
  │         (reutilizados de Translation) ReconstructionResult
  └── TranslationTracerTimer             ReconstructionFeedbackText (línea de simulación y veredicto)
```

Las fichas (`WordTile.tscn`) son las del decodificador ([[translation]]): desde el 2026-12-17 llevan su estilo (borde cian, fondo oscuro, raya dorada, Rajdhani Bold) y el veredicto tiñe también el fondo, no solo el borde de 2 px. Desde el mismo día, un toque (clic sin arrastre) en una ficha la pasa al final de la otra zona (banco ↔ respuesta; `ReconstructionTileBoard.OnTileTapped`), para jugar sin arrastres precisos en táctil (ignorado mientras se ve un veredicto o la ronda terminó: `Interactive`), y soltar en la segunda fila (o por encima o por debajo de la fila) de la respuesta inserta en esa fila (antes `WordDropZone` solo comparaba la X y la metía en la primera; ver el post-mortem de [[translation]]). El decodificador ya no usa `WordDropZone` para su respuesta sino casillas (`WordSlot`); la reconstrucción sigue con la línea que se ordena.

El evaluador compara contra la frase objetivo y cada variante, elige la coincidencia exacta o la más cercana y marca en verde/rojo cada posición. Las palabras trampa usadas se listan en el veredicto. Tras un fallo las fichas quedan donde estaban para corregir; al agotar intentos o tiempo, `Retry` vuelve a barajar.

## Dependencias

- Hacia arriba: [[cases]] vía `CaseReconstructionBinder`.
- Hacia abajo: [[translation]] (`WordTile`, `WordDropZone`, `TranslationTracerTimer`), [[shards]] (`RuneShard` en `RelatedShards`).
- Terceros: solo Godot (arrastrar y soltar con `_GetDragData`/`_DropData`, acción `ui_cancel`).

## Escena de prueba

`godot/Scenes/Test/ReconstructionTest.tscn` abre el tutorial al arrancar y tiene un botón por puzzle. Se ve con `godot --path godot res://Scenes/Test/ReconstructionTest.tscn` o en captura con `Tools/Screenshot.tscn` (ver `CLAUDE.md`).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Dominio (tokenizer, banco, evaluador, feedback) | ✅ | Tests en `godot/Tests/Reconstruction/`. Mismo `System.Random` con semilla que Mono, así una semilla da el mismo banco. |
| `ReconstructionGameUI` + `ReconstructionTileBoard` | ✅ | 194 + 37 (`.Exports.cs`) + 76 líneas. |
| `CaseReconstructionBinder` | ✅ | |
| Escena, datos y escena de prueba | ✅ | `Scenes/UI/ReconstructionUI.tscn`, `Data/Reconstruction/{Tutorial_BrokenWindow,Case02_Extraction}.tres`, `Scenes/Test/ReconstructionTest.tscn` (tutorial abierto y un botón por puzzle). |
| Integración en Case02Test | ✅ | Objetivo `obj_reconstruct_extraction` en `Case02_EcosEnLaCarne.tres`; `Case02FlowTest` la resuelve soltando fichas y pulsando CHECK. |
| Feedback visual del holograma (sprites/animación) | ⏳ | Hoy la "simulación" es una línea de texto. |
| Escalado gramatical por shards del loadout | ⏳ | Depende del sistema de loadout. |
| `CrimeReconstruction` DTO generado por LLM | ⏳ | No hace falta mientras los puzzles sean de autoría. |

## Decisiones vivas

- **2026-12-10** — Puzzles de autoría en vez de LLM. La gramática tiene una respuesta correcta y `gemma4:e2b` agrupa palabras de forma inconsistente (ver post-mortem de [[translation]]); el LLM queda para generar variantes más adelante.
- **2026-12-10** — En Case02 la reconstrucción va después de los interrogatorios y antes de la decisión. Antes de ellos, `CaseRelevantObjectGate` la saltaría al avanzar hasta `InterrogateNpc`.

## Historia del port (diferencias con Unity)

- Los menús de siembra, prefab y escena de prueba no existen: los puzzles se convirtieron desde el seeder y la UI y la escena de prueba son `.tscn`.
- Una zona de respuesta vacía conserva su altura de diseño como mínimo. En Unity el ContentSizeFitter la colapsaba a 0 px y no se podía soltar la primera ficha. Efecto secundario: el banco es una caja fija con las fichas centradas en vertical.
- Escape: Unity sondeaba el teclado en `Update`, así que una pulsación cerraba todos los paneles abiertos; con `_UnhandledInput` cierra uno solo, y un `Control` con foco que consuma la tecla lo bloquea.
- La ficha arrastrada es una vista previa al 75 % de opacidad; la original se oculta y reaparece si se suelta fuera.
- El `ReopenButton` de Case02 («Abrir simulación») se conecta en la escena a `OpenCurrentPuzzle`, como el listener persistente que añadía el builder de Unity.

## Post-mortems

> [!bug] Intercambio con tuplas en el barajado
> Mono `mcs` compiló mal `(a[i], a[j]) = (a[j], a[i])` en la verificación local y duplicó palabras.
> Se usa una variable temporal. Unity (Roslyn) no tiene ese fallo, pero así el código es igual en ambos.

## Referencias

- Código: `godot/Game/Reconstruction/`, `godot/Core/Reconstruction/`; tests en `godot/Tests/Reconstruction/`
- Unity (solo en el historial de git, hasta `b339a14`): `Assets/G3MM4/Gameplay/Reconstruction/`
- Diseño (GDD): [[GDD]]#5.3
- Caso: [[Case02/design]]
