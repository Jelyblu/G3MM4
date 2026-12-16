---
tipo: Guía para agentes
spoilers: sí
actualizado: 2026-12-11, tras el capítulo 1
---

# Cómo se escribe esta novela (para el agente que siga)

> Si vas a continuar la novela de [[Characters/G3MM4|G3MM4]], lee esto entero antes de escribir una línea.
> Lo escribió Claude (`claude-angi`) el 11-dic-2026, a petición de Angi: «deja documentado
> cómo estás haciendo para escribir, para que los demás agentes puedan continuar».

---

## 1. Dónde estamos

| | |
|---|---|
| **Escrito** | Prólogo (2.394), caps. 1 (3.530), 2 (3.396), 3 (3.027), 4 (3.440), 5 (3.050), 6 (3.933), 7 (3.271), 8 (2.883), 9 (2.939), 10 (2.819), 11 (3.552), 12 (2.581), 13 (2.890), 14 (2.622), 15 (2.782), 16 (3.490), 17 (3.860), 18 (4.300), 19 (3.800), 20 (3.500), 21 (2.850), 22 (2.550), 23 (2.400), 24 (2.150), 25 (3.350), 26 (3.000) |
| **Siguiente** | **Novela terminada** (11-dic-2026). Quedan pistas abiertas a propósito: ver `Continuidad/Pistas.md` |
| **Total previsto** | Prólogo + 26 capítulos, unas 93.000 palabras (~330 páginas, como *La cámara secreta*) |
| **Tarea** | «Escribir la novela de [[Characters/G3MM4\|G3MM4]] capítulo a capítulo» (proyecto `g3mm4`, en curso) |

**Actualiza esta tabla cada vez que termines un capítulo.**

---

## 2. Reglas que puso Angi (no se discuten)

- **Angi quiere sorprenderse.** Solo lee `Capitulos/`. No le cuentes la trama, los
  giros ni lo que viene en el resumen que le das al terminar un turno. Dile qué capítulos
  escribiste y cuántas palabras tienen, sin contar qué pasa en ellos.
- **Usa workflows siempre que puedas** (Angi, 11-dic). El trabajo que se reparte por capítulos
  (revisiones, buscar menciones, fichas) va en un workflow con un agente por capítulo o pareja
  de capítulos. La prosa la sigues escribiendo tú, nunca `agy`.
- **Personajes menores:** los de una o dos escenas no tienen ficha en `Characters/`; tienen
  sección en `Continuidad/Personajes_Menores.md` y se enlazan con `#Sección`.
- **Aprobó el hilo general sin leerlo** («acepto lo que digas»). No le pidas decisiones
  de trama: tómalas tú, apúntalas en la biblia y sigue.
- **Toda la novela va en español.**
- **Es cyberpunk: tiene que haber acción, muertes y sexo.** Escenas de sexo entre
  adultos, literarias y con peso emocional, nunca gratuitas.
- **Marca dónde empieza y termina cada caso**, en una línea propia:
  `### ▶ CASO 0X · Título` y `### ■ FIN DEL CASO 0X`.
- **Respeta los casos que ya existen en el juego** (01 a 03): objetivos, NPCs, shards y
  finales. Las fuentes son `documentacion/Case02/design.md`, `documentacion/Case03/design.md`
  y, para el Caso 01, `Assets/Gemma/Data/Cases/Case01_VotosDeCristal.asset` junto con los
  NPCs de `Assets/Gemma/Data/NPCs/`. La novela cuenta los finales `metal_heart`,
  `wire_the_loom` y `follow_the_ash`.
- **Dos flash-forwards** («flashback avanzados»): el 1 abre el cap. 1 y se alcanza en el
  cap. 20; el 2 abre el cap. 17 y se alcanza en el cap. 25.
- **Dentro del mundo los idiomas no se llaman inglés ni español.** Se llaman Lengua
  Ancestral (la que aprende el jugador) y [[Sociedad y Facciones/Bajo_Dialecto|el Habla]] (la suya). [[Sociedad y Facciones/La_Orden_de_Cénit-Script|La Orden]] lo llama, con
  desprecio, «[[Sociedad y Facciones/Bajo_Dialecto|Bajo Dialecto]]».
- **El trabajo creativo no se delega a `agy`** (regla global de Angi, 6-oct-2026). La
  prosa, los nombres y las decisiones de trama los haces tú o un subagente de Claude.

---

## 3. Los archivos

```
Novela/
  LEEME_Agentes.md            ← esto
  00_Auditoria_Canon.md       por qué el canon es como es (histórico)
  01_Decisiones_Pendientes.md lo que decidió Angi y lo que decidí yo (cerrado)
  02_Hilo_General.md          LA VERDAD: trama completa, giros, final y giro final
  03_Escaleta.md              plan capítulo a capítulo + convenciones + nombres nuevos
  Capitulos/NN_Titulo.md      la novela (lo único que lee Angi)
  Continuidad/
    Cronologia.md             fechas relativas a S0 y edades
    Pistas.md                 qué se siembra, dónde y dónde se cosecha
    Quien_sabe_que.md         qué sabe cada personaje al final de cada capítulo
    Personajes_Menores.md     los que no tienen ficha propia
```

