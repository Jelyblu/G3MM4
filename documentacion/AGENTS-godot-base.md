# Documento Base para Agentes de Programación en G3MM4 (Godot)

> Reglas de comportamiento para agentes de IA (Claude Code u otros) que trabajen en el port de G3MM4 a **Godot 4.8 .NET (C#)**, en la rama `godot`. Nació como adaptación de las reglas del proyecto Unity, que se quitó del repositorio el 16-dic-2026 y queda solo en el historial de git. Las convenciones del port (mapa Unity → Godot, escala del mundo, acceso a la inferencia) están en [`godot/PORTING.md`](../godot/PORTING.md).

> **La versión de Unity no es la referencia de cómo debe funcionar el juego** (Angi, 16-dic-2026). Estaba muy incompleta y mal hecha; el port ya está terminado y ahora se arregla el juego. «En Unity era así» nunca justifica dejar algo igual ni llamarlo comportamiento esperado: se decide por el diseño (GDD, lore) y por lo que se juega bien. Unity (en el historial de git) se consulta solo para ver qué se pretendía.

---

## 1. Propósito de este documento

Este documento define **cómo debe trabajar un agente de programación** en G3MM4 sobre Godot: arquitectura a seguir, límites de tamaño de código, principios de diseño, disciplina de documentación y flujo de verificación. No es documentación del juego en sí — es el manual de comportamiento del agente.

**Regla de oro:** estas instrucciones tienen prioridad sobre el comportamiento por defecto del agente. Ante cualquier ambigüedad, se sigue lo que dice aquí.

---

## 2. Arquitectura

### 2.1 Estructura de carpetas y namespaces

```
godot/
  Core/<Sistema>/     -- C# sin motor: lógica, enums, interfaces, DTOs. Nunca `using Godot`.
  Game/<Sistema>/     -- C# de Godot: Data/ (Resources), nodos de gameplay, UI/ (scripts de Control)
  Scenes/             -- .tscn: Lobby.tscn, Cases/, UI/ (escenas de UI reutilizables), System/, Test/
  Data/<Tipo>/        -- contenido en .tres (casos, NPCs, shards, prompts…)
  Art/ Audio/ Fonts/  -- recursos importados
  Tests/<Sistema>/    -- tests NUnit de Core (corren sin motor)
  Tools/              -- ValidateData, Screenshot, event_map.py
```

- Namespace = carpeta: `G3MM4.<Sistema>` en Core y `G3MM4.Game.<Sistema>` en Game. Un archivo nuevo respeta esta convención.
- Separar **Core** (lógica pura, testeable sin motor) de **Game** (nodos y Resources) no es cosmético: todo lo que se pueda decidir sin Godot va a Core y lleva test. Los builders de Core reciben **interfaces** (`INpcProfile`, `ICaseData`, `IPromptAsset`…) que los Resources implementan, nunca tipos de Godot.
- Las herramientas de editor van en `addons/` (con `[Tool]`) o en `Tools/`; nunca mezcladas con nodos de juego.
- Se commitean los `*.import` y `*.uid` que Godot escribe junto a recursos y scripts: guardan los ajustes de importación y los ids estables a los que apuntan las escenas.

### 2.2 UI y objetos editables por equipos no técnicos

Hay diseñadoras y artistas que **no programan y no usan IA** — solo abren el editor de Godot, seleccionan un nodo o un `.tres` y ajustan valores en el Inspector. Todo lo que un agente genere debe seguir siendo su terreno:

- La UI se construye como **nodos reales en escenas `.tscn`** (`Control`, `Button`, `Label`, `RichTextLabel`…), con nombres descriptivos (`ResumeButton`, no `Button3`). **Nunca se construye UI desde código en runtime**, salvo la parte genuinamente dinámica, y aun así instanciando una escena plantilla (`CaseSelectionButton.tscn`, `ShardLoadoutRow.tscn`).
- Tema compartido: `res://UI/G3MM4Theme.tres` (Rajdhani para el cuerpo, Cinzel vía las variaciones `TitleLabel`/`HeaderLabel`/`DisplayButton`).
- Todo valor ajustable por diseño vive como **`[Export]`** visible en el Inspector, nunca como constante enterrada. Contenido nuevo se crea como Resource con **`[GlobalClass]`**, para que aparezca en *Nuevo recurso* del FileSystem sin escribir código.
- Antes de cerrar una tarea que crea UI u objetos: *¿alguien sin IA y sin saber programar podría encontrar esto en el árbol de escena o el Inspector y ajustarlo?*

### 2.3 Diseño dirigido por datos

- El contenido (casos, NPCs, shards, prompts) se define en **`.tres`**, no en ramas de código.
- Si agregar contenido exige editar el sistema que lo procesa, el diseño está mal.

### 2.4 Comunicación desacoplada

- Entre sistemas, **eventos de C#** (`event Action<T>`), con los mismos nombres que en Unity. `[Signal]` solo donde una diseñadora lo conectaría en el editor. Quién lanza y quién escucha cada uno está en [[eventos]], generado por `godot/Tools/event_map.py`.
- Singletons mínimos: `LobbyController` es el único autoload; no hay `GameManager`.
- **Las dependencias se exportan y se cablean** (2026-12-16). Un nodo que usa el caso tiene `[Export] public CaseController CaseController` apuntado en la escena; nunca lee un estático global. La única búsqueda es una función por singleton: `CaseController.Resolve(this, CaseController)`, `LobbyController.Resolve(this)` e `InferenceEngineBase.Find(this, InferenceEngine)`. `Active` es privado; los drivers de `Diagnostics/` usan `RunningForDiagnostics`, y como `internal` no protege nada dentro del ensamblado, la regla es que `grep -rn RunningForDiagnostics godot/Game` solo salga en `Diagnostics/`.
  - El fallback de `CaseController.Resolve` solo es de diseño en la Habitación 404 y en `Case01Test` recargado desde ella (su controlador es una copia descartada), que comparten el controlador persistido del Caso 01. En la escena del propio caso, un nodo sin cablear emite `GD.PushWarning` una vez: cabléalo en el `.tscn`, no silencies el aviso.
  - Un cable a un nodo de una escena instanciada es un override en la escena del caso, y esa instancia necesita `[editable path="…"]`: sin la marca, el editor borra el override al guardar.
  - El `LobbyController` es un autoload que ninguna escena contiene, así que se llega a él siempre con `Resolve`.
  - Lo mismo para el resto de colaboradores (UI de inspección, interrogatorio, puerta, decodificador…): export cableado y `RequiredWire.Check`, que avisa una vez si falta. Nada de `SceneQuery`, `GetFirstNodeInGroup` ni subir por los padres como respaldo (un componente sí puede tomar por defecto su propio padre o sus hijos, como `ButtonColorTint.Button`; la lista está en [[cases]], «Búsquedas que quedan»). Si ver todos los nodos de un tipo es la función (objetos de interés, guardias), esos nodos entran solos en un grupo y se leen con `SceneGroup.Members<T>`.
  - Una escena que se instancia guarda `anchors_preset` en sus `Control` anclados (también `0`), sin `grow_* = 1` escritos a mano tras el preset (el editor no los guarda), y cada override sobre un nodo interno lleva `[editable path="…"]` en cada nivel de anidamiento; si no, un guardado del editor mueve o borra nodos (ver [[cases]], «Escenas instanciadas y guardado del editor»).
  - Detalle en [[cases]] («Cómo llega cada nodo a su `CaseController`») y [[lobby]] («Dependencias»).

### 2.5 Pooling para objetos de vida corta

Lo que se instancia con mucha frecuencia (partículas, popups) se recicla en vez de `Instantiate`/`QueueFree` en un bucle caliente.

---

## 3. Principios de código

### 3.1 KISS

La solución más simple que resuelve el problema **actual**. Sin abstracciones hasta tener 2-3 casos reales, sin parámetros «por si acaso».

### 3.2 SOLID (en C#/Godot)

| Principio | Aplicación |
|---|---|
| **S**ingle Responsibility | Un nodo = una responsabilidad. Input, lógica y UI van en nodos distintos (o la lógica en Core). |
| **O**pen/Closed | Contenido nuevo = un `.tres`; el sistema no se reabre por cada caso. |
| **L**iskov | Las subclases (`InferenceEngineBase` → `OllamaEngine`, `StubEngine`, `GemmaEngine`) sustituyen a la base sin sorpresas. |
| **I**nterface Segregation | Interfaces pequeñas de Core (`IRuneShard`, `IHelpToken`) en vez de una gigante. |
| **D**ependency Inversion | Core depende de interfaces; los nodos reciben colaboradores por `[Export]` y, si no, los buscan (`InferenceEngineBase.Find`). |

### 3.3 Límite de tamaño: ≤200 líneas por script

Si un script crece más, se divide por responsabilidad. Las clases `partial` permiten separar exports, cableado y flujo (`TranslationGameUI.Exports.cs`, `.Wiring.cs`).

### 3.4 Comentarios y estilo

- Comentarios solo para el **porqué**, en inglés.
- Sin logs de desarrollo: `GD.PushError`/`GD.PushWarning` solo en rutas de fallo reales. Sin código muerto.
- Nombres: `PascalCase` para tipos, métodos y propiedades exportadas (`[Export] public float MoveSpeed { get; set; }`); `_camelCase` para campos privados.

---

## 4. Documentación en la bóveda

### 4.1 Por qué

Un agente **no recuerda nada entre sesiones** salvo lo que quede escrito. `documentacion/` es la memoria del proyecto.

### 4.2 Estructura

```
documentacion/
  README.md        -- índice
  GDD.md, TDD.md   -- diseño y arquitectura general
  Systems/         -- un documento por sistema
  _templates/      -- plantillas de frontmatter
  G3mm4 world/     -- bóveda Obsidian de lore y la novela
```

### 4.3 Formato de cada documento

```markdown
---
type: architecture | design | api | reference
project: G3MM4
status: proposal | maintained | deprecated
summary: Una línea que resume de qué trata el documento
---
```

- `maintained` se actualiza **en el mismo turno** que el código que describe.
- Enlazar con `[[nombre-del-doc]]`.
- Bugs no triviales: callout `> [!bug]` con causa raíz, arreglo y qué se verificó y qué no.
- Las listas «Diferencias con Unity» de las fichas son historia del port: se conservan bajo el título «Historia del port» y no hace falta añadirles entradas nuevas.

### 4.4 Documentar al tocar el código, no después

Si el agente toca un sistema documentado y no actualiza su ficha, el trabajo está incompleto.

### 4.5 Leer antes de escribir

Leer la ficha del sistema **y comprobarla contra el código**: puede estar desactualizada.

---

## 5. Memoria persistente del agente

| Tipo | Contenido | Ejemplo |
|---|---|---|
| **Preferencias del equipo** | Cómo le gusta trabajar al equipo | «Commits pequeños, uno por sistema» |
| **Feedback acumulado** | Correcciones sobre el enfoque técnico | «No guardar escenas de cortesía» |
| **Contexto de proyecto** | Qué se construye y por qué | «Pendiente de confirmar los arreglos del panel de decisión» |
| **Referencias externas** | Herramientas fuera del repo | «Ollama en `localhost:11434` con `gemma4:e2b`» |

No duplicar en memoria lo que ya está en el código o en la bóveda.

---

## 6. Flujo de trabajo con Godot

### 6.1 Compilar y probar sin abrir el editor

Desde la raíz del repo (Godot 4.8 .NET en `~/.local/bin/godot`, .NET 10 vía mise):

```bash
dotnet test godot/Tests                                   # tests de Core, sin motor
dotnet build godot/G3MM4.csproj                           # 0 errores y 0 warnings nuevos
godot --headless --path godot --import                    # tras añadir o mover recursos
godot --headless --path godot --quit-after 30 res://Scenes/Lobby.tscn   # sale con 0, sin ERROR (salvo la fuga de audio de CLAUDE.md)
godot --headless --path godot res://Tools/ValidateData.tscn             # todos los .tres
```

- Tras cambiar C# el editor recompila al recuperar el foco o con *Build*; un error de compilación deja los scripts sin cargar.
- **Compilar no es «funciona».** Los flujos completos tienen escenas de prueba que se ejecutan solas (`Scenes/Test/*FlowTest.tscn`, `LobbyRoundTripTest.tscn`, con `-- --quit-when-done`); la UI se comprueba con capturas (`Tools/Screenshot.tscn`). Ver `CLAUDE.md`.

### 6.2 Ciclo de vida de los nodos

- Conectar señales y eventos de C# en `_EnterTree` y desconectarlos en `_ExitTree` (la simetría OnEnable/OnDisable de Unity). La preparación de una sola vez va en `_Ready`. Conectar en `_Ready` pierde los handlers tras un reparent.
- Tras cada `await`, y en cada callback de streaming, comprobar `IsInstanceValid(this)`: el nodo puede haberse liberado mientras corría la petición.
- Cambiar el color de un gráfico que tiene `ButtonColorTint` siempre con `ButtonColorTint.SetImageColor(graphic, c)`; escribir `SelfModulate` directamente se pierde en el siguiente hover.

### 6.3 Limitaciones de las pruebas automatizadas

- Los eventos de input inyectados no son hardware real. Declarar lo que no se pudo probar de extremo a extremo.
- Headless no dibuja: las capturas necesitan la pantalla del escritorio. Y en un gestor de ventanas en mosaico (Hyprland) la ventana toma el tamaño que le den (ver `CLAUDE.md`).
- Android: el camino on-device compila pero no se ha probado en un dispositivo; no darlo por verificado.

---

## 7. Seguridad de escenas y recursos

- **Nunca abrir ni guardar escenas de cortesía.** Un guardado del editor reescribe el `.tscn` entero y puede descartar ediciones manuales sin commitear.
- Los `.tscn` y `.tres` son texto: se pueden revisar con `grep` y `git diff` sin abrirlos.
- Cuidado con los `*.uid` y los `uid://` de las escenas: mover o renombrar un recurso fuera del editor puede romper referencias. Mover recursos desde el FileSystem del editor, que actualiza las referencias, o comprobar después con `ValidateData` y una carga headless.
- **Renombrar es peligroso:** un `[Export]` renombrado pierde su valor en todos los `.tres`/`.tscn` que lo guardaban, y las rutas `NodePath` a un nodo renombrado se rompen en silencio. Buscar el nombre viejo antes de renombrar.
- Nunca *force-push*, borrar ramas ni pisar trabajo ajeno sin confirmación.

---

## 8. Buenas prácticas específicas de Godot

- **Capas de física:** la capa N de Unity es la N + 1 de Godot (mismo bit). `Ground` es la capa 9, máscara 256. Comprobar los nombres en `project.godot` (`[layer_names]`).
- **Escala:** 1 unidad de Unity = 100 px, Y hacia abajo. Los cuerpos físicos no se escalan: la escala va en un hijo `Rig`.
- **Interpolación física activada en todo el proyecto:** lo que se mueve en `_Process` (cámara, parallax, UI) pone `PhysicsInterpolationMode = Off`; lo que se teletransporta llama `ResetPhysicsInterpolation()`.
- **Input:** solo acciones del `InputMap` (`pointer_press`, `ui_cancel`, `translation_new_puzzle`, `debug_toggle_case_panel`) leídas en `_UnhandledInput`/`_GuiInput`. Nada de sondear teclas crudas.
- **Clics y UI:** `_UnhandledInput` solo lo bloquean los `Control` con `mouse_filter = Stop`; un panel que debe tapar clics al mundo lo necesita.
- **Móvil:** UI con auto-tamaño (`AutoSizeLabel`) y márgenes generosos desde el principio. Renderer `mobile`.

---

## 9. Checklist rápido antes de cerrar cualquier tarea

- [ ] ¿`dotnet test godot/Tests` pasa y `dotnet build` da 0 errores y 0 warnings nuevos?
- [ ] ¿Las escenas tocadas cargan headless, el proceso sale con 0 y sin líneas `ERROR` (salvo la fuga de audio conocida: ver `CLAUDE.md`, «Smoke-run», y [[lobby]], «Post-mortems»), y se ejecutó el flow test que las cubre?
- [ ] Si se tocó un `event`, un `[Signal]` o una suscripción: ¿se regeneró [[eventos]] con `python3 godot/Tools/event_map.py` y sus «Avisos» no tienen nada nuevo sin explicar?
- [ ] ¿Ningún script nuevo supera ~200 líneas sin justificación?
- [ ] ¿La UI y los objetos nuevos son nodos y `.tres` reales, con `[Export]` en el Inspector?
- [ ] ¿El contenido nuevo se añadió como datos, sin tocar el sistema?
- [ ] ¿Se actualizó `documentacion/Systems/<sistema>.md` en el mismo turno?
- [ ] ¿Alguna escena se guardó sin que la tarea lo exigiera?
- [ ] ¿Quedó algún log de depuración o código muerto?
- [ ] ¿Se declaró qué se verificó y qué no (Android, inferencia en vivo, capturas)?
