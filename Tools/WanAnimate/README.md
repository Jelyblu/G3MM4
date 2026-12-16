# Animar personajes pintados con Wan 2.2 Animate

Con esto se hicieron el caminar y el reposo de G3MM4. Un modelo de vídeo anima **una sola pintura de
referencia** siguiendo un vídeo de pose (un esqueleto de palitos). Como genera todos los fotogramas a la vez,
el diseño no cambia de uno a otro y el cuerpo se deforma como un cuerpo. **Lo que decide la calidad es el
esqueleto**, no el modelo: casi todo el trabajo está en limpiar y rehacer las poses antes de generar.

El porqué de cada decisión, y lo que se probó y se descartó, está en `documentacion/Systems/cases.md`
(sección de G3MM4). Léelo antes de cambiar algo de aquí.

## Rehacer el caminar instalado

```
Tools/WanAnimate/rehacer_caminar.sh            # deja la hoja en $COMFYUI_DIR/output/g3mm4/rebuild/walk_sheet.png
Tools/WanAnimate/rehacer_caminar.sh --install  # además la copia sobre GemmaWalckCicle.png (en Assets/)
```

Con `--install` la hoja va solo al proyecto Unity; para el juego en Godot, cópiala además como se explica en
«Instalar en Godot».

Todo lo que necesita está en el repositorio: los 36 fotogramas guía (`inputs/walk/drive/`), los puntos de
DWPose (`inputs/walk/dwpose_kps.json`), la indicación (`inputs/walk/prompt.txt`) y la referencia
(`refs/g3mm4_walk_ref.png`). Comprobado el 15-dic-2026: desde estas entradas, las poses y las caras salen
idénticas byte a byte a las de la versión instalada. El vídeo se generó con la semilla 7; el modelo solo da el
mismo resultado con las mismas versiones (`versions.md`) y la misma gráfica.

## Instalación (una vez)

1. ComfyUI en la carpeta que diga la variable `COMFYUI_DIR` (si no existe, `~/ComfyUI`), con un venv de Python 3.12 y torch cu128 (RTX 5070, 12 GB). Nodos en
   `custom_nodes/`: ComfyUI-WanVideoWrapper, ComfyUI-GGUF, comfyui_controlnet_aux, ComfyUI-VideoHelperSuite y
   ComfyUI-KJNodes. Las versiones usadas están en `versions.md`.
2. `$COMFYUI_DIR/.venv/bin/pip install -r Tools/WanAnimate/requirements.txt`
3. Modelos (~20 GB): `$COMFYUI_DIR/.venv/bin/python Tools/WanAnimate/download_models.py`
4. Arrancarlo: `cd $COMFYUI_DIR && .venv/bin/python main.py --port 8188`

Todos los scripts se ejecutan con `$COMFYUI_DIR/.venv/bin/python`. Wan entra en 12 GB porque `animate.py`
pasa sus 40 bloques a la RAM y codifica el texto en la CPU: unos 4 minutos por animación.

## La receta, paso a paso

