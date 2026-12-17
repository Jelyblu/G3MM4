---
type: architecture
project: G3MM4
status: maintained
summary: Minijuego de traducción — el jugador reordena palabras en español para descifrar una comunicación interceptada en inglés bajo presión de tiempo.
---

# Translation

## Propósito

Mecánica de "comunicaciones interceptadas" del GDD §5.4: G3MM4 recibe texto en inglés (fuente narrativa: corpos, bandas, terminales del mundo), y el jugador debe colocar palabras en español en las casillas de la respuesta para producir la traducción correcta antes de que un "Tracer" complete su cuenta atrás. El tiempo depende de la frase y un fallo da una pista en vez de terminar la ronda. Los distractores son errores pedagógicos deliberados (false friends, tiempos verbales incorrectos), no ruido aleatorio.

## Contrato público

- **`TranslationGameUI`** — `CanvasLayer` (capa 250) raíz de `godot/Scenes/UI/PrototypeUI/TranslationUI.tscn`, el decodificador. `Scenes/UI/TranslationUI.tscn` es una escena heredada de esa que solo cambia el tema (Corporate), para Case02, Case03 y la habitación 404. `TimeLimit` (solo lectura) da los segundos del puzzle en el tablero y `AnswerSlots` sus casillas. Coordina el ciclo completo. Entradas externas: `TranslateText(string sourceText[, TranslationDirection])` — sustituye a cualquier petición en curso y, si el motor está ocupado (otra petición, el comentario de Marius), espera a que quede libre; invocado por `TranslatableTextButton` cuando el jugador pincha "Traducir" sobre un texto del mundo, y por el botón HACKEAR del interrogatorio —, `Close()` (oculta y abandona la ronda: tablero, rastreo y petición pendiente; como la llamada al motor no se puede cancelar una vez en marcha, cada petición lleva un número y la respuesta de una petición abandonada o sustituida se descarta), `SetVisible(bool)` y `Phase` (la fase de la ronda, de solo lectura).
- **`TranslationDecoderRound`** — reglas de la ronda en Core ([`TranslationDecoderRound.cs`](../../godot/Core/Translation/TranslationDecoderRound.cs), tests en `TranslationDecoderRoundTests` y `TranslationDecoderHintTests`): `Idle → Loading → Solving → Decoded | WrongAnswer | TracedOut`. `Check(palabras de las casillas)` devuelve un `TranslationDecoderCheck` (`Incomplete`, `Decoded`, `Hint` o `Failed`, con qué casillas aciertan, cuál revela la pista y si eran las palabras correctas en otro orden). `WrongAnswer` es ya el último intento fallido. Cerrar se puede siempre; una ronda fallida se puede reintentar con el mismo puzzle (`Retry`, que devuelve los intentos) o cambiar por otra señal; mientras se genera no se pide otra.
- **`TranslationTimeBudget`** — Core ([`TranslationTimeBudget.cs`](../../godot/Core/Translation/TranslationTimeBudget.cs), tests en `TranslationTimeBudgetTests`): los segundos del rastreo para un puzzle y una dificultad (ver «Decisiones vivas»).
- **`TranslationPuzzle`** — DTO plano (`source_text`, `correct_words[]`, `distractor_words[]`, `difficulty`, `topic_tag`). Ver [`TranslationPuzzle.cs`](../../godot/Core/Translation/TranslationPuzzle.cs).
- **`TranslatableTextBinder`** — nodo hijo de la UI de traducción; escanea los `Label`/`RichTextLabel` visibles cada 0.5 s y les instancia un botón "Traducir" (`Scenes/UI/TranslateButton.tscn`) al hacer hover. Frontera del sistema con el resto del UI del juego. Se salta todo lo que cuelga de un nodo del grupo `player_language` (la UI en español de G3MM4: no tiene sentido traducir el idioma que el jugador ya habla).

## Arquitectura interna