Las fichas de personajes, lugares y objetos están en las carpetas de siempre del vault
(`Characters/`, `Zonas/`, `Sociedad y Facciones/`…). **La novela no las duplica:** las
usa y las amplía. Lo que establece un capítulo va a una sección «📖 Detalles fijados por
la novela» de la ficha correspondiente. Si un personaje no tiene ficha, se crea (mira
`Characters/Ori-6.md` como ejemplo).

Cada ficha termina con **«📖 Aparece en la novela»**: una línea por capítulo con enlace
(`[[Novela/Capitulos/NN_Titulo|Cap. N · Título]]: qué hace ahí.`). Va siempre la última.
Las fichas se enlazan entre sí (`[[Characters/Tessa|Tessa]]`) la primera vez que una
nombra a otra. **Los capítulos también llevan enlaces** (lo pidió Angi el 11-dic), con dos
reglas porque ella lee solo `Capitulos/` y las fichas tienen spoilers: en los capítulos se enlaza
**cada vez** (Angi: «que lleven enlace siempre») que el texto **nombra** algo tal cual (nunca una identidad deducida: el analista del
prólogo no se enlaza a [[Characters/Detective_Veterano|Marius]]). [[Characters/Ash_Corvin_Vale|Ash]] y [[Characters/Cinder_Vale|Cinder]] se enlazan como los demás (Angi: «ponlos normal»). Todo lo de fichas y enlaces está en el §9 (va antes del §8, que es el registro y crece al final). Fichas creadas el 11-dic para la novela: `Characters/Ori-8`,
`Eidolon-404`, `Nim_Tallow`; `Zonas/Lugares/La_Valvula`, `Telar_de_Seda`,
`Fundicion_Siete_Calderas`, `Laboratorio_de_Marius` (el [[Zonas/Lugares/Laboratorio_de_Marius|sótano]]), `El_Pulpo`.

**Orden de autoridad cuando algo choca:** capítulo ya escrito > `02_Hilo_General` >
`03_Escaleta` > fichas. Si cambias algo de la trama, cámbialo en el hilo o la escaleta
**en el mismo turno**.

---

## 4. El ciclo de cada capítulo

1. **Lee** la entrada de la escaleta, `Continuidad/` y las fichas de quien aparezca. Si
   el capítulo pertenece a un caso del juego, lee también su diseño.
2. **Escribe** el capítulo con `Write` en `Capitulos/NN_Titulo.md`, con este frontmatter:
   ```yaml
   ---
   capitulo: N
   titulo: …
   pov: …
   cuando: …          # relativo a S0, la noche en que despierta [[Characters/G3MM4|G3MM4]]
   palabras_aprox: …
   ---
   ```
   Extensión: **entre 3.000 y 4.500 palabras.**
3. **Cuenta las palabras** reales (el número del frontmatter es orientativo):
   ```
   cd Capitulos; for f in *.md; do echo "$f $(sed '1,/^---$/d' "$f" | sed '1,/^---$/d' | wc -w)"; done
   ```
4. **Revisión de coherencia con un subagente nuevo** (`model: sonnet`, que basta y es
   más barato), que no haya visto tu razonamiento. Usa el prompt del §7. Corrige lo
   que sea real; descarta lo que sea un malentendido del revisor.
5. **Actualiza** `Continuidad/` (la cronología, las pistas sembradas y cosechadas, y
   «Quién sabe qué» con una sección por capítulo), las fichas afectadas, la sección
   «📖 Aparece en la novela» de cada ficha que salga en el capítulo, y la tabla del §1.
6. **Fichas y enlaces** según el §9: ficha o sección de menores para todo lo nuevo que se
   nombre, y `enlazar.py` en sus tres modos. Angi no debería tener que decir nunca que algo
   está sin enlazar.
7. **Dile a Angi** solo qué capítulos escribiste y su extensión, sin spoilers.

Escribe **un capítulo por turno** cuando Angi diga «sigue» o «continua» (lo pidió el 11-dic-2026:
«continua pero a un capitulo»; antes eran dos).

---

## 5. El estilo

- **Narrador:** tercera persona cercana a [[Characters/G3MM4|G3MM4]]. Hay capítulos sueltos con otro punto de
  vista ([[Characters/Detective_Veterano|Marius]] en el 3, [[Characters/Ori-6|Ori-6]] en el 12, [[Characters/Ash_Corvin_Vale|Corvin]]/Ash en el prólogo). El POV va en el
  frontmatter.
- **Tono:** noir con humor seco; [[Characters/Detective_Veterano|Marius]] es el que hace los chistes. Frases claras,
  detalle sensorial concreto (hollín, vapor, latón, el *tunc* de la forja) y nada de
  párrafos de exposición: el lore entra por escenas y objetos.
- **Las escenas se separan con `---`.** Los cortes de tiempo grandes llevan un subtítulo
  `## Siete semanas antes`.
- **Los diálogos van con raya (—)**, al estilo español.

### La convención de idioma (la parte más importante)

