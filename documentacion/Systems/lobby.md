---
type: architecture
project: G3MM4
status: maintained
summary: Sistema de Lobby — hub central entre casos, persistencia de progresión global (casos completados, endings elegidos, shards descubiertos), y selección de siguiente caso.
---

# Lobby

## Propósito

Diegéticamente el Lobby es la **Cámara de Memoria**: la oficina alta de Marius
en Sector 7 que G3MM4 percibe simultáneamente como una antesala mental dentro
de su propio Cristal de Memoria. Funcionalmente es el hub entre casos —
persiste todo lo que trasciende el ciclo de vida de un `CaseController` y
lo re-hidrata al arrancar el juego, siempre desde JSON en `persistentDataPath`.

Cada caso se autoconecta al Lobby vía `LobbyReturnBridge`, así que cuando
`CaseController.CaseCompleted` dispara, el estado global se actualiza y la
escena vuelve al Lobby automáticamente.

## Contrato público

- **`LobbyController`** ([Runtime/LobbyController.cs](../../Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyController.cs))
  — MonoBehaviour singleton con `DontDestroyOnLoad`. Acceso global: `LobbyController.Active`.

  ```csharp
  CaseAvailability EvaluateAvailability(CaseData);   // Locked / Available / InProgress / Completed
  bool             IsAvailable(CaseData);            // shortcut booleano
  bool             HasCompleted(CaseData);
  string           EndingFor(CaseData);
  string           DescribeMissingPrerequisites(CaseData);

  bool             EnterCase(CaseData);              // marca activo, carga escena
  void             ReportCaseCompleted(CaseData, string endingId);
  void             ReportShardDiscovered(string shardId);
  void             ReportNpcInterrogated();
  void             ReportTranslationPuzzleSolved();
  void             SaveEquippedShards(IEnumerable<string> shardIds);   // loadout
  void             ResetProgress();

  event Action<LobbyState> StateChanged;
  event Action<CaseData>   CaseEntered;
  ```

- **`LobbyState`** ([Data/LobbyState.cs](../../Assets/G3MM4/Gameplay/Lobby/Data/LobbyState.cs))
  — clase `[Serializable]` (no ScriptableObject, para que sobreviva Play Mode
  stop-restart). Serializa a JSON. Diccionarios se modelan como listas paralelas
  porque `JsonUtility` no soporta `Dictionary`.

- **`LobbyCaseRegistry`** ([Data/LobbyCaseRegistry.cs](../../Assets/G3MM4/Gameplay/Lobby/Data/LobbyCaseRegistry.cs))
  — ScriptableObject `Assets/Gemma/Data/Lobby/LobbyCaseRegistry.asset`. Lista de
  `LobbyCaseEntry { CaseData, AlwaysAvailable }`. El orden solo controla
  presentación; las reglas de desbloqueo viven en `CaseData.Prerequisites`.

- **`CaseAvailability`** ([Data/CaseAvailability.cs](../../Assets/G3MM4/Gameplay/Lobby/Data/CaseAvailability.cs))
  — enum `Locked / Available / InProgress / Completed`. Ver
  `LobbyCaseRegistry.Evaluate(caseData, state, currentCaseId)`.

- **`LobbyLoadoutController`** ([Runtime/LobbyLoadoutController.cs](../../Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyLoadoutController.cs))
  — en su propio objeto de la escena Lobby (no en el del `LobbyController`, que se destruye como duplicado al recargar el Lobby). Convierte `discoveredShardIds` en shards vía `RuneShardCatalog`, aplica `ShardLoadoutConfig`, guarda con `SaveEquippedShards` y, en `CaseEntered`, fija `ShardLoadoutSession.Current`. API: `Install(shard)`, `Uninstall(shard)`, `ClearLoadout()`, `LoadoutChanged`.

- **`LobbyLoadoutPanel` / `ShardLoadoutRow`** ([Runtime/UI/](../../Assets/G3MM4/Gameplay/Lobby/Runtime/UI/))
  — ventana modal "Módulos" (botón en la cabecera): RAM usada, sinergias activas, una fila por shard descubierto con Instalar/Quitar. Textos de UI en español; la palabra del shard en inglés.

