---
type: architecture
project: G3MM4
status: maintained
summary: Simulador móvil para el escritorio — el ratón hace de dedo y un teclado en pantalla en español tapa la parte de abajo del juego al editar un campo de texto, como en Android.
---

# Simulador móvil (escritorio)

## Propósito

Probar en el PC lo que el teléfono hace distinto, sobre todo el **teclado en pantalla**: en Android, al tocar un campo de texto sube un teclado que tapa casi la mitad inferior de la pantalla en horizontal, y Godot no encoge el juego para dejarle sitio. Un campo que queda debajo se ve aquí como el problema real que es, sin exportar un APK. Solo existe en el escritorio: en el teléfono y en las ejecuciones sin ventana no hace nada.

## Cómo se activa

- **Para todas tus ejecuciones:** en el editor, **Proyecto > Herramientas > G3MM4: Simulador móvil > Activar al ejecutar el juego**. La marca se guarda en `user://mobile_sim.cfg`, que es de cada desarrolladora y no entra en git. Solo cuenta en ejecuciones del binario del editor (feature `editor`: cualquier ejecución de `godot` de escritorio, lanzada desde el editor o desde la terminal, no solo desde el editor; una exportación no lo tiene) y **nunca** si la escena de arranque está bajo `res://Scenes/Test/` o `res://Tools/` (también si se pasa como `uid://` o como ruta relativa o absoluta: se convierte a `res://` antes de mirarla): ese archivo lo comparten todas las copias del proyecto en el PC (los worktrees también), y sin esa regla se colaba en las pruebas de flujo con ventana y en las capturas de `Tools/Screenshot.tscn`.
- **Para una sola ejecución:** `godot --path godot -- --mobile-sim`. El argumento vale en cualquier ejecución de escritorio con ventana, también en escenas de prueba y en un juego lanzado desde el editor con ese argumento.
- **A resolución de teléfono:** añade `--resolution 2340x1080` (o la del teléfono que quieras imitar). Con `stretch/aspect = expand` el juego se ensancha como en un teléfono de 19,5:9. El simulador no cambia el tamaño de la ventana.

Por qué un archivo en `user://` y no un ajuste del proyecto: `project.godot` se comparte por git, y activar el teclado para una prueba propia lo activaría también en las ejecuciones de Ana y saldría en cada diff. Los ajustes del editor no sirven, porque el juego corre en otro proceso y no los ve. El editor y el juego usan la misma carpeta `user://` del proyecto, así que lo que marca el menú lo lee la siguiente ejecución.

## Qué simula

- **El ratón como dedo:** `Input.EmulateTouchFromMouse = true`.
- **El teclado en pantalla**, en una `CanvasLayer` 2048 (por encima de todas las del juego; la más alta es el panel de depuración, 1000). Ocupa el 45 % inferior de la pantalla (`MobileKeyboard.HeightFraction`) y se superpone sin redimensionar nada.
  - **Sube** al enfocar un `LineEdit` editable con `VirtualKeyboardEnabled` (si está editando o tiene `VirtualKeyboardShowOnFocus`), al enfocar un `TextEdit` editable con `VirtualKeyboardEnabled` y `VirtualKeyboardShowOnFocus`, y otra vez al tocar el campo.
  - **Baja** al perder el foco, cuando un `LineEdit` sale de edición (Intro lo envía y sale, salvo `KeepEditingOnTextSubmit`), con la tecla «Ocultar» o con `ui_cancel` (Escape), que el simulador atiende en `_Input`, antes que el campo enfocado (su entrada de GUI va después de todos los `_Input`). Un nodo de la escena que trate `ui_cancel` en su propio `_Input` lo ve antes que el simulador (autoload): en el teléfono, el gesto atrás cierra el teclado sin que el juego se entere. Pasar de un campo a otro no lo baja: la bajada espera al final del frame y se cancela si otro campo toma el foco.
  - **Teclas:** distribución española (con ñ), «Mayús» de un solo uso y bloqueo con doble toque, tecla de tilde (una vez `´` para á é í ó ú, dos veces `¨` para ü, tres la quita; seguida de espacio escribe la marca sola), capa «?123» con dígitos, `@`, `¿ ?`, `¡ !` y puntuación, «Borrar», «Intro» y «Ocultar».
  - **Cada tecla llega como un `InputEventKey` real** (Unicode y keycode, pulsada y soltada) por `Input.ParseInputEvent`, así que el campo ejecuta su propio manejo: `text_changed`, `text_submitted`, cursor, longitud máxima y los `_Input` del juego (el interrogatorio envía con Intro así).
  - Las teclas no aceptan foco y el panel para los clics (`mouse_filter = Stop`): tocar el teclado no le quita el foco al campo ni llega al mundo de debajo.
- **La altura del teclado** para el código que la necesite: `MobileSim.KeyboardHeight` (en unidades del viewport, 0 si está oculto) y el evento estático `MobileSim.KeyboardHeightChanged`. Hace de `DisplayServer.VirtualKeyboardGetHeight()`, que el juego **no usa hoy** en ningún sitio (comprobado con grep el 17-dic-2026).

