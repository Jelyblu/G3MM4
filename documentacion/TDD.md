# G3MM4 - Technical Design Document

> **Nota (16-dic-2026):** este TDD se escribió para Unity. El juego ahora es un proyecto Godot 4.8 .NET (`godot/`, rama `godot`) portado 1:1, y el proyecto Unity se quitó del repositorio ese mismo día (queda en el historial de git). La arquitectura de módulos sigue valiendo, pero las rutas y tipos de Unity de abajo son historia: su equivalente está en [`godot/PORTING-STATUS.md`](../godot/PORTING-STATUS.md), y el estado actual de cada sistema en `Systems/`. Para la estructura de hoy, `CLAUDE.md` («Layout»).

> Estado: borrador inicial  
> Proyecto Unity: `Gemma/`  
> Fuente narrativa principal: `documentacion/G3mm4 world/`  
> Fecha de inicio: 2026-05-04

## 1. Objetivo

Este TDD define la arquitectura tecnica que debe guiar el resto del desarrollo de G3MM4. Su funcion es convertir el GDD y la wiki de mundo en sistemas implementables, mantenibles y verificables dentro de Unity.

El proyecto esta en fase de prototipo tecnico. Ya existen pruebas de inferencia LLM, interrogatorio y translation puzzle, pero todavia no existe una vertical slice completa de caso.

## 2. Estructura del Proyecto

La raiz de codigo y assets propios del juego es:

```text
Assets/G3MM4/                        Codigo del juego
  Gameplay/
    <Sistema>/
      Runtime/                         MonoBehaviours, DTOs, tipos runtime
        UI/                              Subfolder para UI dentro del sistema
      Data/                            ScriptableObjects del sistema
    Chat/           Inference/           Interrogation/  Translation/
    Cases/          Player/              Shards/         Shared/
  Editor/                              Herramientas y utilidades de editor
    Utilities/                           Herramientas generales
    Interrogation/                       Herramientas especificas por sistema
  Tests/
    EditMode/                          Tests de EditMode (asmdef propio)

Assets/Gemma/                        Assets no-codigo del juego (contenido)
  Data/                                ScriptableObjects instanciados (.asset)
  Prefabs/                             Prefabs organizados por proposito
    PrototypeUI/    System/    UI/
  Scenes/                              Escenas del juego
    Prototype/                           Escenas exploratorias
    Test/                                Escenas manuales de validacion
  Graphics/       Audio/                Assets de arte y audio
```

Las carpetas de Unity y dependencias se mantienen fuera de `Assets/G3MM4/` y `Assets/Gemma/`:

```text
Assets/Plugins/          Plugins nativos y Android
Assets/Settings/         URP y configuracion grafica
Assets/StreamingAssets/  Modelos y archivos incluidos en build
Assets/TextMesh Pro/     Recursos de TextMesh Pro
Packages/                Dependencias Unity
ProjectSettings/         Configuracion del proyecto Unity
```

Reglas:
- Codigo propio (scripts .cs, tests, editor tools, asmdefs) vive bajo `Assets/G3MM4/` con separacion `Gameplay/<Sistema>/Runtime|Data`, `Editor/`, `Tests/`.
- Assets de contenido del juego (prefabs, escenas, graficos, audio, `.asset` de ScriptableObjects instanciados) viven bajo `Assets/Gemma/`.
- Namespace de un archivo `.cs` = ruta de carpeta bajo `Assets/G3MM4/`. Ejemplos:
  - `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaEngine.cs` → `namespace G3MM4.Gameplay.Inference.Runtime`
  - `Assets/G3MM4/Gameplay/Interrogation/Data/NPCProfile.cs` → `namespace G3MM4.Gameplay.Interrogation.Data`
  - `Assets/G3MM4/Editor/Utilities/AutoSetupUI.cs` → `namespace G3MM4.Editor.Utilities`

## 3. Arquitectura Actual

### 3.1 Inferencia

Contrato principal:

- `IInferenceEngine`: API unica para gameplay.
- `InferenceEngineBase`: carga de modelo, threading, streaming y fallback de salida estructurada.
- `OllamaEngine`: motor de editor/desarrollo via HTTP local.
- `MediaPipeEngine`: motor Android on-device via JNI.
- `StubEngine`: motor falso para UI y pruebas manuales sin modelo.

Decision vigente: el gameplay nunca debe depender de HTTP, JNI, parsing bruto ni detalles de plataforma. Todo sistema de gameplay debe hablar con `IInferenceEngine`.

### 3.2 Salida Estructurada

Los sistemas LLM deben devolver DTOs tipados con schema:

- `InterrogationResponse`
- `TranslationPuzzle`

Pendientes de crear:

- `CrimeReconstruction`
- `CluePayload`

