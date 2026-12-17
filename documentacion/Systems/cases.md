---
type: architecture
project: G3MM4
status: maintained
summary: Sistema de casos — orquestador de estado de investigación (StartCase → Discover shards → Interrogate NPCs → MakeDecision → Report → Reward) con persistencia cross-scene.
---

# Cases

## Propósito

Orquesta el ciclo de vida de un caso de detective: desde el briefing inicial hasta la decisión final del jugador. Publica eventos que los demás sistemas suscriben (interrogatorios, entrada a Room 404, escaneos de escena) y mantiene el estado runtime del caso a través de cambios de escena. `godot/Scenes/Cases/Case01Test.tscn` (con su Habitación 404) es la vertical slice; `Case02Test.tscn` y `Case03Test.tscn` son jugables de principio a fin.

## Contrato público

- **`CaseController`** ([`godot/Game/Cases/CaseController.cs`](../../godot/Game/Cases/CaseController.cs)) — nodo singleton por escena. Con `PersistAcrossScenes` se mueve bajo la raíz del árbol (`GetTree().Root`) para sobrevivir al cambio de escena; un segundo controlador persistente se libera solo. Exports: `CaseData`, `StartOnAwake`, `PersistAcrossScenes`. Estado propio en `State` (`CaseRuntimeState`), inventario en `Inventory` (`RuneShardInventory`). Ningún nodo lo busca por su cuenta: lo recibe por un export cableado en la escena o por `CaseController.Resolve` (ver [Cómo llega cada nodo a su `CaseController`](#cómo-llega-cada-nodo-a-su-casecontroller)).

  API principal:
  ```csharp
  void StartCase(CaseData caseData);            // arranca / reinicia el caso
  bool DiscoverShard(RuneShard);                // añade shard al inventario y marca estado
  bool MarkNpcInterrogated(NPCProfile);
  void CompleteCurrentObjective();
  bool SelectEnding(int index);
  ```

  Eventos:
  ```csharp
  event Action<CaseData>       CaseStarted;
  event Action<CaseObjective>  ObjectiveChanged, ObjectiveCompleted;
  event Action<RuneShard>      ShardDiscovered;
  event Action<NPCProfile>     NpcInterrogated;
  event Action<CaseEnding>     EndingSelected;
  event Action<CaseData>       CaseCompleted;
  ```

- **`CaseData`** (Resource `[GlobalClass]`, `.tres` en `godot/Data/Cases/`; Core lee la interfaz `ICaseData`) — recurso editable con: título, briefing (inglés, para prompts), briefing en español (`BriefingSpanish`, comunicador sin modelo), verdad, `Prerequisites`, `WorldSceneName`, `CoverArt`, `LockedTeaser`, `AvailableShards[]`, `RequiredShards[]`, `Npcs[]`, `Objectives[]`, `Endings[]`. Data-driven según AGENTS §2.3.
- **`CaseRuntimeState`** (Core, sin motor, con tests) — snapshot del progreso: `IsStarted`, `IsCompleted`, `CurrentObjective`, `CompletedObjectiveIds`, `DiscoveredShardIds`, `InterrogatedNpcIds`, `SelectedEndingId`, `HasInterrogated(NPCProfile)`.
- **`RuneShardInventory`** (Core) — objeto C# simple que el `CaseController` posee, sobre `HashSet<IRuneShard>`: `Discover(shard)`, `IsDiscovered(shard)`, `DiscoveredShards` enumerable.
- **`CaseInterrogationBinder`** — conecta el evento `InterrogationSucceeded` del [[interrogation]] al `MarkNpcInterrogated` + avance opcional de objetivo tipo `InterrogateNpc`.
- **`CaseDecisionPanel`** (`godot/Scenes/UI/CaseDecisionPanel.tscn`) — se muestra en cada objetivo `MakeDecision`; un `CaseDecisionButton` por final llama a `CaseDecisionRunner.PickEnding`. `HeaderText` se pone por escena.
- **`CaseReturnToLobbyButton`** (Case02 y Case03) — el botón «Return to Lobby» de la cabecera: vuelve al Lobby sin reportar el caso.
- **`CaseReconstructionBinder`** — abre el `ReconstructionPuzzle` del objetivo `ReconstructScene` actual (esperando a que se oculten los nodos de `WaitWhileVisible`) y completa el objetivo al acertar. Ver [[reconstruction]].

## Arquitectura interna

```
World scene (Case01Test.tscn)               Room 404 scene (Case01Room404.tscn)
──────────────────────────────              ─────────────────────────────
CaseController (persistido en la raíz)      Room404SceneController
  ├── CaseRuntimeState                        └── CaseController.Resolve (fallback de diseño)
  ├── RuneShardInventory                          + Room404EidolonSession
  ├── CaseData (ref)                              + Room404DecisionFlow
  └── events → subscribers:                       + Room404TextBuilder
      ├── CaseInterestObject2D                    + Room404UnlockGate
      │     └── DiscoverShard on Scan()
      ├── CaseGuardInterrogationTarget2D
      │     └── BeginInterrogation gate
      ├── CaseInterrogationBinder
      │     └── MarkNpcInterrogated hook
      ├── LobbyReturnBridge
      │     └── CaseCompleted → reporta al Lobby y vuelve
      ├── Room404EntranceButton
      │     └── unlock check via Room404UnlockGate
      └── CaseInterestInspectionUI (view)
            └── DetectiveNarratorRequest
                streams Marius commentary via LLM
```

## Objetivos (`CaseObjectiveType`)

- `Briefing` — leer el encargo (lo cierra el comunicador de Marius)
- `ScanShard` — recoger vocabulario específico en escena
- `InterrogateNpc` — completar duelo dialectal con éxito
- `ReconstructScene` — ordenar palabras para reconstruir la escena (ver [[reconstruction]])
- `MakeDecision` — expose/protect al final (Case01: Vesper); muestra el `CaseDecisionPanel`
- `Report` — cierre narrativo tras la decisión

El orden lo define `CaseData.Objectives`. `CompleteCurrentObjective()` avanza al siguiente; si no hay más, se emite `CaseCompleted`.

## Aspecto de la escena del Caso 01 (2026-12-11)

> En Godot todo esto ya está dentro de `godot/Scenes/Cases/Case01Test.tscn` (nodos `HotelLook/Lights`, `HotelLook/PostProcessVolume`, `Case01_InterestObjects`, `CaseHUD`), con los valores de la escena de Unity: no hay menú que lo aplique. Equivalencias: luces 2D de URP → `CanvasModulate` + `PointLight2D`; el volumen → `WorldEnvironment` (`godot/Rendering/Case01HotelVolume.tres`) y una capa de viñeta (`Rendering/Vignette.gdshader`); `CaseHUD` → `Scenes/UI/CaseHUD.tscn`. Las coordenadas se multiplican por 100 y la Y se invierte (PORTING.md, «World scale»). Lo que sigue es la historia de cómo se hizo en Unity.

`G3MM4/Scenes/Case01 Apply Hotel Look (safe)` (`Editor/Case01/Case01HotelLookBuilder.cs`) le da a `Case01Test` el estilo pintado del Lobby. Se puede repetir: solo toca lo que crea (`HotelLook`, `CaseHUD`), la cámara y la colocación de cuatro objetos. Las capas antiguas de pixel art (`LHBG_0`, `LHMID_*`, `LHFront_0`, `LH3Layers_0`) quedan desactivadas, no borradas.

- **Resolución completa:** se desactiva la `PixelPerfectCamera`. Dibujaba toda la escena a 314×173 y la ampliaba, y de ahí salía casi todo el emborronado.
- **Fondo pintado en tres capas:** `Graphics/Scenarios/Hotel/HotelLobbyBack.png` (la sala), `HotelLobbyMid.png` (lámparas de araña y faroles colgantes) y `HotelLobbyFront.png` (columnas y palmeras). Se generaron en local con Z-Image Turbo, como el fondo del Lobby, y las dos últimas se recortaron de un fondo verde.
- **`ParallaxLayer2D`:** el fondo va pegado al mundo (`_follow = 0`), porque la recepción sostiene objetos de la escena y no puede deslizarse bajo ellos. Las lámparas (`-0.12`) y la capa delantera (`-0.3`) se mueven en sentido contrario, a distinto ritmo, y dan la profundidad. Las dos crecen solas si la pantalla es más ancha que unos 21:9, así nunca asoma el color de fondo.
- **`CameraFollow2D`:** la cámara sigue a G3MM4 en X entre -2,5 y 1.
- **Luces 2D y posprocesado:** una luz global algo tenue y cuatro puntos de color sobre el loto, el ascensor, el bar y los ventanales (`Case01HotelAtmosphere`). El volumen `Rendering/Case01HotelVolume.asset` lleva bloom, viñeta y un poco de contraste. Se crea una sola vez, así que lo ajustado en el Inspector se conserva.
- **Objetos:** el terminal, la campanilla, la placa del 404 y la caja de señales se recolocan sobre el dibujo nuevo (`Case01HotelProps`). El resto de objetos conserva su posición.
- **Personajes repintados** (en Godot: `godot/Art/Characters/`, `SpriteFrames` en `Animations/*.tres`, que `Tools/WanAnimate` reescribe al instalar una hoja; la velocidad del caminar es `MoveSpeed` = 196 px/s en `Scenes/Characters/G3MM4.tscn`; cómo instalar una hoja nueva: `Tools/WanAnimate/README.md`, «Instalar en Godot») desde su pixel art con img2img de Z-Image (`/sdapi/v1/img2img`; el endpoint `/v1/images/edits` del servidor se cae con una violación de segmento):
  - **Caminar y reposo de G3MM4 (`GemmaWalckCicle`, `GemmaIdle0`): Wan 2.2 Animate**, un modelo de vídeo que anima UNA pintura de referencia con el movimiento de un vídeo de pose. Genera todos los fotogramas juntos, así que el diseño no cambia de uno a otro (no repinta cada fotograma por separado) y el cuerpo se deforma como un cuerpo: nada de piezas rígidas ni cortes en las articulaciones. Corre en local, en ComfyUI (carpeta en `COMFYUI_DIR`), en unos 4 minutos por animación. Herramientas y pasos en `Tools/WanAnimate/README.md`.
    - El movimiento sale del pixel art original: las poses se detectan con DWPose sobre los fotogramas pintados que lo siguen. DWPose confunde la pierna izquierda con la derecha en las vistas laterales y se inventa el brazo tapado; `fixposes.py` elige el etiquetado de toda la secuencia que mantiene cada extremidad en su trayectoria y cierra el ciclo, rehace el brazo lejano con el cercano desfasado medio ciclo y suaviza el movimiento.
    - Se generan 77 fotogramas (dos ciclos y algo) y se usa el segundo: el primero arranca menos estable. La misma pose en la vuelta siguiente difiere en 3,3 de media, frente a 8 entre dos fotogramas seguidos, y los 5 primeros fotogramas del ciclo se funden con los de la vuelta siguiente moviéndolos con flujo óptico (fundirlos sin más dejaba piernas fantasma), así que el último pasa al primero sin salto.
    - **Las dos animaciones salen de la misma pintura de referencia** (`Tools/WanAnimate/refs/g3mm4_ref.png`, de frente y con su melena corta; el caminar, de su variante con la mano vacía). La primera versión del caminar usó otra referencia de perfil y le salió una trenza hasta la cintura que el reposo no tiene: al echar a andar cambiaba de peinado. El pixel art original lleva la misma melena en ambas.
    - **Para rehacerlo:** `Tools/WanAnimate/rehacer_caminar.sh` lo reconstruye con las entradas guardadas en `Tools/WanAnimate/inputs/walk/` (fotogramas guía, puntos de DWPose e indicación final); las versiones de ComfyUI y sus nodos están en `Tools/WanAnimate/versions.md`. Desde esas entradas, poses y caras salen idénticas byte a byte a las de la versión instalada (comprobado el 15-dic-2026). Antes solo estaban en el disco de un PC, mezcladas con unas quince pruebas.
    - Caminar instalado: semilla 7 (la indicación exacta está en `Tools/WanAnimate/inputs/walk/prompt.txt`), con una indicación que pide ilustración anime pintada a mano, traje mate con detalle y manos vacías, y un negativo contra «render 3D, muñeca de plástico, pistola en la mano». La versión anterior (semilla 42, sin ese negativo) parecía una figura de plástico brillante y Angi pidió rehacerla.
    - El fondo se quita con BiRefNet (segmentación) más el recorte por color en los bordes: el traje negro refleja el verde y el recorte por color solo lo volvía semitransparente.
    - Wan a veces mueve el cuerpo entero de golpe entre dos fotogramas: `pack.py` rehace con flujo óptico el fotograma siguiente a partir de sus vecinos, y en el reposo `smoothsway.py` suaviza el balanceo de todo el cuerpo (quedaba un tirón de 0,67 px; ahora el mayor paso es 0,28 px).
    - **Pies del reposo (16-dic-2026):** las botas patinaban: se desplazaban 4,8 y 5,0 px de hoja (unos 6 px en pantalla a 1080p) a lo largo del ciclo, más que la cabeza (2 px), porque Wan mece el cuerpo entero y `smoothsway.py` corrige moviendo fotogramas completos. `Tools/WanAnimate/plantfeet.py` las fija en su posición media y reparte la corrección por las piernas (entera en las suelas, nula de la cadera arriba), así que el torso conserva su balanceo. Medido por la silueta de cada bota: 0,6 y 0,8 px. Un juez independiente (Fable) midió lo mismo y no encontró defectos nuevos (ni pliegue en la cadera, ni halos, ni cambio de forma de la bota; la bota queda un 7 % más suave). Queda, sin corregir: un vaivén vertical de las suelas de hasta 1,4 px, un salto de 3 px del talón trasero en los fotogramas 8-9 y una inversión de la cadera en el 5→6; los dos últimos necesitarían generar otra vez. Un prototipo que sigue cada bota por su textura bajaba el resto a 0,3-0,4 px, pero está hecho a medida de esta hoja.
    - **Verificado:** la hoja se importa y se dibuja en Play Mode sin errores. **No verificado en juego** que los pies se vean quietos: en `Case01Test` G3MM4 empieza detrás del carrito, que tapa las botas.
    - El personaje se encaja con una única escala y posición para todo el ciclo, igual de alto y apoyado donde lo estaba en la hoja anterior.
  - **Velocidad del caminar:** el clip `G3MM4_Walk` tiene 36 fotogramas (2 pasos) a 14 fps; el estado `Walk` lo reproduce a 30/14 (1,2 s por ciclo, 100 pasos por minuto). El pie apoyado retrocede unos 5,4 px de la hoja por sprite, que son 1,96 u/s, y ese es el `_moveSpeed` del prefab `G3MM4`. Si se cambia uno, el otro se ajusta en proporción. El estado `Walk` empieza en `cycleOffset` 0,26 (la pose de paso) para que arrancar no abra la zancada de golpe, y los sprites del caminar tienen el pivote en x = 0,573 (se recalcula con cada hoja nueva: cabeza del caminar sobre la del reposo) para que la cabeza quede donde estaba en el reposo y no salte al empezar a andar. `G3MM4PrefabCreator` y `G3MM4AnimatorControllerBuilder` reproducen todo esto (interpolación, material sin rozamiento, posición de `Visual`, reflejo `GemmaShadow`, velocidad y desfase del estado); antes regenerar el prefab lo perdía.
  - **Pies:** el esqueleto de 18 puntos no tiene pies y Wan pintaba la bota plana y rozando el suelo. `gaitcycle.py` da a cada pie un ángulo a lo largo del paso (apoya el talón con la punta arriba, plano, despega rodando sobre la punta) y dibuja talón y punta sobre la pose.
  - **Piernas (revisión del 14-dic-2026):** la pierna que avanzaba no se levantaba; en 7 de cada 18 fotogramas las dos botas estaban en el suelo y se fundían, y parecía que arrastraba los pies. `gaitcycle.py` ahora sube el pie al vuelo (pico al principio del vuelo), calcula las rodillas con cinemática inversa (longitudes de muslo y espinilla de la fuente, doblando hacia delante) y suaviza su trayectoria para no pasar de 15° por fotograma. En el aire la bota sigue a la espinilla; al despegar, la punta se queda clavada y retrocede con el suelo (doble apoyo, sin flotar ni resbalar; esa corrección se desvanece en el 40 % del vuelo para que la rodilla se doble a tiempo), y la cadera va 9 px más alta para que la pierna de apoyo vaya casi recta.
  - **Qué brazo va delante:** con los hombros superpuestos el esqueleto no dice cuál es el brazo cercano, y según la semilla Wan pinta el mismo brazo delante en cada paso. `Tools/WanAnimate/arm_identity.py <prefijo de fotogramas> <pose .smoothed.json>` lo comprueba en segundos: hay que generar varias semillas y quedarse con una que dé PASS.
  - **Reflejo:** `GemmaShadow` lleva `SpriteReflection`, que copia el sprite y `flipX` del `Visual` en cada `LateUpdate`; antes era el primer sprite del reposo congelado.
  - **Por qué antes «iba a saltos»** (revisión de Fable, 12-dic-2026):
    1. Las hojas conservaban los rectángulos ajustados y el pivote centrado del pixel art: el cuerpo se desplazaba hasta 18 px en pantalla de un sprite a otro y a veces se cortaba el brazo. Ahora las seis hojas de 6×6 (G3MM4 y Aegis) se cortan en celdas completas con el mismo pivote.
    2. El ciclo heredado del pixel art tenía 5 pasos irregulares en 36 fotogramas, así que ninguna velocidad funcionaba. `Tools/WanAnimate/gaitcycle.py` construye un ciclo real de 2 pasos: copia un paso de contacto a contacto, lo retemporiza para que el pie apoyado retroceda a velocidad constante, alarga la zancada, hace el segundo paso intercambiando solo las extremidades, apoya la cadera en el pie plantado, da al pie en el aire un arco suave que aterriza en el contacto y rehace los brazos opuestos a las piernas.
    3. Física: el `Rigidbody2D` del prefab ahora interpola y lleva un material sin rozamiento (`Assets/Gemma/Physics/CharacterNoFriction`), así que avanza a `_moveSpeed` real y sin tirones de 50 Hz.
  - **La pistola en la mano:** la pintura de referencia la tenía en la mano derecha, y Wan la dibujaba al mover el brazo. El caminar usa `Tools/WanAnimate/refs/g3mm4_walk_ref.png`, la misma pintura con la mano repintada vacía y sin la placa del muslo (cambiaba de tono a cada paso); el reposo sigue con la original.
  - **Aegis** (`AegisIdle`, 16-dic-2026) se repintó con Wan Animate (semilla 7). Antes era un único dibujo movido con el flujo óptico de su pixel art: las botas patinaban 7-15 px, el guantelete saltaba 9 px y la armadura se derretía en los fotogramas 4-13. El esqueleto de origen tenía los tobillos derivando 33 y 18 px, así que `Tools/WanAnimate/idlepose.py` suaviza el esqueleto, clava los tobillos y recoloca las rodillas. Medido: botas 0,6 y 0,5 px de recorrido, tirón máximo 1,4 veces la media (antes 2,3). Con la semilla 7 las botas ya salen quietas, así que no lleva `smoothsway.py` ni `plantfeet.py`, que las empeoraban. Fable, como juez independiente, prefería la semilla 21 porque en la 7 la tela trasera del tabardo se oscurece como una capa durante media animación; Angi eligió la 7. Comandos exactos en `Tools/WanAnimate/inputs/aegis_idle/comandos.md`. **Sin verificar en Play Mode** (Unity estaba cerrado). **Bailar** (`GemmaDance`) sigue con 6 maestros pintados y fotogramas intermedios retocados: estable, pero no al nivel de caminar; se puede rehacer con Wan Animate.
  - **Descartado:** pintar fotograma a fotograma o fila a fila (parpadea); encadenar cada fotograma desde el anterior (los errores se acumulan); mover un maestro con el flujo para caminar (manchas donde se cruzan las piernas); un dibujo fijo con un vaivén en código; y un muñeco recortable de piezas rígidas («se ve robótico, no se ve fluido, se cortan las extremidades»). En este PC no caben FLUX.2 Klein ni los modelos de 20 GB o más; Wan Animate entra pasando sus 40 bloques a la RAM.
  - El fondo verde se quita por cromaticidad, no por brillo, para que las sombras verdes oscuras no se queden en la imagen. Ningún píxel puede ser más verde que su rojo o su azul, y el borde transparente toma el color del vecino opaco, para que el filtrado no deje halos. Cada celda deja libres 2 px de margen para que el filtrado no mezcle fotogramas vecinos.
  - Las hojas son el doble de grandes. Sus recortes y sus píxeles por unidad se multiplicaron por 2 sin cambiar nombres ni identificadores, así que las animaciones y el tamaño en el mundo no cambian. Las hojas pixel art originales siguen en git.
- **Objetos repintados:** los diez sprites de `Items01-03` que usa la escena tienen su versión pintada en `Graphics/Scenarios/Hotel/Props/<sprite>.png`, al doble de resolución. `Case01HotelProps` los importa con el mismo pivote y el doble de píxeles por unidad, y los asigna, así que tamaño, colliders y posición no cambian. El terminal y la placa se pintaron con menos intensidad (0,35) para conservar su texto.
- **Marco de pantalla (`CaseHUD`):** el nombre del lugar y el objetivo, con `CaseObjectiveBannerUpdater`, que ahora tiene formato configurable, y las motas del Lobby. Va debajo de los demás canvas y no tiene raycaster, así que no tapa clics.

**Verificado en Play Mode**, con capturas a 2329×1011 y 1920×1080: el seguimiento de la cámara, el parallax y el interrogatorio abierto encima. **Sin verificar:** el juego en un teléfono real y las animaciones vistas en movimiento a velocidad real (se revisaron fotograma a fotograma, en tiras). La Habitación 404 y el Caso 02 siguen con su fondo pixel art, aunque ya muestran a los personajes pintados.

> [!bug] La escena se veía borrosa y con píxeles irregulares
> **Causa:** la `PixelPerfectCamera` tenía una resolución de referencia de 314×173 con `UpscaleRenderTexture`, así que todo se dibujaba a ese tamaño y se ampliaba unas 7 veces. Encima, las texturas estaban comprimidas y escaladas con proporciones no enteras.
> **Arreglo:** se renderiza a resolución completa, con arte pintado sin compresión de baja calidad y escala uniforme.
> **Verificado:** con capturas en Play Mode.

## Dependencias

- **Hacia arriba** (quién lo usa): todas las UIs de escena (Room 404 controller, entrance button), objetos interactuables 2D, [[interrogation]] via binder.
- **Hacia abajo**: [[shards]] (RuneShard, RuneShardInventory), [[interrogation]] Data (NPCProfile), Cases/Data (CaseData).
- **Terceros**: solo Godot.

### Cómo llega cada nodo a su `CaseController`

**Regla (2026-12-16):** las dependencias se exportan y se cablean. Cada nodo que usa un caso tiene `[Export] public CaseController CaseController` (en `CaseDebugPanel` se llama `Controller`), y la escena lo apunta al controlador con un `NodePath`. Para nodos de una escena instanciada (`CaseHUD`, `CaseDecisionPanel`, `InferenceEngine`) el cable va en la escena del caso, como override del nodo interno (`[node name="PickEnding" parent="…/DecisionRow/End_0" node_paths=…]`), **y esa instancia lleva `[editable path="…"]` al final del `.tscn`** (hijos editables). Sin la marca, el override carga bien pero el editor no lo vuelve a escribir al guardar, y el cable se pierde en silencio. Hoy la llevan `CaseHUD`, los `DecisionPanel`, las instancias de `InferenceEngine.tscn` y su `InterrogationUI` anidada, y cada objeto de interés y guardia instanciado (ver [Escenas instanciadas y guardado del editor](#escenas-instanciadas-y-guardado-del-editor)).

`CaseController.Resolve(this, CaseController)` ([`CaseController.Resolve.cs`](../../godot/Game/Cases/CaseController.Resolve.cs)) es la **única** búsqueda: devuelve el export si es válido y no es una copia descartada, y si no, el caso en curso. `Active` es privado. Los drivers de prueba de `Diagnostics/`, que observan el caso que esté corriendo, usan `CaseController.RunningForDiagnostics`; es `internal`, pero eso no protege nada (todo `godot/Game` es un solo ensamblado), así que **la regla es el grep**: `grep -rn 'RunningForDiagnostics' godot/Game` solo debe encontrar archivos de `Diagnostics/`.

**El fallback solo vale para una escena cargada después de la del caso** que comparte su controlador persistido. Hay dos casos, los dos del Caso 01:

1. La Habitación 404 (`Case01Room404.tscn`) no contiene el controlador del Caso 01 y por tanto no puede cablearlo:

| Nodo en `Case01Room404.tscn` | Script |
|---|---|
| `Room404_Canvas/Room404_Runtime` | `Room404SceneController` |
| `EidolonInterrogation/InterrogationUI` | `InterrogationGameUI` |
| `EidolonInterrogation/CaseInterrogationBinder` | `CaseInterrogationBinder` |

2. «Volver» desde la Habitación 404 recarga `Case01Test.tscn` con el controlador original aún vivo bajo la raíz. El `Case01_Runtime` recién cargado es una copia que se descarta a sí misma, y todos los cables de la escena apuntan a ella. `Resolve` rechaza esa copia (aunque siga siendo válida hasta el final del frame, e incluso si el nodo pregunta antes de que la copia entre al árbol) y devuelve el caso en curso. Aquí el aviso de cable ausente no puede saltar: la escena de origen del controlador ya no existe. Lo cubre `Case01FlowTest` («the reloaded banner shows the live objective»).

   El mismo problema lo tiene cualquier **hijo** del controlador cableado desde fuera: Aegis-7 (`Characters/A7`) apunta a `Case01_Runtime/CaseRelevantObjectGate`, que en la escena recargada es la puerta de la copia, y se libera con ella. Para eso está `CaseController.ResolveChild(export)`: si el nodo cuelga de una copia descartada, devuelve el nodo con la misma ruta bajo el controlador en curso (la puerta que ya se desbloqueó). El guardia lo llama en `_Ready`, cuando la copia todavía existe. Lo cubre `Case01FlowTest` («the reloaded Aegis-7 uses the live case's gate», «Aegis-7 can still be interrogated after the return»).

`Resolve` lo distingue solo: el controlador recuerda la escena donde se creó (su `Owner` de más arriba, que existe desde que se instancia la escena, antes de cualquier `_EnterTree`; así no depende del orden de los nodos), y si el nodo que pide está dentro de esa escena (todavía viva) es que faltó el cable. Entonces avisa **una vez por nodo** con `GD.PushWarning("[CaseController] '<ruta>' (<tipo>) has no CaseController wired…")` y devuelve igualmente el caso en curso, para no romper la partida. Si ese aviso sale en una ejecución, hay que cablear el nodo, no silenciar el aviso. Los avisos se cuentan en `CaseController.UnwiredWarnings`, y `Case01FlowTest`, `Case02FlowTest`, `Case03FlowTest` y `CaseSystemsTest` fallan si no es 0.

Fuera de un caso (`InterrogationLiveCheck`, una escena de UI suelta) `Resolve` devuelve `null` sin avisar: no hay nada que cablear.

### Las demás dependencias: cables obligatorios y grupos (2026-12-17)

La misma regla vale para todo lo que no es el `CaseController`: **ningún nodo busca a sus colaboradores recorriendo el árbol**. Cada uno es un `[Export]` cableado en la escena, y si falta, el nodo avisa **una vez** con `GD.PushWarning("[<Tipo>] '<ruta>' has no <Export> wired. Wire its <Export> export in the scene.")` en vez de no hacer nada en silencio. Si el cable existía pero apunta a un nodo ya liberado, el aviso lo dice («…its <Export> was wired to a node that has been freed»). El aviso sale de `RequiredWire.Check` ([`RequiredWire.cs`](../../godot/Game/Shared/RequiredWire.cs)), que los cuenta en `RequiredWire.Warnings`; los cuatro flow tests de casos fallan si no es 0.

| Nodo | Export obligatorio | Dónde se cablea |
|---|---|---|
| `CaseInterestObject2D` | `InspectionUi` | cada objeto de interés → `CaseInterestInspectionUI` de la escena |
| `CaseRelevantObjectGate` | `InspectionUi` | `Case01_Runtime/CaseRelevantObjectGate`, `Case02_SolaceGate`, `Case03_HollowayGate` |
| `CaseGuardInterrogationTarget2D` | `InterrogationUI`, `InspectionUiToClose` si `CloseInspectionUiOnStart`, `RelevantObjectGate` si `RequireGateUnlock` | cada guardia |
| `CaseInterrogationBinder` | `InterrogationUI` | dentro de `Scenes/System/InferenceEngine.tscn` |
| `Room404EntranceButton` | `InterrogationUI` | la instancia `Room404EntranceCanvas` de `Case01Test.tscn` |
| `Room404SceneController` | `EidolonInterrogationUI` | override de `Room404_Canvas/Room404_Runtime` en `Case01Room404.tscn` |
| `InterrogationAssistController`, `InterrogationHackButton` | `Interrogation` | dentro de `Scenes/UI/InterrogationUI.tscn` |
| `InterrogationHackButton` | `Decoder` | override en cada escena de caso (y en `InterrogationTest.tscn`) |
| `CaseReconstructionBinder` | `ReconstructionUI` | `Case02_ReconstructionBinder` |
| `TranslatableTextBinder` | `TranslationUi` | dentro de `TranslationUI.tscn` (y `TranslationGameUI` lo vuelve a configurar) |

**Búsquedas que quedan, por diseño:**

- `CaseInterestInput2D` y `CaseRelevantObjectGate` necesitan **todos** los objetos de interés de la escena, y el router también todos los guardias. No hay lista que mantener: cada `CaseInterestObject2D` entra en el grupo `case_interest_objects` y cada guardia en `case_guard_targets` en su `_EnterTree`, y se leen con `SceneGroup.Members<T>` ([`SceneGroup.cs`](../../godot/Game/Shared/SceneGroup.cs), que libera el `Array` nativo). Un objeto nuevo funciona sin cablear nada más.
- `TranslatableTextBinder` recorre el árbol entero buscando textos visibles a los que poner el botón «Traducir»: es su función.
- `ButtonClickAudioBus` (grupo `button_click_audio_bus`): cada botón con sonido llega al reproductor compartido sin cable, porque cablear cada botón del juego a un único nodo no aportaría nada.
- Partes del propio objeto, como `GetComponent` en Unity: `ButtonColorTint.Button` y `CaseReturnToLobbyButton.Button` valen su padre si no se cablean (el componente va colgado del botón); `Room404EntranceButton.ButtonRoot` vale `Button` o su primer hijo; `ClickToMoveCharacterController` busca `Sprite`, `Animator` y `FootstepAudio` entre sus propios hijos. No salen de su nodo, así que no pueden elegir uno equivocado de otra parte de la escena.
- `ParallaxLayer2D.Camera` vale la cámara activa del viewport (`GetViewport().GetCamera2D()`) si no se cablea: es la del jugador por definición.
- `Room404EidolonSession`: sin `EidolonProfile` cableado, usa el perfil de Eidolon de los datos del caso (`CaseData`), no del árbol.
- `CaseController.Resolve`, `CaseController.ResolveChild`, `LobbyController.Resolve` e `InferenceEngineBase.Find`, descritos arriba. `SceneQuery.FindFirst` solo lo usa ya `CaseController.Resolve`.

Los grupos viejos `translation_game_ui` y `reconstruction_game_ui` desaparecieron: solo servían de respaldo a cables que ahora son obligatorios.

### Escenas instanciadas y guardado del editor

Las piezas que se repiten entre casos son escenas propias:

- `Scenes/Cases/Parts/InterestObject.tscn` — `Area2D` con `CaseInterestObject2D`, un `Sprite` y un `Collider`. Cada objeto de los tres casos (y de `CaseSystemsTest`) es una instancia con **hijos editables**: en la instancia van los datos (`Kind`, `RewardShard`, textos, cables) y en sus hijos la textura, la escala y la forma.
- `Scenes/Cases/Parts/GuardTarget.tscn` — lo mismo con `CaseGuardInterrogationTarget2D`, para los guardias de los casos 02 y 03. Aegis-7 (`Characters/A7` del Caso 01) no lo usa: en vez de `Sprite` lleva dos instancias animadas de `Aegis.tscn`.
- `Scenes/UI/Interrogation/InterrogationAssistArea.tscn` y `InterrogationHackButton.tscn`, dentro de `InterrogationUI.tscn` (ver [[interrogation]]).

No se sacaron a escena el lienzo de cabecera de los casos 02 y 03 (`Case0N_Canvas`) ni los nodos de `Case0N_Runtime`: sus tamaños de letra, nombres y rutas difieren entre casos, y una plantilla los habría convertido en overrides anidados dentro de hijos editables; el panel de decisión que comparten ya es `CaseDecisionPanel.tscn`.

**Dos reglas para que un guardado del editor no pierda nada** (comprobadas guardando cada escena con `PackedScene.Pack` + `ResourceSaver.Save` y comparando todos los nodos y propiedades antes y después):

1. Un override sobre un nodo **interno** de una instancia necesita `[editable path="…"]` en la escena que lo hace, también para instancias anidadas (`Case02Interrogation` **y** `Case02Interrogation/InterrogationUI`). Hasta el 2026-12-17 los casos 02 y 03 no lo tenían para su `InterrogationUI`, y un guardado borraba el área de ayuda y el botón HACKEAR enteros; `InferenceEngine.tscn` perdía igual el ajuste de `Portrail`.
2. Una escena que se instancia **guarda `anchors_preset`** en sus `Control` anclados (`layout_mode = 1`), justo después de `layout_mode`, también cuando vale `0` (el valor por defecto de la clase es `-1`). Si no lo guarda, Godot calcula el preset al empaquetar la escena que la instancia, lo escribe como override, y al recargar ese preset reinicia los offsets: el panel salta de sitio. Las escenas escritas a mano solían omitirlo; desde el 2026-12-17 lo llevan todas las que se instancian: `InterrogationUI.tscn`, `InterrogationAssistArea.tscn`, `Room404UI.tscn`, `CaseHUD.tscn`, `CaseDecisionPanel.tscn`, `TranslationUI.tscn`, `ReconstructionUI.tscn`, `DetectiveCommunicatorUI.tscn`, `CaseInterestInspectionUI.tscn`, `Room404EntranceButton.tscn`, las dos de `PrototypeUI/` y los paneles de `Scenes/UI/Lobby/`.
3. El preset también fija la dirección de crecimiento. Un `grow_horizontal`/`grow_vertical` distinto del que implica el preset se escribe a mano solo si es `0` o `2`: un `= 1` es el valor por defecto, el editor no lo guarda y al recargar gana el del preset. Por eso `HandleRec` (barra de cooperación) y los tres `Accent` del área de ayuda crecen ya como dice su preset; no se nota porque su tamaño mínimo es cero. La única excepción a sabiendas es `InspectionRoot/Panel/Layout` de `CaseInterestInspectionUI.tscn`: su contenido (461 px de mínimo) no cabe en los 438 px del panel y `grow_vertical = 1` lo hace desbordar hacia abajo, así que un guardado de **esa** escena en el editor lo cambiaría a crecer hacia los dos lados (las escenas que la instancian no la tocan).

Relacionado: [[lobby]] (`LobbyController.Resolve`, la misma regla para el autoload), [[inference]] (`InferenceEngineBase.Find`, el modelo de esta función), [[interrogation]], [[detective-communicator]].

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `CaseController` | ✅ | 283 líneas en dos archivos (`CaseController.cs` y `CaseController.Resolve.cs`). Singleton por escena; se persiste reparentándose bajo la raíz. |
| `CaseData` | ✅ | Resource `[GlobalClass]` con Objectives/Endings como sub-recursos (`CaseObjectiveData`, `CaseEndingData`). |
| `CaseRuntimeState` | ✅ | Core, 100 líneas, con tests (`CaseRuntimeStateTests`). |
| `RuneShardInventory` | ✅ | Core. `HashSet<IRuneShard>`. |
| `CaseInterestObject2D` | ✅ | 194 líneas. Area2D con Highlighter (`SpriteTintCache`) y `CaseInterestTextBuilder` (Core) extraídos. |
| `CaseInterestInput2D` | ✅ | 142 líneas. Hover por la posición del ratón, clic por `_UnhandledInput` (`pointer_press`). |
| `CaseGuardInterrogationTarget2D` | ✅ | 165 líneas. Area2D; trigger de interrogatorio gateado por `CaseRelevantObjectGate`. |
| `CaseRelevantObjectGate` | ✅ | 149 líneas. Bloqueador contextual. |
| `CaseInterrogationBinder` | ✅ | Puente eventos → CaseController, en `Scenes/System/InferenceEngine.tscn`. |
| `CaseDecisionPanel` + `CaseDecisionRunner` | ✅ | Panel de decisión jugable (arreglo deliberado, ver abajo). |
| `Room404SceneController` + helpers | ✅ | `Room404TextBuilder` y `Room404UnlockGate` en Core, con tests. |
| `Case01_VotosDeCristal.tres`, `Case02_EcosEnLaCarne.tres`, `Case03_RoboDistritoVapor.tres` | ✅ | En `godot/Data/Cases/`. Los tres registrados en el Lobby. |
| Escenas | ✅ | `godot/Scenes/Cases/Case01Test.tscn`, `Case01Room404.tscn`, `Case02Test.tscn`, `Case03Test.tscn`. |
| Pruebas de recorrido | ✅ | `Scenes/Test/Case01FlowTest.tscn`, `Case02FlowTest.tscn`, `Case03FlowTest.tscn` (`-- --quit-when-done`, Ollama en vivo, ranura 91): Lobby → caso → final → Lobby. Los interrogatorios que no llegan a cooperación total se fuerzan por el camino del binder y lo imprimen (`FORCED`). `CaseSystemsTest.tscn` prueba briefing, escaneo y comentario de Marius. |
| Persistencia entre partidas (save) | 🟡 | El progreso del caso en curso no se guarda; al terminarlo, el Lobby guarda finales y shards (ver [[lobby]]). |
| Múltiples casos activos | 🔴 | Solo puede haber un controlador persistido a la vez, y la Habitación 404 lo comparte por `Resolve`. Los nodos de las escenas de caso ya no dependen de eso: llevan su controlador cableado. |

## Historia del port (diferencias con Unity)

Detalle en [`godot/PORTING-STATUS.md`](../../godot/PORTING-STATUS.md) (filas de Cases y de los `Case0x` del editor):

- `DontDestroyOnLoad` → el `CaseController` se reparenta bajo `GetTree().Root` (diferido, desde `_Ready`). Sus oyentes se suscriben en `_EnterTree` para no perderse con el reparent.
- `RuneShardInventory` es un objeto de Core que posee el controlador, no un componente hermano. `CaseRuntimeState`, `Room404TextBuilder` y `Room404UnlockGate` reciben estado de Core en vez del controlador, así que tienen tests.
- Unity buscaba la UI de inspección, el interrogatorio y la puerta con `FindFirstObjectByType` cuando no estaban asignados. En Godot son exports obligatorios cableados en la escena (`RequiredWire` avisa si faltan) y los objetos y guardias se ven por grupo; los objetos y guardias son instancias de `Scenes/Cases/Parts/`.
- `CaseInterestObject2D` y `CaseGuardInterrogationTarget2D` son `Area2D`; el clic llega por `_UnhandledInput`, así que un clic que tomó un `Control` no escanea. `OnMouseEnter/Down` de Unity no se portaron: con el Input System nunca se disparaban.
- Los scene builders y seeders del editor de Unity no existen: las escenas son `.tscn` hechas a mano con sus valores, y los datos `.tres` convertidos.
- **Arreglos deliberados de bugs de Unity** (pendientes de que Angi confirme que se quedan):
  - **Panel de decisión.** En Unity el builder ponía `CaseDecisionPanelVisibility` en el panel y luego lo desactivaba, así que nunca aparecía, y los botones de final eran lambdas que un builder de editor no guarda: solo se podía elegir un final desde el panel de depuración (F2). En Godot el panel aparece en cada `MakeDecision` y sus botones llaman a `CaseDecisionRunner.PickEnding`. Case02 y Case03.
  - **Return to Lobby.** El botón de la cabecera de Case02/Case03 tampoco hacía nada en Unity (lambda no guardada). En Godot vuelve al Lobby sin reportar el caso.
  - **Objetivo restaurado de Case02.** El `.asset` commiteado de Case02 no tenía `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`), que sí añade el seeder. El port lo trae (siete objetivos, el sexto es la reconstrucción) y la escena incluye `ReconstructionUI` + `CaseReconstructionBinder`, o el caso se pararía antes de la decisión.
  - **Case03 registrado y jugable.** En Unity solo existían el seeder y los builders, sin correr. En Godot tiene datos, escena, entrada en el registro del Lobby y en el catálogo de shards, y un `CaseInterestInput2D` (sin él no se podían escanear los shards).
  - **Escenas jugables.** Case02 y Case03 recibieron `CaseInterestInspectionUI`, `DetectiveCommunicatorUI` y `CaseInterestInput2D`, que en Unity dependían de menús o pasos manuales (en Case03 el escaneo no mostraba tarjeta, el mensaje de la puerta de Holloway no llegaba a ningún sitio y el briefing no tenía ENTENDIDO); Case01 recibió `DetectiveCommunicatorUI` y un `LobbyReturnBridge`.
  - **El guardia gana el clic.** En Unity `CaseInterestInput2D` y `CaseGuardInterrogationTarget2D` leían la misma pulsación cada uno por su lado, en orden indefinido. El colisionador de Aegis-7 se solapa con las copas de la barra: un clic abría el interrogatorio y volvía a escanear la copa, y su tarjeta tapaba el interrogatorio. En Godot, si un guardia que puede empezar su interrogatorio está bajo la pulsación, el objeto no se escanea. Lo cubre `Case01FlowTest`.
  - **Dependencias cableadas.** En Unity cualquier script podía leer `CaseController.Active`, y varias escenas dependían de eso sin que se viera (el `LobbyReturnBridge` de cada caso, los botones de final, el banner del `CaseHUD`, el interrogatorio de Case01 y Case03). En Godot todos llevan el export cableado y la búsqueda global queda en `Resolve`, que avisa si un nodo de la escena del caso no está cableado (ver arriba).
  - **Controlador persistente.** `LobbyReturnBridge` libera el `CaseController` persistido al volver al Lobby; en Unity seguía vivo y `Active`, y al volver a entrar el caso nuevo se destruía a sí mismo.
- La cámara traduce el tamaño ortográfico de Unity a zoom con `CameraFollow2D.OrthographicSize`; el posprocesado de Case01 está activo (en Unity la cámara quizá no lo mostraba).
- El bloom del hotel es el glow de Godot sobre el búfer 2D sin HDR (`hdr_2d` apagado), aunque URP tenía HDR. Con `hdr_2d = true` (probado el 16-dic-2026) el vestíbulo queda a un 40 % de su brillo medio, porque luces y ajustes se igualaron en LDR; se queda apagado.
- El botón «Abrir simulación» de Case02 llama a `CaseReconstructionBinder.OpenCurrentPuzzle` por una conexión de la escena, como el listener persistente del builder de Unity. No es un arreglo: en el primer port faltaba la conexión y cerrar la simulación dejaba el caso sin salida. `Case02FlowTest` la cierra y la vuelve a abrir con clics.
- Los canvas superpuestos de Case02 y Case03 (1280×720, match 0,5 en Unity) usan `ReferenceCanvasScaler`, así que cabecera, banner y panel de decisión quedan donde Unity los ponía en cualquier proporción, no solo a 16:9.
- En la Habitación 404 la `PixelPerfectCamera` del BaseScene seguía activa en Unity (PPU 27, 314×173): a 1920×1080 encuadraba con tamaño ortográfico 3,33, no el 3,74 guardado. Godot usa zoom 1,62 para el mismo encuadre a 1080p, sin el pixelado de la textura ampliada.

## Decisiones vivas

- **2026-07-12** — Singleton `s_activeController` + `DontDestroyOnLoad` cuando `_persistAcrossScenes` (en Godot: reparent bajo la raíz). Razón: la escena Room 404 se carga aparte y necesita acceso al mismo state. Alternativa considerada: pasar refs por evento — descartada porque el binding cross-scene con Unity es doloroso.
- **2026-07-12** — Objetivos como array indexado en `CaseData` con avance secuencial. Alternativa: grafo de dependencias. Descartada como YAGNI — Case01 es lineal.
- **2026-12-11** — Case03 copia la estructura de Case02 (seeder + 4 archivos de escena) y la misma secuencia de tipos de objetivo, para reusar el avance que ya funciona. Se eligió el arco "El Robo en el Distrito de Vapor" de la fase Sospecha; gramática nueva: presente perfecto vs pasado simple, estilo indirecto y modales de deducción.
- **2026-07-12** — `RuneShardInventory` es estado de runtime, no dato editable. Reset al `StartCase`. En Godot pasó a ser un objeto de Core sin nodo.

## Post-mortems

> [!bug] `Case01Room404` moría con SIGSEGV al salir (2026-12-16)
> **Síntoma:** `godot --headless --path godot --quit-after 30 res://Scenes/Cases/Case01Room404.tscn` salía con código 139 en 26 de 40 arranques (4 en paralelo), sin ninguna línea `ERROR`: la regla de «sin líneas ERROR» no lo veía. Con `--quit-after 60` casi nunca. Lobby, `Case01Test` y `Case02Test` no fallaron en 24 arranques cada uno. `coredumpctl` situaba el fallo en el hilo `.NET Finalizer`, dentro de un `pthread_mutex_lock` del motor.
> **Causa raíz:** con `DOTNET_PerfMapEnabled=1` los marcos gestionados del volcado resultaron ser `Godot.Collections.Array::Finalize()` → `godotsharp_array_destroy`. `Node.GetChildren()` devuelve un `Array` cuya parte nativa solo libera su finalizador si nadie lo libera antes, y el juego no liberaba ninguno. En la Habitación 404 cargada sola no hay `CaseController`, así que `InterrogationGameUI._Process` pide `CaseController.Active` en cada fotograma, y eso recorre todo el árbol con `SceneQuery.FindFirst` y crea un `Array` por nodo. Si el recolector de .NET corre durante el cierre, esos finalizadores llaman al motor cuando ya liberó sus mutex.
> **Arreglo:** `NodeChildren.Of(node)` (`godot/Game/Shared/NodeChildren.cs`) copia los hijos con `GetChildCount`/`GetChild` sin crear ningún `Array`. Sustituye a todos los `GetChildren()` de `godot/Game` salvo `Diagnostics/`, y los resultados de `IntersectPoint` se liberan con `using`. La búsqueda en cada fotograma sigue ahí: es asunto de cómo se resuelve `CaseController.Active`, que se cambia aparte.
> **Verificado:** 0 de 40 arranques con `--quit-after 30` tras el arreglo (antes 26 de 40), 0 de 20 con 10 y con 20 fotogramas; `LobbyRoundTripTest` 5 de 5 seguidos con salida 0. Los SIGABRT de `LobbyRoundTripTest` y `Case01FlowTest` que `coredumpctl` registró antes ese día (aborto de `libcoreclr` en el hilo principal) no se reprodujeron y no se pudieron atribuir: no había mapa de símbolos de esos arranques. No verificado: Android, cierre con ventana.

> [!bug] Aegis-7 quedaba bloqueado al volver de la Habitación 404 (2026-12-17)
> **Síntoma:** tras «Volver» desde la Habitación 404, pasar el ratón sobre Aegis-7 en el `Case01Test` recargado daba `[CaseGuardInterrogationTarget2D] … has no RelevantObjectGate wired` y el guardia no se dejaba interrogar. Antes de los cables obligatorios pasaba lo mismo, pero en silencio. Lo encontró la revisión de la rama `wt-scenes`.
> **Causa raíz:** el cable `RelevantObjectGate` de Aegis-7 apunta a un hijo de `Case01_Runtime`. Al recargar la escena, ese `Case01_Runtime` es la copia que se descarta, y su puerta se libera con ella; la puerta viva, ya desbloqueada, sigue bajo la raíz con el controlador persistido. `CaseController.Resolve` solo cubría al controlador, no a sus hijos. En Unity `FindFirstObjectByType` encontraba la puerta persistida.
> **Arreglo:** `CaseController.ResolveChild` (ver [Cómo llega cada nodo a su `CaseController`](#cómo-llega-cada-nodo-a-su-casecontroller)), llamado por el guardia en `_Ready`. `RequiredWire` distingue ahora «sin cable» de «cable a un nodo liberado».
> **Verificado:** `Case01FlowTest` comprueba al volver que la puerta de Aegis-7 es la del controlador vivo y que `CanStartInterrogation()` es verdadero; sin el arreglo esas dos comprobaciones fallan y sale el aviso. No verificado: con ratón real en ventana.

## Referencias

- Código: [`godot/Game/Cases/`](../../godot/Game/Cases/) (nodos y UI), [`godot/Core/Cases/`](../../godot/Core/Cases/) (lógica), tests en `godot/Tests/Cases/`
- Unity (solo en el historial de git, hasta `b339a14`): `Assets/G3MM4/Gameplay/Cases/`
- Diseño: [[GDD]] §4 (bucle principal), §5.5 (Data Shards/Loadout), [[TDD]] §4.3 (Case Flow)
- Sistemas conectados: [[interrogation]], [[shards]], [[translation]]
- Datos activos: `godot/Data/Cases/*.tres`
