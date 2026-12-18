---
type: reference
project: G3MM4
status: maintained
summary: Cómo añadir contenido y código nuevo al proyecto Godot respetando la arquitectura — para diseñadores y para agentes.
---

# Contribuir a G3MM4

Esta guía consolida los **patrones establecidos** para añadir contenido y código al juego en Godot 4.8 .NET (rama `main`, carpeta `godot/`). Antes de improvisar un enfoque nuevo, comprueba si tu caso encaja aquí. La regla general: **contenido nuevo = un `.tres` editable, no código nuevo**.

Prerrequisitos: haber leído [`AGENTS-godot-base.md`](AGENTS-godot-base.md), [`TDD.md`](TDD.md), el `Systems/*.md` del sistema que vas a tocar y las [convenciones del motor](#convenciones-del-motor) del final de esta guía.

**Crear un recurso en el editor de Godot:** panel *FileSystem* (*Sistema de archivos*) → clic derecho en la carpeta → *Create New > Resource…* (*Crear nuevo > Recurso…*; abajo, «Recurso…») → busca el tipo (`NPCProfile`, `RuneShard`, `CaseData`, `PromptAsset`…; aparecen porque son `[GlobalClass]`) → guárdalo como `.tres`. También vale duplicar un `.tres` parecido (clic derecho → *Duplicate…*) y cambiar sus campos, que es lo más rápido. Los `.tres` son texto: se revisan con `git diff`.

**Comprobar datos siempre que toques `Data/`:** `godot --headless --path godot res://Tools/ValidateData.tscn` (desde la raíz). Falla si un `.tres` apunta a un archivo que no existe, si un recurso perdió su script o si hay un `null` donde hace falta una referencia.

> Los `.tres` de `godot/Data/` son la fuente: se editan en Godot (o a mano).

---

## Añadir un NPC nuevo

**Cuándo:** vas a introducir un personaje interrogable en un caso.

1. **Crear el `NPCProfile`** en `godot/Data/NPCs/` (o `NPCs/CaseNN/`): *Crear nuevo > Recurso… > NPCProfile*, guardado como `<Nombre>.tres`.
2. **Rellenar el recurso** (Inspector):
   - Grupo *Identity*: `NpcId` único (`kaito`, `aegis_7`, `eidolon_404`), `DisplayName` («Kaito»), `Role`, `FactionTag`, `Portrait` (opcional), `Voice` (opcional: un `VoiceProfile` de `godot/Data/Speech/` para que «Escuchar» lea sus líneas con su voz; duplica `Aegis7Voice.tres` y cambia la voz de Flite, el tono, el estiramiento y el bus (un bus nuevo se añade en el panel Audio, que guarda `default_bus_layout.tres`). Vacío = voz por defecto. Ver [[Systems/speech]]).
   - Grupo *Interrogation*: `Disposition`, `BaseTension`, `StartingCooperation`, `GrammarFocus` (opcional: «past simple», «conditional»…).
   - `ShortBio`: 2-3 líneas de contexto que el LLM verá.
   - `RewardShards`: los `RuneShard` que el NPC entrega al ser convencido.
3. **Prompt del NPC.** Dos opciones (preferir la primera):
   - **A) `PromptAsset` (recomendado):** crea `godot/Data/Prompts/Interrogation/npc_<id>_default.tres` (*Recurso… > PromptAsset*). Rellena `PromptId` (`interrogation.<id>`), `Template` con el placeholder `{NPC}`, y arrástralo al campo `SystemPromptAsset` del NPC. Ver [[Systems/prompts]].
   - **B) `LegacySystemPrompt`:** el texto pegado en el propio NPC. Solo para NPCs existentes.
4. **Añadirlo al caso:** abre `godot/Data/Cases/CaseNN_*.tres` y añade el NPC al array `Npcs`.
5. **Colocarlo en la escena** del caso (`godot/Scenes/Cases/CaseNNTest.tscn`): instancia `Scenes/Cases/Parts/GuardTarget.tscn` bajo `World/Interrogation_Targets` (arrastrarla al árbol o *Instanciar escena hija*), llámala `Guard_<Nombre>` y activa **Hijos editables** (clic derecho sobre la instancia). Luego:
   - En la instancia: `NpcProfile` (el nuevo NPC), `InterrogationUI` (el `InterrogationGameUI` de la escena, dentro de la instancia de `Scenes/System/InferenceEngine.tscn`) e `InspectionUiToClose` (el `CaseInterestInspectionUI` de la escena). Son obligatorios: si faltan, la consola dice `has no InterrogationUI wired` y el guardia no abre nada.
   - `RequireGateUnlock` y `RelevantObjectGate`: para exigir los objetos relevantes antes de poder hablar. Con `RequireGateUnlock` activo, la puerta también es obligatoria.
   - En sus hijos: la textura y escala de `Sprite` y la forma de `Collider`. La plantilla trae un cuadrado de 16 px y una forma de 16×16 propia de la instancia; si copias la forma de otro guardia, pulsa **«Make Unique»** antes de redimensionarla, o cambiarás la de todos los que la comparten.