`MissionBriefing` y `DetectiveHint` existen como prompts de texto libre del comunicador del detective (ver `Systems/detective-communicator.md`), no como DTO estructurado.

Riesgo actual: `JsonUtility.FromJson<T>` no valida campos requeridos ni enums. Se necesita una capa de validacion explicita por DTO antes de considerar confiable la salida del modelo.

### 3.3 Gameplay Implementado

Implementado como prototipo:

- Chat generico con Gemma.
- Interrogatorio con barra de cooperacion, historial corto, feedback gramatical y soporte opcional de `NPCProfile`.
- Translation puzzle con drag and drop, distractores y temporizador Tracer.
- Help tokens como `ScriptableObject`.
- `RuneShard`, `NPCProfile` y `CaseData` como datos editables base.
- Assets iniciales del Caso 01 para Marius, Aegis-7 y shards tutoriales.
- Runtime minimo de caso con `CaseController`, `CaseRuntimeState`, `RuneShardInventory` y `CaseDebugPanel`.
- Escena manual `Assets/Gemma/Scenes/Test/Case01Test.unity` para recorrer el flujo logico del Caso 01.
- Integracion inicial caso-interrogatorio mediante `CaseInterrogationBinder`.
- Reconstruccion de escena (Modo Simulacion) con puzzles `ReconstructionPuzzle`, Tracer, palabras trampa e integracion en el Caso 02 mediante `CaseReconstructionBinder`. Ver `Systems/reconstruction.md`.

No implementado todavia:

- Escaneo de pistas.
- Rune-Data Shards como sistema completo de inventario/progreso.
- Loadout / memoria RAM.
- FSM de escenas.
- Persistencia de progreso.
- Integracion del Caso 01 end-to-end.

## 4. Modulos Objetivo

### 4.1 Inference

Responsabilidad: ejecutar prompts y devolver texto o DTOs validados.

Componentes previstos:

- `IInferenceEngine`
- `IStructuredOutputValidator<T>`
- `PromptAsset`
- `PromptLibrary`
- `InferenceRuntimeSelector`

Criterios:

- No bloquear main thread.
- Cancelacion por `CancellationToken`.
- Errores visibles y recuperables en UI.
- Modo Stub reproducible para pruebas.

### 4.2 Narrative Data

Responsabilidad: convertir la wiki/GDD en datos editables.

ScriptableObjects previstos:

- `CaseData` - implementado como modelo base.
- `NPCProfile` - implementado como modelo base.
- `RuneShard` - implementado como modelo base.
- `LocationData`
- `FactionData`
- `PromptAsset`

Regla: si un diseñador debe editarlo sin recompilar, debe ser un asset.

### 4.3 Case Flow

Responsabilidad: orquestar un caso completo.

Estados minimos:

```text
Briefing -> Investigation -> Interrogation -> Reconstruction -> Report -> Reward
```

Para la primera vertical slice, el Caso 01 debe cubrir:

- Briefing de Marius.
- Recoleccion de shards en escena.
- Barrera/duelo con Aegis-7.
- Acceso a habitacion 404.
- Decision final.
- Recompensa o consecuencia.

### 4.4 Rune Shards / Loadout

Responsabilidad: progreso linguistico y gating.

Datos minimos:

- `rune_id`
- palabra en ingles
- traduccion al espanol
- categoria gramatical
- tema/faccion
- rareza o nivel
- estado: descubierto, desbloqueado, equipado

Regla de diseno: aprender una palabra debe desbloquear una accion, opcion de dialogo, pista o ventaja concreta.

Implementado (2026-12-10): `ShardLoadout` (RAM por rareza), `ShardSynergyResolver` y la ventana "Modulos" del Lobby; el loadout pasa al caso con `ShardLoadoutSession` y se inyecta en el prompt del interrogatorio. Detalle en `Systems/shards.md`.

### 4.5 UI

Responsabilidad: presentar el dominio interno en espanol y el mundo externo en ingles.

Principio:

- UI interna de G3MM4: espanol.
- Mundo, NPCs, terminales y comandos: ingles.

Pendiente importante: migrar textos hardcodeados cyberpunk al lenguaje rune-cyberpunk actual.

## 5. Datos y Prompts

Los prompts no deben quedar hardcodeados en componentes de UI. Deben moverse a assets editables para versionar cambios y probarlos de forma reproducible.

Formato objetivo:

```text
Assets/Gemma/Data/Prompts/
  Interrogation/
  Translation/
  Hints/
  Reconstruction/
```

Cada prompt debe declarar:

- proposito
- DTO esperado
- dificultad
- tema
- ejemplos few-shot si aplica
- restricciones pedagogicas

## 6. Modelo y Plataformas

### Editor

Ruta de desarrollo:

- `OllamaEngine` para validacion real con servidor local.
- `StubEngine` para UI y pruebas sin modelo.

### Android

Ruta objetivo:

- `MediaPipeEngine`
- modelo `.task` en `StreamingAssets/Models/`
- extraccion inicial a `persistentDataPath`

Riesgo actual: el proyecto contiene un `.tar.gz` grande en `StreamingAssets/Models`, pero no contiene el `.task` que el runtime busca. Esto debe resolverse antes de validar Android.

## 7. Testing y Validacion

Niveles previstos:

- Tests unitarios para DTO validators.
- Tests de integracion con `StubEngine`.
- Escenas manuales en `Assets/Gemma/Scenes/Test`.
- Smoke tests con Ollama en editor.
- Smoke test Android en dispositivo real.

Estado actual (EditMode): 104 tests pasando. Cobertura por sistema:

- **Inference**: OllamaJson.Escape/ExtractField (~15), StructuredOutputRetryLoop.ExtractJsonObject/BuildAugmentedPrompt (~16).
- **Interrogation**: PromptBuilder.Build (~8), GrammarFilter.ForDisplay (~12), EidolonDirectives.ClassifyQuestion/IsGreeting (~13).
- **Translation**: PuzzleTextParser.Parse/NormalizeSourceText (~13), PromptBuilder.BuildFreeGen/FromSource (~9).
- **Prompts**: TemplateRenderer.Render (~10).
- **Cases**: InterestTextBuilder.BuildInspection/BuildDetectivePrompt (~6), Room404UnlockGate.MatchesRequiredNpc (~4).

Los MonoBehaviours y flujos que requieren `PlayMode` no tienen cobertura automatizada — verificacion manual pendiente.

### 7.1 Prueba Manual Actual - Caso 01

Escena principal de prueba:

```text
Assets/Gemma/Scenes/Test/Case01Test.unity
```

Estado de la escena:

- Contiene `Case01_Runtime` con `CaseController`, `RuneShardInventory` y `CaseDebugPanel`.
- `CaseController` referencia `Assets/Gemma/Data/Cases/Case01_VotosDeCristal.asset`.
- Contiene una UI visible de interrogatorio generada desde `InterrogationUISetup`.
- La UI usa `Aegis-7.asset` como `NPCProfile`.
- El interrogatorio usa `StubEngine`, no Ollama, para permitir pruebas sin servidor ni modelo.
- `CaseInterrogationBinder` conecta `InterrogationGameUI` con `CaseController`.
- Si `InterrogationGameUI` emite victoria, el binder marca Aegis-7 como interrogado y avanza el objetivo actual si es de tipo `InterrogateNpc`.
- Si el interrogatorio falla, el binder solo deja log; no cierra el caso.

Flujo recomendado para probar:

1. Abrir `Assets/Gemma/Scenes/Test/Case01Test.unity`.
2. Entrar en Play Mode.
3. En el panel debug, pulsar `Start Case`.
4. Usar `Discover` para simular recoleccion de shards.
5. Avanzar objetivos con `Complete Current Objective` hasta el objetivo de interrogatorio.
6. Escribir en el input visible del interrogatorio y pulsar `SEND`.
7. Verificar que Aegis-7 puede quedar marcado como interrogado y que el objetivo avanza cuando el resultado es victoria.

Limitacion importante: como `StubEngine` devuelve respuestas enlatadas, esta escena valida el cableado de flujo, no la calidad pedagogica ni narrativa del modelo.

## 8. Roadmap Tecnico

### Hito 1 - Base ordenada

- Consolidar estructura bajo `Assets/Gemma/`.
- Crear TDD inicial.
- Corregir rutas de herramientas editor.
- Definir convenciones de datos.

### Hito 2 - Datos editables

- Crear `RuneShard`. Hecho.
- Crear `NPCProfile`. Hecho.
- Crear `CaseData`. Hecho.
- Crear assets iniciales del Caso 01. Hecho.
- Conectar `InterrogationGameUI` a `NPCProfile`. Hecho, con fallback legacy.
- Migrar tokens actuales a estructura de shards o documentar diferencia. Pendiente.
- Conectar sistemas runtime a estos assets. Pendiente.

### Hito 3 - Prompts versionados

- Crear `PromptAsset`. Hecho. Ver [[Systems/prompts]].
- Migrar prompts hardcodeados de interrogatorio y traduccion. Parcialmente:
  * `NPCProfile.SystemPrompt` acepta override via `_systemPromptAsset` (Aegis-7 y Eidolon-404 wired).
  * `TranslationPromptBuilder.BuildFreeGeneration` y `BuildFromSource` aceptan `PromptAsset optionalOverride`.
  * `CaseInterestTextBuilder.BuildDetectivePrompt` acepta override (Marius); expuesto en `CaseInterestObject2D._detectivePromptOverride`.
  * Pendiente: sub-prompts fijos (BuildInterrogationInstructions, BuildCooperationLine, EidolonNarrativeDirectives) siguen en código.