- **`LobbyReturnBridge`** ([Runtime/LobbyReturnBridge.cs](../../Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyReturnBridge.cs))
  — MonoBehaviour a colocar en cada escena de caso (Case01Test, Case02Test).
  Escucha `CaseController.CaseCompleted` y `ShardDiscovered` y forwardea al
  `LobbyController` global, luego carga la escena Lobby tras un delay.

## Flujo de datos

```
Boot / Lobby scene
  └─ LobbyController.Awake
       └─ LobbySaveService.Load(slot) → LobbyState

Player opens "Módulos" and installs shards
  └─ LobbyLoadoutController.Install/Uninstall
       └─ LobbyController.SaveEquippedShards → State.equippedShardIds → Save

Player picks a case
  └─ LobbyController.EnterCase(caseData)
       ├─ State.lastActiveCaseId = caseId
       ├─ LobbySaveService.Save + emit StateChanged
       ├─ SceneManager.LoadScene(caseData.WorldSceneName)   (se aplica el frame siguiente)
       └─ CaseEntered → LobbyLoadoutController → ShardLoadoutSession.Set(snapshot)

Inside a case (Case01Test / Case02Test)
  ├─ CaseController.CaseStarted, ObjectiveChanged, ShardDiscovered, ...
  └─ LobbyReturnBridge subscribes:
       ├─ ShardDiscovered → LobbyController.Active.ReportShardDiscovered(shard.RuneId)
       ├─ NpcInterrogated → LobbyController.Active.ReportNpcInterrogated()
       └─ CaseCompleted   → LobbyController.Active.ReportCaseCompleted(caseData, State.SelectedEndingId)
                            → wait _returnDelaySeconds → SceneManager.LoadScene("Lobby")
```

## Reglas de desbloqueo (`CaseAvailability`)

`LobbyCaseRegistry.Evaluate(caseData, state, currentCaseId)` decide:

1. `state.HasCompleted(caseData.CaseId)` → **Completed** (rejugable).
2. `entry.AlwaysAvailable == true` → **InProgress** si es `currentCaseId`, si no **Available**.
3. Todos los `caseData.Prerequisites` completados → mismo diagnóstico.
4. En cualquier otro caso → **Locked** (con `DescribeMissingPrerequisites` para el tooltip).

`Case01_VotosDeCristal.asset` tiene `_prerequisites = []` y en el registry
`AlwaysAvailable = true`. `Case02_EcosEnLaCarne.asset` tiene
`_prerequisites = [Case01]`.

## Persistencia

- **Formato**: JSON via `JsonUtility` sobre `LobbyState`.
- **Ruta**: `Application.persistentDataPath/g3mm4_lobby_slot{N}.json`.
- **Momentos de guardado**: cada `Report*`, cada `EnterCase` y cada cambio del loadout disparan `Persist()`.
- **Esquema**: `schemaVersion = 3`. v2 añadió el loadout (`equippedShardIds`); v3 añade `interrogationDifficulty` (enum `InterrogationDifficulty`, guardado como número: 0 Fácil, 1 Medio, 2 Difícil). `MigrateIfNeeded` sube los saves antiguos y deja a quien ya jugaba en Difícil (chat libre), que era lo único que había. También repara listas nulas.
- **Dificultad de interrogatorios**: la elige `DifficultySelector` (panel `DifficultyPanel` del Canvas, tres botones) vía `LobbyController.SetInterrogationDifficulty`. Usa los marcos de `Botones.png` como el resto del Lobby: dorado el nivel elegido, cian los demás. Al entrar a un caso, `EnterCase` la pasa a `InterrogationDifficultySession` para que la lea la escena. Ver [[interrogation]].
- **Robustez**: escritura atómica (`File.Replace(tmp, path, bak)`); en caso
  de crash entre pasos, el `.bak` permite recuperar la versión previa.
  Lectura fail-soft: JSON corrupto → renombra a `.corrupted`, devuelve
  `LobbyState` vacío + log warning (así el próximo `Save` no lo pisa).