| # | script | qué hace | por qué |
|---|---|---|---|
| 1 | (a mano) | Fotogramas guía: la animación original pintada o en pixel art, sobre verde, 544×736, un ciclo de 36. | Wan copia el movimiento, no el dibujo. |
| 2 | `dwpose.py <dir guía> <nombre>` | Detecta el esqueleto de cada fotograma (DWPose en ComfyUI). | |
| 3 | `fixposes.py <kps.json> <dir pose> 77 1.0` (`MIRROR_ARM=1` si camina) | Corrige izquierda/derecha en todo el ciclo, rehace el brazo tapado y suaviza en bucle. | DWPose confunde las piernas de perfil y se inventa el brazo lejano. |
| 4 | `gaitcycle.py <pose.smoothed.json> <dir ciclo> 77 18 1.2` | **Solo para caminar.** Un ciclo limpio de 2 pasos: pie apoyado a velocidad constante, pie que sube, rodillas por cinemática inversa, talón y punta, brazos opuestos a las piernas. | La fuente tenía 5 pasos desiguales y el esqueleto no tiene pies. |
| 4b | `idlepose.py <pose.smoothed.json> <dir pose> 77 [2.5]` | **Solo reposo.** Suaviza el esqueleto en bucle, fija los tobillos en su posición media y recoloca las rodillas (cinemática inversa, un solo lado de flexión por pierna, trayectoria suavizada). Después, `facecrops.py` con su `.smoothed.json`. | Wan copia el esqueleto: si los tobillos se mueven, los pies patinan. El reposo de Aegis traía 33 px de deriva en los tobillos y tirones de 7 px. |
| 5 | `facecrops.py <dir guía> <pose.smoothed.json> <dir caras> 77 [<ciclo>.times.json]` | Recortes de la cara que siguen al esqueleto. | Wan los usa para la expresión. |
| 6 | `animate.py <nombre> <ref en ComfyUI/input> <dir pose> <dir caras> "<indicación>" <semilla> 77` | Genera 77 fotogramas (dos vueltas y algo). | Se usa la 2.ª vuelta: la 1.ª arranca menos estable. |
| 7 | `arm_identity.py <prefijo de salida> <pose.smoothed.json>` | **Caminar:** ¿alterna el brazo cercano? Si da FAIL, prueba otra semilla. | Según la semilla, Wan pinta el mismo brazo delante en cada paso. |
| 8 | `pack.py <prefijo de salida> <hoja pixel antigua> <hoja.png>` | Hoja 6×6: 2.ª vuelta, bucle sin salto, fondo quitado con BiRefNet + recorte por color, mismo tamaño y apoyo que la hoja antigua. | |
| 9 | `smoothsway.py <hoja> <salida>` | **Solo reposo:** suaviza el balanceo del cuerpo entero. | Un tirón de 0,7 px se nota en una animación casi quieta. |
| 9b | `plantfeet.py <hoja> <salida>` | **Solo reposo, después de 9:** deja las botas fijas y reparte la corrección por las piernas (entera en las suelas, nada de la cadera arriba). | Wan mece el cuerpo entero, pies incluidos, y `smoothsway.py` mueve fotogramas completos: las botas patinaban 5 px. |
| 10 | `preview.py <hoja> <tira.png> <anim.gif> 14` | Tira y GIF para revisar, y la estadística de saltos. | `max/mean` alto = un fotograma salta; `loop/mean` alto = el bucle salta. |

## Hacer una animación nueva con la misma calidad

1. **Una sola referencia para todas las animaciones del personaje.** Con dos referencias distintas cambia el
   diseño al pasar de una a otra (a G3MM4 le salió una trenza solo al andar).
2. **Quita de la referencia lo que no debe moverse con la mano.** La pistola de la pintura original
   aparecía en la mano al andar; se repintó la mano vacía. Una placa del muslo cambiaba de tono en cada paso;
   también se quitó.
3. **Pide un juez independiente.** Un subagente con el modelo Fable, con las hojas de antes y después como «A» y «B» sin decirle cuál crees que está bien, que mida y escriba un informe con números (así se encontraron los saltos del caminar y se validó `plantfeet.py`).
4. **Mira el esqueleto antes de generar** (las imágenes de la carpeta de poses). Si el esqueleto tiene un
   fallo, el vídeo también lo tendrá. Generar cuesta 4 minutos; mirar, segundos.
5. **Para un ciclo de pasos, parte de `gaitcycle.py`.** Para otros movimientos (baile, golpe) el paso 4 no
   sirve tal cual, pero la idea sí: un ciclo que cierre exacto, sin poses que no existan en un cuerpo real.
