---
type: architecture
project: G3MM4
status: maintained
summary: Duelo dialectal — el jugador negocia con un NPC en inglés vía LLM; cada turno mueve la barra de cooperación hasta cerrar el encuentro con éxito o fracaso.
---

# Interrogation

## Propósito

Mecánica estrella del GDD §3.1 y §5.1: G3MM4 conversa con un NPC en inglés y su elección de vocabulario/gramática mueve una barra de cooperación (−1 = hostilidad total, +1 = plena confianza). El LLM devuelve JSON estructurado con diálogo del NPC, delta de tensión y corrección gramatical opcional. El sistema entrelaza contexto del caso activo (`CaseController`), vocabulario descubierto (`RuneShard`), y perfil del NPC (`NPCProfile`) en cada prompt.

## Contrato público

- **`InterrogationGameUI`** ([`godot/Game/Interrogation/UI/InterrogationGameUI.cs`](../../godot/Game/Interrogation/UI/InterrogationGameUI.cs) + `.Turn.cs`, `.Wiring.cs`) — `CanvasLayer` raíz de `godot/Scenes/UI/InterrogationUI.tscn` (y de la variante `Scenes/UI/PrototypeUI/InterrogationUI.tscn`); su `UiRoot` es el control `Canvas`. Las escenas de caso la usan a través de `Scenes/System/InferenceEngine.tscn` (motor + UI + `CaseInterrogationBinder`). El área de ayuda por dificultad (`AssistArea`, script `InterrogationAssistController`) y el botón HACKEAR (`InterrogationHackButton`) son subescenas propias, `Scenes/UI/Interrogation/InterrogationAssistArea.tscn` e `InterrogationHackButton.tscn`, instanciadas una sola vez dentro de `InterrogationUI.tscn` con su `Interrogation` ya cableado; hasta el 2026-12-17 cada escena de caso añadía esos 25 nodos a mano. La escena del caso solo cablea `HackButton.Decoder` (override con `[editable]`, ver [[cases]] «Escenas instanciadas y guardado del editor»). Al unificarlas, el `DeleteWordButton` del Caso 02 pasó de `grow_horizontal = 2` a `0` (tiene offsets fijos, no se nota), y los `ColorTint` de `< BORRAR` y HACKEAR llevan su `Button` cableado (`..`), como los tenía el Caso 02. Entrada externa: `BeginInterrogation(NPCProfile npc)` para lanzar un encuentro. Eventos: `InterrogationSucceeded`, `InterrogationFailed`, `InterrogationClosed(profile, succeeded)`.
- **`InterrogationResponse`** — DTO estructurado (`npc_dialogue`, `tension_level` [−1, 1], `grammar_feedback`). Ver [`InterrogationResponse.cs`](../../godot/Core/Interrogation/InterrogationResponse.cs) (esquema JSON copiado byte a byte).
- **`InterrogationTurnContext`** (Core) — snapshot inmutable del turno pasado al prompt builder. Perfila explícitamente todas las dependencias que el prompt necesita: `ICaseData`, `CaseRuntimeState` y `RuneShardInventory` en lugar del `CaseController`.

## Arquitectura interna

```
UI (godot/Game/Interrogation/UI/)        Domain (godot/Core/Interrogation/)
─────────────────────────────             ──────────────────────────────
InterrogationGameUI (5 partials, ≤187 l.)  InterrogationTurnContext (struct)
  └── coordinates:                          └── snapshot for prompt building
      ├── InterrogationChatView            InterrogationPromptBuilder (static)
      │     └── bubbles + scroll             └── Build(ctx) — assembles full prompt
      ├── InterrogationCooperationBar        └── delegates Eidolon arc to →
      │     └── slider + tri-color ramp    EidolonNarrativeDirectives (static)
      ├── ChatBubble (ChatBubble.tscn)        └── keyword classifier for Room 404
      └── HelpTokenTile (HelpTokenTile.tscn)                  storyline: PlayerIdentity,
                                                  Vesper, Identity, CoverStory,
                                                  Cheating, Protection, Threat
                                          InterrogationGrammarFilter (static)
                                            └── discards meta-commentary in
                                                grammar_feedback (small models
                                                sometimes praise NPC tone
                                                instead of correcting player)
```

## DTOs consumidos

- Del sistema Cases: `ICaseData`, `CaseRuntimeState`, `CaseObjective` (Core); `CaseController` solo en los nodos.
- Del sistema Interrogation: `INpcProfile`/`NPCProfile`, `NPCRole`, `IHelpToken`/`HelpToken`.
- Del sistema Shards: `IRuneShard`, `RuneShardInventory`, `ShardLoadoutSnapshot`.

