---
name: novela-g3mm4
description: Escribir, revisar o enlazar la novela de G3MM4 y su wiki de Obsidian (documentacion/G3mm4 world). Úsala al continuar capítulos («sigue», «continua»), al crear fichas, al revisar coherencia o cuando digan que algo no está enlazado.
---

# Novela de G3MM4

Si existe `documentacion/G3mm4 world/Novela/LEEME_Agentes.md` (las reglas propias de la autora; es
local y no se sube a git), léelo entero antes de tocar nada: manda sobre esta skill si discrepan.

Lo mínimo que no se puede olvidar:

1. **Sin spoilers en el resumen.** Quien lee la novela lee solo `Novela/Capitulos/`; las fichas y
   la escaleta tienen spoilers. Al terminar, di qué capítulos y cuántas palabras, nada de trama,
   salvo que te pidan lo contrario.
2. **La prosa la escribe el agente principal**, no se delega en otro modelo ni herramienta. El
   resto (revisiones, buscar menciones, crear fichas) se reparte en subagentes, uno por capítulo
   o pareja de capítulos, siempre que se pueda.
3. **Todo lo nombrado tiene ficha o sección de menores, y lleva enlace cada vez que aparece**
   en un capítulo. Si tienes el LEEME local, sus reglas, ambigüedades resueltas y anti-bucles están en su §9.
4. Un capítulo por turno. Tras cada capítulo, desde la raíz del vault:
   ```
   python3 Novela/enlazar.py --caps --dry   # revisa la lista
   python3 Novela/enlazar.py --caps && python3 Novela/enlazar.py --novela && python3 Novela/enlazar.py
   ```
   Una segunda pasada con «total 0» significa terminado.
5. La revisión de coherencia (prompt del §7) incluye enlaces y menciones, solo de los
   capítulos nuevos, y sus fallos se corrigen una vez, sin revisar la corrección.
