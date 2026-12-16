# Exportar la novela (PDF y audiolibro)

Hecho el 11-dic-2026 a petición de Angi. Los dos scripts leen `../Capitulos/`, quitan los enlaces de
Obsidian y el frontmatter, y escriben fuera del repositorio, en la carpeta que les pases.

## PDF

```
uv run --with weasyprint --with markdown pdf.py <carpeta de salida>/G3MM4.pdf
```

Formato A5, con portada, índice con números de página y cabecera con el capítulo. Tarda unos 10 s.

## Audiolibro

```
<venv de Kokoro>/bin/python audiolibro.py <carpeta de salida>/Audiolibro
```

- **Voz:** Kokoro-82M, un modelo local de 82 M de parámetros, con la voz española `ef_dora`. Otras
  voces: `em_alex` y `em_santa` (`--voz`). `--solo 0 5` regenera solo esos capítulos.
- **Entorno:** un venv propio con Kokoro y torch 2.8 cu128. Hace falta cu128 porque la
  RTX 5070 (sm_120) no funciona con torch cu124. En la gráfica va unas 75
  veces más rápido que el tiempo real; en CPU, unas 2 veces.
- **Salida:** un MP3 por capítulo (64 kbps, mono) y un `.m4b` con marcas de capítulo.
- **Texto para la voz** (`texto.para_voz`):
  - G3MM4 se lee «Gemma».
  - Los tramos ▒ (Ancestral que ella no entiende) se convierten en silencios.
  - Los rótulos en mayúsculas se pasan a minúsculas para que la voz no los deletree.
  - `Aegis-7` y `Ori-6` se leen con el número en palabras.
- **Comprobado** transcribiendo con faster-whisper `medium` un trozo del cap. 5: la transcripción
  coincide casi palabra por palabra con el texto.