| Qué | Cómo se escribe | Ejemplo |
|---|---|---|
| [[Sociedad y Facciones/Bajo_Dialecto\|El Habla]] | Diálogo normal | —Calma, que el óxido no tiene prisa. |
| [[Energia y Metafisica/Lengua_Ancestral\|Lengua Ancestral]] que **el personaje del POV entiende** | *Cursiva* | —*[[Energia y Metafisica/El_Verbo\|El Verbo]] provee.* |
| [[Energia y Metafisica/Lengua_Ancestral\|Lengua Ancestral]] que **[[Characters/G3MM4\|G3MM4]] no entiende** | `▒` por cada letra, más o menos | ▒▒▒▒ ▒▒▒▒▒▒▒▒. |
| Palabras que [[Characters/G3MM4\|G3MM4]] **ya tiene como shard** dentro del ruido | MAYÚSCULAS, **traducidas al español** | ▒▒▒ [[Tecnologia y Hardware/Shards_de_G3MM4\|HABITACIÓN]] ▒▒ [[Tecnologia y Hardware/Shards_de_G3MM4\|RESERVADA]] |
| Lo que dice [[Tecnologia y Hardware/Familiar_Mecanico\|Hollín]] (el cuervo) | Diálogo normal: traduce al [[Sociedad y Facciones/Bajo_Dialecto\|Habla]] con la voz de [[Characters/Detective_Veterano\|Marius]] | —Dice «abierto». |
| Una frase que alguien recuerda sin entenderla | Entre comillas «», nunca en cursiva | «Calma, que el óxido no tiene prisa» |

**La proporción de ruido baja a medida que [[Characters/G3MM4|G3MM4]] aprende.** En el Acto I casi todo el
mundo es `▒`. En el Acto III lo entiende todo y la [[Energia y Metafisica/Lengua_Ancestral|Lengua Ancestral]] va en cursiva. Lleva
la cuenta de sus shards en «Quién sabe qué». Los shards del juego están en los diseños
de los casos; tradúcelos al español al escribirlos.

---

## 6. Lo que no hay que hacer

- No escribas «inglés» ni «español» dentro del mundo.
- No le pidas decisiones de trama a Angi ni le cuentes spoilers.
- No toques el juego (`Assets/`, seeders, `design.md` de los casos). Lo que la novela
  cambie del juego va a la tarea «Llevar al juego [[Characters/G3MM4|G3MM4]] la decisión de idiomas
  ficticios».
- No hagas commit salvo que Angi lo pida. La rama actual tiene trabajo de otro agente.
- No cambies el texto de un capítulo ya escrito sin un motivo de coherencia, y si lo
  haces, apúntalo.

---

## 7. Prompt de la revisión de coherencia

Cambia los archivos de capítulo y la lista de fichas:

```
Eres revisor de continuidad de una novela en español. No escribas ni reescribas prosa:
solo busca contradicciones.

Lee estos capítulos: <rutas de Capitulos/…>
Y compáralos contra la biblia: Novela/02_Hilo_General.md, Novela/03_Escaleta.md,
Novela/Continuidad/*.md y estas fichas: <rutas>.
(Todo bajo `documentacion/G3mm4 world/`)

Busca:
1. Contradicciones de hechos entre capítulos y biblia (fechas, quién sabe qué,
   descripciones físicas, nombres, lugares).
2. Incumplimientos de la convención de idioma de LEEME_Agentes.md §5. Dentro del mundo
   nunca deben aparecer las palabras «inglés» ni «español».
3. Cosas que el texto revela antes de tiempo según la escaleta.
4. Errores internos del propio texto.
5. Enlaces y menciones (§9 del LEEME), SOLO en los capítulos que revisas:
   a) nombres, lugares, objetos o frases con peso que NO llevan enlace [[...]];
   b) enlaces que apuntan a la ficha equivocada (p. ej. «Ori» a Ori-6 cuando es Ori-8,
      «proyector» de Hollín enlazado al de Eidolon);
   c) cosas nombradas que no tienen ficha ni sección en Personajes_Menores;
   d) fichas cuyo «📖 Aparece en la novela» no lista estos capítulos.
   Lista los fallos; no propongas reescribir la prosa para enlazar.

Devuelve SOLO una lista numerada (15 puntos como mucho) con: archivo, cita breve, el
problema y la fuente que contradice. Pon aparte, como «ficha a actualizar», lo que el
capítulo establece sin contradecir nada. Sin elogios ni resúmenes. Si no hay nada, di
«sin problemas».
```

---

## 9. Fichas y enlaces (lo que debe estar enlazado)

Regla de Angi (11-dic): **todo lo que se nombre en la novela tiene ficha o sección, y lleva
enlace cada vez que aparece en un capítulo.** «Cualquier mínima aparición o mención merece
su ficha»; «que lleven enlace siempre».

**Dónde va cada cosa**

| Qué | Dónde |
|---|---|
| Personaje con peso (más de dos escenas o importante para la trama) | `Characters/Nombre.md` |
| Personaje de una o dos escenas, con o sin nombre | sección `## Nombre` en `Continuidad/Personajes_Menores.md` |
| Lugar | `Zonas/Lugares/`, o `Zonas/Ubicaciones Clave/` y `Zonas/Sectores/` si ya existe ahí |
| Objeto, documento o arma | `Objetos/` |
| Protocolo o tecnología | `Tecnologia y Hardware/` |
| Facción, gremio, cuerpo | `Sociedad y Facciones/` (las empresas en `Corpos/Corporaciones_Ciudad`) |
| Concepto, suceso histórico, ciclo | `Energia y Metafisica/` |
| Frase recurrente, motivo | `Frases y Motivos/` |
| Shards (palabras en MAYÚSCULAS) | tabla de `Tecnologia y Hardware/Shards_de_G3MM4.md` |
| Casos del juego | `Casos/CasoN.md` |