```
UI (godot/Game/Translation/UI/)               Domain (godot/Core/Translation/)
──────────────────────────────                ─────────────────────────
TranslationGameUI (+ Generation, Exports, Wiring)    TranslationPromptBuilder (static)
  └── coordinates:                                └── BuildFreeGeneration
      ├── TranslationCanvasVisibility               └── BuildFromSource
      │     └── CanvasLayer.Visible,              └── (retry reminder)
      │         defensive tree repair
      ├── TranslationDecoderRound (Core) ───────── fases, reintento, salidas
      ├── TranslationTracerTimer                  TranslationPuzzleRequester
      │     └── countdown + fill color              └── prompt + IInferenceEngine +
      │                                                 retry ×3 + parse
      ├── TranslationPuzzleBoard (+ .Moves)        TranslationPuzzleTextParser (static)
      │     └── casillas, banco, mover/intercambiar,  └── plaintext protocol
      │         toques, pista, pintar el veredicto        (SOURCE=/TRANSLATION=/DISTRACTORS=)
      ├── TranslationDecoderView (textos)            TranslationAnswerCheck, TranslationDecoderCheck,
      ├── WordSlot (una casilla, una ficha)          TranslationTimeBudget
      ├── WordDropZone + WordGridContainer (banco)
      └── WordTile (arrastrar y tocar)
```

**Contrato con Inference:** el sistema NO usa `GenerateStructuredAsync<TranslationPuzzle>` (schema-driven decoding), usa el flujo plaintext + parser custom. Razón: la salida estructurada nativa de Ollama produjo agrupaciones inconsistentes con modelos pequeños (`gemma4:e2b`) — el parser plaintext resultó más robusto en la práctica. Ver post-mortem abajo.

## Dependencias

