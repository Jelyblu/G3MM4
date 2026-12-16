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

- **`InterrogationGameUI`** — MonoBehaviour ancla. Entrada externa: `BeginInterrogation(NPCProfile npc)` para lanzar un encuentro. Eventos: `InterrogationSucceeded`, `InterrogationFailed`, `InterrogationClosed(profile, succeeded)`.
- **`InterrogationResponse`** — DTO estructurado (`npc_dialogue`, `tension_level` [−1, 1], `grammar_feedback`). Ver [`InterrogationResponse.cs`](../../Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationResponse.cs).
- **`InterrogationTurnContext`** — snapshot inmutable del turno pasado al prompt builder. Perfila explícitamente todas las dependencias que el prompt necesita.

## Arquitectura interna

```
UI (Runtime/UI/)                          Domain (Runtime/)
─────────────────────────────             ──────────────────────────────
InterrogationGameUI (544 lines)           InterrogationTurnContext (struct)
  └── coordinates:                          └── snapshot for prompt building
      ├── InterrogationChatView            InterrogationPromptBuilder (static)
      │     └── bubbles + scroll             └── Build(ctx) — assembles full prompt
      ├── InterrogationCooperationBar        └── delegates Eidolon arc to →
      │     └── slider + tri-color ramp    EidolonNarrativeDirectives (static)
      ├── ChatBubble (prefab)                 └── keyword classifier for Room 404
      └── HelpTokenTile (prefab)                  storyline: PlayerIdentity,
                                                  Vesper, Identity, CoverStory,
                                                  Cheating, Protection, Threat
                                          InterrogationGrammarFilter (static)
                                            └── discards meta-commentary in
                                                grammar_feedback (small models
                                                sometimes praise NPC tone
                                                instead of correcting player)
```

## DTOs consumidos

- Del sistema Cases: `CaseController`, `CaseRuntimeState`, `CaseData`, `CaseObjective`.
- Del sistema Interrogation.Data: `NPCProfile`, `NPCRole`, `HelpToken`.
- Del sistema Shards: `RuneShard`, `RuneShardInventory`.

## Dependencias