6. `ValidateData`, y el flow test del caso (`Scenes/Test/CaseNNFlowTest.tscn`) si existe.

**Cross-reference:** [[Systems/interrogation]], [[Systems/prompts]], [[Systems/cases]]

---

## Añadir un shard de vocabulario nuevo

**Cuándo:** el jugador debe descubrir una palabra o frase en inglés.

1. **Crear el `RuneShard`** en `godot/Data/RuneShards/Case<N>/` (*Recurso… > RuneShard*).
2. **Rellenar campos:**
   - `RuneId`: `case<N>_<slug>` único (era `ShardId` en los documentos viejos).
   - `DisplayName`: la palabra visible («WINE»).
   - `AncestralWord`: la palabra en inglés que el jugador ve en el mundo.
   - `BajoDialecto`: la traducción interna (español de G3MM4).
   - `Category` (enum): `Noun`, `Verb`, `Adjective`, `Phrase`, `Protocol`, `Quantity`, `Connector`…; `Rarity`, `InitialState`, `PowerLevel`.
   - `GrammarTag`, `TopicTag`, `FactionTag`, `Description`: contexto pedagógico y de mundo.
3. **Añadirlo al caso:** en `CaseData.AvailableShards` (todos los obtenibles) y/o `RequiredShards` (los necesarios para el objetivo).
4. **Añadirlo al catálogo** `godot/Data/Shards/RuneShardCatalog.tres`, que alimenta el loadout del Lobby. `ValidateData` comprueba que cubra los shards de los casos registrados.
5. **Asociarlo a un objeto de escena:** ver «Añadir un objeto de interés» abajo; en el objeto, `RewardShard` = el shard y `Kind = Useful`.

**Cross-reference:** [[Systems/shards]], [[Systems/cases]]

---

## Añadir un objeto de interés

**Cuándo:** algo del escenario que el jugador puede escanear (útil, con su shard, o basura que solo da texto).

1. En la escena del caso, **instancia `Scenes/Cases/Parts/InterestObject.tscn`** bajo el nodo de objetos (`World/Interest_Objects` en los casos 02 y 03, `Case01_InterestObjects` en el 01) y llámalo `Interest_<PALABRA>_<Cosa>`.
2. **Activa Hijos editables** en la instancia (clic derecho). Sin eso no se pueden tocar `Sprite` ni `Collider`, y si se editan a mano en el `.tscn` sin la marca `[editable path="…"]`, el siguiente guardado del editor los borra.
3. **En la instancia** (Inspector, grupo *Case*): `CaseController` y `InspectionUi` (el `CaseInterestInspectionUI` de la escena) son obligatorios; `Kind` (`Useful` o `Trash`), `RewardShard` si es útil, y en *Inspection* `DisplayNameRaw`, `CaseInformation` (útil) o `IrrelevantInformation` (basura). Colócalo moviendo la instancia.
4. **En sus hijos:** la textura, escala y orden de dibujo de `Sprite`, y la forma de `Collider`, que es la zona que se puede pulsar. La plantilla trae un cuadrado de 16 px (`InterestObject_Square.png`) y un `RectangleShape2D` de 16×16 propio de cada instancia, para que el objeto se vea y se pueda seleccionar en cuanto se suelta. **Antes de cambiar el tamaño de una forma copiada de otro objeto, pulsa «Make Unique»** en el recurso: los objetos que ya existen comparten una sola forma por escena (`RectangleShape2D_interest` en el Caso 02, por ejemplo), y redimensionarla cambia la zona de todos.
5. No hace falta registrarlo en ningún sitio: el objeto entra solo en el grupo `case_interest_objects`, donde lo ven `CaseInterestInput2D` (ratón y toque) y la puerta `CaseRelevantObjectGate` (si es útil, cuenta para desbloquear el interrogatorio).
6. Prueba: smoke-run de la escena sin líneas `has no … wired`, y el flow test del caso.

**Cross-reference:** [[Systems/cases]], [[Systems/detective-inspection]]

---

## Añadir un caso nuevo

**Cuándo:** vas a introducir una investigación completa (Case04…).