- **Hacia arriba** (quién lo usa): sistema de UI de mundo — cualquier `Label`/`RichTextLabel` visible ≥ 8 caracteres recibe el botón "Traducir" automáticamente vía `TranslatableTextBinder`, salvo la UI en el idioma del jugador (grupo `player_language`).
- **Hacia abajo**: [[inference]] vía `IInferenceEngine.GenerateResponseAsync` (respuesta plaintext, no estructurada).
- **Terceros**: solo Godot (`ProgressBar` del Tracer, `Button` de Check/New, arrastrar y soltar con `_GetDragData`/`_DropData`).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `TranslationGameUI` | ✅ | Flujo en `TranslationGameUI.cs`, la petición al modelo en `.Generation.cs` (número de petición, petición en espera), campos del Inspector en `.Exports.cs` y botones, teclas, binder y `Close` en `.Wiring.cs`. Pruebas en vivo: `Scenes/Test/TranslationLiveCheck.tscn` genera y resuelve un puzzle EN→ES y otro ES→EN; `Scenes/Test/DecoderFromCardCheck.tscn` lo abre desde una ficha de inspección, comprueba la línea de espera ([[thinking-indicator]]) en cada petición y recorre rastreo agotado, reintento, el tiempo según la frase, mover fichas con arrastres reales y clics (casilla equivocada → correcta, intercambio, vuelta al banco), DESCIFRAR incompleto, fallo con pista y con palabra revelada, último fallo, acierto, el toque en la reconstrucción, el ✕ sobre la tarjeta, cerrar con la petición en marcha, una petición fallida (un segundo decodificador sobre `StubEngine`), una señal de 40 palabras y Escape con una reconstrucción debajo. Las dos salen con 0; `DecoderFromCardCheck` imprime a propósito un `ERROR: [TranslationGameUI] Translation model output did not include TRANSLATION=` (la petición fallida). |
| `DecoderLayoutFrame` | ✅ | Encoge el contenido de forma uniforme (hasta 0,45) cuando una señal larga necesita más filas de las que caben, midiendo las zonas al ancho que tendrían. Dentro de una ronda solo encoge, para que mover fichas no haga saltar el tablero. Medido: 40 palabras (46 en la respuesta, 50 fichas) caben a escala 0,78 y se resuelven, con arrastre real del ratón. |
| `TranslationDecoderRound` | ✅ | Core, con tests. Sustituye al `bool _puzzleChecked`. |
| Salidas de cada estado | ✅ | Cabecera: ✕ en todos los estados (la tarjeta de resultado empieza por debajo de la cabecera). Petición fallida: NUEVA SEÑAL queda activa y el estado lo dice en español (el detalle técnico va al log). Tarjeta de resultado: REINTENTAR (solo si falló), NUEVA SEÑAL y CERRAR. Escape cierra el decodificador y no lo que haya debajo. |
| `TranslationPromptBuilder` | ✅ | Core, 158 líneas. Pure functions, plantillas byte a byte. |
| `TranslationPuzzleRequester` | ✅ | Core, 85 líneas. Retry loop + parser, con tests. |
| `TranslationPuzzleTextParser` | ✅ | 137 líneas. Extrae `SOURCE=`/`TRANSLATION=`/`DISTRACTORS=`. |
| `TranslationCanvasVisibility` | ✅ | 59 líneas. `CanvasLayer.Visible`; la reparación salta `ResultPanel`, `*_Template`, fichas y botones de traducir. Los botones de resultado cuelgan de `ResultPanel`, así que la reparación no los toca. |
| `TranslationTracerTimer` | ✅ | 68 líneas. Emite `TimeExpired`. El tiempo lo calcula `TranslationTimeBudget`. |
| Casillas y fichas | ✅ | `WordSlot` (una ficha por casilla) y `TranslationPuzzleBoard.Moves.cs`: soltar en una casilla ocupada intercambia, arrastrar al banco devuelve, tocar una ficha colocada la devuelve y tocar una del banco llena la primera casilla libre. Puntuación en Core (`TranslationAnswerCheck`, `TranslationDecoderCheck`, con tests); `TranslationAnswerEvaluator` desapareció (el tablero pinta). |
| `WordDropZone`, `WordTile`, `WordGridContainer` | ✅ | Drag & drop UI; `WordGridContainer` reproduce GridLayoutGroup + ContentSizeFitter. |
| `TranslatableTextBinder`, `TranslatableTextButton` | ✅ | Auto-scan de `Label`/`RichTextLabel` cada 0.5 s y botón hover instanciado de `TranslateButton.tscn`. |
| UI como escena, no código | ✅ | `TranslationUI.tscn` es una escena real; la violación de `TranslationUISetup` desapareció con el port. |
| Prompts como PromptAsset override | ✅ | 2 slots opcionales en Inspector: `FreeGenerationPromptOverride`, `FromSourcePromptOverride`. Default hardcoded como constantes `DefaultFreeGenerationTemplate`/`DefaultFromSourceTemplate` con placeholders `{Topic}` `{Difficulty}` `{WordTarget}` `{DistractorCount}` `{RetryReminder}` `{SourceText}`. Ver [[prompts]]. |
| Auto-scan de todas las etiquetas | 🟡 | `TranslatableTextBinder` recorre la escena cada 0.5 s — costoso si la escena crece. Refactor pendiente a suscripción por evento. |
| Dirección ES→EN | ✅ | `TranslationDirection` (`EnglishToSpanish` por defecto, `SpanishToEnglish`). `TranslateText(texto, dirección)` la fija; NUEVA SEÑAL siempre genera EN→ES. En ES→EN el rótulo sobre la frase dice TU FRASE, no SEÑAL INTERCEPTADA. El prompt propio es `DefaultFromSpanishTemplate` (ver post-mortem). Lo usa el botón HACKEAR del interrogatorio ([[interrogation]]). |
| Evento `PuzzleChecked` | ✅ | `(puzzle, dirección, acierto)` al terminar la ronda: acierto, último intento fallido o rastreo agotado. Un fallo con pista no lo lanza. Un reintento lo vuelve a lanzar con su propio resultado. |
| Cleanup de suscripciones | ✅ | Señales de los botones y `TimeExpired` del tracer se desconectan en `_ExitTree`. |

## Decisiones vivas

