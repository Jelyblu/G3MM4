---
type: index
project: G3MM4
status: maintained
summary: Punto de entrada a toda la documentación del proyecto — diseño, arquitectura, lore y sistemas.
---

# Documentación de G3MM4

Este directorio contiene **toda la documentación viva** del proyecto: diseño de juego, arquitectura técnica, lore de mundo y estado de cada sistema. Está organizada para que cualquier colaborador (humano o agente) pueda orientarse sin releer todo el código.

## Mapa

| Ruta | Qué contiene | Cuándo consultar |
|---|---|---|
| [`GDD.md`](GDD.md) | Game Design Document — visión de juego, mecánicas, principios de diseño | Antes de proponer una feature nueva o cambiar el bucle principal |
| [`TDD.md`](TDD.md) | Technical Design Document — arquitectura general, módulos, roadmap técnico | Antes de tocar la arquitectura, mover carpetas, o cambiar la capa de inferencia |
| [`AGENTS-unity-base.md`](AGENTS-unity-base.md) | Reglas de comportamiento para agentes de IA en Unity | Todo agente lo lee **antes** de escribir código |
| [`flujo-unity-cli.md`](flujo-unity-cli.md) | Unity CLI y MCP oficiales: abrir, compilar, tests, menús, Play Mode desde la terminal | Antes de automatizar algo del Editor o al configurar un agente |
| [`CONTRIBUTING.md`](CONTRIBUTING.md) | Cómo añadir NPCs / shards / casos / prompts / scripts / tests siguiendo los patrones | Al empezar a añadir contenido nuevo |
| [`Systems/`](Systems/) | Un documento por sistema técnico — estado actual, contratos, decisiones | Al tocar un sistema existente o crear uno nuevo |
| [`Systems/inference.md`](Systems/inference.md) | Capa de LLM (Ollama/MediaPipe/Stub + structured output) | Al añadir un DTO estructurado o cambiar engine |
| [`Systems/android-device-test.md`](Systems/android-device-test.md) | Prueba de Gemma on-device en un teléfono Android (Hito 5) | Antes de un build Android o al cambiar de runtime |
| [`Systems/interrogation.md`](Systems/interrogation.md) | Duelo dialectal contra NPC vía LLM | Al añadir un arco de NPC o afinar prompts |
| [`Systems/translation.md`](Systems/translation.md) | Minijuego de traducción con Tracer y distractores | Al modificar generación de puzzles o UI drag&drop |
| [`Systems/reconstruction.md`](Systems/reconstruction.md) | Modo Simulación: ordenar palabras para reconstruir la escena | Al añadir puzzles o tocar la evaluación |
| [`Systems/cases.md`](Systems/cases.md) | Orquestador de estado de caso (Start → Discover → Interrogate → Decide) | Al añadir un caso nuevo o tipo de objetivo |
| [`Systems/shards.md`](Systems/shards.md) | Vocabulario como ScriptableObjects (`RuneShard`) y loadout de módulos (RAM, sinergias) | Al añadir palabras nuevas o sistema de Loadout |
| [`Systems/player.md`](Systems/player.md) | Click-to-move + input reader cross-backend | Al tocar movimiento del personaje o input |
| [`Systems/detective-inspection.md`](Systems/detective-inspection.md) | Tarjeta de inspección con comentario streaming del detective | Al añadir mentores o cambiar el prompt de escaneo |
| [`Systems/detective-communicator.md`](Systems/detective-communicator.md) | Comunicador con Marius: briefing y consultas limitadas por caso | Al cambiar el costo de las pistas o los prompts del detective |
| [`Systems/prompts.md`](Systems/prompts.md) | PromptAsset ScriptableObjects + PromptTemplateRenderer | Al migrar un prompt hardcoded a asset editable |
| [`_templates/`](_templates/) | Plantillas de frontmatter y estructura para nuevos documentos | Al crear un doc nuevo |
| [`G3mm4 world/`](G3mm4%20world/) | Bóveda Obsidian de **lore**: Casos, Personajes, Corpos, Zonas, Facciones | Al escribir diálogo, diseñar un caso o un NPC |

## Reglas de mantenimiento

1. **Documentar en el mismo turno que se toca código.** Si modificas un sistema documentado sin actualizar su `.md`, la tarea queda incompleta.
2. **Leer antes de asumir.** La documentación puede haber quedado desactualizada — verifica contra el código actual antes de tratarla como fuente de verdad.
3. **`status: maintained`** = describe algo que existe en el código y se actualiza al tocarlo. **`status: proposal`** = plan aún no implementado. **`status: deprecated`** = ya no aplica, pero se conserva por historial.
4. **Enlazar con wikilinks:** `[[nombre-del-doc]]` construye grafo navegable.

## Distinción entre `TDD.md` y `Systems/`

- **`TDD.md`** es la **visión general** del proyecto — el "mapa del mundo" técnico. No entra en detalles de contratos ni línea a línea; describe módulos, decisiones vivas y roadmap.
- **`Systems/<sistema>.md`** es el **detalle** de un módulo — API pública, DTOs, dependencias, estado de implementación, post-mortems de bugs no triviales.

Cuando `TDD.md` menciona "el módulo Inference", la ficha detallada está en [`Systems/inference.md`](Systems/inference.md).