- **Editor helper**: los saves están en `Application.persistentDataPath` (en Windows, `AppData/LocalLow/<empresa>/<producto>/` del usuario).

## Herramientas Editor (menús)

**UI (seguro, idempotente):**
- **G3MM4/UI/Add Lobby Difficulty Selector (safe)** — añade el selector de dificultad a la escena del Lobby abierta; si ya lo tiene, lo reemplaza por la versión actual. `LobbySceneBuilder` ya lo incluye al reconstruir.

**Data-only (seguros, idempotentes):**
- **G3MM4/Data/Seed Case03 (full)** — igual que Case02 para
  `documentacion/Case03/design.md`. Necesita que Case02 ya exista porque
  es su prerrequisito. El registry del Lobby también lo incluye. Ver
  [Case03Seeder.cs](../../Assets/G3MM4/Editor/Case03/Case03Seeder.cs).
- **G3MM4/Data/Seed Case02 (full)** — crea/actualiza los 21 assets
  (14 shards, 3 NPCs, 3 prompts, 1 CaseData) desde
  `documentacion/Case02/design.md`. Los textos largos (`_briefing`,
  `_truth`) solo se escriben si están vacíos, así ediciones manuales del
  Inspector sobreviven a re-runs. Ver
  [Case02Seeder.cs](../../Assets/G3MM4/Editor/Case02/Case02Seeder.cs).
- **G3MM4/Data/Seed Lobby Case Registry** — crea/actualiza el
  `LobbyCaseRegistry.asset` con Case01 + Case02 wire-up.
- **G3MM4/Data/Seed Shard Loadout** — crea/actualiza `RuneShardCatalog.asset`
  (todos los shards de `Assets/Gemma/Data/RuneShards`) y crea
  `ShardLoadoutConfig.asset` solo si no existe (no pisa ajustes manuales).
  El builder del Lobby lo corre solo.

Ambos tienen auto-trigger vía marker file en `Library/g3mm4_seed_*.trigger`
(seguro — solo tocan ScriptableObjects, no escenas).

**Scene builders (destructivos, opt-in explícito):**
- **G3MM4/Scenes/Build Lobby Scene (safe)** — construye
  `Assets/Gemma/Scenes/Lobby.unity` si no existe. Refuse if exists.
- **G3MM4/Scenes/REBUILD Lobby Scene (destructive)** — sobrescribe
  con diálogo de confirmación.
- **G3MM4/Scenes/Build Case02Test (safe)** — construye
  `Assets/Gemma/Scenes/Test/Case02Test.unity` si no existe.
- **G3MM4/Scenes/REBUILD Case02Test (destructive)** — sobrescribe con
  diálogo de confirmación.
- **G3MM4/Scenes/Build Case03Test (safe)** / **REBUILD Case03Test
  (destructive)** — lo mismo para `Case03Test.unity`. Además agrega la
  escena a la lista de escenas del build si falta.

Los scene builders **NO tienen auto-trigger** por diseño. Razones:
1. `EditorSceneManager.NewScene(EmptyScene, Single)` cierra la escena
   actualmente abierta — si tiene ediciones sin guardar, se abre un
   diálogo modal que bloquea la automatización y puede pisar trabajo
   del usuario.
2. Corren en `[InitializeOnLoadMethod]` antes de que `AssetDatabase`
   termine su import inicial; los refs a `CaseData.AvailableShards`
   resuelven a null y el mundo se genera vacío. Angelina lanza el
   builder desde el menú de Unity — para entonces todo está listo.

Los builders también rechazan si detectan escenas con cambios sin
guardar en el editor (guard anti-clobber).

## Estilo visual (2026-12-11)

Todo el Lobby sale de una misma rejilla, definida en `Editor/Lobby/LobbyStyle.cs`. El lienzo escala **por el alto** (`matchWidthOrHeight = 1`): siempre mide 1080 de alto y el ancho depende de la pantalla (1440 en 4:3, 1920 en 16:9, unas 2400 en un móvil de 20:9). Así el texto tiene el mismo tamaño en cualquier pantalla, y una pantalla más panorámica da más ancho en vez de aplastar el contenido.