- **2026-12-17** — **Casillas reales, pistas y tiempo según la frase** (Angi: «me equivoqué en el "el" y después no pude ubicarlo en el slot correcto, necesito más tiempo y que si fallo me den una pista, el tiempo debe variar dependiendo de la complejidad y el largo de la oración»).
  - *Casillas.* La respuesta es una fila de `WordSlot` con una ficha cada una, no una lista que se empaqueta desde la izquierda. Arrastrar a una casilla ocupada intercambia (la ficha que estaba va a donde venía la otra: otra casilla o el banco); arrastrar al banco devuelve; un toque (clic sin arrastre, `pointer_press`, sirve en táctil porque Godot emula el ratón) devuelve una ficha colocada al banco y manda una del banco a la primera casilla libre. La línea bajo la respuesta (`HintLabel`) lo explica al empezar: «Toca un fragmento para colocarlo o devolverlo al banco; arrástralo para cambiarlo de casilla.»
  - *Tiempo.* `TranslationTimeBudget`: `(15 s + 6 s por palabra + 2 s por palabra larga (≥ 8 letras) + 2 s por distractor + 0,1 s por carácter de la señal) × dificultad (Fácil 1,3 · Media 1 · Difícil 0,8)`, entre 45 y 240 s. Los 6 s por palabra son encontrar la ficha, decidir dónde va y arrastrarla; los 0,1 s por carácter, leer inglés como segunda lengua (~10 caracteres/s); los 15 s, situarse en el tablero. «Activa el escudo cinético antes de que comience el asalto» (10 palabras, 2 largas, 4 distractores, 54 caracteres) da 92 s en Media, 120 en Fácil y 74 en Difícil; antes eran 30 s en Case02/03/404 y 60 en Case01. Todos los números son exports de `TranslationGameUI` (grupo *Tracer Mechanic → Time per signal*); `BaseTimeLimit` desapareció.
  - *Pistas.* DESCIFRAR con casillas vacías no gasta nada («Faltan N fragmentos por colocar»). Un fallo gasta uno de `MaxWrongAttempts` (4) y la ronda sigue: las casillas acertadas se fijan en verde (bloqueadas), las fichas equivocadas se marcan en rojo pero se pueden mover (el rojo se va al moverlas) y, desde el segundo fallo (`RevealFromWrongAttempt`), el cuervo coloca y fija la palabra correcta de la primera casilla que falla, sacándola del banco o de otra casilla. El rastreo no se detiene ni penaliza: la tensión la ponen el reloj y los intentos, y la pista es lo que enseña. El cuarto fallo termina la ronda («SEÑAL PERDIDA», con la traducción y REINTENTAR / NUEVA SEÑAL / CERRAR); el rastreo agotado, igual que antes.
  - *Orden alternativo.* La comprobación compara palabra por palabra con una sola traducción, así que «Antes de que comience el asalto, activa el escudo cinético» cuenta como fallo. Si el jugador usó exactamente las palabras correctas en otro orden (`TranslationAnswerCheck.SameWords`), la pista no dice que estén mal: «Tus fragmentos son los correctos, pero el cristal dañado solo reconoce el orden de la señal original», y la tarjeta final dice «Tu orden también puede valer en español, pero el cristal esperaba: …». Aceptar órdenes alternativos de verdad necesitaría variantes en el puzzle (como en [[reconstruction]]); queda pendiente.
  - *Textos* (propuesta, en la voz de G3MM4; el cuervo lleva la Lengua Ancestral y el cristal está dañado): «El cuervo fija en verde los fragmentos que encajan. Los rojos no van ahí: muévelos.», «Además rescata un fragmento de la Lengua Ancestral y lo fija en su casilla.», estado «Descifrado incompleto · quedan N intentos» / «· último intento antes de perder la señal», y al final «El cristal no pudo fijar la señal».
