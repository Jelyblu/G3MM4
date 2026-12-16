---
type: architecture
project: G3MM4
status: maintained
summary: Sistema de vocabulario — RuneShards son ScriptableObjects que representan cada palabra/frase inglés-español que el jugador descubre; alimentan interrogatorios, prompts y gating narrativo.
---

# Shards

## Propósito

Modela el vocabulario que G3MM4 acumula durante la investigación. Cada `RuneShard` es una palabra o frase con su traducción, categoría gramatical, tema, facción de origen y una descripción en universo. Los shards actúan como:

- **Datos de inventario** — el jugador los descubre al escanear objetos 2D.
- **Contexto para el LLM** — los shards descubiertos se inyectan en el prompt del NPC (ver [[interrogation]] §BuildCaseContext).
- **Gates narrativos** — `CaseData.RequiredShards[]` marca qué vocabulario necesita el jugador para "leer" ciertas escenas.
- **Módulos del loadout** — en el Lobby el jugador instala shards descubiertos dentro de un límite de RAM; los instalados (y sus sinergias) viajan al caso y se inyectan en el prompt del interrogatorio.

Encaja con el pilar del GDD §5.5: *"el equipo de G3MM4 no son armas sino conocimiento"*.

## Contrato público

- **`RuneShard`** ([Data/RuneShard.cs](../../Assets/G3MM4/Gameplay/Shards/Data/RuneShard.cs)) — ScriptableObject con `CreateAssetMenu`:
  ```csharp
  string ShardId;              // "case01_room", único
  string DisplayName;          // "ROOM"
  string AncestralWord;        // "ROOM" (el término del mundo, en inglés)
  string BajoDialecto;         // "habitación" o significado interno
  RuneShardCategory Category;  // Noun, Verb, Adjective, Adverb, Phrase,
                               // Connector, Protocol, Quantity...
  string GrammaticalForm;      // "noun" | "past_participle" | "quantity_phrase"...
  string Theme;                // "hotel-tech", "item", "protocol"...
  string Faction;              // "Order of Cenit-Script", "Crystal Bastion"
  string Description;          // Nota interna del vocabulario
  ```

- **Loadout** ([Runtime/](../../Assets/G3MM4/Gameplay/Shards/Runtime/), [Data/](../../Assets/G3MM4/Gameplay/Shards/Data/)):
  ```csharp
  // Data
  ShardLoadoutConfig   // SO: RamCapacity (6), coste por rareza (1/2/3), ShardSynergy[]
  ShardSynergy         // struct: SynergyId, Tag, MinEquipped, Title (es), PromptHint (en),
                       //   NpcFactions[], StartingCooperationBonus, PenaltyReduction
  RuneShardCatalog     // SO: todos los RuneShard; Find(runeId)
  // Runtime (clases puras, testeables)
  ShardLoadout         // TryEquip → Equipped | AlreadyEquipped | NotEnoughRam | NoShard; Unequip; LoadFrom; UsedRam/FreeRam
  ShardSynergyResolver // Resolve(equipped, synergies); Matches(shard, tag)
  ShardLoadoutSnapshot // copia congelada: Equipped + ActiveSynergies
  ShardLoadoutSession  // static Current: el Lobby lo fija al entrar a un caso; null si la escena se abre sola
  ShardSynergyEffectText // textos en español de los efectos para la UI interna
  ```
  Una sinergia coincide con un shard si su `Tag` es igual al `TopicTag` o al `FactionTag`, o es su prefijo antes de `-` (`corporate` cubre `corporate-legal` y `corporate-tech`). Sin distinguir mayúsculas.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `RuneShard` | ✅ | 75 líneas. `[CreateAssetMenu]`, campos `[SerializeField]` con accesores. |