- **Rejilla:** borde de 40, separación de 20 y dos bandas de 110 y 120 con el marco `ContenedorLargo1`. Arriba van el título, la frase de Marius y MÓDULOS; abajo, la dificultad.
- **Columnas:** casos (28 % del ancho, marco cian), expediente (el resto, dorado) y Cristal de Memoria (24 %, morado). Cada marco lleva una placa oscura interior (`Shade`) para que el texto se lea sobre su relleno de color.
- **Expediente** (`LobbyCaseFileView`, construido por `LobbyCaseFileBuilder`):
  - La portada (`CaseData.CoverArt`) ocupa el 42 % superior. Se recorta con `AspectRatioFitter` (Envelope) dentro de una máscara y se mueve despacio (`UIKenBurns`).
  - Debajo van el título, el resumen (reduce la letra si no cabe), el estado y el botón.
  - **Un caso bloqueado se puede seleccionar.** Muestra la portada oscurecida con un «?», el título «Expediente sellado», su `CaseData.LockedTeaser` y el requisito. El botón dice BLOQUEADO y no responde.
- **Marius** (`MariusGreeting`): escribe su frase letra a letra en la cabecera, con el sonido de máquina de escribir.
  - La frase sale de `Data/Lobby/MariusLobbyLines.asset` (`MariusLineSet`), según la situación del guardado: primera visita, caso en curso, tras cerrar un caso o todo resuelto.
  - La regla está en `MariusGreetingPicker`, con 5 tests.
  - El asset se crea solo si no existe, así que lo editado en el Inspector sobrevive a las regeneraciones.
- **Cristal de Memoria:** casos resueltos sobre el total y vocabulario sobre los fragmentos que ofrecen los casos registrados, con barra dorada. Etiqueta a la izquierda y valor a la derecha.
- **Entrada al caso** (`LobbyEnterTransition`):
  - Fundido a negro con «CONECTANDO CON EL EXPEDIENTE» y el título del caso. La música baja durante el fundido.
  - El texto aparece en la segunda mitad del fundido y el negro se mantiene 0,4 s antes de cargar.
  - Si `EnterCase` falla, se deshace el fundido.
- **Ambiente:** motas de luz que suben despacio (`UIAmbientMotes`, por encima de los paneles y muy tenues), fundido de entrada (`CanvasFadeIn`) y «Above_The_Rain» en bucle.
- **Botones:** crecen al pasar el puntero y se hunden al pulsar (`UIHoverScale`), y suenan con el clic del juego (`ButtonClickAudio`).
- **Tipografía:** Cinzel Bold para títulos, cabeceras y botones; Rajdhani para el resto. Las dos son OFL, con su licencia en `Assets/Gemma/Fonts/OFL-*.txt`.
  - Los assets TMP se crean con `G3MM4/UI/Create Game Font Assets` (`Editor/Utilities/GameFonts.cs`).
  - El resto del juego se pasó con `G3MM4/UI/Apply Game Fonts To UI (safe)` (`GameFontApplier`): interrogatorio, decodificador, tarjeta de inspección, bocadillos y fichas.
  - En las fichas, la palabra nunca se parte: reduce la letra sin pasar del tamaño de diseño.
- **Idioma:** el Lobby es menú interno de G3MM4, así que va en español (GDD §3). Los títulos y resúmenes de caso siguen en inglés porque son texto del mundo.
- **Arte generado en local** con Z-Image Turbo (`omarchy models start z-image-turbo-sdcpp-cuda-x86`, API compatible con OpenAI en `127.0.0.1:11435`), eligiendo entre varias propuestas:
  - `Graphics/Scenarios/LobbyMariusOffice.png`: el fondo, recortado para llenar la pantalla.
  - `Graphics/Scenarios/Covers/Case0NCover.png`: las portadas, a 1536×448.
  - Portadas y textos de intriga se asignan a mano en el `CaseData`; los seeders no tocan esos campos.