6. **Indicación:** estilo («2D anime illustration, hand-painted cel shading»), el personaje, lo que debe
   hacer el cuerpo, «plain flat green background, static camera». `animate.py` ya lleva un negativo contra
   el aspecto de muñeca de plástico y los objetos en la mano; si el personaje debe sostener algo (la espada de
   Aegis), pasa tu propio añadido en la variable `NEG_EXTRA` (ejemplo en `inputs/aegis_idle/negative_extra.txt`).
7. **Prueba varias semillas** y compara las tiras. Guarda en `inputs/<animación>/` los fotogramas guía, los
   puntos de DWPose y la indicación, y anota la semilla en `documentacion/Systems/cases.md`, para que se pueda
   rehacer.
8. **Al instalar la hoja,** recalcula el pivote (cabeza sobre la del reposo) y la velocidad del caminar (lo que
   retrocede el pie apoyado por sprite × sprites por segundo). Detalle en `cases.md` y en «Instalar en Godot».

## Instalar en Godot

El juego se desarrolla en Godot (rama `godot`, carpeta `godot/`); el proyecto Unity de `main` queda como
referencia. La herramienta solo admite **un** `destino` por `anim.toml`, y ese sigue siendo la hoja de Unity
(`Assets/Gemma/Graphics/...`), porque de ahí y de su `.meta` (cortes y pivotes) salen los recursos de Godot.
Cada `anim.toml` lleva en un comentario su ruta de Godot. Después de `instalar-hoja` (o de
`rehacer_caminar.sh --install`):

1. **Copia la hoja a su gemela de Godot**, misma ruta bajo `godot/Art/` en lugar de `Assets/Gemma/Graphics/`:

   | animación | Unity (`destino`) | Godot |
   |---|---|---|
   | `walk` | `Assets/Gemma/Graphics/Characters/G3MM4/GemmaWalckCicle.png` | `godot/Art/Characters/G3MM4/GemmaWalckCicle.png` |
   | `idle` | `Assets/Gemma/Graphics/Characters/G3MM4/GemmaIdle0.png` | `godot/Art/Characters/G3MM4/GemmaIdle0.png` |
   | `aegis_idle` | `Assets/Gemma/Graphics/Characters/Aegis/AegisIdle.png` | `godot/Art/Characters/Aegis/AegisIdle.png` |

   ```
   cp Assets/Gemma/Graphics/Characters/G3MM4/GemmaWalckCicle.png godot/Art/Characters/G3MM4/
   godot --headless --path godot --import
   ```

2. **Si la hoja conserva la rejilla de 6×6 y el pivote**, ya está: los `SpriteFrames` (`godot/Art/Characters/<personaje>/Animations/*.tres`)
   recortan la imagen por regiones y la toman tal cual.
3. **Si cambia el pivote o los cortes**, actualízalos en el `.meta` del sprite de Unity y regenera los
   `SpriteFrames` con `python3 godot/Tools/convert_unity_anims.py` (desde la raíz; reescribe los `.tres` de
   `godot/Art/`, no los edites a mano).
4. **Velocidad del caminar:** en Godot es `MoveSpeed` del nodo `G3MM4` en `godot/Scenes/Characters/G3MM4.tscn`,
   en píxeles por segundo (196 = 1,96 u/s de Unity × 100).
5. Compruébalo con una captura de `res://Scenes/Test/PlayerTest.tscn` (herramienta de capturas en `CLAUDE.md`).

## Qué no está guardado

- El reposo (`GemmaIdle0`) se hizo con este mismo proceso, pero sus entradas y comandos exactos no se
  guardaron. Para rehacerlo hay que partir de la hoja pixel `Tools/PaintedAnimation/pixel/GemmaIdle0.png`.
- Los fotogramas guía del caminar salieron de una pintura fotograma a fotograma que ya no existe; se guardan
  los fotogramas, que es lo que hace falta.
- Ruta de ComfyUI: los scripts la leen de `COMFYUI_DIR` (`paths.py`); no escribas rutas de tu PC en ellos.
