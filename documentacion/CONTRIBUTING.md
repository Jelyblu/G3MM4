---
type: reference
project: G3MM4
status: maintained
summary: Cómo añadir contenido y código nuevo al proyecto respetando la arquitectura — para diseñadores y para agentes.
---

# Contribuir a G3MM4

Esta guía consolida los **patrones establecidos** para añadir contenido y código al proyecto. Antes de improvisar un enfoque nuevo, comprueba si tu caso encaja aquí. La regla general: **contenido nuevo = asset editable, no código nuevo**.

Prerrequisitos: haber leído [`AGENTS-unity-base.md`](AGENTS-unity-base.md), [`TDD.md`](TDD.md), y el `Systems/*.md` del sistema que vas a tocar.

---

## Añadir un NPC nuevo

**Cuándo:** vas a introducir un personaje interrogable en un caso.

1. **Crear el `NPCProfile.asset`.** En Unity: `Assets/Gemma/Data/NPCs/` → click derecho → *Create > G3MM4 > Data > NPC Profile*.
2. **Rellenar el asset** (Inspector):
   - `NpcId`: identificador único (`kaito`, `aegis_7`, `eidolon_404`).
   - `DisplayName`: nombre visible ("Kaito").
   - `Role`, `FactionTag`, `Portrait`.
   - `Disposition`, `BaseTension`, `StartingCooperation`.
   - `GrammarFocus` (opcional): "past simple", "conditional", etc.
   - `ShortBio`: 2-3 líneas de contexto que el LLM verá.
   - `RewardShards`: array de `RuneShard` que el NPC entrega al ser convencido.
3. **Prompt del NPC.** Dos opciones (preferir la primera):
   - **A) `PromptAsset` (recomendado):** crea `Assets/Gemma/Data/Prompts/Interrogation/npc_<id>.asset` con *Create > G3MM4 > Data > Prompt Asset*. Rellena `PromptId` (`interrogation.<id>`), `Template` con placeholder `{NPC}`, y arrástralo al slot `SystemPromptAsset` del NPCProfile. Ver [[Systems/prompts]] para el patrón de templates.
   - **B) Inline `_systemPrompt`** (legacy): pegar el string directamente en el campo `_systemPrompt` del NPCProfile. Solo para NPCs existentes; nuevos NPCs deberían usar (A).
4. **Añadir al `CaseData`.** Abrir `Assets/Gemma/Data/Cases/CaseXX_*.asset`, en `Npcs[]` añadir referencia al nuevo `NPCProfile`.
5. **Colocar en escena.** Crear un `CaseGuardInterrogationTarget2D` en la escena de investigación, asignarle:
   - `NpcProfile`: tu nuevo NPCProfile.
   - `InterrogationUI`: referencia a la `InterrogationGameUI` prefab en escena.
   - `RelevantObjectGate` (opcional): para gating de "requiere shards X antes de poder hablar".

**Cross-reference:** [[Systems/interrogation]], [[Systems/prompts]], [[Systems/cases]]

---

## Añadir un shard de vocabulario nuevo

**Cuándo:** el jugador debe descubrir una palabra o frase en inglés.

1. **Crear el `RuneShard.asset`** en `Assets/Gemma/Data/RuneShards/Case<N>/` → *Create > G3MM4 > Data > Rune Shard*.
2. **Rellenar campos:**
   - `ShardId`: `case<N>_<slug>` único.
   - `DisplayName`: la palabra visible ("WINE").
   - `AncestralWord`: la palabra en inglés que el jugador ve en el mundo.
   - `BajoDialecto`: la traducción interna (español/dialecto de G3MM4).
   - `Category` (enum): `Noun`, `Verb`, `Adjective`, `Phrase`, `Protocol`, `Quantity`, `Connector`, etc.
   - `GrammaticalForm`: refinamiento textual ("past_participle", "quantity_phrase").
   - `Theme`, `Faction`, `Description`: contexto pedagógico y de mundo.
3. **Añadir al caso:** en `CaseData.AvailableShards[]` (todos los shards obtenibles) y/o `RequiredShards[]` (los necesarios para desbloquear el objetivo).
4. **Asociar a un objeto de escena:** en un `CaseInterestObject2D` de la escena, arrastrar el shard al campo `RewardShard`, y marcar `Kind = Useful`.

**Cross-reference:** [[Systems/shards]], [[Systems/cases]]

---

## Añadir un caso nuevo

**Cuándo:** vas a introducir una investigación completa (Case03, Case04…).