## Dependencias

- **Hacia arriba**: [[cases]] (`CaseInterrogationBinder` conecta victoria/derrota con progreso de objetivos de tipo `InterrogateNpc`).
- **Hacia abajo**: [[inference]] vía `IInferenceEngine.GenerateStructuredAsync<InterrogationResponse>`; [[cases]] para contexto de caso; sistema de shards para vocabulario descubierto.
- **Terceros**: solo Godot (`LineEdit`, `ScrollContainer`, `Button`; la barra es `CooperationSlider`).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `InterrogationGameUI` | ✅ | Partida en `InterrogationGameUI.cs` (185), `.Turn.cs` (187), `.Wiring.cs` (90), `.Settings.cs` (74) y `.Controls.cs` (48). La línea de estado de la cabecera queda vacía mientras el NPC piensa: la espera la cuenta `ReplyWaiting` en el chat, con su nombre y en español (antes decía «NPC is thinking...»). Reiniciar el encuentro suelta la petición en curso (`_cts = null`), y `OnSend` no toca el chat nuevo si su petición ya no es la actual. `InterrogationSessionResetter` (Core) e `InterrogationStatusPresenter` (texto en Core `InterrogationStatusText`, con tests) ya están extraídos. Prueba en vivo: `Scenes/Test/InterrogationLiveCheck.tscn` (dos turnos por SEND, sale con 0 si ambos se parsean y mueven la barra). |
| `InterrogationTurnContext` | ✅ | Struct inmutable. Constructor de 10 argumentos con `ShardLoadoutSnapshot Loadout`; el de 9 se mantiene (pasa `null`). |
| `InterrogationLoadoutContext` | ✅ | Agrega al prompt los módulos instalados en el Lobby y las pistas de sinergias activas. Devuelve "" sin loadout, así que una escena abierta sola produce el mismo prompt que antes. Ver [[shards]]. |
| `InterrogationLoadoutEffects` | ✅ | Números del loadout por encuentro: cooperación inicial + bono de sinergias de la facción del NPC, pérdidas suavizadas y bono por usar palabras equipadas (por rareza, una vez por shard, solo en turnos sin tensión negativa). Mensajes en español en el chat (`-- MÓDULOS ACTIVOS --`, `-- MÓDULO USADO --`). Sin loadout no cambia nada. |
| `InterrogationPromptBuilder` | ✅ | Core, 198 líneas. Tests dorados (`InterrogationPromptGoldenTests`) con el texto esperado escrito a mano. |
| `EidolonNarrativeDirectives` | ✅ | 170 líneas. Todo el arco Room 404 aislado aquí. |
| `InterrogationGrammarFilter` | ✅ | 58 líneas. Meta-commentary detection. |
| `InterrogationChatView` | ✅ | 90 líneas. Instancia burbujas, baja el scroll cuando la barra ya tiene su rango y mueve la línea de espera ([[thinking-indicator]]) bajo la última burbuja. |
| Espera de la respuesta | ✅ | Mientras llega la respuesta estructurada del NPC, `ReplyWaiting` (un [[thinking-indicator]] dentro de `Content`) dice «{NAME} sopesa qué decirte · el cuervo escucha» bajo la última burbuja. `InterrogationChatView.ShowPending`/`HidePending`; se oculta también con STOP, al salir y en error. La ayuda (Fácil/Medio) muestra `AssistWaiting` en el sitio de las opciones: «Tu cristal de memoria rebusca en la Lengua Ancestral», ya desde que espera a que el motor quede libre; mientras tanto la cabecera dice solo «// AYUDA». Los textos de la cabecera son exports del `InterrogationAssistController` (grupo *Texts*). Los flow tests comprueban que la línea se va tras cada turno. |
| `InterrogationCooperationBar` | ✅ | Tri-color ramp sobre `CooperationSlider`. |
| `ChatBubble`, `HelpTokenTile` | ✅ | UI atómica reutilizable. |
| Session reset con guardrails | ✅ | `InterrogationSessionResetter` (Core). |
| Streaming token-a-token | ⏳ | Actualmente espera respuesta completa vía `GenerateStructuredAsync`. Podría usar `GenerateResponseStreaming` + parse incremental para respuestas más largas. |
| Memoria conversacional persistente | ⏳ | Historia se limita a últimos 6 turnos (`RecentHistoryTurns`); no hay estado entre encuentros. |
| Prompts como PromptAsset | ✅ | `NPCProfile.SystemPromptAsset` override el legacy `LegacySystemPrompt`. Aegis-7, Eidolon-404 y los NPCs de Case02/03 tienen prompt asignado (`godot/Data/Prompts/Interrogation/`). Sub-prompts (instrucciones fijas, cooperation lines, arc directives) siguen en código — ver [[prompts]]. |
| Cleanup de suscripciones | ✅ | Señales y eventos conectados en `_EnterTree` y desconectados en `_ExitTree`. |
| Niveles de dificultad (Fácil / Medio / Difícil) | ✅ | `InterrogationAssistController` en el `AssistPanel` del Canvas. Lee `InterrogationDifficultySession` (lo pone el Lobby al entrar al caso; sin Lobby usa `DifficultyWhenNoLobby`, por defecto Difícil). **Fácil**: tras cada turno pide a Gemma tres frases (`GOOD=`/`WRONG1=`/`WRONG2=`: una buena, una con un error gramatical y una con mala táctica), las baraja y al tocar una se envía. **Medio**: pide `WORDS=` (10 palabras) y les suma las básicas de `AlwaysIncludedWords`; el campo queda en solo lectura y se arma la frase tocando fichas, con BORRAR para quitar la última. **Difícil**: chat libre, igual que antes. Prompts en `InterrogationAssistPromptBuilder` (texto plano, no JSON, por la misma razón que la traducción), parser tolerante en `InterrogationAssistParser`, reintento en `InterrogationAssistRequester`. Si la ayuda falla, se desbloquea la escritura. En Difícil el panel se oculta y el chat recupera su altura (`ChatBottomWithoutAssist`), así que la sala queda como siempre. Estilo copiado de lo que ya hay en la sala, para que tenga el del resto del juego: etiqueta como `// AVAILABLE TOKENS`, panel como `TokensPanel`, frases con la receta de las fichas de ayuda (placa oscura y barra de color a la izquierda), BORRAR copiado de STOP y HACKEAR copiado de SEND con el marco morado de `Botones.png`. El `AssistArea` y el `HackButton` son subescenas instanciadas dentro de `InterrogationUI.tscn`. Fácil y Medio no se han ejecutado en vivo. |
| Hackeo ES→EN (botón HACKEAR) | ✅ | `InterrogationHackButton` en el `InputBar`. El jugador escribe en español, el botón abre el decodificador ([[translation]]) en dirección `SpanishToEnglish` y, si lo resuelve, deja la frase en inglés en el campo, lista para enviar. Gratis e ilimitado a propósito. Si falla, ve la solución y puede reintentar en el propio decodificador o volver a pulsar. EN→ES ya lo daba el botón «Traducir» al pasar sobre cualquier texto del mundo. |
| Ganchos públicos de `InterrogationGameUI` | ✅ | `EncounterStarted`, `TurnFinished` (se lanza siempre al acabar un turno, haya respuesta o error), `SubmitPlayerLine`, `ConversationHistory`, `InputField`, `Engine`. Son lo único que usa la ayuda; no hay otra lógica nueva dentro de la clase. |
| UI como escena, no código | ✅ | `InterrogationUI.tscn` es una escena real. |

