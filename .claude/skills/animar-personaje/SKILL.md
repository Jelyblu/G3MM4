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
6. **El juego está en Godot** (rama `godot`). `instalar-hoja` solo copia al `destino` de Unity
   (`Assets/Gemma/Graphics/...`): copia también la hoja a su gemela en `godot/Art/...` (cada `anim.toml` la
   lleva en un comentario). Si cambian el pivote o los cortes, cámbialos en el `.meta` de Unity y regenera con
   `python3 godot/Tools/convert_unity_anims.py`; la velocidad del caminar es `MoveSpeed` de
   `godot/Scenes/Characters/G3MM4.tscn`, en px/s. Pasos en el README, «Instalar en Godot».
7. Generar ocupa la gráfica unos 4 minutos y necesita ComfyUI abierto (`curl -s localhost:8188/system_stats`), en la carpeta de `COMFYUI_DIR`.
   Si el editor de Godot (o Unity) está abierto, avisa a Angi: compiten por la VRAM.
8. **Antes de instalar, un juez independiente:** un subagente con `model: fable` que recibe las hojas de antes y
   después como «A» y «B» (sin tu opinión), mide y escribe un informe con números. Pídele un resumen corto y el
   informe en un archivo. Funcionó con los saltos del caminar y con los pies del reposo.
9. Es trabajo creativo y visual: no se delega en `agy`. Revisa tú las tiras (`preview.py`) y enséñaselas a
   Angi antes de instalar nada.