## Qué NO simula

- **El IME de verdad:** ni Gboard ni Samsung Keyboard; no hay composición del sistema (`ApplyIme`/`HasImeText` nunca se activan), ni predicción, autocorrección, sugerencias, dictado por voz, deslizar para escribir, emojis ni otros idiomas.
- **Las variantes del redimensionado de Android:** aquí siempre se superpone, como hace Godot en Android. No imita un `adjustResize` que encoja la vista, el modo flotante ni el teclado partido, ni teclados de otra altura (cambia `HeightFraction` para probar otra).
- **El tipo de teclado:** `VirtualKeyboardType` (número, correo, URL, contraseña) se ignora; siempre sale el mismo.
- **El tacto real:** latencia, multitáctil, gestos, la zona muerta de los bordes y el tamaño del dedo. Un clic de ratón es más preciso que un pulgar.
- **La tecla atrás de Android**, las barras del sistema y los recortes de la cámara.
- **Mantener pulsado** (borrar en ráfaga, acentos en menú emergente).
- **Que el juego deje de ver un ratón.** Los eventos de ratón siguen llegando con `device` 0 además de los toques emulados, así que lo que distingue ratón de dedo (como `CaseInterestInput2D` y su resaltado al pasar por encima) sigue viendo un ratón: el hover no desaparece como en el teléfono.
- **Campos dentro de otra `Window`** (un `Window`/`Popup` propio, no incrustado en el viewport principal): el simulador solo escucha el foco del viewport principal y ahí no sale teclado.

## Qué hace el juego con el teclado

- `godot/Game/Shared/UI/OnScreenKeyboard.cs` es la única fuente de la altura del teclado para el juego, en unidades del canvas: en el teléfono `DisplayServer.VirtualKeyboardGetHeight()` dividido por la escala de pantalla del viewport (`GetScreenTransform().Scale.Y`; el proyecto usa `stretch/mode = canvas_items`, `aspect = expand`); en el escritorio la del simulador; si no, 0. El evento `Changed` solo lo lanza el simulador: Godot no avisa cuando cambia el teclado del sistema.
- `godot/Game/Shared/UI/KeyboardAvoider.cs` (exports `Target`, `Field`, `Margin`, `AnimationSeconds`, cableados con `RequiredWire`) sube `Target` lo justo para que `Field` quede `Margin` por encima del teclado, con una animación de 0,15 s, y lo devuelve cuando el teclado baja o el campo pierde el foco. Solo mueve los offsets del panel. En el escritorio reacciona a `OnScreenKeyboard.Changed` y al foco del campo; en el teléfono, como no hay señal, mira la altura en `_Process`, y solo mientras el campo tiene el foco o el panel está levantado (una llamada barata por frame). En el teléfono la altura cambia en cada frame mientras el teclado entra, así que se aplica directamente, sin animación; la animación de 0,15 s es para el simulador. Al pasar la app a segundo plano (`NotificationApplicationPaused`, y `ApplicationFocusOut` en el teléfono) suelta el foco del campo y baja el panel, porque Godot deja de actualizar la altura y podría quedarse la última. Al salir del árbol también lo baja.
- La cuenta (cuánto subir, sin sacar el campo por arriba, y la conversión de píxeles) está en `godot/Core/Shared/KeyboardAvoidance.cs`, con tests en `godot/Tests/Shared/KeyboardAvoidanceTests.cs`.
- Lo usan [[interrogation]] y [[detective-communicator]].
- **Sin probar en un teléfono.** Revisado en el código de Godot (18-dic-2026): en Android el teclado siempre se superpone, la vista no se encoge, y la altura llega en píxeles de pantalla, que `GetScreenTransform` pasa bien al canvas. Falta verlo en un dispositivo.

## Contrato público

- `godot/addons/g3mm4_mobile_sim/MobileSim.cs` — autoload `MobileSim` (`MobileSim.tscn`). `KeyboardHeight`, `KeyboardHeightChanged`, `IsActive`, `Keyboard`; al desactivarse libera el teclado y devuelve `EmulateTouchFromMouse` a su valor anterior; `RunningForDiagnostics` y `ActivateForDiagnostics()` solo para las escenas de prueba.
- `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboardLayout.cs` — `[GlobalClass]` con las filas de cada capa como texto (`SpanishLayout.tres`). Una fila: teclas separadas por espacios, las especiales entre llaves con ancho opcional (`{shift:1.5}`; `space`, `backspace`, `enter`, `shift`, `layer`, `accent`, `hide`).
- `godot/Core/MobileSim/` — la lógica sin motor: `MobileKeyboardState` (mayúsculas, capa, tilde, qué emite cada tecla, qué etiqueta lleva; las palabras de las teclas especiales vienen de `SpanishLayout.tres`, grupo «Key labels»), `MobileKeyboardLayoutParser`, `MobileKeyCodes` (keycode de cada carácter) y `MobileSimGate` (cuándo puede correr y qué escena arrancó).

## Arquitectura interna

