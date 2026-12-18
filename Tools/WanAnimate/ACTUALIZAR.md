# Pasar a versiones más nuevas

Todo lo que usa la herramienta está fijado a una versión, para que la misma animación salga igual mañana y en otro equipo parecido:

| qué | dónde está fijado |
|---|---|
| Python de la herramienta y sus paquetes (numpy, OpenCV, Pillow, rembg…) | `pyproject.toml` y `uv.lock` |
| ComfyUI, sus nodos, torch y los modelos | `versiones.toml` |

Una versión nueva puede traer mejoras, pero también cambiar el resultado sin avisar: numpy 2 dejó de aceptar `np.cross` con vectores de 2 dimensiones y rompió `idlepose.py`, y un nodo nuevo podría cambiar el negativo por defecto o cómo se dibujan los esqueletos. Por eso se actualiza así.

## El método

1. **Una sola cosa cada vez, en una rama.** `git switch -c actualizar-<qué>`. Si cambias tres cosas y algo empeora, no sabrás cuál fue.
2. **Guarda las medidas de antes.** Con lo instalado:
   ```
   uv run wananimate.py medir ../../godot/Art/Characters/G3MM4/GemmaWalckCicle.png ../../godot/Art/Characters/Aegis/AegisIdle.png
   ```
3. **Cambia la versión.**
   - Un paquete de Python: `uv add "numpy==X.Y.Z"` (actualiza `pyproject.toml` y `uv.lock`). Para ver qué hay nuevo: `uv lock --upgrade --dry-run`.
   - Python: cambia `requires-python` en `pyproject.toml` y ejecuta `uv sync`.
   - ComfyUI o un nodo: cambia su `commit` en `versiones.toml` y ejecuta `uv run wananimate.py montar-entorno`.
   - torch: cambia `torch` (y `torch_index` si cambia CUDA) en `versiones.toml` y repite `montar-entorno`.
   - Un modelo: cambia su entrada en `versiones.toml` (`repo`, `ruta`, `bytes`) y `animate.py` si cambia el nombre del archivo.
4. **Comprueba que el equipo está bien:** `uv run wananimate.py revisar`.
5. **Rehaz las dos animaciones de control** y compáralas:
   ```
   uv run wananimate.py hacer inputs/walk/anim.toml --trabajo /tmp/control_walk
   uv run wananimate.py hacer inputs/aegis_idle/anim.toml --trabajo /tmp/control_aegis
   ```
   - Si solo cambiaste paquetes de los pasos sin gráfica (poses, montaje, limpieza), empieza en `--desde poses` y salta la generación con `--hasta caras` primero: los esqueletos tienen que salir **idénticos** (`diff -r`). Si no, el cambio toca los cálculos y hay que mirarlo antes de seguir.
   - Si cambiaste ComfyUI, un nodo, torch o un modelo, la imagen puede cambiar. Compara las medidas de `medidas_s7.json` con las del paso 2: pies quietos (recorrido de las botas por debajo de 1 px en un reposo), tirones (`jump_max/mean`) sin empeorar, y que el caminar siga dando `PASS` en los brazos. Mira las tiras y pide el informe del juez independiente (README, «Juez independiente»).
6. **Decide.**
   - Igual o mejor: apunta las versiones nuevas (ya están en `pyproject.toml`, `uv.lock` o `versiones.toml`), anota en `versiones.toml` la fecha y el equipo con que se probó, haz commit y fusiona la rama.
   - Peor: vuelve a la versión fijada (`git restore` en esos archivos, `uv sync` o `montar-entorno`) y apunta aquí abajo qué se probó y por qué no, para que nadie lo repita.

Las hojas instaladas no se reemplazan al actualizar. Para cambiar una, abre un PR aparte con las tiras y el informe del juez (README, «Juez independiente») y espera la revisión.

## Probado y descartado

(Nada todavía.)