- **2026-12-17** — **Línea de espera en el decodificador.** Mientras se genera el puzzle (o se espera al motor ocupado), el recuadro de la señal muestra el [[thinking-indicator]] «El cuervo desarma la señal en fragmentos» y el tablero vacío se atenúa a 0,3 (`SignalWaiting`, `WaitingDimmed`, `WaitingDimAlpha` en `TranslationGameUI.Exports.cs`). Se atenúa en vez de ocultar para que el tablero no salte al llegar el puzzle. La cabecera dice «Señal entrante» (con el motor ocupado, «· el cuervo atiende otro enlace»).
- **2026-12-17** — **El decodificador va encima de quien lo abre.** Capa 250: por encima de la ficha de inspección (240), el comunicador (60), la reconstrucción (70) y el interrogatorio (10); solo el panel de depuración (1000) queda encima. Su fondo cubre toda la pantalla y bloquea los clics (`mouse_filter = Stop`). Se eligió capa en vez de ocultar la ficha mientras se traduce: la ficha no se toca, el comentario de Marius sigue llegando debajo, y al cerrar el jugador vuelve exactamente a donde estaba, sin estado que restaurar. Las escenas de caso ya no fijan la capa del decodificador.
- **2026-12-17** — **Ninguna pantalla sin salida.** Al fallar (respuesta incorrecta o rastreo completado) la tarjeta de resultado ofrece REINTENTAR (el mismo puzzle, tablero nuevo, sin llamar al modelo), NUEVA SEÑAL y CERRAR. Tras acertar, NUEVA SEÑAL y CERRAR. Tras el rastreo no se enseña la solución, para que reintentar tenga sentido; tras una respuesta incorrecta sí (aprender es el objetivo). Las reglas están en Core (`TranslationDecoderRound`).
- **2026-12-17** — **Textos en español, señal en inglés.** El decodificador es una herramienta de G3MM4 (GDD §3, «logs de sistema»): título DECODIFICADOR, SEÑAL INTERCEPTADA, ARMA LA TRADUCCIÓN, FRAGMENTOS DISPONIBLES, DESCIFRAR, NUEVA SEÑAL, estado y resultados. La frase interceptada sigue en inglés. `MainPanel` está en el grupo `player_language`, así que ningún binder (tampoco el de otro decodificador en la escena) le pone «Traducir». Al abrirse suelta el foco del teclado, para que Enter no vuelva a pulsar el botón que lo abrió.
- **2026-12-17** — **Estilo del Lobby y del comunicador.** Marco turquesa de `ContenedoresDeColores` (`Rect2(52, 35, 981, 333)`, PPU 2), la señal en el marco dorado (`Rect2(53, 380, 980, 334)`), botones de `Botones.png` (turquesa, dorado, morado) con `ButtonColorTint` blanco (pulsado 0,82), `UIHoverScale` y `ButtonClickAudio`; Cinzel en títulos y botones, Rajdhani en el cuerpo. El contenido va en un `VBoxContainer` (`Layout`): la zona de respuesta (`AnswerArea`, un `MarginContainer` que apila casillas y fichas) crece con sus filas y empuja al banco hacia abajo, y `DecoderLayoutFrame` (padre del `Layout`) lo encoge si no cabe. Fichas y casillas (`WordTile.tscn`, `WordSlot.tscn`) son las mismas de [[reconstruction]], que hereda el estilo.

- **2026-12-17** — «Traducir» solo en el texto del mundo (inglés). La UI propia de G3MM4 (español, GDD §3) entra en el grupo `player_language` y el binder se salta su subárbol. Marcados: la raíz del [[detective-communicator]], el `LocationBanner` de `CaseHUD`, `HeaderFrame` y `ObjectiveBanner` de Case02/03 y la instrucción de [[reconstruction]]. Una UI nueva en español debe entrar en el grupo (receta en `CONTRIBUTING.md`).

- **2026-07-12** — Migrado de `GenerateStructuredAsync<TranslationPuzzle>` (Ollama `format:schema`) a **plaintext protocol** (`SOURCE=`/`TRANSLATION=`/`DISTRACTORS=` líneas + parser). El structured output nativo agrupó los tokens de forma inconsistente con `gemma4:e2b` (arrays con oraciones enteras en un elemento). El plaintext protocol es más robusto con modelos pequeños.
- **2026-07-12** — `Difficulty` y `TopicTag` vivían como enums anidados en `TranslationGameUI`. En Godot son enums de Core (`TranslationDifficulty`, `TranslationTopicTag`), porque el prompt builder de Core los necesita sin depender de la UI.