Para cambiar medidas o colores, edita `LobbyStyle` y regenera con `G3MM4/Scenes/REBUILD Lobby Scene (destructive)`. Esa opción borra las ediciones hechas a mano en el Inspector. El botón de caso se regenera con `LobbyCaseButtonPrefabBuilder.BuildAndSave()`.

**Verificado en Play Mode:** a 2496×1011 y a 16:9 (1920×1080), con capturas. Comprobados la selección del caso bloqueado, la transición, la música, la frase de Marius y el paso al Caso 01. **Sin verificar:** el rebote de los botones y el sonido de clic, que en las capturas no se ven ni se oyen, y el juego en un teléfono real.

> [!bug] Halo verde alrededor de los sprites recortados (2026-12-11)
> **Causa raíz:** el arte de UI, personajes y objetos se recortó sobre fondo verde, y los píxeles semitransparentes del borde conservaban ese verde. Se veía como un contorno verde en marcos, botones e iconos.
> **Arreglo:** *despill* sobre los PNG de `Assets/Gemma/Graphics`: el verde de cada píxel se limita al mayor de rojo y azul, y el verde fuerte en bordes blandos se atenúa a la mitad. La paleta del juego no tiene verdes (el cian lleva el azul tan alto como el verde), así que solo cambia el halo. Se tocaron 27 archivos; tamaño, `.meta` y cortes de sprite siguen igual.
> **Verificado:** comparación visual antes y después de las hojas más tocadas (Items, Iconos) y capturas del Lobby. No se revisaron una a una las escenas de los casos.

## Post-mortems

> [!bug] El Lobby se veía aplastado, a oscuras y sin lista de casos (2026-12-11)
> **Causa raíz:** cuatro fallos que se sumaban.
> 1. Las tres columnas (`CaseListPanel`, `BriefingPanel`, `StatsPanel`) se estiran en vertical, pero llevaban `y = 460-520`: el centro quedaba casi una pantalla más arriba y solo asomaba una franja bajo la cabecera.
> 2. `Room404UIFactory.StretchWithPadding` pasaba los márgenes tal cual a `anchoredPosition`/`sizeDelta`, así que **desplazaba** el nodo en vez de dejar margen. Por eso el resumen del caso salía dentro de la cabecera. Afecta a todo lo construido con él: Habitación 404, comunicador del detective y panel de módulos.
> 3. `Fondo.png` estaba teñido de `(0.05, 0.07, 0.1)`, casi negro, y el marco decorado no se veía. Además no había cámara, de ahí el aviso «No cameras rendering».
> 4. Los iconos `lock.png` y `check.png` no existen: salía un cuadrado blanco.
>
> **Arreglo:**
> - Columnas entre la cabecera y el selector de dificultad (`ColumnTopInset`/`ColumnBottomInset` en `LobbyUIBuilder`).
> - `StretchWithPadding` corregido.
> - Lista de casos anclada arriba.
> - Fondo sin teñir y cámara negra (`LobbySceneBuilder.BuildCamera`).
> - Iconos tomados de `Iconos.png`: «?» cian para bloqueado y balanza dorada para resuelto.
> - El modal de módulos pasa a opaco del todo; con 0.97 se leía el Lobby a través.
>
> Ese mismo día, con el arreglo hecho, el Lobby seguía viéndose plano y descuadrado. Se rediseñó sobre una rejilla común (ver *Estilo visual*) y se regeneró la escena con el constructor. Así recuperó también el botón **MÓDULOS**, que faltaba porque la escena se había construido antes del loadout.
>
> **Verificado:** Play Mode, con capturas del Lobby y del modal de módulos, y el paso Lobby → Caso 01. Habitación 404 y comunicador **no** se reconstruyeron: siguen con la geometría vieja hasta que se vuelvan a generar.

## Cross-links

- Cómo un caso reporta su cierre: [cases.md](cases.md) → `CaseController.CaseCompleted`.
- Cómo se aprenden shards durante un caso: [shards.md](shards.md).
- Cómo se persisten los interrogatorios que suben `_globalInterrogatedNpcIds`:
  [interrogation.md](interrogation.md).