```
MobileSim (autoload, Node)
 ├─ _Ready: MobileSimGate → si toca, carga KeyboardScenePath
 ├─ MobileSim.Target: sigue el campo enfocado (GuiFocusChanged, FocusExited,
 │   EditingToggled, GuiInput) y decide SetShown(true/false)
 └─ MobileKeyboard.tscn (CanvasLayer 2048)
     └─ Root/Panel/Margin/{LetterRows,SymbolRows}
          └─ MobileKeyRow.tscn × fila → MobileKey.tscn × tecla
               Tapped → MobileKeyboardState.Press → MobileKeyInjector (diferido)
```

La escena del teclado no se carga hasta que el simulador se activa, así que en el teléfono solo existe el nodo vacío del autoload. Las filas se instancian desde las plantillas al arrancar, a partir del recurso de distribución.

## Dependencias

- Hacia arriba: ninguna; el juego no lo llama. El simulador le pasa su altura a `OnScreenKeyboard.ReportSimulated`. Los campos de texto del juego son los que prueba: [[interrogation]], [[detective-communicator]].
- Hacia abajo: el tema `UI/G3MM4Theme.tres` (Rajdhani en las teclas).
- Relacionado: [[android-device-test]] (el teléfono de verdad), [[eventos]].

## Android: por qué no le afecta

- `MobileSim._Ready` mira `OS.HasFeature("mobile"/"android"/"ios")` antes que nada (y una exportación de escritorio sin `--mobile-sim` tampoco lo activa: el ajuste del menú exige la feature `editor`): en el teléfono no lee `user://mobile_sim.cfg`, no carga el teclado ni toca `EmulateTouchFromMouse`. Tampoco con `--mobile-sim`.
- El preset `Android` excluye `addons/g3mm4_mobile_sim/Keyboard/*.tscn`, `Keyboard/*.tres` y `Scenes/Test/MobileSimCheck.tscn`. El autoload referencia el teclado por ruta en texto (`KeyboardScenePath`), no como recurso, así que nada exportado depende de lo excluido.
- El plugin de editor va entre `#if TOOLS` y no existe en la exportación.
- Razonado sobre el código, no comprobado con un APK.

## Pruebas

- `dotnet test godot/Tests --filter "FullyQualifiedName~MobileSim"` — estado del teclado, distribución, puerta y keycodes, y que `SpanishLayout.tres` tenga todas las teclas.
- `godot --headless --path godot res://Scenes/Test/MobileSimCheck.tscn -- --quit-when-done` — activa el simulador sin ventana, enfoca un `LineEdit` y un `TextEdit` y hace clic con eventos de ratón reales en las teclas: mayúscula, bloqueo, ñ, tildes, ü, capa ?123, borrar, que el foco no se mueva, Intro que envía, y cada forma de subir y bajar el teclado.
  - `--game-fields` además abre `Case01Test` (ranura de guardado 95), toca el campo del interrogatorio y el del comunicador y comprueba que cada uno queda por encima del teclado y vuelve a su sitio cuando el teclado baja. Al final descarga el caso antes de salir.
  - `--shots-dir=/ruta` guarda capturas (solo con ventana; lánzalo con `godot-pruebas` y el `override.cfg` temporal de CLAUDE.md, «Screenshot»).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Teclado en pantalla, capas, mayúsculas, tildes | ✅ | Verificado headless y con ventana (17-dic-2026) |
| Ratón como dedo | ✅ | Solo activa `EmulateTouchFromMouse`; el tacto real no se puede simular |
| Altura para el juego | ✅ | Nadie la usa todavía |
| Campos del juego tapados | ✅ | A 1920×1080 el teclado empieza en y=594 y tapaba el campo del interrogatorio (y 926–969) y el del comunicador (y 870–918). Desde el 17-dic-2026 un `KeyboardAvoider` sube cada panel (ver «Qué hace el juego con el teclado») y `MobileSimCheck --game-fields` lo comprueba |

## Decisiones vivas

- **2026-12-17** — El ajuste del menú no cuenta en escenas de `Scenes/Test/` ni `Tools/`, ni fuera del editor; `--mobile-sim` sí. Revisión independiente: el archivo se colaba en las pruebas con ventana.
- **2026-12-17** — El interruptor vive en `user://mobile_sim.cfg` y no en `project.godot`, para que activarlo no afecte a nadie más (ver «Cómo se activa»).
- **2026-12-17** — Las teclas se inyectan como eventos y no escribiendo en `Text`: así se prueba el manejo real de cada campo (incluido el `_Input` del interrogatorio que envía con Intro).
- **2026-12-17** — Superponer sin redimensionar, como hace Godot en Android: lo que el simulador quiere enseñar es justamente lo que queda tapado.

## Referencias

- Código: `godot/addons/g3mm4_mobile_sim/`, `godot/Core/MobileSim/`; tests en `godot/Tests/MobileSim/`
- Escena de prueba: `godot/Scenes/Test/MobileSimCheck.tscn`
- [[android-device-test]] · [[interrogation]] · [[detective-communicator]]