Toda ficha termina con «📖 Aparece en la novela» (§3). Solo hechos del texto, nada inventado.

**Qué se enlaza y cómo**
- En **capítulos** y en las notas de la **novela** (Continuidad, hilo, escaleta, LEEME): cada
  aparición. En las **fichas**: la primera vez que nombran a otra.
- Se enlaza lo que el texto **nombra**, también por un nombre corto («[[Characters/G3MM4|Gemma]]», «el [[Zonas/Lugares/Telar_de_Seda|Telar]]»,
  «[[Zonas/Ubicaciones Clave/Vertedero_de_Hierro|Vertedero]]», «[[Sociedad y Facciones/Bajo_Dialecto|el Habla]]», «[[Sociedad y Facciones/La_Orden_de_Cénit-Script|la Orden]]», «el [[Zonas/Sectores_Ciudad|Cénit]]», «el [[Zonas/Lugares/Laboratorio_de_Marius|sótano]]») o por la descripción fija de un
  personaje menor («el tuerto», «el hombre de la compuerta»). Las palabras-shard en mayúsculas
  enlazan a la tabla de shards; las marcas `▶ CASO 0N` a su caso.
- Dentro de una tabla la barra del alias va escapada: `[[Ruta\|texto]]`.
- No se enlaza: lo que va en bloques de código, el título `# ` del capítulo,
  pronombres, ni descripciones genéricas («una mujer», «el hombre»), que marcarían a otros.

**Ambigüedades ya resueltas** (no las repitas)
- «Ori» → [[Characters/Ori-6|Ori-6]] en el prólogo y los caps. 12 y 19; [[Characters/Ori-8|Ori-8]] en el resto. Si un capítulo nuevo usa «Ori» suelto para [[Characters/Ori-6|Ori-6]], añade su número a la regla del script.
- «proyector» → solo el de [[Characters/Eidolon-404|Eidolon]] («[[Objetos/Proyector_Haptico|proyector háptico]]», «el [[Objetos/Proyector_Haptico|proyector]] de debajo de la cama»);
  el de [[Tecnologia y Hardware/Familiar_Mecanico|Hollín]] no se enlaza a esa ficha.
- «el hombre del collar» → [[Characters/Cinder_Vale|Cinder]]. El «[[Sociedad y Facciones/Inquisidores|inquisidor]] de la columna norte» es [[Characters/Ash_Corvin_Vale|Corvin]] ([[Characters/Ash_Corvin_Vale|Ash]]).
- «[[Characters/Archivista_Supremo|Archivista Supremo]]» (el anterior) y «la [[Characters/Archivista_Supremo|Archivista]]» ([[Characters/Halcyon_Dree|Halcyon]]) comparten ficha de cargo.
- «[[Zonas/Lugares/Laboratorio_de_Marius|sótano]]» → el de [[Characters/Detective_Veterano|Marius]], salvo «[[Zonas/Lugares/La_Valvula|La Válvula]] era un sótano» (cap. 2) y el almacén de [[Characters/Kade|Kade]] (cap. 12),
  que el script excluye a propósito.
- Objetos que cambian de dueño según el capítulo («brazo de latón»: [[Characters/Brask_Holloway|Holloway]] en 13-15, [[Characters/Detective_Veterano|Marius]] en
  el resto; «alabarda», «carreta», «collar») llevan en `E` un tercer elemento con los capítulos
  donde valen. Los encabezados de Personajes_Menores no se enlazan nunca: las anclas `#Sección`
  dependen de su texto plano.
- «Silencio» con mayúscula no se enlaza solo: a veces es narración («—Silencio—»).

**Cómo se hace** (desde [[Zonas/Ubicaciones Clave/La_Raiz|la raíz]] del vault)
1. Crea las fichas o secciones nuevas.
2. Añade sus nombres a la lista `E` de `Novela/enlazar.py` (los nombres largos antes que los
   cortos; para una sección de menores, `Novela/Continuidad/Personajes_Menores#Sección`).
3. `python3 Novela/enlazar.py --caps`, `--novela` y sin modo (fichas). Usa `--dry` primero y
   mira la lista: una palabra común enlazada donde no toca se ve ahí.
4. Para descripciones de personajes menores sin nombre, un workflow con un agente por pareja de
   capítulos que devuelva frases exactas, y aplícalas tú (así se hizo el 11-dic).

**Para no caer en bucles**
- `enlazar.py` es idempotente: nunca toca texto que ya está dentro de `[[...]]`. Si una segunda
  pasada da «total 0», está terminado; no lo vuelvas a lanzar esperando más.
- La revisión de coherencia mira solo los capítulos nuevos. Sus fallos de enlace se corrigen
  **una vez** con el script o a mano, sin otra revisión de la corrección.
- Si el revisor marca algo de esta lista de ambigüedades resueltas, descártalo.
- Si una palabra no tiene ficha y no tiene peso (un objeto de fondo en una sola frase), basta
  con anotarla en la ficha del lugar donde sale. No crees fichas para que el revisor calle.

---

## 8. Registro de decisiones tomadas al escribir

Apunta aquí cada decisión de trama que tomes al escribir y que no esté en el hilo:

- **11-dic, prólogo:** [[Characters/Ash_Corvin_Vale|Ash]] es humano y se llama [[Characters/Ash_Corvin_Vale|Corvin Vale]]. [[Characters/Cinder_Vale|Cinder]] es su hermano
  menor. [[Characters/Ori-6|Ori-6]] lo encontró en el foso. El protocolo Silencio también se aplica a humanos.
