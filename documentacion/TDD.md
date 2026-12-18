---
type: architecture
project: G3MM4
status: maintained
summary: Visión técnica general de G3MM4 en Godot 4.8 .NET — estructura, módulos, inferencia, plataformas, pruebas, hitos y riesgos abiertos.
---

# G3MM4 - Technical Design Document

## 1. Objetivo

Este documento es el mapa técnico del juego: cómo se reparte en módulos, qué decisiones siguen vigentes y qué falta. El detalle de cada módulo (API, DTOs, post-mortems) está en `Systems/<sistema>.md`; las reglas de trabajo en [[AGENTS-godot-base]] y [[CONTRIBUTING]]; los comandos de compilación y prueba en `CLAUDE.md` («Build and test»).

G3MM4 es un juego narrativo de detectives para móvil, hecho en **Godot 4.8 .NET (C#)**, para aprender inglés. El modelo de lenguaje es Gemma: Ollama en el PC y en el editor, LiteRT-LM en el propio teléfono Android.

## 2. Estructura del proyecto

El proyecto Godot está en `godot/`:

```text
godot/
  Core/<Sistema>/     C# sin motor: lógica, enums, interfaces, DTOs. Sin `using Godot`. Namespace G3MM4.<Sistema>
  Game/<Sistema>/     C# de Godot: Data/ (Resources), nodos, UI/ (scripts de Control). Namespace G3MM4.Game.<Sistema>
  Scenes/             Lobby.tscn (principal), Cases/, UI/, System/ (autoloads y motores), Characters/, Test/
  Data/<Tipo>/        contenido en .tres: Cases, NPCs, RuneShards, Prompts, HelpTokens, Lobby, Shards…
  Art/ Audio/ Fonts/  recursos importados; UI/G3MM4Theme.tres es el tema común
  Tests/<Sistema>/    tests NUnit de Core (G3MM4.Core.Tests.csproj), dobles en Tests/Support
  Tools/              ValidateData, Screenshot, event_map.py
  android/plugins/    plugins Android (LiteRT-LM, MediaPipe opcional)
  addons/g3mm4_android_llm/   plugin de editor y de exportación para los runtimes Android
```

Sistemas: Cases, Chat, Detective, Inference, Interrogation, Lobby, ModelDownload, Player, Prompts, Reconstruction, Shards, Shared, Translation.

Regla de reparto: lo que se puede decidir sin el motor va en `Core/` con tests; el nodo de `Game/` solo lo envuelve. Core recibe interfaces (`ICaseData`, `INpcProfile`, `IRuneShard`, `IPromptAsset`, `IInferenceEngine`), nunca tipos de Godot.

## 3. Arquitectura

### 3.1 Inferencia

- `IInferenceEngine` es la única API que ve el gameplay: `GenerateResponseAsync`, `GenerateResponseStreaming`, `GenerateStructuredAsync<T>`, `ResetSession`. Nunca HTTP ni plugins directamente.
- La lógica está en `InferenceEngineCore` (Core, con tests); los motores son nodos (`InferenceEngineBase`): `GemmaEngine` (el de las escenas: Ollama fuera del teléfono, LiteRT-LM en Android), `OllamaEngine`, `StubEngine` (respuestas enlatadas para UI) y `MediaPipeEngine` (alternativa sin uso).
- En el teléfono un solo modelo para toda la partida, en el autoload `OnDeviceModel`, con carga en GPU y respaldo en CPU. El modelo (~2,5 GB) lo descarga la app al primer arranque ([[model-download]]).

Decisión vigente: el gameplay nunca depende de HTTP, JNI, parsing bruto ni detalles de plataforma. Detalle en [[inference]].

### 3.2 Salida estructurada

Los sistemas que necesitan datos del modelo piden DTOs con su JSON Schema (`InterrogationResponse`, `TranslationPuzzle`). Ollama usa decodificación restringida por gramática (`format: <schema>`); el resto, prompt + extracción de JSON balanceado + hasta 3 reintentos (`StructuredOutputRetryLoop`). Los DTOs se leen con `LenientJson`, que es permisivo a propósito.

La traducción evita la salida estructurada: usa un protocolo de texto plano (`SOURCE=`/`TRANSLATION=`/`DISTRACTORS=`) que parsea `TranslationPuzzleTextParser`.

Pendientes: `CrimeReconstruction` y `CluePayload` como DTOs, y una validación explícita por DTO (`LenientJson` no valida campos requeridos ni enums).

### 3.3 Datos y prompts

- El contenido son Resources `[GlobalClass]` con propiedades `[Export]` (`CaseData`, `NPCProfile`, `RuneShard`, `PromptAsset`, `HelpToken`, `LobbyCaseRegistry`…), guardados como `.tres` en `godot/Data/`. Si una diseñadora debe editarlo sin recompilar, es un recurso. `res://Tools/ValidateData.tscn` comprueba todos.
- El texto de los prompts vive en `PromptAsset` (`Data/Prompts/<Sistema>/`) con placeholders `{NOMBRE}`, que rellena `PromptTemplateRenderer`. Los consumidores tienen una plantilla por defecto en código y un `PromptAsset` opcional que la sustituye. Algunos sub-prompts siguen en código (`EidolonNarrativeDirectives`, las instrucciones fijas del interrogatorio). Ver [[prompts]].

## 4. Módulos

### 4.1 Inference

Ver §3.1 y §3.2 y [[inference]]. Criterios: no bloquear el hilo principal, cancelación por `CancellationToken`, errores visibles y recuperables en pantalla, modo Stub reproducible.

### 4.2 Datos narrativos

`CaseData`, `NPCProfile`, `RuneShard` y `PromptAsset` existen. `LocationData` y `FactionData` no: hoy son etiquetas de texto (`LocationId`, `FactionTag`).

### 4.3 Flujo de caso

`LobbyController` (autoload) guarda el progreso, lista los casos y abre su escena. En cada caso, `CaseController` avanza por los objetivos de `CaseData.Objectives`:

```text
Briefing -> ScanShard -> InterrogateNpc -> ReconstructScene -> MakeDecision -> Report
```

y publica eventos de C# a los que se suscriben los nodos de la escena (objetos de interés, guardias, interrogatorio, reconstrucción, panel de decisión, vuelta al Lobby). Los tres casos (Case01 con su Habitación 404, Case02 y Case03) se juegan de principio a fin. Ver [[cases]] y [[lobby]].

### 4.4 Rune Shards / Loadout

Cada `RuneShard` es una palabra o frase en inglés con su traducción, categoría gramatical, tema, facción y rareza. Se descubren escaneando objetos y se equipan en el Lobby (`ShardLoadout`, RAM por rareza, sinergias por facción); el loadout entra al prompt del interrogatorio. Regla de diseño: aprender una palabra desbloquea una acción, una opción de diálogo, una pista o una ventaja concreta. Ver [[shards]].

### 4.5 UI e idioma

La UI son escenas `.tscn` con nodos reales y el tema común `UI/G3MM4Theme.tres` (Rajdhani para leer, Cinzel para títulos). La UI interna de G3MM4 va en español; el mundo (NPCs, carteles, terminales) en inglés, y todo texto del mundo se puede traducir con el botón «Traducir» ([[translation]]).

## 5. Plataformas

- **PC y editor:** Ollama en `http://localhost:11434` con `gemma4:e2b`. `StubEngine` para trabajar en UI sin modelo.
- **Android:** LiteRT-LM con Gemma 4 E2B (`gemma-4-E2B-it.litertlm`) en el plugin `G3MM4LiteRtLm`. Preset de exportación `Android` (Gradle build, arm64). La app descarga el modelo al primer arranque; `adb push` sirve de atajo. Exportación y prueba en el dispositivo: [[android-device-test]].

## 6. Pruebas

- Tests NUnit de Core sin motor: `dotnet test godot/Tests`.
- Escenas de prueba headless en `godot/Scenes/Test/` que salen con 0 o 1: ida y vuelta al Lobby, un caso entero por cada caso (contra Ollama), sistemas sueltos, descarga y precarga del modelo.
- `InferenceSmoke.tscn` contra Ollama; `AndroidInferenceTest.tscn` en el teléfono.
- Lo que no cubren (táctil, la mayoría de detalles de UI, Android) se prueba a mano.

## 7. Hitos

- **Hito 1 — Base ordenada.** Hecho.
- **Hito 2 — Datos editables** (`RuneShard`, `NPCProfile`, `CaseData` y sus `.tres`). Hecho.
- **Hito 3 — Prompts versionados.** `PromptAsset` hecho; NPCs, traducción y Marius aceptan un `PromptAsset`. Pendiente: los sub-prompts fijos que siguen en código y separar los prompts cyberpunk antiguos de los rune-cyberpunk actuales.
- **Hito 4 — Vertical slice del Caso 01.** Hecho: escaneo, interrogatorio con Aegis-7, Habitación 404, decisión y vuelta al Lobby.
- **Hito 5 — Android real.** Runtime elegido: LiteRT-LM con Gemma 4 E2B. Exportación, descarga del modelo y precarga hechas; el APK arranca en un teléfono. Pendiente: medir carga, memoria y latencia en dispositivo con LiteRT-LM 0.21.0.

## 8. Riesgos abiertos

- Rendimiento y memoria del modelo en teléfonos de gama media.
- Salida estructurada sin validación fuerte.
- GDD cyberpunk antiguo duplicado con el rework rune-cyberpunk; prompts desalineados con el lore actual.
- La exportación de C#/.NET a Android es experimental en Godot.

El ciclo que tiene que funcionar de forma estable, editable y medible es:

```text
caso -> pista -> shard -> diálogo en inglés -> validación del LLM -> consecuencia
```