## Historia del port (diferencias con Unity)

- UI: prefab → escena (`TranslationUI.tscn`). El Slider es un `ProgressBar`, los Outline son bordes de `StyleBoxFlat`, espaciado y cursiva son `FontVariation`. `CanvasGroup` alpha/raycasts → `CanvasLayer.Visible`.
- Teclas: acciones `translation_new_puzzle` (T) y `ui_cancel`. Unity sondeaba el teclado en `Update`, así que un Escape cerraba todos los paneles abiertos; ahora cierra uno, y un `Control` con foco que consuma la tecla lo bloquea.
- La zona de respuesta y el banco conservan una altura mínima (una fila / dos filas); en Unity el ContentSizeFitter los colapsaba al vaciarse y no había dónde soltar la primera ficha.
- `WordTile`: el arrastre es una vista previa al 75 %; la ficha se oculta y reaparece si se suelta fuera. El auto-size de TMP está reimplementado en tamaños enteros 10–25 (TMP daba 18,8 donde ahora sale 18). En la zona de respuesta del prototipo Godot mantiene la palabra a 10 px; según el código de TMP, Unity probablemente mostraba la ficha en blanco.
- El botón Traducir es una escena instanciada (Unity lo construía por código); sus tintes son el ColorTint por defecto de uGUI (×0,96 hover, ×0,784 pulsado).
- Hasta el 2026-12-17 se mantenía un defecto de Unity: `ResultLabel` medía 200×50 con ajuste de línea y el título se partía en varias líneas («ENCRYP / TION / TRACED / - FAILED»). Se rehízo con el rediseño (ver post-mortem).
- `TranslationPuzzleTest` usa la acción `translation_new_puzzle` en vez de una tecla cruda.

## Post-mortems

> [!bug] Una ficha mal colocada no se podía llevar a su casilla (2026-12-17)
> **Síntoma (Angi):** con «Activa el escudo cinético antes de que comience el asalto» puso «el» donde no iba y después no pudo moverlo a la casilla correcta; se acabó el tiempo.
> **Causa raíz (un fallo y una carencia):** las casillas eran solo dibujo. Encima había una `WordDropZone` que empaquetaba las fichas en orden desde la primera casilla, así que soltar en la casilla 5 con las anteriores vacías la dejaba en la 1. Y el punto de inserción (`GetInsertIndex`) solo miraba la X: con 10 palabras la respuesta ocupa dos filas, y soltar en la segunda fila comparaba con los centros de la primera y metía la ficha en la primera fila (al principio, si se soltaba a la izquierda). No había forma de poner una ficha en la segunda fila salvo al final. Faltaba además el toque: solo se movía arrastrando.
> **Arreglo:** casillas reales (`WordSlot`, intercambio al soltar sobre una ocupada) y toque para devolver y colocar (ver «Decisiones vivas»). `WordDropZone.GetInsertIndex` lee la rejilla fila a fila, lo que arregla también la línea de respuesta de [[reconstruction]].
> **Verificado:** `DecoderFromCardCheck` contra Ollama, sin ventana y con ventana: con arrastres reales del ratón, ficha a la casilla equivocada → a la correcta, a una casilla ocupada desde el banco (la otra vuelve al banco), intercambio entre dos casillas, de vuelta al banco; clic en una ficha colocada y en una del banco; DESCIFRAR incompleto; fallo con pista (9 de 11 fijadas) y segundo fallo con una palabra revelada; acierto después; último fallo con la tarjeta; tiempo según la frase (82 s y 99 s en dos partidas). Capturas `decoder_tile_moved.png` y `decoder_hint.png`. **Sin verificar:** toque real en un teléfono (el clic emulado sí), Android, y arrastrar dentro de la segunda fila de la reconstrucción (el cálculo es el mismo).