1. **`CaseData.asset`** en `Assets/Gemma/Data/Cases/CaseNN_<Título>.asset`.
2. **Campos:** `CaseId`, `Title`, `Briefing`, `Truth`, `LocationId`, `FactionTag`, `Prerequisites[]`, `WorldSceneName`, `AvailableShards[]`, `RequiredShards[]`, `Npcs[]`, `Objectives[]`, `Endings[]`.
3. **`Prerequisites[]`:** referencias a otros `CaseData` que deben estar completados antes de que este se desbloquee en el Lobby. Vacío = disponible desde el arranque.
4. **`WorldSceneName`:** nombre de la escena (sin `.unity`) que el Lobby cargará al pulsar *Enter*. Ej. `Case02Test`.
5. **`Objectives[]`:** array ordenado, cada uno con `Id`, `Title`, `Description`, y `Type` (enum): `Briefing`, `ScanShard`, `InterrogateNpc`, `ReconstructScene`, `MakeDecision`, `Report`.
6. **`Endings[]`:** al menos 2. Cada uno tiene `EndingId`, `Title`, `Summary`.
7. **Escena de investigación:** duplicar `Case01Test.unity` como `CaseNNTest.unity`, ajustar `CaseController._caseData`, poblar con `CaseInterestObject2D` que apunten a los shards. Añadir un `LobbyReturnBridge` para que la finalización reporte al Lobby y vuelva a `Lobby.unity`.
8. **Registrar en Lobby.** Abrir `Assets/Gemma/Data/Lobby/LobbyCaseRegistry.asset` y añadir una entrada nueva con el `CaseData` y `AlwaysAvailable = false` (o ejecutar el menú *G3MM4/Data/Seed Lobby Case Registry* para regenerarlo).

**Atajo para nuevos casos con diseño rico (workflow-driven):** ver la
carpeta `Assets/G3MM4/Editor/Case02/` como plantilla — el `Case02Seeder`
materializa 21 assets (14 shards + 3 NPCs + 3 prompts + 1 CaseData) desde
`documentacion/Case02/design.md`. Para Case03 en adelante: copiar y adaptar
los seeder + data files, luego menú *G3MM4/Data/Seed CaseNN (full)*.
Case03 ya sigue este camino (`Assets/G3MM4/Editor/Case03/`); los pasos para
probarlo están en `documentacion/Case03/design.md`, sección «Cómo probarlo
en Unity». Su scene builder agrega `Case03Test` a la lista de escenas del
build por su cuenta.

**Flujo completo Editor → Lobby → Caso jugable** (Angelina, primera vez o
tras un reset):

1. `G3MM4/Data/Seed Case02 (full)` — crea los 21 assets si faltan.
2. `G3MM4/Data/Seed Lobby Case Registry` — meter Case01 + Case02 en el registry.
3. `G3MM4/Scenes/REBUILD Lobby Scene (destructive)` — Lobby con la nueva
   topología (LobbyUI en el Canvas, no en el LobbyController persistente).
4. `G3MM4/Scenes/REBUILD Case02Test (destructive)` — escena jugable de
   Case02 con las mecánicas Case01 preservadas (5 `CaseInterestObject2D`
   para escanear shards, 3 `CaseGuardInterrogationTarget2D` para
   interrogatorios LLM de Solace/Kade/Ori-8, panel de decisión con los 2
   endings, `LobbyReturnBridge` para volver al Lobby).