| `RuneShardCategory` enum | ✅ | Cubre las categorías gramaticales del Caso 01. |
| Shards del Caso 01 (`Assets/Gemma/Data/RuneShards/Case01/`) | ✅ | ROOM, BOOKED, TWO GLASSES, WINE, SERVICE, CLEAN + otros — semilla por `InitialDataAssetCreator`. |
| Rareza (Común/Raro/Épico del GDD §5.5) | ✅ | Cuesta RAM (1/2/3) y paga más cuando G3MM4 usa la palabra en un interrogatorio (+3/+5/+8 % de cooperación, una vez por shard). Raros: SERVICE, hereby, be advised, undergo, side effect. Épicos: whereas, protocol delta. |
| Loadout con límite de RAM | ✅ | `ShardLoadout` + ventana "Módulos" en el Lobby. Guardado en `LobbyState.equippedShardIds`. Ver [[lobby]]. |
| Sinergias por tema | ✅ | 4 por defecto (`corporate`, `medical`, `hotel`, `street`) en `ShardLoadoutConfig.asset`. Cambian el prompt y, contra NPCs de las facciones que listan, suben la cooperación inicial y reducen lo que se pierde en un turno malo (ver [[interrogation]]). Aún no hay hackeo ni opciones de diálogo nuevas. |
| Sinergia con reconstrucción de escena (GDD §5.5, shards de gramática) | ⏳ | Pendiente: depende de la reconstrucción (PR aparte). |

## Consumidores

- **[[cases]]** vía `RuneShardInventory.Discover(shard)` y `CaseData.AvailableShards[]/RequiredShards[]`.
- **[[interrogation]]** vía `InterrogationPromptBuilder.BuildCaseContext` — inyecta shards descubiertos y requeridos en el prompt como líneas `- WORD (dialecto): descripción`.
- **[[cases]] → Room404SceneController** vía `Room404TextBuilder.AppendDiscoveredShards`.

## Dependencias

- **Hacia arriba**: [[cases]], [[interrogation]] Runtime.
- **Hacia abajo**: solo UnityEngine.
- **Terceros**: ninguno.

## Decisiones vivas

- **2026-07-12** — `RuneShard` es un solo ScriptableObject con múltiples campos textuales en vez de una jerarquía por tipo gramatical. Razón: los tipos son ortogonales al comportamiento — el LLM lee todos los campos como contexto. Una jerarquía introduciría acoplamiento innecesario.
- **2026-07-12** — Namespace propio (`G3MM4.Gameplay.Shards.Data`) en vez de meterlo en `Interrogation.Data` o `Cases.Data`. Razón: los shards son consumidos por múltiples sistemas — no pertenecen a ninguno.

- **2026-12-11** — Efectos de juego del loadout (no solo prompt). Las sinergias actúan por facción del NPC (`NPCProfile.FactionTag`, coincidencia exacta) porque los tags de facción de los NPCs no siguen los temas de los shards. Las bajas de cooperación no se acumulan entre sinergias: aplica la mayor. El bono por usar una palabra solo cuenta si el turno no restó tensión, para premiar el uso correcto y no repetir palabras al azar. Re-ejecutar *Seed Shard Loadout* agrega estos efectos a configs viejas sin tocar lo editado.

## Deuda / próximos pasos

- **Efectos mecánicos de las sinergias** — hoy solo agregan una línea al prompt. Falta que `corporate` facilite hackeos y `street` abra opciones de diálogo (GDD §5.5).
- **Rarezas en los datos** — decidir qué shards son Raro/Épico.
- **El caso no usa aún "equipado" fuera del interrogatorio** — `RuneShardInventory` sigue siendo plano dentro del caso.

- **2026-12-10** — El loadout vive en el Lobby y se pasa al caso con un `static ShardLoadoutSession` (no con un componente persistente). Razón: las escenas de caso deben seguir funcionando solas; si `Current` es null, el prompt queda igual que antes.
- **2026-12-10** — Solo se pueden instalar shards ya descubiertos (`LobbyState.discoveredShardIds`). `LobbyState.SetEquippedShards` filtra ids no descubiertos o repetidos.

## Referencias

- Código: [`Assets/G3MM4/Gameplay/Shards/Data/`](../../Assets/G3MM4/Gameplay/Shards/Data/), [`Shards/Runtime/`](../../Assets/G3MM4/Gameplay/Shards/Runtime/)
- Editor: `G3MM4/Data/Seed Shard Loadout` ([ShardLoadoutSeeder.cs](../../Assets/G3MM4/Editor/Shards/ShardLoadoutSeeder.cs)) → `Assets/Gemma/Data/Shards/RuneShardCatalog.asset` + `ShardLoadoutConfig.asset`
- Tests: `ShardLoadoutTests`, `ShardSynergyResolverTests`, `InterrogationLoadoutContextTests`
- Datos activos: `Assets/Gemma/Data/RuneShards/Case01/*.asset`
- Diseño: [[GDD]] §5.5 (Data Shards/Loadout), [[TDD]] §4.4 (Rune Shards)
- Consumidores: [[cases]], [[interrogation]]