- **11-dic, cap. 1:** el cuervo se llama [[Tecnologia y Hardware/Familiar_Mecanico|Hollín]]. [[Characters/Detective_Veterano|Marius]] le dice a [[Characters/G3MM4|G3MM4]] que el módulo es
  «nuevo de fábrica» (es mentira). Edades fijadas en la cronología.
- **11-dic, biblia:** el módulo de [[Characters/Ori-6|Ori-6]] salió del [[Zonas/Lugares/Telar_de_Seda|Telar de Seda]] como «impuro» y [[Characters/Detective_Veterano|Marius]]
  lo compró en el mercado negro.
- **11-dic, cap. 2:** la cazadora muerta es [[Characters/Rhea_Coss|Rhea Coss]] (hija de 9 años, [[Zonas/Sectores/Sector_4|Sector 4]]) y
  llevaba una [[Objetos/Aguja_de_Silencio|aguja de Silencio]] de [[Sociedad y Facciones/La_Orden_de_Cénit-Script|la Orden]]. [[Characters/Kade|Kade]] y [[Characters/Ori-8|Ori-8]] aparecen sin nombre en La
  Válvula. Una palabra solo se vuelve shard si «le importa» a [[Characters/G3MM4|G3MM4]], y no siempre funciona.
- **11-dic, cap. 3:** [[Characters/Detective_Veterano|Marius]] dibujó la gráfica falsa del [[Zonas/Lugares/Tribunal_del_Verbo|Tribunal]]. El aviso de [[Characters/Halcyon_Dree|Halcyon]]
  llegó 16 días antes de S0 (antes ponía 9; corregido al mover el rescate), en seda con olor a sándalo. El sello del [[Zonas/Lugares/Archivo_Supremo|Archivo Supremo]] está
  dentro de la placa pectoral de [[Characters/G3MM4|G3MM4]]. [[Tecnologia y Hardware/Familiar_Mecanico|Hollín]] se maneja por un enlace del brazo de [[Characters/Detective_Veterano|Marius]].
- **11-dic, convención:** los flashbacks llevan un subtítulo `## Hace N años`, **no** van
  en cursiva. Las frases que alguien piensa o recuerda van entre «».
- **11-dic, cap. 4:** el recibo del [[Objetos/Huso_de_Hilar|huso]] ([[Zonas/Lugares/Telar_de_Seda|Telar de Seda]]) es de [[Characters/Vesper|Vesper]]. **El núcleo de
  [[Characters/Eidolon-404|Eidolon-404]] se construyó sobre un módulo extraído por el [[Zonas/Lugares/Telar_de_Seda|Telar]]**: el Caso 01 queda unido
  al 02 y al tema (las voces robadas). [[Characters/Eidolon-404|Eidolon]] aún no lo sabe.
- **11-dic, cap. 5:** el «[[Sociedad y Facciones/Inquisidores|inquisidor]]» de los rumores de [[Characters/Silas|Silas]] es [[Characters/Aegis-7|Aegis-7]]. En el destello
  dorado [[Sociedad y Facciones/Inquisidores|Aegis]] dijo algo con una sola nota que [[Characters/Detective_Veterano|Marius]] oyó y ocultó (qué dijo exactamente:
  por decidir antes del cap. 22; tiene que sonar a reconocer una autoridad).
- **11-dic, convención:** la [[Energia y Metafisica/Lengua_Ancestral|Lengua Ancestral]] que **dice [[Characters/G3MM4|G3MM4]]** con palabras que ya entiende va
  en *cursiva minúscula*, mezclada con ▒ para las [[Energia y Metafisica/Bisagras|bisagras]] que copia sin entender. Sus shards
  dentro del ruido **de los demás** van en MAYÚSCULAS.
- **11-dic, cap. 6:** final `metal_heart`. [[Characters/G3MM4|G3MM4]] calla y protege a [[Characters/Vesper|Vesper]] y a [[Characters/Eidolon-404|Eidolon]]; [[Characters/Detective_Veterano|Marius]] le
  dice a [[Characters/Silas|Silas]] que no hay amante. **[[Characters/Eidolon-404|Eidolon]] habla [[Sociedad y Facciones/Bajo_Dialecto|el Habla]]** con acento del [[Zonas/Sectores/Sector_7|Sector 7]] sin saber
  por qué: su núcleo es la voz robada que extrajo el [[Zonas/Lugares/Telar_de_Seda|Telar]]. Quién era esa voz: por decidir antes
  del cap. 10.
- **11-dic, cap. 7:** [[Characters/G3MM4|G3MM4]] **empieza a dormir y soñar** desde la 404 (antes no lo hacía). La
  **marca de pluma** de la muñeca del sueño es el emblema que se tatúan los maestros forjadores
  del Archivo; el de su forja era un hombre mayor, sin nombre todavía, que trabajaba solo para
  la [[Characters/Archivista_Supremo|Archivista]]. [[Characters/Detective_Veterano|Marius]] dice «el Archivo», no «el [[Zonas/Lugares/Archivo_Supremo|Archivo Supremo]]», delante de ella. [[Characters/Tessa|Tessa]] le
  arregló el brazo a [[Characters/Detective_Veterano|Marius]] tres inviernos gratis.