## Decisiones vivas

- **2026-07-12** — Arco Eidolon-404 aislado en `EidolonNarrativeDirectives`. Razón: el arco Room 404 tiene vocabulario específico (Vesper, Silas, deletion, Order, illegal companion AI) que solo aplica a un NPC. Meterlo en el builder genérico haría el prompt de NPCs normales confuso.
- **2026-07-12** — Prompt builder es **static + snapshot-driven** (`InterrogationTurnContext`). Alternativa considerada: builder-como-clase-viva con estado mutable. Descartada porque el prompt es puro output de sus inputs y la testabilidad manda.
- **2026-07-12** — `grammar_feedback` pasa por `InterrogationGrammarFilter.ForDisplay(...)` antes de mostrarse. Modelos pequeños (`gemma4:e2b`) a veces usan el campo para elogiar el tono del NPC en lugar de corregir gramática del jugador. El filtro busca vocabulario meta ("the response conveys", "character profile", etc.) y descarta.

- **2026-12-11** — Dificultad global elegida en el Lobby. Fácil = elegir entre 3 frases generadas por Gemma, Medio = banco de palabras, Difícil = chat libre. La ayuda comparte el motor del interrogatorio y espera a que esté libre: así no hace falta una segunda conexión a Ollama. Ya viene en las escenas de caso.

## Detalles de comportamiento

