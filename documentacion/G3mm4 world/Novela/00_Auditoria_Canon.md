---
tipo: Auditoría de canon
fecha: 2026-12-11
autor: Claude (claude-angi)
estado: decisiones respondidas, ver 01_Decisiones_Pendientes
alcance: las 29 notas del vault, documentacion/GDD.md, Case02/design.md, Case03/design.md y los datos del Caso 01 en Unity
---

# Auditoría del canon antes de escribir la novela

> Antes del hilo general hay que saber qué es canon. Este documento recoge las
> contradicciones entre notas y lo que hay que decidir. Las marcadas como
> **decisión** las decidís vosotras; las de la sección «Arreglos mecánicos» las hago yo
> después, sin cambiar nada de la historia.

**Formato de la novela** (Angi, 11-dic-2026): capítulos tipo novela. Un capítulo
puede contener varios casos, y un caso puede ocupar varios capítulos.

---

## Lo que ya es sólido

Esto encaja entre todas las fuentes y se puede usar tal cual:

- **La metáfora central:** la [[Energia y Metafisica/Lengua_Ancestral|Lengua Ancestral]] es el código de la realidad, y el Bajo
  Dialecto es el idioma de los «mudos» del [[Zonas/Sectores_Ciudad|Substrato]]. Aprender la [[Energia y Metafisica/Lengua_Ancestral|Lengua Ancestral]] es
  reparar el cristal. (Desde D1 no se equiparan a inglés y español dentro del mundo.)
- **[[Characters/Detective_Veterano|Marius]] y el cuervo-dron:** exiliado de Cénit-Script, laboratorio bajo una forja en
  el [[Zonas/Sectores/Sector_7|Sector 7]], nunca sale y habla con [[Characters/G3MM4|G3MM4]] a través del cuervo.
- **[[Characters/Aegis-7|Aegis-7]]:** el portero purista que juzga la gramática.
- **El método de los [[Sociedad y Facciones/Los_Fragmentadores|Fragmentadores]]:** atacan el cristal (Sintax-Strike), [[Sociedad y Facciones/La_Orden_de_Cénit-Script|la Orden]]
  descarta al autómata, ellos recogen el chasis en el [[Zonas/Ubicaciones Clave/Vertedero_de_Hierro|Vertedero]] y le instalan firmware
  de obediencia. El Caso 03 lo cuenta exactamente así.
- **La cadena Caso 01 → 02 → 03** está bien cosida: el shard `[ILLEGAL] [SURGERY]` del
  hotel resulta ser un recibo del [[Zonas/Lugares/Telar_de_Seda|Telar de Seda]], y en el Caso 03 [[Characters/Detective_Veterano|Marius]] retoma lo que dijo
  [[Characters/Kade|Kade]] («[[Characters/Kade|Kade]] tenía razón en algo»). Además, el giro del Caso 03 (a [[Characters/G3MM4|G3MM4]] la habían
  *reservado*) cumple la sección 3 de [[Historia_Principal_Gemma]].
- **Los giros personales que ya existen y que la novela tiene que pagar:**
  - [[Characters/Ori-8|Ori-8]] es de la misma línea de producción que [[Characters/G3MM4|G3MM4]] (Caso 02).
  - [[Characters/Detective_Veterano|Marius]] compró piezas al [[Corpos/Corporaciones_Ciudad|Cónclave]] para [[Characters/G3MM4|G3MM4]] y miente sobre si eran usadas (Caso 02).
  - Los [[Sociedad y Facciones/Los_Fragmentadores|Fragmentadores]] pidieron el chasis de [[Characters/G3MM4|G3MM4]] tres horas antes de que [[Characters/Detective_Veterano|Marius]] la
    encontrara (Caso 03).

---

## Decisiones que necesito

Están en su propia nota para contestarlas cómodo: **[[01_Decisiones_Pendientes]]**.

---

## Arreglos mecánicos (los hago yo tras las decisiones; no cambian la historia)

- Corregir los enlaces rotos: `Casos/Caso_01_El_Inquisidor_Mudo` (según D7) y
  `La_Orden_de_Cenit-Script` sin tilde en [[Mainframe_Arcane]] y
  [[Vertedero_de_Hierro]]. Algunos enlaces a [[Energia y Metafisica/Flux-Arcano|Flux-Arcano]] apuntan a Sector_7.
- [[Tecnologia y Hardware/Cristal_de_Memoria]] enlaza la palabra «Español» a El_Verbo:
  tiene que ir a [[Bajo_Dialecto]].
- El [[GDD]] del vault tiene secciones duplicadas («Misiones y Casos» aparece dos
  veces) y una línea cortada al final («k a Rune-Cyberpunk.»).
- Al vault le falta **[[Characters/Eidolon-404|Eidolon-404]]**, que es un personaje del Caso 01 en el juego (la IA
  de compañía de [[Characters/Vesper|Vesper]], con su propio arco), y le faltan los personajes de los
  Casos 02 y 03 ([[Characters/Ori-8|Ori-8]], [[Characters/Solace_Verrin|Solace]], [[Characters/Kade|Kade]], [[Characters/Tessa|Tessa]], [[Characters/Brask_Holloway|Holloway]], [[Characters/Nim_Tallow|Nim]] y [[Characters/Cinder_Vale|Cinder Vale]]). Les hago
  ficha a todos.
- Añadir `estado: canon | propuesta | descartado` al frontmatter de cada nota.
- [[Familiar_Mecanico]] dice que el cuervo «traduce las órdenes de [[Characters/Detective_Veterano|Marius]] al español»,
  pero [[Characters/Detective_Veterano|Marius]] es hispanohablante nativo. Habría que precisar que traduce **el mundo**,
  no a [[Characters/Detective_Veterano|Marius]].

---

## Estructura propuesta para la novela

```
Novela/
  00_Auditoria_Canon.md        ← este documento
  01_Decisiones_Pendientes.md  lo que tenéis que decidir
  02_Hilo_General.md           tramas, subtramas, giros, desenlace y giro final
  03_Escaleta.md               capítulo a capítulo: qué pasa, qué casos cubre y qué se revela
  Capitulos/Cap_01.md …
  Continuidad/
    Cronologia.md              qué pasa y cuándo (incluye lo anterior a la novela)
    Quien_sabe_que.md          qué sabe cada personaje al final de cada capítulo
    Pistas.md                  cada pista sembrada: dónde se planta y dónde se paga
```

Las fichas de personajes, lugares y objetos siguen en sus carpetas de siempre: la
novela las usa y las actualiza, pero no las duplica.