> [!bug] Las fichas no correspondían a la frase (2026-12-17)
> **Síntoma:** al traducir el texto de una tarjeta («Two glasses, one unfinished appointment…»), el banco traía palabras de otra frase («Todo el personal táctico debe seguir…»), imposible de armar.
> **Causa raíz:** la plantilla «desde texto visible» ponía la frase como línea de salida `SOURCE=…` junto a una etiqueta de tema (`military`). `gemma4:e2b` a veces la sustituía por una frase inventada del tema (1 de cada 3 en la prueba con Ollama). El parser ignoraba ese `SOURCE=` y mostraba la frase pedida con la traducción de la inventada. Era el mismo fallo que ya se había corregido en la plantilla desde español.
> **Arreglo:** `DefaultFromSourceTemplate` tiene la misma forma que la de español: la frase va primero, etiquetada `English:`, sin tema y sin línea `SOURCE=` de salida (12 de 12 correctas contra Ollama). Además `TranslationPuzzleTextParser` lanza `FormatException` si el modelo devuelve un `SOURCE=` distinto del pedido, así que el requester reintenta en vez de enseñar un puzzle imposible.
> **Verificado:** tests nuevos del parser, `TranslationLiveCheck` y `DecoderFromCardCheck` contra Ollama. **Sin verificar:** LiteRT-LM en Android con el prompt nuevo.

> [!bug] Click en "Traducir" no mostraba nada (2026-07-12)
> Ver [[inference]] §Post-mortems — mismo bug, primer análisis. El fix defensivo vive en `TranslationCanvasVisibility` (en Unity `RepairContentTree()`, en `Awake` y antes de cada `SetVisible(true)`; en Godot, igual al mostrarse). Si un colaborador oculta `MainPanel` a mano en el editor, se vuelve a mostrar la próxima vez que se abra el decodificador.

> [!bug] ES→EN traducía otra frase inventada (2026-12-11)
> **Causa:** el primer prompt ES→EN copiaba la forma del EN→ES: la frase iba al final como `SOURCE=<frase>` dentro de la plantilla de salida, con un «Topic tag». `gemma4:e2b` lo tomó como hueco que rellenar y devolvió una frase militar sin relación («The reconnaissance team arrived at the meeting point.» para «¿Quién entró en la habitación 404?»).
> **Arreglo:** `DefaultFromSpanishTemplate` pone la frase primero, etiquetada `Spanish:`, sin tema, y solo pide `TRANSLATION=` y `DISTRACTORS=` (el parser ya toma el origen de la petición).
> **Verificado:** 6 de 6 traducciones correctas contra Ollama con dos frases, y la partida completa en Play Mode (HACKEAR → decodificar → la frase en inglés queda en el campo). El prompt EN→ES se probó igual y no tenía el fallo, así que no se tocó.

> [!bug] Una ficha «WORD» suelta en el centro del decodificador (2026-12-11)
> **Causa:** `TranslationCanvasVisibility.RepairContentTree()` reactiva todo el árbol del Canvas al mostrarse, y eso incluía `WordTile_Template`, la plantilla apagada que se clona por código.
> **Arreglo:** el recorrido salta los nodos cuyo nombre termina en `_Template`. De paso, las casillas de respuesta del prefab `PrototypeUI/TranslationUI` pasaron de 130×48 a 110×34, porque con más de 7 palabras la segunda fila tapaba «AVAILABLE TOKENS».
> **Verificado:** Play Mode en Case01Test, sin ficha suelta. No se probó la escena `TranslationTest` a mano.