- **Hacia arriba**: [[cases]] (`CaseInterrogationBinder` conecta victoria/derrota con progreso de objetivos de tipo `InterrogateNpc`).
- **Hacia abajo**: [[inference]] vía `IInferenceEngine.GenerateStructuredAsync<InterrogationResponse>`; [[cases]] para contexto de caso; sistema de shards para vocabulario descubierto.
- **Terceros**: TextMeshPro, UnityEngine.UI (Slider, ScrollRect, Button).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `InterrogationGameUI` | ✅ | **544 líneas** tras split (era 1321). Sigue por encima del ≤200 de AGENTS §3.3 — próxima iteración: extraer `InterrogationSessionResetter` (~40 líneas) e `InterrogationStatusPresenter` (~30 líneas). |
| `InterrogationTurnContext` | ✅ | Struct inmutable. Constructor de 10 argumentos con `ShardLoadoutSnapshot Loadout`; el de 9 se mantiene (pasa `null`). |
| `InterrogationLoadoutContext` | ✅ | Agrega al prompt los módulos instalados en el Lobby y las pistas de sinergias activas. Devuelve "" sin loadout, así que una escena abierta sola produce el mismo prompt que antes. Ver [[shards]]. |
| `InterrogationLoadoutEffects` | ✅ | Números del loadout por encuentro: cooperación inicial + bono de sinergias de la facción del NPC, pérdidas suavizadas y bono por usar palabras equipadas (por rareza, una vez por shard, solo en turnos sin tensión negativa). Mensajes en español en el chat (`-- MÓDULOS ACTIVOS --`, `-- MÓDULO USADO --`). Sin loadout no cambia nada. |
| `InterrogationPromptBuilder` | ✅ | 203 líneas. Cabe justo — usa `StringBuilder` para eficiencia. |
| `EidolonNarrativeDirectives` | ✅ | 170 líneas. Todo el arco Room 404 aislado aquí. |
| `InterrogationGrammarFilter` | ✅ | 58 líneas. Meta-commentary detection. |
| `InterrogationChatView` | ✅ | 76 líneas. Instancia burbujas + fuerza rebuild + scroll. |
| `InterrogationCooperationBar` | ✅ | 51 líneas. Tri-color ramp. |
| `ChatBubble`, `HelpTokenTile` | ✅ | UI atómica reutilizable. |
| Session reset con guardrails | ✅ | En `InterrogationGameUI.TryResetModelSessionForEncounter`. |
| Streaming token-a-token | ⏳ | Actualmente espera respuesta completa vía `GenerateStructuredAsync`. Podría usar `GenerateResponseStreaming` + parse incremental para respuestas más largas. |
| Memoria conversacional persistente | ⏳ | Historia se limita a últimos 6 turnos (`RecentHistoryTurns`); no hay estado entre encuentros. |
| Prompts como PromptAsset | ✅ | `NPCProfile._systemPromptAsset` override el legacy `_systemPrompt` string. Aegis-7 y Eidolon-404 tienen assets asignados (`Assets/Gemma/Data/Prompts/Interrogation/`). Sub-prompts (instrucciones fijas, cooperation lines, arc directives) siguen en código — ver [[prompts]]. |
| Cleanup de suscripciones | ✅ | `OnDestroy` remueve `onClick` de send/stop buttons — evita leak si Button sobrevive al MonoBehaviour. |
| Niveles de dificultad (Fácil / Medio / Difícil) | ✅ | `InterrogationAssistController` en el `AssistPanel` del Canvas. Lee `InterrogationDifficultySession` (lo pone el Lobby al entrar al caso; sin Lobby usa `_difficultyWhenNoLobby`, por defecto Difícil). **Fácil**: tras cada turno pide a Gemma tres frases (`GOOD=`/`WRONG1=`/`WRONG2=`: una buena, una con un error gramatical y una con mala táctica), las baraja y al tocar una se envía. **Medio**: pide `WORDS=` (10 palabras) y les suma las básicas de `_alwaysIncludedWords`; el campo queda en solo lectura y se arma la frase tocando fichas, con BORRAR para quitar la última. **Difícil**: chat libre, igual que antes. Prompts en `InterrogationAssistPromptBuilder` (texto plano, no JSON, por la misma razón que la traducción), parser tolerante en `InterrogationAssistParser`, reintento en `InterrogationAssistRequester`. Si la ayuda falla, se desbloquea la escritura. En Difícil el panel se oculta y el chat recupera su altura (`_chatBottomWithoutAssist`), así que la sala queda como siempre. Estilo copiado de lo que ya hay en la sala (Angi, 11-dic: «que tenga el estilo del resto del juego»): etiqueta como `// AVAILABLE TOKENS`, panel como `TokensPanel`, frases con la receta de las fichas de ayuda (placa oscura y barra de color a la izquierda), BORRAR copiado de STOP y HACKEAR copiado de SEND con el marco morado de `Botones.png`. Lo construye `InterrogationAssistStyle`; volver a pasar el menú reemplaza la versión anterior. |
| Hackeo ES→EN (botón HACKEAR) | ✅ | `InterrogationHackButton` en el `InputBar`. El jugador escribe en español, el botón abre el decodificador ([[translation]]) en dirección `SpanishToEnglish` y, si lo resuelve, deja la frase en inglés en el campo, lista para enviar. Gratis e ilimitado a propósito. Si falla, ve la solución y puede volver a pulsar. EN→ES ya lo daba el botón «Traducir» al pasar sobre cualquier texto del mundo. |
| Ganchos públicos de `InterrogationGameUI` | ✅ | `EncounterStarted`, `TurnFinished` (se lanza siempre al acabar un turno, haya respuesta o error), `SubmitPlayerLine`, `ConversationHistory`, `InputField`, `Engine`. Son lo único que usa la ayuda; no hay otra lógica nueva dentro de la clase. |
| UI generada por prefabs, no código | 🔴 | `InterrogationUISetup` construye todo con `new GameObject`. Viola AGENTS §2.2 — refactor pendiente. |