- La UI es una escena (`InterrogationUI.tscn`, raíz `CanvasLayer`).
- El campo de texto es un `LineEdit`: Enter envía por `text_submitted`; el modo solo lectura de la dificultad Medio es `Editable = false`.
- **Voces (2026-12-18):** cada burbuja se marca con la voz de quien la dice para el botón «Escuchar» ([[speech]]): `// NPC` con `NpcProfile.Voice`, `// YOU` y `// GRAMMAR` en inglés con el export `PlayerVoice` (G3MM4, `Data/Speech/G3MM4Voice.tres`, cableado en las dos `InterrogationUI.tscn`; obligatorio, `RequiredWire`). Lo decide `InterrogationGameUI.VoiceFor` y lo aplica `InterrogationChatView.VoiceOf` al crear la burbuja. Las líneas de sistema en español (`InterrogationLoadoutEffects.StartMessage`/`UsageMessage` y el aviso de espera del modelo) se añaden con `playerLanguage: true`: la burbuja entra en `player_language` y no lleva voz, «Traducir» ni «Escuchar» (GDD §3). `Case01FlowTest` lo comprueba sobre el chat real.
- `InterrogationTurnContext` lleva `ICaseData`, `CaseRuntimeState` y `RuneShardInventory` en vez del `CaseController`, así que el builder se prueba sin motor.
- `InterrogationAssistController` sigue la visibilidad del nodo en el árbol.
- `InterrogationHackButton` recibe el decodificador por su export `Decoder`, cableado en cada escena. Si falta, avisa una vez (`RequiredWire`, ver [[cases]]).
- `InterrogationDifficultySession.Clear()` reinicia la dificultad de la sesión.
- `InterrogationTest` (escena `Scenes/Test/InterrogationTest.tscn`) lee su tecla por `_UnhandledInput`, no sondeando.
- Los saltos de línea de los prompts son `'\n'` en todas las plataformas.
- **Teclado en pantalla (2026-12-17):** un `KeyboardAvoider` (hijo de la raíz de `InterrogationUI.tscn`, con `Target = Canvas/MainPanel` y `Field = …/InputField`) sube el panel entero lo justo para que el campo quede 16 px por encima del teclado del teléfono, y lo baja cuando el teclado se va. Se sube el panel y no solo la barra para que la última línea del NPC siga a la vista justo encima del campo; la cabecera queda fuera de pantalla mientras tanto. A 1920×1080 con el teclado al 45 % sube 391 px (campo de y 926–969 a 535–578). Ver [[mobile-sim]]. Sin probar en un teléfono; según el código de Godot, en Android el teclado se superpone y la altura llega en píxeles de pantalla (detalle en [[mobile-sim]]).

## Post-mortems

> [!bug] Room404EidolonSession.Subscribe leaked handlers cada "Talk to Eidolon" (2026-07-13)
> **Causa raíz:** el refactor de `Room404SceneController` a `Room404EidolonSession` cambió una suscripción por *method-group* (`ui.InterrogationClosed += HandleClosed`) a una suscripción por *lambda con closure*. El código intentaba desuscribir con `-= (npc, ok) => HandleClosed(npc, caseController)` antes de reasignar `_cachedCloseHandler`, pero cada lambda es un closure fresco con Target distinto — la delegate equality falla y el `-=` es no-op. Al sobrescribir `_cachedCloseHandler` se orfanaba el handler previo sin manera de quitarlo.
> **Manifestación:** Player entra a Room 404 → `_EnterTree` Subscribe → H1 attached. Player click "Talk to Eidolon" → `BeginConversation` → Subscribe otra vez → H2 attached, H1 leaked. Al cerrar interrogatorio, `InterrogationClosed` dispara ambos: `Refresh()` corre 2×. Cada click adicional agrega otro handler leak que pinning `Room404EidolonSession` + `CaseController` hasta que el scene unload.
> **Fix:** llamar `Unsubscribe()` al principio de `Subscribe` — usa el `_cachedCloseHandler` (única referencia estable) para hacer `-=` correctamente, luego crea el nuevo closure y suscribe. Ahora la re-suscripción es idempotente.
> **Descubierto por:** workflow adversarial (w1us715v0) — detectado por dimensiones event-cleanup Y correctness independientemente, verificado por 2 refutadores distintos.
> **Lección:** al refactorizar suscripción por method-group a lambda-con-closure, siempre mantener el handle cacheado y desuscribir explícitamente antes de reasignar. `-=` con closure fresh siempre es no-op.

## Referencias

- Código: [`godot/Game/Interrogation/`](../../godot/Game/Interrogation/), [`godot/Core/Interrogation/`](../../godot/Core/Interrogation/); tests en `godot/Tests/Interrogation/`
- Diseño: [[GDD]] §3.1 (Interrogatorios), §5.1 (duelo dialectal)
- Contrato LLM: [[inference]]
- Progresión de caso: [[cases]]
- Reglas de agentes: [[AGENTS-godot-base]] §3.3 (≤200), §2.2 (UI en escenas)