1. **`CaseData`** en `godot/Data/Cases/CaseNN_<Título>.tres`.
2. **Campos:** `CaseId`, `Title`, `Difficulty`, `Briefing` (y `BriefingSpanish`), `Truth`, `LocationId`, `FactionTag`, `Prerequisites`, `WorldSceneName`, `AvailableShards`, `RequiredShards`, `Npcs`, `Objectives`, `Endings`, `CoverArt` y `LockedTeaser` (tarjeta del Lobby).
3. **`Prerequisites`:** los `CaseData` que deben estar completados para desbloquearlo. Vacío = disponible desde el arranque. Una entrada vacía (`null`) **bloquea** el caso a propósito.
4. **`WorldSceneName`:** el nombre de la escena **sin ruta ni extensión** (`Case04Test`). El Lobby carga `res://Scenes/Cases/<WorldSceneName>.tscn`; si está vacío, `<CaseId>Test`. No hay lista de escenas del build que mantener: si el archivo no existe, `EnterCase` lo rechaza con un `GD.PushError` y no guarda nada.
5. **`Objectives`:** array ordenado de `CaseObjectiveData` (sub-recursos), cada uno con `ObjectiveId`, `Title`, `Description` y `Type`: `Briefing`, `ScanShard`, `InterrogateNpc`, `ReconstructScene` (con su `ReconstructionPuzzle`), `MakeDecision`, `Report`.
6. **`Endings`:** al menos 2 `CaseEndingData`, con `EndingId`, `Title`, `Summary`.
7. **Escena de investigación:** duplica `godot/Scenes/Cases/Case03Test.tscn` como `CaseNNTest.tscn` (es la plantilla más limpia: mundo, `CaseNN_Runtime`, puerta, interrogatorio, traducción, HUD y panel de decisión) y cambia:
   - `CaseNN_Runtime/CaseController.CaseData` → tu caso. Deja el `LobbyReturnBridge` hermano: reporta la finalización y vuelve a `res://Scenes/Lobby.tscn`.
   - Los objetos de interés (uno por shard, instancias de `Scenes/Cases/Parts/InterestObject.tscn`, ver arriba) y los guardias (uno por NPC, instancias de `Scenes/Cases/Parts/GuardTarget.tscn`, ver «Añadir un NPC nuevo»).
   - El `HeaderText` del `CaseDecisionPanel` (`Scenes/UI/CaseDecisionPanel.tscn`): sus botones leen los finales del caso.
   - Si un objetivo es `ReconstructScene`, mira `Case02Test.tscn`: necesita `ReconstructionUI` y `CaseReconstructionBinder`, o el caso se queda parado antes de la decisión.
   - **Los cables del `CaseController`.** Unos 15 nodos llevan `CaseController = NodePath("…/Case03_Runtime/CaseController")`: si renombras `Case03_Runtime`, cambia todas esas rutas (`grep -n Case03_Runtime` en la escena nueva). Conserva las líneas `[editable path="…"]` del final: sin ellas, guardar la escena en el editor borra los cables del `DecisionPanel` y del interrogatorio. Al probarla, ninguna línea `has no CaseController wired` ni `has no … wired` (ver [[cases]], «Cómo llega cada nodo a su `CaseController`» y «Las demás dependencias»).
   - **El botón HACKEAR** ya viene dentro del interrogatorio: cablea su `Decoder` a la `TranslationUI` de la escena (override de `…/InterrogationUI/Canvas/MainPanel/InputBar/Row/HackButton`, como en `Case03Test.tscn`).
8. **Registrar en el Lobby:** en `godot/Data/Lobby/LobbyCaseRegistry.tres`, añade al array `Cases` un `LobbyCaseEntryData` con tu `CaseData` y `AlwaysAvailable = false`. Añade sus shards a `RuneShardCatalog.tres`.
9. **Probarlo:**
   - `ValidateData` y `godot --headless --path godot --quit-after 30 res://Scenes/Cases/CaseNNTest.tscn`: sale con 0 y sin líneas `ERROR` (salvo la fuga de audio conocida: ver `CLAUDE.md`, «Smoke-run», y [[lobby]], «Post-mortems»).
   - Un flow test: copia `Scenes/Test/Case03FlowTest.tscn` y su driver `Game/Cases/Diagnostics/Case03FlowTestDriver*.cs`, y adapta los nombres de nodos. Se ejecuta con `-- --quit-when-done` (sale con 0 si todo va bien; usa la ranura de guardado 91, no la del jugador).
   - A mano: `godot --path godot`, entrar al caso desde el Lobby, jugarlo y volver.

El diseño de Case02 y Case03 (`documentacion/Case02/`, `documentacion/Case03/`) sirve de modelo para escribir el de un caso nuevo antes de crear los recursos.

**Cross-reference:** [[Systems/cases]], [[Systems/lobby]]

---

## Añadir un prompt para el LLM

**Cuándo:** vas a cambiar cómo se le habla al modelo — para un NPC, para el detective, para el generador de puzzles.

1. **Crea un `PromptAsset`** en `godot/Data/Prompts/<Sistema>/` (*Recurso… > PromptAsset*).
2. **Rellenar:**
   - `PromptId`: estable (`interrogation.aegis_7`, `translation.free_gen`, `cases.marius_narrator`).
   - `Purpose`: descripción para el próximo humano o agente.
   - `Template`: cuerpo del prompt con placeholders `{NAME}` (llaves, no `$NAME`).
   - `FewShots` (opcional): ejemplos que se anteponen al template.
