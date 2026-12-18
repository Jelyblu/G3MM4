---
name: animar-personaje
description: Crear o rehacer animaciones pintadas de personajes de G3MM4 (caminar, reposo, baile, golpes) con Wan 2.2 Animate en ComfyUI, con la calidad del caminar de G3MM4. Úsala cuando pidan animar un personaje, rehacer una hoja de sprites animada o arreglar cómo se ve un ciclo de animación.
---

# Animar un personaje pintado

La guía completa está en `Tools/WanAnimate/README.md`. Léela entera antes de empezar. El porqué de cada
paso, y lo que ya se probó y se descartó, está en `documentacion/Systems/cases.md` (sección de G3MM4).

Reglas que han costado caro aprenderlas:

1. **Rehacer el caminar de G3MM4 no requiere pensar:** `Tools/WanAnimate/rehacer_caminar.sh`. No improvises
   otra receta.
2. **No repitas lo descartado** (`cases.md`): pintar fotograma a fotograma, encadenar fotogramas, mover un
   maestro con flujo óptico o un muñeco de piezas rígidas. Parpadean, manchan o se ven robóticos.
3. **La calidad está en el esqueleto.** Revisa las imágenes de pose antes de generar, y si algo se ve mal en el
   vídeo, arréglalo en las poses (`fixposes.py`, `gaitcycle.py`), no en la indicación.
4. **Una sola pintura de referencia por personaje**, sin objetos en las manos.
5. **Guarda lo que hace falta para rehacerla** en `Tools/WanAnimate/inputs/<animación>/` (fotogramas guía,
   puntos de DWPose, indicación) y anota la semilla. Una animación que solo existe en tu disco no se puede
   repetir.
6. **Instalar es un comando:** `uv run wananimate.py instalar-hoja <anim.toml> --semilla N` copia la hoja a su
   `destino` en `godot/Art/...` y rehace su animación en el `SpriteFrames` de la tabla `[godot]` (velocidad,
   pivote y rejilla salen de ahí). No edites los `.tres` de animación a mano. La velocidad del caminar es
   `MoveSpeed` de `godot/Scenes/Characters/G3MM4.tscn`, en px/s. Pasos en el README, «Instalar en Godot».
7. Generar ocupa la gráfica unos 4 minutos y necesita ComfyUI abierto (`curl -s localhost:8188/system_stats`), en la carpeta de `COMFYUI_DIR`.
   Requisitos de máquina en el README («Instalación»). Si el editor de Godot está abierto, compiten por la VRAM:
   avisa a quien te lo pidió antes de generar.
8. **Antes de instalar, un juez independiente:** un revisor que no haya visto tu razonamiento (otra persona o un
   subagente nuevo) recibe las hojas de antes y después como «A» y «B», sin tu opinión, mide y escribe un informe
   con números. Pídele un resumen corto y el informe en un archivo. Funcionó con los saltos del caminar y con los
   pies del reposo. Detalle en el README, «Juez independiente».
9. Es trabajo visual que se juzga a ojo: revisa tú las tiras (`preview.py`) y no reemplaces una hoja instalada
   sin revisión. Abre un PR con las tiras, el GIF y el informe del juez, y espera el visto bueno.
