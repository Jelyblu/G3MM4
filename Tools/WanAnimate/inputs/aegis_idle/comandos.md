# Reposo de Aegis: cómo se hizo (16-dic-2026)

Instalada (elegida el 16-dic-2026): semilla 7, sin limpiezas después de `pack.py` (`smoothsway.py` y
`plantfeet.py` empeoraban los pies: las botas ya salen quietas gracias a `idlepose.py`). La hoja de
`godot/Art/Characters/Aegis/AegisIdle.png` es el `sheet.png` de abajo, sin retocar.
Defecto conocido: la tela trasera del tabardo se oscurece como una capa en los fotogramas ~4-20.

Desde una carpeta de trabajo, con ComfyUI en marcha:

```
H=<repo>/Tools/WanAnimate; I=$H/inputs/aegis_idle; PY=$COMFYUI_DIR/.venv/bin/python
cp $H/refs/aegis_ref.png $COMFYUI_DIR/input/aegis_ref.png
$PY $H/fixposes.py $I/dwpose_kps.json pose 77 1.0
$PY $H/idlepose.py pose.smoothed.json idle_pose 77 2.5
$PY $H/facecrops.py $I/drive idle_pose.smoothed.json idle_face 77
NEG_EXTRA="$(cat $I/negative_extra.txt)" $PY $H/animate.py aegis_idle aegis_ref.png $PWD/idle_pose $PWD/idle_face "$(cat $I/prompt.txt)" 7 77
$PY $H/pack.py $COMFYUI_DIR/output/g3mm4/anim_aegis_idle_s7_ <repo>/Tools/PaintedAnimation/pixel/AegisIdle.png sheet.png
```

- `drive/`: la animación pintada anterior (`AegisIdle.png`) recortada al encuadre vertical (celda pixel
  (8,4)-(99,127)) sobre verde, 544×736. Solo sirve para detectar el esqueleto.
- `refs/aegis_ref.png`: `Tools/PaintedAnimation/masters/aegis_f29.png` con el mismo recorte.
- `pack.py` necesita unos 8 GB de RAM libres: con ComfyUI abierto y otros programas pesados, el sistema puede
  matarlo por falta de memoria. `wananimate.py hacer` le pide antes a ComfyUI que suelte los modelos.