3. **Asignarlo** al campo del consumidor:
   - NPCs: `NPCProfile.SystemPromptAsset`.
   - Marius por objeto: `CaseInterestObject2D.DetectivePromptOverride`.
   - Traducción: `TranslationGameUI.FreeGenerationPromptOverride` / `FromSourcePromptOverride`.
4. **Placeholders soportados por consumidor:** ver la tabla de [[Systems/prompts]].
5. **Si necesitas un placeholder nuevo:** hay que añadir la sustitución en el builder de Core que consume el prompt (y su test). Es un cambio de código, no solo de datos.

**Cross-reference:** [[Systems/prompts]]

---

## Añadir un mentor / voz narrativa nueva

**Cuándo:** además de Marius, quieres otro personaje que comente algo.

Hoy solo Marius está cableado (`CaseInterestTextBuilder` en Core, disparado por `CaseInterestObject2D`). Para un mentor nuevo:

1. Un `PromptAsset` con la voz del nuevo mentor.
2. Un `[Export] public PromptAsset <Mentor>PromptOverride { get; set; }` en el nodo que dispara la voz.
3. Renderizar con `PromptTemplateRenderer.Render(asset, substitutions)` (acepta `IPromptAsset`).
4. Streamear al `Label` de destino con `DetectiveNarratorRequest` (o uno análogo), comprobando `IsInstanceValid` en cada callback.

**Cross-reference:** [[Systems/detective-inspection]], [[Systems/prompts]]

---

## Añadir un script nuevo

**Cuándo:** necesitas comportamiento que ningún nodo existente cubre.

1. **Separar lógica y nodo.** Lo que se pueda decidir sin el motor va en `godot/Core/<Sistema>/` (namespace `G3MM4.<Sistema>`, **sin `using Godot`**) y recibe interfaces de Core (`ICaseData`, `INpcProfile`, `IInferenceEngine`…). El nodo va en `godot/Game/<Sistema>/` (namespace `G3MM4.Game.<Sistema>`; los `Control` en `UI/`, los Resources en `Data/`). Un sistema nuevo crea sus dos carpetas.
2. **Tipos:** `public partial class X : Node` / `Node2D` / `Control`. Un Resource de contenido lleva `[GlobalClass]`. Después de añadir o mover scripts, `godot --headless --path godot --import` genera su `.uid`; commitéalo.
3. **Ciclo de vida:** suscripciones en `_EnterTree`, bajas en `_ExitTree`; preparación única en `_Ready`. Tras cada `await`, `if (!IsInstanceValid(this)) return;`.
4. **Inferencia:** `[Export] public InferenceEngineBase InferenceEngine { get; set; }` y `_engine = InferenceEngineBase.Find(this, InferenceEngine);`. Nunca HTTP ni el plugin directamente.
5. **Tamaño:** ≤200 líneas (AGENTS §3.3). Si crece, dividir por responsabilidad; las clases `partial` separan exports y cableado (`TranslationGameUI.Exports.cs`, `.Wiring.cs`).
6. **Sin logs de desarrollo.** Solo `GD.PushError`/`GD.PushWarning` en rutas de fallo reales.
7. **Input:** acciones del `InputMap` (`project.godot`) en `_UnhandledInput`/`_GuiInput`. Una acción nueva se añade al `InputMap`, no se lee la tecla cruda.
8. **Datos:** todo valor ajustable → `[Export]`. Contenido nuevo → un Resource. No hardcodear.
9. **Compilar:** `dotnet build godot/G3MM4.csproj` con 0 errores y 0 warnings nuevos.
10. **Documentar:** actualizar `Systems/<sistema>.md` en el mismo turno (AGENTS §4.4). Sistema nuevo: crear su `.md` desde [`_templates/system.md`](_templates/system.md).

---

## Añadir un test

**Cuándo:** vas a proteger lógica de Core (parser, builder de prompts, reglas de un sistema) contra regresiones.

1. **Ubicación:** `godot/Tests/<Sistema>/<TypeName>Tests.cs`, proyecto `godot/Tests/G3MM4.Core.Tests.csproj` (NUnit, referencia directa a Core).
2. **Namespace:** `G3MM4.Tests`.
3. **Patrón:** se llama a Core directamente. Los datos se fingen con las clases de `Tests/Support/` (`FakeCaseData`, `FakeRuneShard`, `FakePromptAsset`, `FakeNpcProfile`); un motor de inferencia falso implementa `IInferenceEngine`. Para leer un `.tres` real, `Tests/Support/TresFile.cs` (ejemplo: `Case03DesignDataTests`).
4. **Ejecutar:** `dotnet test godot/Tests` (todos) o `dotnet test godot/Tests --filter <Clase>`.
5. Lo que solo existe con el motor (nodos, escenas, UI) no entra aquí: se cubre con una escena de prueba en `godot/Scenes/Test/` que se ejecuta headless con `-- --quit-when-done` y sale con 0 o 1, como `LobbyRoundTripTest.tscn` o los `CaseNNFlowTest.tscn`.