- **11-dic, caps. 8-9:** «el [[Zonas/Lugares/Telar_de_Seda|Telar]]» lava los módulos robados para venderlos al [[Zonas/Sectores_Ciudad|Cénit]]. Los que no
  se dejan lavar (los que tienen **efectos secundarios**: muletillas, risas, canciones) se los
  vende a [[Characters/Kade|Kade]]. **El de [[Characters/Ori-6|Ori-6]] fue uno de esos**, y por eso [[Characters/G3MM4|G3MM4]] tiene su [[Frases y Motivos/La_Muletilla|muletilla]]: se revela en
  el cap. 11. El núcleo de [[Characters/Eidolon-404|Eidolon]] también fue uno. En el cap. 1 [[Characters/Detective_Veterano|Marius]] dijo «a un proveedor,
  nuevo de fábrica», sin nombrar el [[Zonas/Lugares/Telar_de_Seda|Telar]]. [[Characters/Cinder_Vale|Cinder]] es la figura de la bufanda gris.
- **11-dic, fechas de [[Characters/Ori-6|Ori-6]]:** recoge a [[Characters/Tessa|Tessa]] hace 11 años y muere en el [[Zonas/Lugares/Telar_de_Seda|Telar]] hace 3. Su módulo
  pasa 3 años en el almacén de [[Characters/Kade|Kade]], sin venderse por sus manías, y **[[Characters/Detective_Veterano|Marius]] lo compra en S0 − 7**,
  entre el rescate (S0 − 16) y el despertar (S0).
- **11-dic, caps. 10-11:** final `wire_the_loom`. Se fija que **[[Characters/G3MM4|G3MM4]] sabe ya que su módulo era
  de [[Characters/Ori-6|Ori-6]] y que se lo compró [[Characters/Detective_Veterano|Marius]]**, pero [[Characters/Tessa|Tessa]] no. Los registros del [[Zonas/Lugares/Telar_de_Seda|Telar]] incluyen la reventa
  de [[Characters/Kade|Kade]] («comprador M., detective, [[Zonas/Sectores/Sector_7|Sector 7]]»). Muere la gólem de la cara pintada. [[Characters/Solace_Verrin|Solace]] queda
  encerrada viva. Los dos módulos extra del estante doce quedan por decidir.
- **11-dic, cap. 12:** primer capítulo con POV de [[Characters/Ori-6|Ori-6]]: la [[Energia y Metafisica/Lengua_Ancestral|Lengua Ancestral]] va **entera en
  cursiva** porque ella la entiende. [[Characters/Solace_Verrin|Solace]] operó a [[Characters/Ori-6|Ori-6]] y no paró; de ahí sus guantes. La coda en
  S0 − 7 muestra que **[[Characters/Detective_Veterano|Marius]] preguntó de quién era el módulo** (y en el cap. 11 dijo que no): solo
  el lector lo sabe.
- **11-dic, cap. 13:** la [[Zonas/Lugares/Fundicion_Siete_Calderas|Fundición]] está en el [[Zonas/Lugares/Distrito_de_Vapor|Distrito de Vapor]], al pie del [[Zonas/Ubicaciones Clave/Vertedero_de_Hierro|Vertedero]], bajando por
  la rampa de los carros. [[Characters/Nim_Tallow|Nim]] habla en estilo indirecto. La [[Objetos/Nota_de_Tiza_4471|nota de tiza]] («tiene que haber salido
  por aquí… [[Objetos/Unidad_4471|4471]]») queda sin autor: decidir en el cap. 14 si la escribió [[Characters/Cinder_Vale|Cinder]].
- **11-dic, caps. 14-15:** final `follow_the_ash`. La reserva del [[Objetos/Manifiesto_de_ASH-0|manifiesto]] es de las 23:40 de
  la víspera de S0 − 16; [[Characters/Detective_Veterano|Marius]] la sacó hacia las 02:40 y la carreta de [[Characters/Ash_Corvin_Vale|Ash]] llegó hacia las 05:40.
  **El rescate pasó a S0 − 16** (antes S0 − 9) para que cuadre el ciclo de la [[Energia y Metafisica/La_Novena_Noche|novena noche]]: [[Characters/G3MM4|G3MM4]]
  pasó 16 días apagada y lo descubre en el cap. 14. [[Characters/Ash_Corvin_Vale|Ash]] habla con frases cosidas y escritas de
  antemano (no entiende lo que ella contesta; la conversación está prevista). [[Characters/Ash_Corvin_Vale|Ash]] no menciona
  el dibujo de [[Characters/Detective_Veterano|Marius]]: solo el [[Zonas/Lugares/Tribunal_del_Verbo|Tribunal]] y «por qué sabía dónde estabas». **[[Characters/Ash_Corvin_Vale|Ash]] ya le ha dicho a [[Characters/G3MM4|G3MM4]] el nombre de [[Characters/Halcyon_Dree|Halcyon]]** y lo
  del [[Zonas/Lugares/Tribunal_del_Verbo|Tribunal]]; el cap. 16 es la versión de [[Characters/Detective_Veterano|Marius]]. [[Characters/Nim_Tallow|Nim]] acaba en el taller de [[Characters/Tessa|Tessa]]. [[Characters/Brask_Holloway|Holloway]] lo
  mata [[Characters/Cinder_Vale|Cinder]]. El capítulo 15 termina con «Te lo voy a contar todo» y la marca de fin del caso.