- Separar prompts cyberpunk legacy de prompts rune-cyberpunk. Pendiente.

### Hito 4 - Vertical slice Caso 01

- Implementar flujo de caso simple. En curso: runtime debug creado.
- Escaneo de shards.
- Interrogatorio contra Aegis-7. Integracion inicial creada: victoria en `InterrogationGameUI` marca el NPC interrogado y avanza objetivo de tipo `InterrogateNpc`.
- Decision final con resultado.
- Hacer que el objetivo de interrogatorio se pueda resolver de forma determinista en modo Stub. Pendiente.
- Sustituir acciones debug por interacciones reales de escena. Pendiente.

### Hito 5 - Android real

- Runtime elegido: LiteRT-LM con Gemma 4 E2B (`gemma-4-E2B-it.litertlm`, copiado al telefono con `adb push`).
- Validar carga LiteRT-LM en dispositivo. Herramienta lista: escena `AndroidInferenceTest` (ver `Systems/android-device-test.md`). Pendiente correrla en un telefono.
- Medir memoria, latencia y tamanio de build. El reporte de la escena de prueba mide carga, primer token, caracteres por segundo y memoria.
- Motor por plataforma en las escenas del juego: hecho con `GemmaEngine` (Ollama en Editor, LiteRT-LM en Android).

## 9. Convenciones

- Namespace raiz del codigo del juego: `G3MM4`. Namespace de un archivo `.cs` = ruta de carpeta bajo `Assets/G3MM4/` (ver seccion 2).
- Codigo runtime por sistema: `Assets/G3MM4/Gameplay/<Sistema>/Runtime/`.
- ScriptableObjects por sistema: `Assets/G3MM4/Gameplay/<Sistema>/Data/`.
- Codigo editor: `Assets/G3MM4/Editor/{Utilities,<Sistema>}/`.
- Tests: `Assets/G3MM4/Tests/EditMode/` con asmdef propio (`G3MM4.EditMode.Tests`).
- Prefabs reutilizables: `Assets/Gemma/Prefabs/`.
- Instancias de ScriptableObjects (.asset con datos concretos): `Assets/Gemma/Data/`.
- Escenas de prueba manual: `Assets/Gemma/Scenes/Test`.
- Escenas exploratorias: `Assets/Gemma/Scenes/Prototype`.
- Limite duro de tamanio por script: ~200 lineas ([`AGENTS-godot-base.md`](AGENTS-godot-base.md)).

No se deben crear nuevos assets propios de codigo en `Assets/Scripts`, `Assets/Gemma/Scripts` (carpeta legacy eliminada en Fase 2 del refactor) ni namespaces `Gemma.*` — la migracion a `G3MM4.*` es completa y unica direccion valida.

## 10. Riesgos Abiertos

- Validacion Android no realizada.
- Modelo on-device incorrecto o ausente.
- Salida estructurada sin validacion fuerte.
- GDD cyberpunk legacy duplicado con el rework rune-cyberpunk.
- Prompts hardcodeados y desalineados con lore actual.
- Falta de tests automatizados.
- Cambios sin commit en paquetes MCP/NuGet y prefabs.

## 11. Decision Actual

La direccion tecnica recomendada es priorizar una vertical slice corta antes de ampliar sistemas. El objetivo no es implementar todos los subsistemas del GDD, sino demostrar que el ciclo:

```text
caso -> pista -> shard -> dialogo en ingles -> validacion LLM -> consecuencia
```

funciona de forma estable, editable y medible.

## 12. Estado de Continuacion

Ultimo estado guardado:

- Proyecto organizado bajo `Assets/Gemma/`.
- Datos base creados: `RuneShard`, `NPCProfile`, `CaseData`.
- Datos semilla del Caso 01 creados: Marius, Aegis-7 y shards tutoriales.
- Runtime minimo de caso creado.
- `InterrogationGameUI` soporta `NPCProfile` y emite eventos de victoria/fracaso.
- `CaseInterrogationBinder` conecta resultado de interrogatorio con progreso del caso.
- `Case01Test.unity` contiene UI visible de interrogatorio y panel debug.

Siguiente trabajo recomendado:

- Ajustar `StubEngine` o el flujo de debug para poder forzar victoria/fracaso del interrogatorio sin depender de respuestas aleatorias/enlatadas.
- Crear un primer sistema de escaneo interactivo que llame a `CaseController.DiscoverShard`.
- Mover prompts hardcodeados a `PromptAsset`.