> [!bug] El decodificador se abría detrás de la ficha y el rastreo dejaba al jugador sin salida (2026-12-17)
> **Síntomas (Angi):** «al darle traducir no quita la UI del frente»; «fallé la encriptación y se bloquea el juego».
> **Causa 1:** el decodificador estaba en la capa 1 (20 en Case01, 60 en los demás casos, como en Unity) y la ficha de inspección en la 240, así que «Traducir» sobre el texto de la ficha abría el decodificador debajo de ella. **Arreglo:** capa 250 en la escena del decodificador y fuera las capas de las escenas de caso. Escape se lee en `_ShortcutInput`, antes que cualquier `_UnhandledInput`, para que cierre el decodificador y no el panel de debajo (la reconstrucción también cierra con Escape y va después en el árbol).
> **Causa 2:** al agotarse el tiempo, `ResultPanel` tapaba todo el panel, botones incluidos, con «Reset required» y ningún botón; solo Escape cerraba, y nada lo decía. Además el título, en un rótulo de 200 px con ajuste de línea, salía partido en cuatro líneas. **Arreglo:** tarjeta de resultado con botones reales (REINTENTAR / NUEVA SEÑAL / CERRAR), ✕ en la cabecera (también sobre la tarjeta), título de una línea con `AutoSizeLabel`, y las reglas de qué se puede hacer en cada fase en Core con tests.
> **Verificado:** `DecoderFromCardCheck` (sin ventana y con ventana, contra Ollama): capa por encima de la ficha, fondo que bloquea, rastreo agotado con las tres salidas y título en una línea, reintento con el mismo puzzle, respuesta incorrecta con reintento, acierto sin reintento, CERRAR y Escape devuelven a la ficha intacta. Capturas antes y después a 1920×1080. **Sin verificar:** táctil y Android; abrirlo con el botón HACKEAR o con «Traducir» sobre un texto del interrogatorio no lo cubre ningún test (los tests de flujo no tocan el decodificador).

> [!bug] Cerrar no soltaba la petición, una petición fallida dejaba NUEVA SEÑAL apagada y las señales largas se salían del panel (2026-12-17, revisión de Fable)
> **Causa 1:** `Close()` cancelaba el token, pero `InferenceEngineCore.GenerateResponseAsync` es un `Task.Run` que solo mira el token antes de empezar, así que la respuesta llegaba igual y se jugaba con el decodificador oculto (el rastreo se agotaba sin que nadie lo viera y lanzaba `PuzzleChecked(false)`), y reabrir mientras corría mostraba el puzzle viejo en vez del texto pulsado. **Arreglo:** número de petición (la respuesta de una petición cerrada o sustituida se descarta), `TranslationDecoderRound.Abandon()` y `Start` solo desde `Loading`, y una petición en espera que arranca cuando el motor queda libre. El botón HACKEAR cierra con `Close()`. Lo de fondo (que el motor respete el token) es del sistema [[inference]].
> **Causa 2:** `ShowLoading` apagaba NUEVA SEÑAL y los dos `catch` solo cambiaban el estado. **Arreglo:** `ShowLoadFailed` en todos los caminos sin puzzle, con texto en español.
> **Causa 3:** el `VBoxContainer` sin límite crecía por arriba y por abajo pasadas unas 20 palabras: tapaba la cabecera y dejaba fichas bajo los botones, sin poder resolverse. **Arreglo:** `DecoderLayoutFrame`. `WordDropZone` calcula el punto de inserción con el rectángulo global (con escala) y la vista previa del arrastre lleva la escala de la ficha.
> **De paso:** `ButtonColorTint` no atenuaba un botón desactivado mientras su capa estaba oculta (un botón oculto no se dibuja y el tinte esperaba a su `Draw`); ahora se pone al día al mostrarse (`VisibilityChanged`). Se veía en DESCIFRAR apagado con aspecto de activo.
> **Verificado:** `DecoderFromCardCheck` contra Ollama, sin ventana y con ventana (captura `decoder_long_40.png`), y tests de Core de `Abandon`/`Start`. **Sin verificar:** táctil, Android, otras resoluciones.

## Referencias

- Código: [`godot/Game/Translation/`](../../godot/Game/Translation/), [`godot/Core/Translation/`](../../godot/Core/Translation/); tests en `godot/Tests/Translation/`
- Unity (solo en el historial de git, hasta `b339a14`): `Assets/G3MM4/Gameplay/Translation/`
- Diseño: [[GDD]] §5.4 (Translation Puzzle — comunicaciones interceptadas)
- Contrato LLM: [[inference]]
- Reglas de agentes: [[AGENTS-godot-base]] §3.3 (≤200 líneas), §2.2 (UI editable por diseñadores)
