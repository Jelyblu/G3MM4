---
type: index
project: G3MM4
status: maintained
summary: Punto de entrada a toda la documentación del proyecto — diseño, arquitectura, lore y sistemas.
---

# Documentación de G3MM4

Este directorio contiene **toda la documentación viva** del proyecto: diseño de juego, arquitectura técnica, lore de mundo y estado de cada sistema. Está organizada para que cualquier colaborador (humano o agente) pueda orientarse sin releer todo el código.

**El juego está en Godot 4.8 .NET (C#)**, en la carpeta `godot/`. Las fichas de `Systems/` describen ese código. Cómo compilar y probar: [`../README.md`](../README.md) y `CLAUDE.md` en la raíz; convenciones del motor y recetas para añadir contenido: [`CONTRIBUTING.md`](CONTRIBUTING.md).

## Mapa

| Ruta | Qué contiene | Cuándo consultar |
|---|---|---|
| [`GDD.md`](GDD.md) | Game Design Document — visión de juego, mecánicas, principios de diseño | Antes de proponer una feature nueva o cambiar el bucle principal |
| [`TDD.md`](TDD.md) | Technical Design Document — arquitectura general, módulos, hitos y riesgos | Antes de tocar la arquitectura, mover carpetas, o cambiar la capa de inferencia |
| [`AGENTS-godot-base.md`](AGENTS-godot-base.md) | Reglas de comportamiento para agentes de IA en el proyecto Godot | Todo agente lo lee **antes** de escribir código |
| [`CONTRIBUTING.md`](CONTRIBUTING.md) | Cómo añadir NPCs / shards / casos / prompts / scripts / tests, y las convenciones del motor (escala, sprites, física) | Al empezar a añadir contenido nuevo o a colocar arte y física |
| [`Systems/`](Systems/) | Un documento por sistema técnico — estado actual, contratos, decisiones | Al tocar un sistema existente o crear uno nuevo |
| [`Systems/inference.md`](Systems/inference.md) | Capa de LLM (Ollama/LiteRT-LM/MediaPipe/Stub + structured output) | Al añadir un DTO estructurado o cambiar engine |
| [`Systems/android-device-test.md`](Systems/android-device-test.md) | Prueba de Gemma on-device en un teléfono Android y exportación del APK desde Godot | Antes de exportar a Android o al cambiar de runtime |
| [`Systems/model-download.md`](Systems/model-download.md) | Descarga del modelo al primer arranque en Android: reanudación por Range, SHA-256, ventana del Lobby y puerta de los casos | Al cambiar de modelo, la URL o la ventana de descarga |
| [`Systems/mobile-sim.md`](Systems/mobile-sim.md) | Simulador móvil del escritorio: teclado en pantalla en español y ratón como dedo | Al tocar campos de texto o UI que el teclado del teléfono pueda tapar |
| [`Systems/interrogation.md`](Systems/interrogation.md) | Duelo dialectal contra NPC vía LLM | Al añadir un arco de NPC o afinar prompts |
| [`Systems/speech.md`](Systems/speech.md) | Voz que lee en inglés el texto del mundo (botón «Escuchar»): Flite con efectos por personaje, voces del sistema de respaldo | Al tocar «Escuchar», las voces o buses de un personaje, la librería de Flite o las voces por plataforma |
| [`Systems/translation.md`](Systems/translation.md) | Minijuego de traducción con Tracer y distractores | Al modificar generación de puzzles o UI drag&drop |
| [`Systems/reconstruction.md`](Systems/reconstruction.md) | Modo Simulación: ordenar palabras para reconstruir la escena | Al añadir puzzles o tocar la evaluación |
| [`Systems/cases.md`](Systems/cases.md) | Orquestador de estado de caso (Start → Discover → Interrogate → Decide) | Al añadir un caso nuevo o tipo de objetivo |
| [`Systems/shards.md`](Systems/shards.md) | Vocabulario como recursos `.tres` (`RuneShard`) y loadout de módulos (RAM, sinergias) | Al añadir palabras nuevas o sistema de Loadout |
| [`Systems/player.md`](Systems/player.md) | Click-to-move (RigidBody2D) + lectura de puntero por acciones del InputMap | Al tocar movimiento del personaje o input |
| [`Systems/detective-inspection.md`](Systems/detective-inspection.md) | Tarjeta de inspección con comentario streaming del detective | Al añadir mentores o cambiar el prompt de escaneo |
| [`Systems/lobby.md`](Systems/lobby.md) | Hub de casos, guardado, dificultad, loadout y saludo de Marius | Al tocar el Lobby, el guardado o el registro de casos |
| [`Systems/detective-communicator.md`](Systems/detective-communicator.md) | Comunicador con Marius: briefing y consultas limitadas por caso | Al cambiar el costo de las pistas o los prompts del detective |
| [`Systems/eventos.md`](Systems/eventos.md) | Mapa generado de eventos de C# y señales conectadas desde código: quién los lanza y quién reacciona | Cuando pasa algo y no sabes quién reacciona; al tocar un `event` o un `+=`/`-=` (se regenera con `godot/Tools/event_map.py`) |
| [`Systems/thinking-indicator.md`](Systems/thinking-indicator.md) | Línea animada «pensando» mientras un texto espera al LLM, con textos del mundo | Al añadir otra espera del LLM o cambiar esos textos |
| [`Systems/prompts.md`](Systems/prompts.md) | Recursos `PromptAsset` + `PromptTemplateRenderer` | Al migrar un prompt hardcoded a asset editable |
| [`_templates/`](_templates/) | Plantillas de frontmatter y estructura para nuevos documentos | Al crear un doc nuevo |
| [`G3mm4 world/`](G3mm4%20world/) | Bóveda Obsidian de **lore**: Casos, Personajes, Corpos, Zonas, Facciones | Al escribir diálogo, diseñar un caso o un NPC |

## Reglas de mantenimiento

1. **Documentar en el mismo turno que se toca código.** Si modificas un sistema documentado sin actualizar su `.md`, la tarea queda incompleta.
2. **Leer antes de asumir.** La documentación puede haber quedado desactualizada — verifica contra el código actual antes de tratarla como fuente de verdad.
3. **`status: maintained`** = describe algo que existe en el código y se actualiza al tocarlo. **`status: proposal`** = plan aún no implementado. **`status: deprecated`** = ya no aplica, pero se conserva por historial.
4. **Enlazar con wikilinks:** `[[nombre-del-doc]]` construye grafo navegable.

## Distinción entre `TDD.md` y `Systems/`

- **`TDD.md`** es la **visión general** del proyecto — el "mapa del mundo" técnico. No entra en detalles de contratos ni línea a línea; describe módulos, decisiones vivas e hitos.
- **`Systems/<sistema>.md`** es el **detalle** de un módulo — API pública, DTOs, dependencias, estado de implementación, post-mortems de bugs no triviales.

Cuando `TDD.md` menciona "el módulo Inference", la ficha detallada está en [`Systems/inference.md`](Systems/inference.md).
