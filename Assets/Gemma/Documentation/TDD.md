# G3MM4 - Technical Design Document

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
Assets/Gemma/
  Data/                 ScriptableObjects y datos editables del juego
  Documentation/        Documentos importados o legacy dentro de Unity
  Editor/               Herramientas de editor y generadores internos
  Prefabs/
    PrototypeUI/        Prefabs anteriores o prototipos grandes
    System/             Prefabs de soporte compartido
    UI/                 Prefabs finales/reutilizables de interfaz
  Scenes/
    Prototype/          Escenas exploratorias y no definitivas
    Test/               Escenas manuales de validacion
  Scripts/
    Chat/               Chat generico con Gemma
    Inference/          Abstraccion de LLM y motores concretos
    Interrogation/      Duelo dialectal / duelo de voluntades
    Translation/        Puzzle de traduccion
```

Las carpetas de Unity y dependencias se mantienen fuera de `Assets/Gemma/`:

```text
Assets/Plugins/          Plugins nativos, Android, NuGet, MCP
Assets/Settings/         URP y configuracion grafica
Assets/StreamingAssets/  Modelos y archivos incluidos en build
Assets/TextMesh Pro/     Recursos de TextMesh Pro
Packages/                Dependencias Unity
ProjectSettings/         Configuracion del proyecto Unity
```

Regla: todo asset propio nuevo debe vivir bajo `Assets/Gemma/`, salvo que Unity o una dependencia requiera una ruta convencional especifica.

## 3. Arquitectura Actual

### 3.1 Inferencia

Contrato principal:

- `IInferenceEngine`: API unica para gameplay.
- `InferenceEngineBase`: carga de modelo, threading, streaming y fallback de salida estructurada.
- `OllamaEngine`: motor de editor/desarrollo via HTTP local.
- `MediaPipeEngine`: motor Android on-device via JNI.

Decision vigente: el gameplay nunca debe depender de HTTP, JNI, parsing bruto ni detalles de plataforma. Todo sistema de gameplay debe hablar con `IInferenceEngine`.

### 3.2 Salida Estructurada

Los sistemas LLM deben devolver DTOs tipados con schema:

- `InterrogationResponse`
- `TranslationPuzzle`

Pendientes de crear:

- `CrimeReconstruction`
- `CluePayload`
- `MissionBriefing`
- `DetectiveHint`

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
- Pruebas reproducibles con modelo real y semilla configurada.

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

### Android

Ruta objetivo:

- `MediaPipeEngine`
- modelo `.task` en `StreamingAssets/Models/`
- extraccion inicial a `persistentDataPath`

Riesgo actual: el proyecto contiene un `.tar.gz` grande en `StreamingAssets/Models`, pero no contiene el `.task` que el runtime busca. Esto debe resolverse antes de validar Android.

## 7. Testing y Validacion

Niveles previstos:

- Tests unitarios para DTO validators.
- Tests de integracion con `OllamaEngine` en editor.
- Escenas manuales en `Assets/Gemma/Scenes/Test`.
- Smoke tests con Ollama en editor.
- Smoke test Android en dispositivo real.

Primeros tests recomendados:

- `TranslationPuzzle` rechaza tokens con espacios.
- `TranslationPuzzle` rechaza `topic_tag` o `difficulty` fuera de enum.
- `InterrogationResponse` clampa o rechaza tension fuera de rango.
- `InferenceEngineBase.ExtractJsonObject` extrae JSON valido de una respuesta con texto adicional.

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
- El interrogatorio usa `OllamaEngine`; requiere Ollama local y el modelo configurado.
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

Limitacion importante: la escena ahora valida el flujo con un modelo real local, asi que requiere que Ollama este levantado antes de entrar en Play Mode.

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

- Crear `PromptAsset`.
- Migrar prompts hardcodeados de interrogatorio y traduccion.
- Separar prompts cyberpunk legacy de prompts rune-cyberpunk.

### Hito 4 - Vertical slice Caso 01

- Implementar flujo de caso simple. En curso: runtime debug creado.
- Escaneo de shards.
- Interrogatorio contra Aegis-7. Integracion inicial creada: victoria en `InterrogationGameUI` marca el NPC interrogado y avanza objetivo de tipo `InterrogateNpc`.
- Decision final con resultado.
- Hacer que el objetivo de interrogatorio se pueda resolver de forma determinista con modelo real. Pendiente.
- Sustituir acciones debug por interacciones reales de escena. Pendiente.

### Hito 5 - Android real

- Sustituir archivo de modelo por `.task` compatible.
- Validar carga MediaPipe en dispositivo.
- Medir memoria, latencia y tamanio de build.

## 9. Convenciones

- Namespace raiz: `Gemma`.
- Codigo runtime: `Assets/Gemma/Scripts`.
- Codigo editor: `Assets/Gemma/Editor`.
- Prefabs reutilizables: `Assets/Gemma/Prefabs`.
- Datos editables: `Assets/Gemma/Data`.
- Escenas de prueba manual: `Assets/Gemma/Scenes/Test`.
- Escenas exploratorias: `Assets/Gemma/Scenes/Prototype`.

No se deben crear nuevos assets propios en `Assets/Scripts`, `Assets/Prefabs`, `Assets/Scenes` ni `Assets/_Project`.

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

- Ajustar el flujo de debug para poder forzar victoria/fracaso del interrogatorio sin depender de respuestas del modelo.
- Crear un primer sistema de escaneo interactivo que llame a `CaseController.DiscoverShard`.
- Mover prompts hardcodeados a `PromptAsset`.