---

## Flujo de git: una rama por cambio

`main` siempre compila y pasa las pruebas: es lo que se exporta al teléfono. Nadie (persona o agente) trabaja directamente sobre ella.

**1. Una rama por cambio, desde `main` al día.**

```
git fetch origin
git switch -c feat/decodificador-relleno --no-track origin/main
```

(Así funciona también dentro de un worktree, donde `main` está ocupada por el checkout principal.) Una rama ya fusionada no se reutiliza: tras el squash su historia ya no coincide con `main`. El siguiente cambio empieza en una rama nueva.

Prefijos: `feat/` (algo nuevo para el jugador), `fix/` (un fallo), `docs/`, `refactor/` (mismo comportamiento), `chore/` (herramientas, build), `test/`. El nombre dice el cambio en pocas palabras, en minúsculas con guiones. Un cambio = una rama: si a mitad de camino aparece otro arreglo que no tiene que ver, va en su propia rama, aunque sea de una línea. Eso es lo que permite llevarse luego uno sin el otro.

**2. Commits pequeños y que se sostienen solos.** Cada commit compila, pasa `dotnet test godot/Tests` y hace una sola cosa, con su test y su documentación en el mismo commit. Así un `git cherry-pick` de ese commit funciona en otra rama sin arrastrar nada. Mensajes en inglés con el estilo convencional (`feat(translation): …`, `fix(android): …`): la primera línea dice qué cambia para quien juega o mantiene; el cuerpo, por qué.

- Nada de commits «wip» o «arreglos» en `main`: se ordenan antes de abrir el PR (`git rebase -i` o se aplasta al fusionar).
- Lo generado se regenera, no se edita a mano ni se resuelve un conflicto en él: `documentacion/Systems/eventos.md` con `python3 godot/Tools/event_map.py`. Si un cherry-pick choca ahí, acepta cualquier lado y vuelve a generarlo.
- Los `.import` y `.uid` que escribe Godot van en el mismo commit que el archivo al que acompañan.

**3. Al terminar: ponerse al día y abrir un PR.**

```
git fetch origin && git rebase origin/main      # la rama queda encima de main, sin commits de merge
git push -u origin feat/decodificador-relleno
gh pr create --fill --base main
```

Si después de abrir el PR hay arreglos de la revisión y vuelves a hacer rebase, el `git push` normal falla porque reescribiste la rama: usa `git push --force-with-lease`. Es la única historia que se reescribe, y solo en **tu** rama de PR; en una rama que comparte otra persona, en vez de rebase haz `git merge origin/main`.

El PR dice qué se verificó (tests, pruebas de flujo, capturas) y qué no (teléfono, tacto), como en «Antes de cerrar cualquier PR / turno». Antes de fusionar lo revisa alguien que no lo escribió: otra persona o un agente revisor independiente.

**4. Fusionar aplastando (squash).** Cada PR entra en `main` como **un solo commit** con el título del PR. Así cada funcionalidad es un commit: para llevarla a otra rama (una versión publicada, una rama de pruebas) basta `git cherry-pick <ese commit>`, y para deshacerla, `git revert <ese commit>`. La rama se borra al fusionar.

```
gh pr merge <número> --squash
git branch -D feat/decodificador-relleno       # y git worktree remove <ruta> si trabajabas en uno
```

GitHub borra la rama remota al fusionar y solo permite fusionar aplastando. (`--delete-branch` no hace falta, y desde un worktree falla al intentar volver a `main`.)

**5. Versiones.** Cada APK que sale del equipo lleva una etiqueta sobre el commit del que salió (`git tag -a v0.3.0 -m "…"` y `git push origin v0.3.0`), así un informe de fallo de un teléfono se reproduce con el código exacto. La etiqueta coincide con `version/name` del preset de Android en `godot/export_presets.cfg` (y `version/code` sube en cada APK que se instala encima de otro). Un arreglo urgente para una versión ya publicada se hace en `main` y se lleva con `git cherry-pick -x <commit>` (el `-x` anota de dónde vino) a una rama `release/v0.3` creada desde la etiqueta.

**Para agentes.** Cada agente trabaja en su propio worktree y su propia rama con los prefijos de arriba (nunca en el checkout principal de otro, nunca en `main`), con el mismo criterio de un cambio por rama. No hace `push --force` a `main` ni reescribe historia publicada salvo su propia rama de PR (`--force-with-lease`, ver arriba), no fusiona su propio PR sin revisión y no hace commits de archivos que no ha leído. Si dos agentes tocan el mismo `.tscn` a la vez, uno espera: las escenas se fusionan mal (ver abajo).

**Particularidades de un juego.**

