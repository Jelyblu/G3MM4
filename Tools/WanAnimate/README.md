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
Tools/WanAnimate/rehacer_caminar.sh --install  # además la instala en Godot (ver «Instalar en Godot»)
```

Todo lo que necesita está en el repositorio: los 36 fotogramas guía (`inputs/walk/drive/`), los puntos de
DWPose (`inputs/walk/dwpose_kps.json`), la indicación (`inputs/walk/prompt.txt`) y la referencia
(`refs/g3mm4_walk_ref.png`). Comprobado el 15-dic-2026: desde estas entradas, las poses y las caras salen
idénticas byte a byte a las de la versión instalada. El vídeo se generó con la semilla 7; el modelo solo da el
mismo resultado con las mismas versiones (`versions.md`) y la misma gráfica.

## Instalación (una vez)

Requisitos: Linux, una gráfica NVIDIA con al menos 12 GB de VRAM y CUDA 12.8 (probado con una RTX 5070 de
12 GB), 32 GB de RAM (8 GB libres al montar la hoja, el paso de `pack.py`), unos 40 GB de disco (31 GB de modelos más ComfyUI y torch),
[`uv`](https://docs.astral.sh/uv/) y `git`. `uv run wananimate.py revisar` comprueba la máquina contra
`versiones.toml`, y `uv run wananimate.py montar-entorno` instala ComfyUI, los nodos y los modelos fijados.

A mano:

1. ComfyUI en la carpeta que diga la variable `COMFYUI_DIR` (si no existe, `~/ComfyUI`), con un venv de Python 3.12 y torch cu128. Nodos en
   `custom_nodes/`: ComfyUI-WanVideoWrapper, ComfyUI-GGUF, comfyui_controlnet_aux, ComfyUI-VideoHelperSuite y
   ComfyUI-KJNodes. Las versiones usadas están en `versions.md`.
2. `$COMFYUI_DIR/.venv/bin/pip install -r Tools/WanAnimate/requirements.txt`
3. Modelos (~31 GB): `$COMFYUI_DIR/.venv/bin/python Tools/WanAnimate/download_models.py`

Todos los scripts se ejecutan con `$COMFYUI_DIR/.venv/bin/python`. Wan entra en 12 GB porque `animate.py`
pasa sus 40 bloques a la RAM y codifica el texto en la CPU: unos 4 minutos por animación.

### Arrancar ComfyUI

`cd $COMFYUI_DIR && .venv/bin/python main.py --port 8188`, y déjalo abierto mientras generas.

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
3. **Pide un juez independiente** (sección «Juez independiente», abajo).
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

## Juez independiente

Antes de reemplazar una hoja instalada, alguien que no haya visto tu razonamiento (otra persona, o un agente
nuevo sin tu conversación) recibe las hojas de antes y después como «A» y «B», sin decirle cuál crees que está
bien, mide y escribe un informe con números (`medir`, `preview.py`). Así se encontraron los saltos del caminar
y se validó `plantfeet.py`. Abre después un PR con las tiras, el GIF y el informe para que se revise antes de
fusionar.

## Instalar en Godot

`instalar-hoja` deja la animación lista en el juego (`godot/`), sin pasos a mano:

```
uv run wananimate.py instalar-hoja inputs/walk/anim.toml --semilla 7      # la final_s7.png de «hacer»
uv run wananimate.py instalar-hoja inputs/walk/anim.toml --hoja hoja.png  # cualquier hoja ya montada
godot --headless --path godot --import                                     # desde la raíz del repo
```

1. **Copia la hoja a `destino`**, una ruta `res://` del proyecto de Godot (p. ej.
   `res://Art/Characters/G3MM4/GemmaWalckCicle.png`). Si la imagen es nueva, `--import` crea su `.import`.
2. **Rehace la animación** que dice la tabla `[godot]` del `anim.toml` en su `SpriteFrames`
   (`spriteframes.py`): un `AtlasTexture` por celda de la rejilla, fila a fila. El resto del `.tres` (otras
   animaciones, metadatos como `cycle_offsets`) queda igual byte a byte; si el `.tres` no existe, lo crea.

   | clave de `[godot]` | qué es | si falta |
   |---|---|---|
   | `spriteframes` | el `.tres` (`res://`) | obligatoria |
   | `animacion` | nombre de la animación (`Walk`, `Idle`, `A7Idle`) | obligatoria |
   | `velocidad` | fotogramas por segundo en el juego | `fps` |
   | `pivote` | punto de apoyo de la celda, x desde la izquierda, y desde abajo | `[0.5, 0.5]` |
   | `rejilla` | columnas y filas | `[6, 6]` (lo que monta `pack.py`) |
   | `bucle` | si se repite | `true` |

   El pivote se guarda como márgenes del `AtlasTexture`: la celda se rellena para que el pivote quede en su
   centro, que es donde un `AnimatedSprite2D` centrado dibuja la textura.
3. **Al cambiar el caminar,** recalcula `pivote` (cabeza del caminar sobre la del reposo) y `MoveSpeed` del
   nodo `G3MM4` en `godot/Scenes/Characters/G3MM4.tscn`, en píxeles por segundo (detalle en `cases.md`).
4. Compruébalo con una captura de `res://Scenes/Test/PlayerTest.tscn` (herramienta de capturas en `CLAUDE.md`).

Comprobado el 16-dic-2026: instalar las tres hojas actuales sobre una copia de `godot/Art` deja los
`.tres` y las imágenes idénticos byte a byte.

## Qué no está guardado

- El reposo (`GemmaIdle0`) se hizo con este mismo proceso, pero sus entradas y comandos exactos no se
  guardaron. Para rehacerlo hay que partir de la hoja pixel `Tools/PaintedAnimation/pixel/GemmaIdle0.png`.
- Los fotogramas guía del caminar salieron de una pintura fotograma a fotograma que ya no existe; se guardan
  los fotogramas, que es lo que hace falta.

## Variables y opciones

| qué | dónde | por defecto |
|---|---|---|
| `COMFYUI_DIR` | carpeta de ComfyUI, para todos los scripts (`paths.py`) y `rehacer_caminar.sh` | `~/ComfyUI` |
| `PY` | Python con el que `rehacer_caminar.sh` ejecuta los pasos | `$COMFYUI_DIR/.venv/bin/python` |
| `NEG_EXTRA` | añadido al negativo de `animate.py` | el de `animate.py` |
| `MIRROR_ARM=1` | `fixposes.py` refleja el brazo cercano (caminar) | apagado |
| `--trabajo DIR` | carpeta de trabajo de `hacer` e `instalar-hoja` | `$COMFYUI_DIR/output/wananimate/<nombre>` |
| `--godot DIR` | proyecto de Godot de `instalar-hoja` | `godot/` del repo |

ComfyUI se espera en `127.0.0.1:8188`, su puerto por defecto. No escribas rutas de tu máquina en los scripts:
añade una variable o una opción.