## Decisiones vivas

- **2026-07-12** — Arco Eidolon-404 aislado en `EidolonNarrativeDirectives`. Razón: el arco Room 404 tiene vocabulario específico (Vesper, Silas, deletion, Order, illegal companion AI) que solo aplica a un NPC. Meterlo en el builder genérico haría el prompt de NPCs normales confuso.
- **2026-07-12** — Prompt builder es **static + snapshot-driven** (`InterrogationTurnContext`). Alternativa considerada: builder-como-clase-viva con estado mutable. Descartada porque el prompt es puro output de sus inputs y la testabilidad manda.
- **2026-07-12** — `grammar_feedback` pasa por `InterrogationGrammarFilter.ForDisplay(...)` antes de mostrarse. Modelos pequeños (`gemma4:e2b`) a veces usan el campo para elogiar el tono del NPC en lugar de corregir gramática del jugador. El filtro busca vocabulario meta ("the response conveys", "character profile", etc.) y descarta.

- **2026-12-11** — Dificultad global elegida en el Lobby (Angi). Fácil = elegir entre 3 frases generadas por Gemma, Medio = banco de palabras, Difícil = chat libre. La ayuda comparte el motor del interrogatorio y espera a que esté libre: así no hace falta una segunda conexión a Ollama. Las escenas se montan con **G3MM4/UI/Add Interrogation Assist + Hack (safe)**, y los constructores de Case02/03 lo llaman solos.

## Post-mortems

> [!bug] Room404EidolonSession.Subscribe leaked handlers cada "Talk to Eidolon" (2026-07-13)
> **Causa raíz:** el refactor de `Room404SceneController` a `Room404EidolonSession` cambió una suscripción por *method-group* (`ui.InterrogationClosed += HandleClosed`) a una suscripción por *lambda con closure*. El código intentaba desuscribir con `-= (npc, ok) => HandleClosed(npc, caseController)` antes de reasignar `_cachedCloseHandler`, pero cada lambda es un closure fresco con Target distinto — la delegate equality falla y el `-=` es no-op. Al sobrescribir `_cachedCloseHandler` se orfanaba el handler previo sin manera de quitarlo.
> **Manifestación:** Player entra a Room 404 → `OnEnable` Subscribe → H1 attached. Player click "Talk to Eidolon" → `BeginConversation` → Subscribe otra vez → H2 attached, H1 leaked. Al cerrar interrogatorio, `InterrogationClosed` dispara ambos: `Refresh()` corre 2×. Cada click adicional agrega otro handler leak que pinning `Room404EidolonSession` + `CaseController` hasta que el scene unload.
> **Fix:** llamar `Unsubscribe()` al principio de `Subscribe` — usa el `_cachedCloseHandler` (única referencia estable) para hacer `-=` correctamente, luego crea el nuevo closure y suscribe. Ahora la re-suscripción es idempotente.
> **Descubierto por:** workflow adversarial (w1us715v0) — detectado por dimensiones event-cleanup Y correctness independientemente, verificado por 2 refutadores distintos.
> **Lección:** al refactorizar suscripción por method-group a lambda-con-closure, siempre mantener el handle cacheado y desuscribir explícitamente antes de reasignar. `-=` con closure fresh siempre es no-op.

## Referencias

- Código: [`Assets/G3MM4/Gameplay/Interrogation/`](../../Assets/G3MM4/Gameplay/Interrogation/)
- Diseño: [[GDD]] §3.1 (Interrogatorios), §5.1 (duelo dialectal)
- Contrato LLM: [[inference]]
- Progresión de caso: [[cases]]
- Reglas de agentes: [[AGENTS-unity-base]] §3.3 (≤200), §2.2 (UI en prefabs)