- **Escenas y recursos (`.tscn`, `.tres`).** Son texto, pero un conflicto en ellos se resuelve mal a mano (ids `ExtResource`, `uid`, `load_steps`). Evita que dos ramas editen la misma escena a la vez; si pasa, quédate con una versión y rehaz el otro cambio en el editor. Un guardado del editor reescribe el archivo entero: haz commit solo de las escenas que tu cambio necesitaba tocar.
- **Binarios (arte, audio, fuentes).** Están marcados como binarios en `.gitattributes`: git no intenta fusionarlos. Un binario cambiado en dos ramas es un conflicto que solo se resuelve eligiendo uno. Una hoja de sprites nueva va en su propio commit (o PR), separada del código que la usa, para que se pueda revisar y revertir sola.
- **Lo que no va en git:** la carpeta `.godot/`, las exportaciones (APK, AAR compilados), los modelos (`*.litertlm`, se descargan), los worktrees de agentes (`.claude/worktrees/`), los secretos (`.env*`, keystores de firma `*.keystore`/`*.jks`) y los archivos personales. Ya lo cubre `.gitignore`; si añades un tipo nuevo de artefacto, añádelo ahí.
- **Archivos grandes.** Hoy el repositorio pesa ~95 MB y no usa Git LFS. Si se empiezan a versionar binarios grandes que cambian a menudo (vídeo, audio largo, hojas de animación de muchos MB), conviene pasar esos tipos a LFS antes de que el historial crezca: después cuesta reescribirlo.

## Antes de cerrar cualquier PR / turno

Checklist obligatorio (AGENTS §9):

- [ ] `dotnet build godot/G3MM4.csproj`: 0 errores, 0 warnings nuevos.
- [ ] `dotnet test godot/Tests`: todo en verde.
- [ ] `ValidateData` sin problemas si se tocó `Data/`.
- [ ] Si se añadió, quitó o cambió un `event`, un `[Signal]`, un `?.Invoke(` o una suscripción (`+=`/`-=`, `Connect`, conexión del editor): `python3 godot/Tools/event_map.py` regenera [[eventos]] y su sección «Avisos» no tiene nada nuevo sin explicar. El mapa es heurístico: ayuda a revisar, no garantiza que cada `+=` tenga su `-=`. `--check` sale con 1 si su estructura quedó desactualizada.
- [ ] Las escenas tocadas cargan headless, el proceso sale con 0 y sin líneas `ERROR` (salvo la fuga de audio conocida: ver `CLAUDE.md`, «Smoke-run», y [[lobby]], «Post-mortems»), y se ejecutó el flow test que las cubre.
- [ ] Ningún script nuevo supera ~200 líneas sin justificación explícita.
- [ ] Sin logs de desarrollo en el código del juego.
- [ ] El contenido nuevo se agregó como `.tres`, no como ramas de código.
- [ ] `Systems/*.md` del sistema tocado se actualizó en el mismo turno.
- [ ] Ninguna escena se guardó sin que la tarea lo exija.
- [ ] Se declaró qué se verificó (build, tests, flow tests, capturas) y qué no (Android, táctil).

---

## Anti-patrones aprendidos (evitar)

### Suscripción por lambda con closure — leaks garantizados

[[eventos]] marca estos casos como **BUG -= lambda** y avisa de los `+=` sin `-=` que encuentra (es heurístico): revísalo después de tocar una suscripción.

Al refactorizar una suscripción de *method-group* a *lambda con closure*, este patrón **es siempre bug**:

```csharp
// ❌ WRONG: cada lambda es un closure fresco → -= no matches → handler leak
event -= (a, b) => HandleClosed(a, b, someCapture);
_cached = (a, b) => HandleClosed(a, b, someCapture);
event += _cached;
```

Delegate equality compara `Target + Method`. Cada lambda con closure produce un **nuevo Target**, así que `-=` con una lambda recién creada nunca coincide con una suscripción previa. Cada re-suscripción agrega un handler que nadie puede quitar.

**Solución correcta:**

```csharp
// ✅ Idempotente: siempre quita el handler cacheado antes de resuscribir
public void Subscribe(...) {
    Unsubscribe();   // usa el _cached actual
    _cached = (a, b) => HandleClosed(a, b, someCapture);
    event += _cached;
}
```

O simplemente *method group* si el estado capturado es un campo:

```csharp
// ✅ Method group compara por método — dedupe automático
event -= HandleClosed;
event += HandleClosed;
```

Descubierto por workflow adversarial (2026-07-13, `Room404EidolonSession.Subscribe`).

### Suscribirse en `_Ready` — los handlers se pierden al reparentar

`_Ready` corre una sola vez por nodo; `_EnterTree`/`_ExitTree` corren cada vez que entra o sale del árbol. Un `CaseController` con `PersistAcrossScenes` se mueve bajo la raíz del árbol para sobrevivir al cambio de escena (Case01 → Room 404): si sus oyentes se suscribieron en `_Ready` y se dieron de baja en `_ExitTree`, al volver a entrar ya no escuchan. Regla: **conectar en `_EnterTree`, desconectar en `_ExitTree`**.

