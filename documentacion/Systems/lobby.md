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
lo re-hidrata al arrancar el juego, siempre desde JSON en `user://`.

Cada caso se autoconecta al Lobby vía `LobbyReturnBridge`, así que cuando
`CaseController.CaseCompleted` dispara, el estado global se actualiza y la
escena vuelve al Lobby automáticamente.

## Contrato público

- **`LobbyController`** ([`godot/Game/Lobby/LobbyController.cs`](../../godot/Game/Lobby/LobbyController.cs))
  — **autoload** `res://Scenes/System/LobbyController.tscn` registrado en `project.godot` (siempre persiste). Se llega a él solo con `LobbyController.Resolve(this)` (ver [Dependencias](#dependencias)). La escena principal es `res://Scenes/Lobby.tscn`.

  ```csharp
  CaseAvailability EvaluateAvailability(CaseData);   // Locked / Available / InProgress / Completed
  bool             IsAvailable(CaseData);            // shortcut booleano
  bool             HasCompleted(CaseData);
  string           EndingFor(CaseData);
  string           DescribeMissingPrerequisites(CaseData);

  bool             EnterCase(CaseData);              // marca activo, carga res://Scenes/Cases/<escena>.tscn
  void             UseSaveSlot(int);                 // pruebas: otra ranura de guardado
  void             ReportCaseCompleted(CaseData, string endingId);
  void             ReportShardDiscovered(string shardId);
  void             ReportNpcInterrogated();
  void             ReportTranslationPuzzleSolved();
  void             SaveEquippedShards(IEnumerable<string> shardIds);   // loadout
  void             ResetProgress();

  event Action<LobbyState> StateChanged;
  event Action<CaseData>   CaseEntered;
  ```

- **`LobbyState`** ([`godot/Core/Lobby/LobbyState.cs`](../../godot/Core/Lobby/LobbyState.cs))
  — clase de Core (no un Resource). Se serializa a JSON con `LobbyStateJson`, con
  los mismos nombres de campo y esquema que Unity; los diccionarios siguen como
  listas paralelas, así un save de Unity se lee igual.

- **`LobbyCaseRegistry`** ([`godot/Game/Lobby/Data/LobbyCaseRegistry.cs`](../../godot/Game/Lobby/Data/LobbyCaseRegistry.cs))
  — Resource `godot/Data/Lobby/LobbyCaseRegistry.tres`. Array `Cases` de
  `LobbyCaseEntryData { CaseData, AlwaysAvailable }`; las reglas están en Core (`LobbyCaseRules`). El orden solo controla
  presentación; las reglas de desbloqueo viven en `CaseData.Prerequisites`.

- **`CaseAvailability`** ([`godot/Core/Lobby/CaseAvailability.cs`](../../godot/Core/Lobby/CaseAvailability.cs))
  — enum `Locked / Available / InProgress / Completed`. Ver
  `LobbyCaseRegistry.Evaluate(caseData, state, currentCaseId)`.

- **`LobbyLoadoutController`** ([`godot/Game/Lobby/LobbyLoadoutController.cs`](../../godot/Game/Lobby/LobbyLoadoutController.cs))
  — nodo `LobbyLoadoutController` de `Scenes/Lobby.tscn` (no en el autoload: es estado de la escena). Espera en `_Process` a que exista el autoload. Convierte `discoveredShardIds` en shards vía `RuneShardCatalog`, aplica `ShardLoadoutConfig`, guarda con `SaveEquippedShards` y, en `CaseEntered`, fija `ShardLoadoutSession.Current`. API: `Install(shard)`, `Uninstall(shard)`, `ClearLoadout()`, `LoadoutChanged`.

- **`LobbyLoadoutPanel` / `ShardLoadoutRow`** ([`godot/Game/Lobby/UI/`](../../godot/Game/Lobby/UI/), fila `Scenes/UI/Lobby/ShardLoadoutRow.tscn`)
  — ventana modal "Módulos" (botón en la cabecera): RAM usada, sinergias activas, una fila por shard descubierto con Instalar/Quitar. Textos de UI en español; la palabra del shard en inglés.

- **`ModelDownloadPanel`** ([`godot/Game/ModelDownload/UI/`](../../godot/Game/ModelDownload/UI/))
  — ventana sobre el Lobby que descarga el modelo on-device en el teléfono. `LobbyUI` la tiene cableada en `ModelGate` y llama a `AllowsEnteringCase()` al pulsar entrar: sin modelo no carga el caso y reabre la ventana con el motivo. En el PC siempre deja pasar. Ver [[model-download]].
- **`ModelLoadStatus`** (`LobbyCanvas/ModelLoadStatus`, instancia de `Scenes/UI/ModelLoadStatus.tscn` con la tarjeta compacta en la parte baja del panel CRISTAL DE MEMORIA, bajo las estadísticas, y `StayWhenReady`) — en el teléfono enseña la carga del modelo que empieza al abrir el juego, con REINTENTAR, USAR CPU / PROBAR GPU, COMPARTIR y COPIAR. No tapa el EXPEDIENTE: la primera versión iba abajo a la derecha y lo cubría. Va antes de `ModelDownloadPanel`, que la tapa si está abierta. Ver [[inference]].

- **`LobbyReturnBridge`** ([`godot/Game/Lobby/LobbyReturnBridge.cs`](../../godot/Game/Lobby/LobbyReturnBridge.cs))
  — nodo hijo del `CaseController` en cada escena de caso (Case01Test, Case02Test, Case03Test).
  Escucha `CaseController.CaseCompleted` y `ShardDiscovered` y forwardea al
  `LobbyController` global, luego carga `LobbyScenePath` (`res://Scenes/Lobby.tscn`) tras
  `ReturnDelaySeconds`, y libera el `CaseController` persistido si lo había.

## Flujo de datos

```
Arranque (autoload)
  └─ LobbyController._EnterTree/_Ready
       └─ LobbySaveService.Load(slot) → LobbyState

Player opens "Módulos" and installs shards
  └─ LobbyLoadoutController.Install/Uninstall
       └─ LobbyController.SaveEquippedShards → State.equippedShardIds → Save

Player picks a case
  └─ LobbyController.EnterCase(caseData)
       ├─ State.lastActiveCaseId = caseId
       ├─ LobbySaveService.Save + emit StateChanged
       ├─ InterrogationDifficultySession ← State.interrogationDifficulty
       ├─ CaseEntered → LobbyLoadoutController → ShardLoadoutSession.Set(snapshot)
       └─ ChangeSceneToPacked(res://Scenes/Cases/<WorldSceneName o CaseId+"Test">.tscn)
            (archivo inexistente → GD.PushError, return false, nada guardado)

Inside a case (Case01Test / Case02Test / Case03Test)
  ├─ CaseController.CaseStarted, ObjectiveChanged, ShardDiscovered, ...
  └─ LobbyReturnBridge (export CaseController cableado al del caso) subscribes:
       ├─ ShardDiscovered → LobbyController.Resolve(this).ReportShardDiscovered(shard.RuneId)
       ├─ NpcInterrogated → LobbyController.Resolve(this).ReportNpcInterrogated()
       └─ CaseCompleted   → LobbyController.Resolve(this).ReportCaseCompleted(caseData, State.SelectedEndingId)
                            → wait ReturnDelaySeconds → ChangeSceneToFile(LobbyScenePath)
```

## Reglas de desbloqueo (`CaseAvailability`)

`LobbyCaseRegistry.Evaluate(caseData, state, currentCaseId)` decide:

1. `state.HasCompleted(caseData.CaseId)` → **Completed** (rejugable).
2. `entry.AlwaysAvailable == true` → **InProgress** si es `currentCaseId`, si no **Available**.
3. Todos los `caseData.Prerequisites` completados → mismo diagnóstico.
4. En cualquier otro caso → **Locked** (con `DescribeMissingPrerequisites` para el tooltip).

`Case01_VotosDeCristal.tres` no tiene `Prerequisites` y en el registry
`AlwaysAvailable = true`. `Case02_EcosEnLaCarne.tres` tiene
`Prerequisites = [Case01]` y `Case03_RoboDistritoVapor.tres`, `[Case02]`.
Una entrada `null` en `Prerequisites` bloquea el caso (y `ValidateData` la reporta).

## Persistencia

- **Formato**: JSON vía `LobbyStateJson` (`System.Text.Json`) sobre `LobbyState`.
- **Ruta**: `user://g3mm4_lobby_slot{N}.json` (en Linux, `~/.local/share/godot/app_userdata/G3MM4/`). Las pruebas usan las ranuras 90 (`LobbyRoundTripTest`) y 91 (flow tests de casos), nunca la 0 del jugador.
- **Momentos de guardado**: cada `Report*`, cada `EnterCase` y cada cambio del loadout disparan `Persist()`.
- **Esquema**: `schemaVersion = 3`. v2 añadió el loadout (`equippedShardIds`); v3 añade `interrogationDifficulty` (enum `InterrogationDifficulty`, guardado como número: 0 Fácil, 1 Medio, 2 Difícil). `MigrateIfNeeded` sube los saves antiguos y deja a quien ya jugaba en Difícil (chat libre), que era lo único que había. También repara listas nulas.
- **Dificultad de interrogatorios**: la elige `DifficultySelector` (nodo en `DifficultyPanel`, tres botones) vía `LobbyController.SetInterrogationDifficulty`. Usa los marcos de `Botones.png` como el resto del Lobby: dorado el nivel elegido, cian los demás. Al entrar a un caso, `EnterCase` la pasa a `InterrogationDifficultySession` para que la lea la escena. Ver [[interrogation]].
- **Robustez**: `LobbySaveStore` (Core, con tests): escritura atómica (`File.Replace(tmp, path, bak)`, un rename en Unix); en caso
  de crash entre pasos, el `.bak` permite recuperar la versión previa.
  Lectura fail-soft: JSON corrupto → renombra a `.corrupted`, devuelve
  `LobbyState` vacío + log warning (así el próximo `Save` no lo pisa).
- **Dónde mirar**: en el editor, *Proyecto > Abrir carpeta de datos de usuario*.

## Herramientas y pruebas

En Godot no hay menús de editor para el Lobby: la escena `Scenes/Lobby.tscn` con sus paneles, las tarjetas (`Scenes/UI/Lobby/CaseSelectionButton.tscn`) y las filas del loadout (`ShardLoadoutRow.tscn`) son escenas hechas a mano con los valores de los builders de Unity, y los datos (`LobbyCaseRegistry.tres`, `MariusLobbyLines.tres`, `RuneShardCatalog.tres`, `ShardLoadoutConfig.tres`) ya están convertidos. Se editan en el editor de Godot.

- **Registrar un caso:** añadir una entrada al array `Cases` de `LobbyCaseRegistry.tres` (ver [CONTRIBUTING](../CONTRIBUTING.md), «Añadir un caso nuevo»).
- **Comprobar datos:** `godot --headless --path godot res://Tools/ValidateData.tscn`, que también verifica las reglas del registro y que el catálogo cubra los shards de los casos registrados.
- **Ida y vuelta:** `godot --headless --path godot res://Scenes/Test/LobbyRoundTripTest.tscn -- --quit-when-done` (ranura 90) recorre Lobby → caso falso → Lobby y sale con 0. Las dos líneas `ERROR: … Scene file not found` que imprime son esperadas: prueba el caso de escena inexistente. `--shots-dir=/ruta` guarda capturas.
- **Recorridos completos:** `Scenes/Test/Case0{1,2,3}FlowTest.tscn` entran desde el Lobby y vuelven (ver [[cases]]).

## Estilo visual (2026-12-11)

Todo el Lobby sale de una misma rejilla (en Unity, `Editor/Lobby/LobbyStyle.cs`; en Godot, ya horneada en `Scenes/Lobby.tscn` y sus paneles de `Scenes/UI/Lobby/`). En Unity el lienzo escalaba **por el alto** (`matchWidthOrHeight = 1`). En Godot el proyecto usa `canvas_items`/`expand` desde 1920×1080: igual en 16:9 y más panorámico, pero en 4:3 el lienzo mide 1920×1440 y la UI se ve un 25 % más pequeña (`keep_height` lo igualaría; es una decisión del proyecto entero, pendiente).

- **Rejilla:** borde de 40, separación de 20 y dos bandas de 110 y 120 con el marco `ContenedorLargo1`. Arriba van el título, la frase de Marius y MÓDULOS; abajo, la dificultad.
- **Columnas:** casos (28 % del ancho, marco cian), expediente (el resto, dorado) y Cristal de Memoria (24 %, morado). Cada marco lleva una placa oscura interior (`Shade`) para que el texto se lea sobre su relleno de color.
- **Expediente** (`LobbyCaseFileView`, nodo en `BriefingPanel`):
  - La portada (`CaseData.CoverArt`) ocupa el 42 % superior. Se recorta con un `TextureRect` en *keep aspect covered* dentro de un contenedor con `clip_contents` y se mueve despacio (`UIKenBurns`).
  - Debajo van el título, el resumen (reduce la letra si no cabe), el estado y el botón.
  - **Un caso bloqueado se puede seleccionar.** Muestra la portada oscurecida con un «?», el título «Expediente sellado», su `CaseData.LockedTeaser` y el requisito. El botón dice BLOQUEADO y no responde.
- **Marius** (`MariusGreeting`): escribe su frase letra a letra en la cabecera, con el sonido de máquina de escribir.
  - La frase sale de `godot/Data/Lobby/MariusLobbyLines.tres` (`MariusLineSet`), según la situación del guardado: primera visita, caso en curso, tras cerrar un caso o todo resuelto.
  - La regla está en `MariusGreetingPicker` (Core), con tests.
- **Cristal de Memoria:** casos resueltos sobre el total y vocabulario sobre los fragmentos que ofrecen los casos registrados, con barra dorada. Etiqueta a la izquierda y valor a la derecha.
- **Entrada al caso** (`LobbyEnterTransition`):
  - Fundido a negro con «CONECTANDO CON EL EXPEDIENTE» y el título del caso. La música baja durante el fundido.
  - El texto aparece en la segunda mitad del fundido y el negro se mantiene 0,4 s antes de cargar.
  - Si `EnterCase` falla, se deshace el fundido.
- **Ambiente:** motas de luz que suben despacio (`UIAmbientMotes`, por encima de los paneles y muy tenues), fundido de entrada (`CanvasFadeIn`) y «Above_The_Rain» en bucle.
- **Botones:** crecen al pasar el puntero y se hunden al pulsar (`UIHoverScale`), y suenan con el clic del juego (`ButtonClickAudio`).
- **Tipografía:** Cinzel Bold para títulos, cabeceras y botones; Rajdhani para el resto. Las dos son OFL, con su licencia en `godot/Fonts/OFL-*.txt`.
  - En Godot las aplica el tema `godot/UI/G3MM4Theme.tres` (Rajdhani por defecto, Cinzel con las variaciones `TitleLabel`/`HeaderLabel`/`DisplayButton`); no hacen falta assets TMP ni el `GameFontApplier`.
  - En las fichas, la palabra nunca se parte: reduce la letra sin pasar del tamaño de diseño.
- **Idioma:** el Lobby es menú interno de G3MM4, así que va en español (GDD §3). Los títulos y resúmenes de caso siguen en inglés porque son texto del mundo.
- **Arte generado en local** con Z-Image Turbo (`omarchy models start z-image-turbo-sdcpp-cuda-x86`, API compatible con OpenAI en `127.0.0.1:11435`), eligiendo entre varias propuestas:
  - `godot/Art/Scenarios/LobbyMariusOffice.png`: el fondo, recortado para llenar la pantalla.
  - `godot/Art/Scenarios/Covers/Case0NCover.png`: las portadas, a 1536×448.
  - Portadas y textos de intriga se asignan a mano en el `CaseData`.

### Escenas del Lobby (2026-12-17)

`Scenes/Lobby.tscn` solo monta la pantalla: música, `LobbyLoadoutController`, `UIAudioBus`, `LobbyCanvas` (con el fondo, las motas, el botón MÓDULOS, `LobbyLoadoutPanel` y `CanvasFadeIn`) y una instancia por panel. Cada panel es su propia escena en `Scenes/UI/Lobby/`, instanciada con el mismo nombre de nodo que tenía, así que las rutas de `LobbyUI` y `LobbyLoadoutPanel` (`BriefingPanel/EnterButton`, `LoadoutWindow/Body/ShardList/Content`…) no cambiaron:

| Nodo en `LobbyCanvas` | Escena | Qué contiene |
|---|---|---|
| `Header` | `LobbyHeader.tscn` | título, frase de Marius (`MariusGreeting`) y su `TypingAudio` |
| `CaseListPanel` | `LobbyCaseListPanel.tscn` | marco y `CaseList`, donde `LobbyUI` instancia `CaseSelectionButton.tscn` |
| `BriefingPanel` | `LobbyBriefingPanel.tscn` | portada, textos, botón de entrada y `LobbyCaseFileView` |
| `StatsPanel` | `LobbyStatsPanel.tscn` | cinco filas `LobbyStatRow.tscn` (cada instancia solo cambia su altura), barra de vocabulario y `LobbyStatsPanel` |
| `DifficultyPanel` | `LobbyDifficultyPanel.tscn` | los tres botones y `DifficultySelector` |
| `LoadoutWindow` | `LobbyLoadoutWindow.tscn` | ventana de módulos (la lógica es `LobbyLoadoutPanel`, en `Lobby.tscn`) |
| `EnterTransition` | `LobbyEnterTransition.tscn` | fundido de entrada; su `Music` se cablea en `Lobby.tscn` |
| `ModelLoadStatus` | `../ModelLoadStatus.tscn` | tarjeta de la carga del modelo en el teléfono ([[inference]]) |
| `ModelDownloadPanel` | `ModelDownloadPanel.tscn` | descarga del modelo al primer arranque en Android; `LobbyUI.ModelGate` le pregunta antes de entrar a un caso ([[model-download]]) |

Para cambiar un panel se abre su escena; para moverlo en la pantalla, su instancia en `Lobby.tscn`. Ninguna instancia lleva hijos editables: si hiciera falta, la escena del panel ya guarda `anchors_preset` en sus nodos (ver [[cases]], «Escenas instanciadas y guardado del editor»).

Para cambiar medidas o colores, edita esas escenas (o `CaseSelectionButton.tscn`) en el editor de Godot. Los botones tiñen con `ButtonColorTint`: un script que cambie el color de una placa lo hace con `ButtonColorTint.SetImageColor`.

**Verificado en Play Mode (Unity):** a 2496×1011 y a 16:9 (1920×1080), con capturas. **En Godot:** `LobbyRoundTripTest` y capturas a 1920×1080 con `Tools/Screenshot.tscn`. Comprobados la selección del caso bloqueado, la transición, la música, la frase de Marius y el paso al Caso 01. **Sin verificar:** el rebote de los botones y el sonido de clic, que en las capturas no se ven ni se oyen, y el juego en un teléfono real.

> [!bug] Halo verde alrededor de los sprites recortados (2026-12-11)
> **Causa raíz:** el arte de UI, personajes y objetos se recortó sobre fondo verde, y los píxeles semitransparentes del borde conservaban ese verde. Se veía como un contorno verde en marcos, botones e iconos.
> **Arreglo:** *despill* sobre los PNG de `Assets/Gemma/Graphics` (copiados así a `godot/Art/`): el verde de cada píxel se limita al mayor de rojo y azul, y el verde fuerte en bordes blandos se atenúa a la mitad. La paleta del juego no tiene verdes (el cian lleva el azul tan alto como el verde), así que solo cambia el halo. Se tocaron 27 archivos; tamaño, `.meta` y cortes de sprite siguen igual.
> **Verificado:** comparación visual antes y después de las hojas más tocadas (Items, Iconos) y capturas del Lobby. No se revisaron una a una las escenas de los casos.

## Historia del port (diferencias con Unity)

Detalle en [`godot/PORTING-STATUS.md`](../../godot/PORTING-STATUS.md), filas de Lobby:

- `DontDestroyOnLoad` → autoload. `_persistAcrossScenes` desaparece (un autoload siempre persiste).
- Nombre de escena → ruta: `res://Scenes/Cases/{0}.tscn`. No hay lista de escenas del build; un archivo que falta se rechaza con `GD.PushError` sin guardar nada, y si `ChangeSceneToPacked` falla se restaura `lastActiveCaseId` y el fundido se deshace.
- `CaseEntered` se emite **antes** de cambiar de escena, porque Godot quita la escena saliente al momento (Unity cargaba un frame después).
- `LobbyReturnBridge` libera el `CaseController` persistido al volver al Lobby (en Unity seguía vivo y `Active`, y al reentrar el caso nuevo se destruía a sí mismo). Arreglo deliberado.
- `LobbyReturnBridge` recibe su `CaseController` por un export cableado; en Unity tomaba `CaseController.Active`, el que hubiera. Todo acceso al lobby pasa por `LobbyController.Resolve` (ver [Dependencias](#dependencias)).
- `LobbyStatsPanel`: el truco de una sola etiqueta «nombre a la izquierda, valor a la derecha» (`<line-height=0>`) son dos `Label` por fila (`LobbyStatRow`); el valor empieza después del nombre y se corta con elipsis. Arreglo deliberado: en Unity «case02_ecos_en_la_carne» se dibujaba encima de «Último caso».
- `LobbyStateJson` es más estricto que `JsonUtility`: un valor del tipo equivocado hace que el archivo pase a `.corrupted` y el progreso se reinicie. Unity nunca escribe un archivo así; solo afecta a saves editados a mano.
- Las tarjetas oscurecen su placa con `ButtonColorTint.SetImageColor`, así hover y pulsado multiplican el oscurecido como en Unity. El título de la tarjeta es un `AutoSizeLabel` (21–25) para que «Crystal Vows and Neon Lies» quepa entero.
- La transición de entrada atenúa la música por `VolumeDb` y comprueba tras cada `await` que el nodo siga vivo.
- El escalado de la UI difiere en 4:3 (ver *Estilo visual*).
- Se eliminó el `translationPuzzlesSolved += 0` sin efecto de Unity.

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
> **Verificado:** Play Mode, con capturas del Lobby y del modal de módulos, y el paso Lobby → Caso 01. (Historia de Unity; en Godot la Habitación 404 y el comunicador son escenas propias, sin `StretchWithPadding`.)

> [!bug] «2 resources still in use at exit» al cerrar el Lobby (2026-12-16)
> **Síntoma:** `godot --headless --verbose --path godot --quit-after 30 res://Scenes/Lobby.tscn` termina con `WARNING: 4 ObjectDB instances were leaked` y `ERROR: 2 resources still in use at exit`: `Above_The_Rain.mp3`, el bucle de máquina de escribir de `TypingAudio` y sus dos `AudioStreamPlaybackMP3`. Con la música de `Case01Test` (`Ascent_to_the_Penthouse.mp3`) y de `Case01Room404` (`Above_The_Rain.mp3`) sale el par `2` + `1`. Es una carrera: el Lobby lo mostró en todos los arranques medidos (14 de 14), `Case01Test` en 9 de 10. `Case02Test` y `Case03Test`, sin música, salen limpios. Sin `--verbose` solo se ven las dos líneas con el número, no el `.mp3`.
> **Causa raíz:** no es una referencia de C#. Es un fallo de Godot 4.8: `AudioServer` solo saca un *playback* de su lista durante un paso de mezcla, y al cerrar detiene los drivers antes, así que lo que suena en el último fotograma se queda con su referencia. Se reproduce con una escena sin ningún script (un `AudioStreamPlayer` con `autoplay`), aunque ahí falla solo a veces. Llamar a `Stop()` en `_ExitTree` no sirve: `stop_playback_stream` solo marca el *playback* para borrarlo en la siguiente mezcla, que ya no llega. Es godotengine/godot#76745; lo arregla el PR #122742 (fusionado en `master` el 14-dic-2026, no está en 4.8-stable).
> **Arreglo:** ninguno en el juego: la memoria la recupera el sistema al salir. La regla de las pruebas de humo en `CLAUDE.md` admite exactamente esos números y esos `.mp3`, comprobados con `--verbose`; cualquier otro objeto o un número mayor es una fuga de verdad. Al pasar a una versión de Godot con el PR #122742 la excepción se quita.
> **Ojo, otro fallo en la misma escena:** `Case01Room404` además moría a veces con SIGSEGV (código 139) al salir, sin ninguna línea `ERROR`. No era esta fuga sino un finalizador de .NET: ver [[cases]], «Post-mortems». Por eso la prueba de humo comprueba también el código de salida.
> **Verificado:** escena de prueba sin scripts (2 fugas en 5 arranques); el Lobby con `autoplay` quitado de `LobbyMusic` solo deja la fuga del bucle de escritura; código de `AudioServer::finish()` en 4.8-stable comparado con el del PR. No verificado: el cierre con ventana ni Android.

## Dependencias

**Regla (2026-12-16):** las dependencias se exportan y se cablean; la única búsqueda es `LobbyController.Resolve(Node from)` ([`LobbyController.Resolve.cs`](../../godot/Game/Lobby/LobbyController.Resolve.cs)). `Active` es privado; los drivers de prueba de `Diagnostics/` usan `LobbyController.RunningForDiagnostics`, y solo ellos (la regla es el grep: `internal` no protege nada dentro del ensamblado).

El `LobbyController` es el autoload `/root/LobbyController` y ninguna escena lo contiene, así que ninguna puede cablearlo con un `NodePath`. Por eso todos sus consumidores pasan por `Resolve`, que es su camino de diseño y no avisa: `LobbyUI`, `DifficultySelector`, `MariusGreeting`, `LobbyStatsPanel`, `LobbyLoadoutController` y `LobbyReturnBridge`. Si el autoload falta (no debería pasar al correr el proyecto), `Resolve` avisa una vez con `GD.PushWarning`.

`LobbyReturnBridge`, en cambio, sí tiene su `CaseController` cableado en cada escena de caso (`CaseController = NodePath("..")` o `"../CaseController"`): la regla de [[cases]] (`CaseController.Resolve`) avisa si falta.

## Cross-links

- Cómo un caso reporta su cierre: [cases.md](cases.md) → `CaseController.CaseCompleted`.
- Cómo se aprenden shards durante un caso: [shards.md](shards.md).
- Cómo se persisten los interrogatorios que suben el contador global de NPCs interrogados:
  [interrogation.md](interrogation.md).