5. **File > Build Profiles > Scene List** — ya viene configurada en
   `ProjectSettings/EditorBuildSettings.asset` (Lobby en el índice 0, así el
   build arranca en el hub). Solo verificar que esté en este orden:
   - `Assets/Gemma/Scenes/Lobby.unity`
   - `Assets/Gemma/Scenes/Test/Case01Test.unity`
   - `Assets/Gemma/Scenes/Test/Case01Room404.unity`
   - `Assets/Gemma/Scenes/Test/Case02Test.unity`

   Sin esto, `LobbyController.EnterCase` falla con `LogError` ("scene
   not in Build Settings") — arreglo intencional para que el error sea
   accionable (bug #7 del review adversarial).
6. Play Mode desde `Lobby.unity` → click en un caso → jugar → al terminar
   vuelve al Lobby con el ending registrado.

**Cross-reference:** [[Systems/cases]], [[Systems/lobby]]

---

## Añadir un prompt para el LLM

**Cuándo:** vas a cambiar cómo se le habla al modelo — para un NPC, para el detective, para el generador de puzzles.

1. **Crea `PromptAsset`** en `Assets/Gemma/Data/Prompts/<Sistema>/` → *Create > G3MM4 > Data > Prompt Asset*.
2. **Rellenar:**
   - `PromptId`: estable (`interrogation.aegis_7`, `translation.free_gen`, `cases.marius_narrator`).
   - `Purpose`: descripción para el próximo humano/agente.
   - `Template`: cuerpo del prompt con placeholders `{NAME}` (llaves — no `$NAME`).
   - `FewShots[]` (opcional): ejemplos que se prepondrán al template.
3. **Asignar el asset** al slot del consumidor:
   - NPCs: `NPCProfile.SystemPromptAsset`.
   - Marius por objeto: `CaseInterestObject2D._detectivePromptOverride`.
   - Traducción global: `TranslationGameUI._freeGenerationPromptOverride` / `_fromSourcePromptOverride`.
4. **Placeholders soportados por consumidor:** ver [[Systems/prompts]] tabla de contratos.
5. **Si tu prompt necesita un placeholder nuevo:** hay que añadir la substitución en el builder correspondiente. Es un cambio de código — no puramente de asset.

**Cross-reference:** [[Systems/prompts]]

---

## Añadir un mentor / voz narrativa nueva

**Cuándo:** además de Marius, quieres otro personaje que comente algo (ej. el detective compañero del arco Room 404).

Actualmente solo Marius está cableado (via `CaseInterestObject2D.BuildDetectivePrompt`). Para un mentor nuevo:

1. Añadir un `PromptAsset` con la voz del nuevo mentor.
2. Añadir un slot `[SerializeField] PromptAsset _<mentor>PromptOverride` en el componente que dispara la voz (probablemente un componente de UI nuevo).
3. Renderizar con `PromptTemplateRenderer.Render(asset, substitutions)`.
4. Streamear al `TextMeshProUGUI` de destino usando `DetectiveNarratorRequest` (o análogo).

**Cross-reference:** [[Systems/detective-inspection]], [[Systems/prompts]]

---

## Añadir un script runtime nuevo

**Cuándo:** necesitas comportamiento que ningún componente existente cubre.

1. **Elegir el sistema:** `Assets/G3MM4/Gameplay/<Sistema>/{Runtime,Data}/`. Si no encaja en ninguno, crear un sistema nuevo (`Gameplay/<NuevoSistema>/Runtime/`).
2. **Namespace = ruta de carpeta:** `G3MM4.Gameplay.<Sistema>.Runtime`.
3. **Tamaño:** apuntar a ≤200 líneas (AGENTS §3.3). Si el script crece, dividir por responsabilidad — ver ejemplos en [[Systems/interrogation]] (6 extracts) y [[Systems/room404]] (implícito en Room404 UI split).
4. **Sin `Debug.Log()` de desarrollo.** Solo `LogError`/`LogWarning` en rutas de fallo reales.
5. **Input:** si necesitas leer teclado/mouse/touch, usar `Keyboard.current`/`Mouse.current` (nuevo Input System). Nunca `Input.GetKeyDown` (legacy) mezclado.
6. **Datos:** cualquier valor ajustable por diseño → `[SerializeField]`. Contenido nuevo → `[CreateAssetMenu]`. No hardcodear.
7. **Documentar:** actualizar el `Systems/<sistema>.md` correspondiente en el mismo turno (AGENTS §4.4). Si es sistema nuevo, crear su `.md` desde [`_templates/system.md`](_templates/system.md).

---

## Añadir un test EditMode

**Cuándo:** vas a proteger una función pura (parser, template renderer, utilidad de texto) contra regresión.

1. **Ubicación:** `Assets/G3MM4/Tests/EditMode/<TypeName>Tests.cs`.
2. **Namespace:** `G3MM4.Tests`.
3. **Patrón:** el asmdef `G3MM4.EditMode.Tests` **no tiene referencia directa** al runtime — usar `TestTypeLookup.Find("full.name.of.type")` + reflection para invocar métodos. Ver ejemplos en `PromptTemplateRendererTests`, `OllamaJsonEscapeTests`, `EidolonQuestionClassifierTests`.
4. **Ejecutar:** el skill `tests-run` corre los tests. Para debug local: Unity → Window → General → Test Runner → EditMode → Run All.

Actualmente **80 tests EditMode passing**, cubriendo: OllamaJson escape/extract, StructuredOutputRetryLoop.ExtractJsonObject, PromptTemplateRenderer, TranslationPuzzleTextParser, InterrogationGrammarFilter, EidolonNarrativeDirectives (classifier + IsGreetingOrSmallTalk), CaseInterestTextBuilder, TranslationPromptBuilder.

---

## Antes de cerrar cualquier PR / turn

Checklist obligatorio (AGENTS §9):

- [ ] Compilación limpia (`console-get-logs` filtro `Error` sin resultados en `Assets\\`).
- [ ] Tests EditMode passing (`tests-run` → `TotalTests == PassedTests`).
- [ ] Ningún script nuevo supera ~200 líneas sin justificación explícita.
- [ ] Sin `Debug.Log()` de desarrollo en runtime code.
- [ ] Contenido nuevo se agregó por assets, no por ramas de código.
- [ ] `Systems/*.md` del sistema tocado se actualizó en el mismo turno.
- [ ] Ninguna escena/prefab se guardó sin que la tarea lo exija.
- [ ] Se declaró explícitamente qué se pudo verificar (compile/tests) y qué no (Play Mode).

---

## Anti-patrones aprendidos por refactor (evitar)

### Suscripción por lambda con closure — leaks garantizados

Al refactorizar una suscripción de *method-group* a *lambda con closure*, este patrón **es siempre bug**:

```csharp
// ❌ WRONG: cada lambda es un closure fresco → -= no matches → handler leak
event -= (a, b) => HandleClosed(a, b, someCapture);
_cached = (a, b) => HandleClosed(a, b, someCapture);
event += _cached;
```

Delegate equality compara `Target + Method`. Cada lambda con closure sobre variables externas produce un **nuevo Target** cada vez que se ejecuta, así que `-=` con lambda recién creada nunca hace match con una suscripción previa. Consecuencia: cada re-suscripción agrega un handler que nadie puede quitar (`_cached` se sobrescribe orfanando la referencia previa).

**Solución correcta:**

```csharp
// ✅ Idempotente: siempre quita el handler cacheado antes de resuscribir
public void Subscribe(...) {
    Unsubscribe();   // usa el _cached actual — funciona porque es el mismo Target que se suscribió
    _cached = (a, b) => HandleClosed(a, b, someCapture);
    event += _cached;
}
```

O simplemente usar *method group* si el captured state es un field:

```csharp
// ✅ Method group compara por método — dedupe automático
event -= HandleClosed;
event += HandleClosed;
```

Descubierto por workflow adversarial (2026-07-13, Room404EidolonSession.Subscribe).

### Seeders con referencias cruzadas — `SaveAssets` entre etapas

Al crear ScriptableObjects que se referencian entre sí (Case02Seeder crea
shards, luego prompts, luego NPCs, luego CaseData), cada etapa que crea
assets nuevos **debe** llamar a `AssetDatabase.SaveAssets()` antes de que
la siguiente etapa haga `LoadAssetAtPath` sobre esos assets. Sin ese flush,
los GUIDs recién creados no están indexados y las referencias serializadas
quedan como `{fileID: 0}` (referencias rotas silenciosamente).

Descubierto por Case02Seeder (2026-07-13) cuando `_availableShards` del
`CaseData.asset` salió lleno de `{fileID: 0}` en la primera pasada.

### Auto-triggers Editor via marker files

Desde 2026-12-11 la Unity CLI ejecuta menús directamente
(`unity command editor invoke_menu --path "G3MM4/..."`, ver [[flujo-unity-cli]]),
así que esto ya solo hace falta en CI sin Editor abierto. Las herramientas Editor
se pueden auto-disparar con:

```csharp
[UnityEditor.Callbacks.DidReloadScripts]
[InitializeOnLoadMethod]
private static void CheckAndSeed()
{
    var abs = Path.GetFullPath("Library/g3mm4_seed_X.trigger");
    if (!File.Exists(abs)) return;
    try { RunTheThing(); }
    finally { File.Delete(abs); }
}
```

Angelina o CI crea el marker; el próximo domain reload lo consume. Idempotente
y explícito. Ver `Case02Seeder`, `LobbyRegistrySeeder`.

**Antipatrón crítico**: si el `finally` borra el marker aunque haya throw
en el `try`, un seed roto se vuelve invisible al siguiente reload — solo
queda un `LogError` en el scrollback (a veces ya limpiado). Regla: borrar
el marker **solo en el path de éxito**, después de `Debug.Log(...)`. En
`catch`, dejar el marker vivo para que el próximo domain reload reintente.

**Los scene builders NO deben usar auto-triggers.** Razones descubiertas
por marathon Ch2 (2026-07-14):

1. `EditorSceneManager.NewScene(EmptyScene, Single)` cierra la escena
   activa. Si tiene ediciones no guardadas, abre modal "Save changes?"
   que **bloquea la automatización** y puede clobbberar trabajo del
   usuario si la escena activa era la que se está reconstruyendo.
2. `[InitializeOnLoadMethod]` corre ANTES de que `AssetDatabase`
   termine su import inicial. Los `LoadAssetAtPath<CaseData>` devuelven
   la instancia, pero `caseData.AvailableShards` resuelve como array
   con nulls porque los assets referenciados aún no están indexados.
   Resultado: escena reconstruida vacía (containers sin children).
   Ni `EditorApplication.delayCall` es suficientemente tarde en algunos
   arranques.

Los scene builders deben:
- Exponer dos menús: `Build X (safe)` (refuse if exists) + `REBUILD X
  (destructive)` (con `EditorUtility.DisplayDialog`).
- Guard `sceneCount > 0 && any(isDirty)` → refuse con LogError.
- No tener `[InitializeOnLoadMethod]`. Punto.

Ver `Case02TestSceneBuilder`, `LobbySceneBuilder`.

### Componentes UI en GameObjects DontDestroyOnLoad — Canvas dies, UI stays

Si pones un `MonoBehaviour` que serializa referencias a hijos de un
Canvas de escena (labels, botones, containers) en el mismo GameObject
que un singleton con `DontDestroyOnLoad`, después de cambiar de escena:

1. El Canvas y su árbol UI mueren con la escena.
2. El GameObject persistente sobrevive con sus refs **fake-null** hacia
   los hijos destruidos.
3. Al volver a la escena original, el nuevo GameObject singleton se
   auto-destruye por dedup (`if (s_active != null) Destroy(gameObject)`)
   — llevándose consigo el `MonoBehaviour` UI recién cableado.

Resultado: pantalla en blanco / UI congelada aunque el estado del
singleton siga vivo.

**Regla**: separar UI (scene-local, muere con la escena) de estado
(persistente, `DontDestroyOnLoad`). En Lobby:
- `LobbyController` en su propio GO persistente (solo estado).
- `LobbyUI` como componente del Canvas de la escena Lobby.
- `LobbyUI.OnEnable` busca `LobbyController.Active` (no
  `GetComponent`) — polleando si el controller aún no arrancó.

Descubierto por review adversarial 2026-07-13 (16 bugs confirmados en
Ch2 review — este era 2 de los 3 críticos).

### Guarda todas las escrituras a componentes Unity (`if (comp != null) ...`)

Cuando un `MonoBehaviour` puede recibir eventos de un singleton persistente
después de que su GameObject fue destruido (por scene reload), cada acceso
a un componente Unity debe estar guardado. Unity sobrecarga `==` para
detectar "fake-null" en objetos destruidos, pero solo lee correctamente
con la comparación explícita `!= null`.

Un solo acceso sin guarda (ej. `_button.interactable = !locked;`) tira
`MissingReferenceException` que desanuda el stack del evento y **impide
que corran los handlers siguientes** — incluida la corrutina que
devuelve al Lobby. Consecuencia: jugador atrapado en la escena del caso
después de terminarlo.

### `File.Delete` + `File.Move` no es atómico — usa `File.Replace`

Para persistir estado (JSON save games), el patrón `Delete(path); Move(tmp, path);`
tiene una ventana entre las dos operaciones donde un crash/kill/power-cut
pierde el save permanentemente. Solución: `File.Replace(tmp, path, backup)`
en Windows/NTFS es atómico y preserva la versión anterior como `.bak`.

### Referencias nullables en arrays serializados — trata null como "no satisfecho"

Si `CaseData.Prerequisites` contiene una entrada `null` (por ejemplo:
un seeder que escribió `LoadAssetAtPath<T>(missing_path)`), es tentador
ignorarla en el loop de verificación (`if (prereq == null) continue;`).
Eso **desbloquea el caso silenciosamente** — porque un array `[null]`
pasa "todos los prerequisitos completados". Regla: cualquier `null`
inesperado en un array de refs debe fallar el gate (`return false`)
para que el problema sea visible en runtime, no en producción.

Los seeders deben validar que las refs existen ANTES de escribir el
asset, no confiar en que downstream lo revalide.

## Rollback si algo se rompe

Cada milestone del refactor vive en un commit. Para volver:

```bash
git log --oneline -20   # ver historial
git reset --hard <sha>  # rollback duro (destructivo)
```

El commit `fbf77eb` es el snapshot pre-refactor de Fase 2 (namespace migration). Anterior a eso: `edcade9` (Translation UI + Room404 setup, estado antes de la reorganización).