### Usar el nodo después de un `await` sin comprobarlo

Una petición al LLM tarda segundos; mientras tanto la escena puede cambiar y el nodo liberarse. Acceder a un nodo liberado lanza `ObjectDisposedException`. Tras **cada** `await`, y en cada callback de streaming (`onToken`, `onComplete`, `onError`): `if (!IsInstanceValid(this)) return;`. Lo mismo para cualquier otro nodo guardado en un campo.

### Escribir `SelfModulate` en un gráfico con `ButtonColorTint`

`ButtonColorTint` (hijo del `Button`) tiñe el gráfico de un botón según su estado: es dueño del `SelfModulate` de su gráfico y lo recalcula como `ImageColor × color del estado` en cada hover o pulsación. Un script que escribe `SelfModulate` directamente ve su color borrado al siguiente hover. Regla: **`ButtonColorTint.SetImageColor(graphic, c)`** (ejemplos: `CaseSelectionButton`, `DifficultySelector`).

### UI en nodos persistentes — el canvas muere, la UI no

Si un script que referencia hijos de un canvas de escena (labels, botones) vive en el autoload `LobbyController` o en un `CaseController` persistido, al cambiar de escena el canvas se libera y el script se queda con referencias a nodos muertos. **Regla:** separar estado persistente de UI local de escena. En el Lobby:
- `LobbyController` es el autoload (`Scenes/System/LobbyController.tscn`): solo estado.
- `LobbyUI` vive en el `LobbyCanvas` de `Scenes/Lobby.tscn` y llega al autoload con `LobbyController.Resolve(this)`.

### Handlers de singletons persistentes: comprueba cada nodo

Cuando un nodo recibe eventos de un singleton persistente (`LobbyController`, un `CaseController` persistido) después de que su escena cambió, cada acceso a otro nodo debe ir guardado con `IsInstanceValid(node)`. Una sola excepción desanuda la invocación del evento e **impide que corran los handlers siguientes**, incluido el que devuelve al Lobby: el jugador queda atrapado en el caso terminado.

### `GetChildren()` y colecciones de Godot sin liberar — crash al salir

`GetChildren()` devuelve un `Godot.Collections.Array` cuya parte nativa solo se libera en su finalizador de .NET si nadie lo libera antes. Si el finalizador corre cuando el motor ya se cerró, el proceso muere con un SIGSEGV al salir y sin ninguna línea `ERROR`. Se usa `NodeChildren.Of(node)` (`godot/Game/Shared/NodeChildren.cs`), y lo que devuelve el motor como `Array`/`Dictionary` (`IntersectPoint`…) se libera con `using`. Ver [[cases]], «Post-mortems».

### Buscar colaboradores en el árbol en vez de cablearlos

`SceneQuery.FindFirst<T>`, `GetFirstNodeInGroup` o subir por los padres «por si no está cableado» esconden los errores: con dos interrogatorios en la escena se elige uno al azar, y sin ninguno el nodo no hace nada en silencio. Exporta la dependencia, cabléala en el `.tscn` y compruébala con `RequiredWire.Check(this, Export, nameof(Export))`, que avisa una vez. Solo se busca cuando ver **todos** los nodos de un tipo es la función (objetos de interés, guardias): esos nodos entran solos en un grupo en `_EnterTree` y se leen con `SceneGroup.Members<T>`. Ver [[cases]], «Las demás dependencias».

### Escena instanciada sin `anchors_preset` o sin `[editable]`

Un override sobre un nodo interno de una instancia sin `[editable path="…"]` se pierde al guardar en el editor, también en instancias anidadas (hace falta la marca en cada nivel). Y una escena que se instancia debe guardar `anchors_preset` en sus `Control` anclados (también `0`, porque el valor por defecto de la clase es `-1`): si no, el guardado de la escena que la instancia lo escribe como override y al recargar reinicia los offsets. El preset también fija `grow_*`; un `grow_* = 1` escrito a mano tras un preset que implica otro valor no sobrevive al guardado (el editor no escribe valores por defecto). Ver [[cases]], «Escenas instanciadas y guardado del editor».

### UI en español sin el grupo `player_language` — «Traducir» sobre el idioma del jugador

`TranslatableTextBinder` pone un botón «Traducir» en todo texto visible de 8 caracteres o más. La UI propia de G3MM4 está en español (GDD §3), el idioma que el jugador ya habla, así que su nodo raíz entra en el grupo `player_language` (en el `.tscn`: `groups=["player_language"]` en la cabecera del nodo, o en el Inspector, pestaña Node → Groups). Pasó el 2026-12-17 con el comunicador de Marius. Ver [[translation]].

### `File.Delete` + `File.Move` no es atómico

Para persistir estado (JSON de partida), `Delete(path); Move(tmp, path);` deja una ventana en la que un cierre pierde el save. `LobbySaveStore` escribe a un temporal y lo reemplaza (`File.Replace`, que en Unix es un rename atómico), guardando la versión anterior como `.bak` y un archivo ilegible como `.corrupted`.