- **11-dic, enlaces:** `Novela/enlazar.py` enlaza la primera mención de cada ficha conocida.
  Ejecútalo desde [[Zonas/Ubicaciones Clave/La_Raiz|la raíz]] del vault: `python3 Novela/enlazar.py` para las fichas y
  `python3 Novela/enlazar.py --caps` para los capítulos y `--novela` para Continuidad, hilo,
  escaleta y este LEEME; en esos dos modos enlaza todas las apariciones, también en tablas
  (con `\|`)
  (`--dry` para simular). Es idempotente. Cuidado con palabras comunes: «proyector» solo enlaza
  al de [[Characters/Eidolon-404|Eidolon]] («[[Objetos/Proyector_Haptico|proyector]] de debajo de la cama»), no al de [[Tecnologia y Hardware/Familiar_Mecanico|Hollín]].
  Si creas una ficha nueva, añade su nombre a la lista `E` del script.
- **Caps. 16-17:** [[Characters/Detective_Veterano|Marius]] firmó la retractación en su juicio (por eso no lo silenciaron) y
  lo juzgaron en un despacho, no en la cúpula, y no ha vuelto a ver a [[Characters/Halcyon_Dree|Halcyon]] desde la noche del [[Zonas/Lugares/Tribunal_del_Verbo|Tribunal]] (cap. 3). [[Objetos/Enlace_de_Voz|El enlace]] se corta desde el antebrazo de latón;
  [[Tecnologia y Hardware/Familiar_Mecanico|Hollín]] se queda con [[Characters/Detective_Veterano|Marius]]. El [[Characters/El_Herrero|herrero]] habla por primera vez al irse [[Characters/G3MM4|G3MM4]]. [[Characters/Halcyon_Dree|Halcyon]] escribe
  y habla un [[Sociedad y Facciones/Bajo_Dialecto|Habla]] «de libro». El flash-forward 2 ocurre «tres semanas» después de S0 + 30
  (S0 + 53; corregido tras el cap. 25), después del [[Energia y Metafisica/El_Glitch|Glitch]] del [[Zonas/Lugares/Hotel_Neon_Lotus|Bastión]] (S0 + 49). Cita de [[Characters/Cinder_Vale|Cinder]]: próxima [[Energia y Metafisica/La_Novena_Noche|novena noche]],
  S0 + 38, en el foso cuatro. La [[Novela/Continuidad/Personajes_Menores#La vendedora de setas|vendedora de setas]] del cap. 2 es la de [[Tecnologia y Hardware/Shards_de_G3MM4|DEUDA]]. En el flash-forward
  2 [[Characters/G3MM4|G3MM4]] entiende todo el Ancestral, pero lo que dice «alguien» va en cursiva con su POV, como
  en el flash-forward 1.
- **Cap. 18:** [[Characters/Ash_Corvin_Vale|Ash]] no puede leer ni escribir (ha perdido toda lengua). [[Characters/Cinder_Vale|Cinder]] le cuenta las cosas
  con gestos (sí, no, espera, cuidado) y negocia él. El [[Corpos/Corporaciones_Ciudad|Cónclave]] encontró a [[Characters/G3MM4|G3MM4]] por la lámpara de
  brazo de la camilla del [[Zonas/Lugares/Telar_de_Seda|Telar]], que lee la cabecera del cristal, cruzada con la copia de la reventa
  de [[Characters/Kade|Kade]]. La subasta es en S0 + 39, en la [[Zonas/Lugares/Hospital_del_Conclave|sala de la cúpula verde]] del [[Zonas/Lugares/Hospital_del_Conclave|hospital del Cónclave]]. Los
  [[Sociedad y Facciones/Codificadores|Codificadores]] solo hablan Ancestral en público.
- **Cap. 19:** se sube al [[Zonas/Sectores_Ciudad|Cénit]] por el [[Zonas/Lugares/Elevador_de_la_Columna|elevador]] de la columna (solo obedece Ancestral perfecto). Arriba
  no llueve hollín y se ven las estrellas. La [[Characters/La_Administradora|Administradora]] del [[Corpos/Corporaciones_Ciudad|Cónclave]] habla con voces del [[Sociedad y Facciones/Bajo_Dialecto|Habla]]
  robadas; muere muda. [[Characters/Solace_Verrin|Solace]] muere estrangulada por sus propios guantes (orden de fábrica *no soltar*).
  «Ori» suelto en el cap. 19 es [[Characters/Ori-6|Ori-6]].
- **Cap. 20 (▶ Caso 04):** [[Tecnologia y Hardware/SILENCE_ALL|SILENCE_ALL]] mudea a toda la gente de una manzana y **revienta hacia fuera
  los implantes de habla** del [[Zonas/Sectores_Ciudad|Cénit]]. La sangre del flash-forward 1 es de [[Characters/Vesper|Vesper]], que muere. La escena
  de la calle repite el flash-forward 1 casi palabra por palabra (es la misma noche, 23:15). Una parte
  de [[Characters/Eidolon-404|Eidolon]] se queda en el cristal de [[Characters/G3MM4|G3MM4]]. La «fusión íntima» de la escaleta se escribió dentro de
  la red, entre dos [[Sociedad y Facciones/Bajo_Dialecto|Habla]] robadas.
- **Cap. 21 (■ fin del Caso 04):** la [[Sociedad y Facciones/Guardia_del_Archivo|Guardia del Archivo]] son [[Sociedad y Facciones/Inquisidores|Aegis]] de ranura **blanca**; [[Characters/Halcyon_Dree|Halcyon]] habla por
  ellos. La nota del destello dorado de [[Characters/Aegis-7|Aegis-7]] queda fijada: «*Ama*». [[Characters/Detective_Veterano|Marius]] tiene un ataque de vapor en el
  puño (la «flor»), que queda tocado. El [[Zonas/Lugares/Hotel_Neon_Lotus|Bastión]] es una cúpula de cristal dorado sobre mármol de veinte plantas;
  se entra por la puerta de servicio de atrás y se sube en ascensor de servicio (no hay cubos ni escaleras).
- **Cap. 22 (▶ Caso 05, Acto III):** [[Zonas/Ubicaciones Clave/La_Raiz|la raíz]] del [[Zonas/Ubicaciones Clave/Mainframe_Arcane|Mainframe]] está **abajo**, en la roca bajo el [[Zonas/Ubicaciones Clave/Vertedero_de_Hierro|Vertedero]]; la columna es una tubería (órdenes bajan, voces suben). [[Characters/Ash_Corvin_Vale|Ash]] baja por la compuerta de drenaje con las cuarenta cajas para atragantar al [[Zonas/Ubicaciones Clave/Mainframe_Arcane|Mainframe]] (el [[Tecnologia y Hardware/El_Gran_Reseteo|Gran Reseteo]]). [[Characters/Aegis-7|Aegis-7]] fue forjado para custodiar a [[Characters/G3MM4|G3MM4]].
- **Cap. 23:** el [[Objetos/Expediente_de_Forja|expediente de forja]] tiene las **dos firmas**: [[Sociedad y Facciones/El_Gabinete|el gabinete]] (presidido por el [[Characters/Archivista_Supremo|Archivista]] viejo, sello de círculo abierto con pluma rota en lacre verde, y el [[Novela/Continuidad/Personajes_Menores#El maestro forjador del Archivo|maestro forjador]] de la pluma tatuada) y [[Characters/Ash_Corvin_Vale|ASH-0]]. [[Characters/Halcyon_Dree|Halcyon]] pidió la ranura vacía para [[Sociedad y Facciones/Bajo_Dialecto|el Habla]] y no sabía del ataque. El Silencio **calló** el Ancestral de [[Characters/G3MM4|G3MM4]], no lo borró. [[Characters/Ash_Corvin_Vale|Ash]] le giró el cristal: «la mano está abierta».
- **Cap. 24 (el giro):** la [[Energia y Metafisica/La_Primera_Pagina|primera página]], en el fondo de la boca de [[Zonas/Ubicaciones Clave/La_Raiz|la raíz]], está en [[Sociedad y Facciones/Bajo_Dialecto|el Habla]]: «Esta ciudad es de quien la habla». La línea más baja de las paredes la traduce añadiendo «correctamente». Las voces bajan por tubos a la boca. [[Characters/Eidolon-404|Eidolon]] reconoce la voz del pozo porque es [[Sociedad y Facciones/Bajo_Dialecto|el Habla]] misma. Las llaves sirven para escribir en [[Zonas/Ubicaciones Clave/La_Raiz|la raíz]], en las dos lenguas.
- **Cap. 25 (■ fin del Caso 05):** el flash-forward 2 se alcanza casi palabra por palabra; los dos dedos al pecho son el toc, toc y la [[Frases y Motivos/La_Muletilla|muletilla]]. [[Characters/Aegis-7|Aegis-7]] muere de pie («*Custodia. Cumplida*»). [[Tecnologia y Hardware/Familiar_Mecanico|Hollín]] cae a la boca. [[Characters/G3MM4|G3MM4]] **añade** una línea en las dos lenguas (no borra «correctamente»). Las voces de la boca entran en los gólems. [[Characters/Ash_Corvin_Vale|Ash]] entiende la [[Frases y Motivos/La_Muletilla|muletilla]] y la dice al morir. **[[Characters/Halcyon_Dree|Halcyon]] habla un [[Sociedad y Facciones/Bajo_Dialecto|Habla]] de libro** (cap. 17): no podía escribir en [[Zonas/Ubicaciones Clave/La_Raiz|la raíz]] porque no es un [[Sociedad y Facciones/Bajo_Dialecto|Habla]] vivida. Esto corrige el §6 del Hilo («la [[Characters/Archivista_Supremo|Archivista]] solo habla la Ancestral»).
- **Cap. 26 (final):** el Silencio calla y no borra: la manzana muda termina sus frases; la abuela del [[Zonas/Sectores/Sector_4|Sector 4]] vuelve a hablar. Edicto de [[Characters/Halcyon_Dree|Halcyon]] en las dos lenguas. [[Characters/Tessa|Tessa]] recibe la grabación de la [[Frases y Motivos/La_Muletilla|muletilla]]. [[Tecnologia y Hardware/Familiar_Mecanico|Hollín]] sobrevive. [[Characters/Halcyon_Dree|Halcyon]] entra en la forja. [[Characters/Eidolon-404|Eidolon]] se queda en [[Characters/G3MM4|G3MM4]]. Última línea: *Abierto.* / Abierto.