### Referencias nulas en arrays exportados — trata null como «no satisfecho»

Si `CaseData.Prerequisites` contiene una entrada vacía, es tentador ignorarla (`if (prereq == null) continue;`). Eso **desbloquea el caso en silencio**, porque `[null]` pasa «todos los prerrequisitos completados». Regla: un `null` inesperado en un array de referencias falla el gate (`return false`) para que el problema se vea. `ValidateData` además lo reporta antes de jugar.

### Renombrar un `[Export]` o un nodo

Godot guarda los valores por nombre de propiedad y las referencias por `NodePath`. Un `[Export]` renombrado pierde su valor en todos los `.tres`/`.tscn` sin error al compilar; un nodo renombrado rompe los `NodePath` que lo apuntaban. Antes de renombrar: `grep -rn "<NombreViejo>" godot/`, y después `ValidateData` más una carga headless de las escenas afectadas.

## Convenciones del motor

Lo que hay que saber para colocar arte, física y cámaras sin sorpresas.

### Escala del mundo

- **Las distancias son píxeles y la Y apunta hacia abajo.** Una «unidad de mundo» son 100 px: es la medida en la que se expresan los tamaños de cámara (`CameraFollow2D.OrthographicSize`) y la escala de los sprites. Las velocidades van en px/s (G3MM4 camina a 196 px/s). La gravedad es la de Godot por defecto (980 px/s²).
- **Tamaño de los sprites.** Un sprite pintado a una densidad de *N* píxeles por unidad se escala a `100 / N`: densidad 100 → escala 1, 200 (G3MM4, Aegis, objetos del hotel) → 0,5, 16 (`Ground_Sprite`, `InterestObject_Square`) → 6,25. Los `SpriteFrames` la llevan en `metadata/pixels_per_unit`.
- **Pivote.** Los `Sprite2D` centrados se dibujan alrededor del centro de la textura. Los fotogramas de las animaciones están rellenados (`margin` del `AtlasTexture`) para que el pivote del personaje quede en el centro; un sprite suelto con otro pivote usa `offset`.
- **Filtro.** El filtro es del nodo (`CanvasItem.texture_filter`), no de la importación. El del proyecto es lineal. El pixel art va con `texture_filter = 1` (Nearest) en su nodo: `EidolonIdle`, `Ground_Sprite`, `InterestObject_Square`, `Items01`, `Items03`, `LH3Layers`, `LHBG`, `LHFront`, `LHMID`. Los `SpriteFrames` lo llevan en `metadata/texture_filter`. Sin mipmaps.
- **Orden de dibujo.** `z_index`; a igual valor, el orden del árbol.
- **Capas de física.** `Ground` es la capa 9 (máscara 256), y la usa el click-to-move.

### Cámara y pantalla

- El juego dibuja a 1920×1080 con `stretch_mode = canvas_items` y `aspect = expand`. `CameraFollow2D.OrthographicSize` = *S* muestra 2·S·100 px de mundo en vertical (zoom = alto del viewport / (200·S); el 3,74 del Caso 01 da zoom 1,444 a 1080 p).
- Un canvas diseñado a 1280×720 (superposiciones de los casos 02 y 03, Room 404) se escala con `Game/Shared/UI/ReferenceCanvasScaler.cs`, cuyo `Match` mezcla ancho (0) y alto (1).

### Física

- **Los cuerpos no se escalan.** La escala visual va en un hijo `Rig` con los gráficos, y las formas de colisión se dimensionan con la escala ya aplicada (G3MM4 usa 2,397).
- **La interpolación de física está activa en todo el proyecto** (`physics/common/physics_interpolation`), para que los cuerpos se vean fluidos en pantallas de más de 60 Hz. Trae dos obligaciones:
  - Un nodo que se mueve en cada fotograma desde `_Process` (cámara, parallax, movimiento de UI) pone `PhysicsInterpolationMode = Off`, o se dibuja a saltos del tick. Una `Camera2D` lo hace antes de entrar al árbol (en el constructor).
  - El código que teletransporta un nodo interpolado (escribe su posición fuera del paso de física o lo reparenta) llama a `ResetPhysicsInterpolation()` justo después, o se dibuja deslizándose desde el sitio viejo durante un tick. Los cuerpos se mueven con velocidades, no escribiendo su transform.

### Inferencia

Los detalles de cómo un nodo encuentra su motor, los hilos de los callbacks y `LenientJson` están en [[Systems/inference]], «Contrato público» y «Detalles de comportamiento». Para ver el árbol de una escena sin abrir el editor: un `.tscn` es texto, así que `grep '^\[node' godot/Scenes/X.tscn` lista sus nodos; con el juego en marcha, la pestaña *Remote* del editor enseña el árbol vivo. `Scenes/Test/GemmaChatTest.tscn` es un chat listo con su motor, para probar el modelo a mano.
