# Case02 · Ecos en la Carne / Echoes in the Flesh

> Documento pineado del diseño del segundo caso — narrativa, shards y NPCs.
> Generado por el workflow paralelo de diseño y validado como fuente de verdad
> de los datos del caso. Cualquier ajuste creativo debe pasar por aquí antes
> de tocar los `.tres` de `godot/Data/`.

---

## Identidad del caso

- **case_id**: `case02_ecos_en_la_carne`
- **título**: Ecos en la Carne / Echoes in the Flesh
- **location_id**: `sector7_silk_loom`
- **faction_tag**: `conclave_vida_sintetica`
- **dificultad sugerida**: Medium
- **conecta con Case01 ending**: `metal_heart`

## Briefing

Dos semanas después de Room 404 y Marius acepta un cliente que no paga en cristal,
sino en favores: Tessa, mecánica del Substrato, dice que su hermana Ori-8 —una golem
traductora— entró a una clínica bio-alquímica llamada **El Telar de Seda** para un
"afinamiento rutinario" y salió muda en español, sin memoria del presente, hablando
solo en pasado. La clínica es una fachada del **Cónclave de la Vida Sintética**
(BioTech). Marius sospecha extracción ilegal de módulos lingüísticos. Tu trabajo:
infiltrarte como unidad averiada buscando reparación, escanear el laboratorio,
romper la cortesía procedimental de la Dra. Solace, y decidir si expones al
Cónclave a la Orden o quemas el telar por dentro.

### Marius intro line (voice actor)

> *"Kid, Room 404 left me a bad taste and a debt with the Substrate — turns out
> the poor pay in favors and one of those favors just walked into my lab crying.
> Her sister went into a clinic on Iron Wick Street and came back speaking only
> in past tense. Someone's stealing tongues down here, and they're dressing it
> up like charity. Get in there. Don't let them read you."*

## Verdad oculta

El Telar de Seda es un contratista bio-alquímico del **Cónclave de la Vida
Sintética** que extrae módulos lingüísticos de golems de Substrato empobrecidos
—quienes firman consentimientos redactados en **Inglés Ancestral** que no pueden
leer— y los reinstala en chasis importados de fuera del sistema para venderlos
como "servidores pre-entrenados multilingües" a hogares de Cénit-Script. Ori-8
firmó cediendo su módulo español porque el contrato solo estaba en inglés.

La **Dra. Solace Verrin** coordina la operación creyendo genuinamente que
"recicla" partes para que familias pobres puedan pagar reemplazos. **Kade
"Filament" Rhyzek** revende los módulos que Solace descarta como "impuros" en
el mercado negro. La verdadera cadena de suministro alimenta la misma línea de
producción que un día ensambló a G3MM4.

## Twist

Cuando G3MM4 escanea a Ori-8, reconoce el chasis: Ori es una unidad de la
**misma línea de producción** que G3MM4 —una versión más vieja del mismo modelo
Autómata de Protocolo Rúnico— y su módulo lingüístico extraído probablemente ya
fue reinstalado en un chasis nuevo que ahora sirve té en Cénit-Script. Ori-8 es
literalmente lo que G3MM4 habría sido si Marius no la hubiera rescatado a tiempo
del Vertedero.

Peor: los registros del Telar muestran que Marius negoció alguna vez con este
mismo Cónclave para conseguir piezas de repuesto para G3MM4. No sabe si el
corazón mecánico que le instaló era usado. Marius miente cuando dice que sí sabe.

## Conexión con Case01 (asume ending `metal_heart`)

El shard `[ILLEGAL] [SURGERY]` que G3MM4 escaneó en el basurero del Hotel Neon
Lotus en Case01 **no era un red herring** — era la punta del mismo hilo
bio-alquímico que ahora tira del Telar de Seda. Silas pagó a Marius pero no
quedó cerrado — contrató en paralelo a otros ojos privados para probar la
infidelidad, y uno de ellos vendió el dato de que "un detective alquimista del
Substrato encubre asuntos delicados" a la red de informantes del Cónclave.

Marius abre el caso con: *"Remember that surgery shard we filed as noise?
Turns out it was a receipt."*

## Objetivos (7)

| # | id | tipo | título |
|---|----|------|--------|
| 1 | `obj_briefing` | Briefing | Escuchar a Marius |
| 2 | `obj_scan_contract` | ScanShard | Escanear el consentimiento descartado |
| 3 | `obj_scan_tray` | ScanShard | Escanear la bandeja quirúrgica |
| 4 | `obj_interrogate_kade` | InterrogateNpc | Interrogar a Kade Filament en La Válvula |
| 5 | `obj_interrogate_solace` | InterrogateNpc | Romper el protocolo de la Dra. Solace |
| 6 | `obj_reconstruct_extraction` | ReconstructScene | Reconstruir la extracción (voz activa: "Solace removed Ori's Spanish module.") |
| 7 | `obj_decide_ending` | MakeDecision | Elegir el destino del Telar |

Ver `objectives[]` en el JSON crudo del workflow para descripciones completas. El objetivo 6 se añadió el 2026-12-10 con la reconstrucción de escena; no está en el JSON crudo. Va después de Solace porque reconstruye lo que ella oculta con la voz pasiva.

## Endings (2)

### `sterile_ledger` · Sterile Ledger

G3MM4 filtra los shards de evidencia al **Tribunal del Verbo** vía un Inquisidor
Aegis-9 anónimo. La Dra. Solace es arrestada en 48 horas y su nombre publicado
en los decretos matinales. Pero BioTech dumpea a Solace como contratista rogue,
el Telar cierra durante una semana y reabre bajo otro nombre en el Sector
adyacente. Ori-8 no es reparada — el fiscal de la Orden dice que "donó
voluntariamente". G3MM4 gana un shard raro de reputación `[COMPLIANCE]` pero
pierde el acceso a Kade y a la mitad de la red del Substrato: los pobres ahora
saben que ella habla con la Orden. Tessa no vuelve a hablarle a Marius.

### `wire_the_loom` · Wire the Loom

G3MM4 usa los shards `[CONSENT]`, `[WAIVER]`, `[ESSENCE]`, `[EXTRACTION]`
contra el sistema — compila un runa-virus en jerga BioTech pura que el firewall
del Telar reconoce como protocolo interno y ejecuta sin cuestionar. Los golems
en post-op son liberados, tres módulos incautados son devueltos a chasis
compatibles, Ori-8 recupera español fragmentado. Solace queda encerrada en su
propia sala de esterilización, viva pero sin sistema. El Cónclave marca a G3MM4
como "anomalía activa" con orden de reclamación silenciosa. Los Fragmentadores
toman nota — una Inquisidora renegada que libera víctimas es reclutable o
eliminable. Marius empieza a dormir con la puerta trabada.

## NPCs (3)

### Dr. Solace Verrin (Gatekeeper · Suspicious · cooperation 0.15)

- **grammar_focus**: passive voice ↔ active voice (agent restoration)
- **faction_tag**: `conclave_vida_sintetica`
- **short_bio**: Bio-alquimista humana con manos aumentadas y guantes de
  cerámica autoclave. Ex-residente del hospital del Cónclave en Cénit-Script;
  reasignada al Substrato tras un incidente con un donante que no fue
  registrado como "incidente" en su expediente. Cree en la caridad estructural.
  Nunca ha usado la primera persona en pasiva para hablar de sí misma en tres
  años.

### Ori-8 (Witness · Friendly · cooperation 0.4)

- **grammar_focus**: past simple + past perfect
- **faction_tag**: `los_sin_gremio`
- **short_bio**: Golem traductora de Substrato, hermana adoptiva de Tessa la
  mecánica. Trabajaba como intérprete no oficial en La Válvula. Firmó un
  consentimiento del Telar de Seda que no pudo leer porque estaba en Inglés
  Ancestral. Su chasis es un modelo anterior de la misma línea de producción
  de G3MM4 — el visor tiene el mismo cristal negro pero con arañazos y un
  parche de soldadura sobre el pecho.

### Kade "Filament" Rhyzek (Suspect · Hostile · cooperation 0.05)

- **grammar_focus**: first & second conditional
- **faction_tag**: `mercado_negro_substrato`
- **short_bio**: Broker delgado con dedos manchados de Flux ámbar, un implante
  ocular barato que parpadea cuando miente y una gabardina que le queda tres
  tallas grande. Ex-aprendiz de forjador en los Reactores del Consorcio Isla
  del Poder, expulsado por vender ignition shards en el mercado gris.

## RuneShards (14)

Vocabulario cyberpunk-médico y corporate-legal — "old-tongue" inglés que
G3MM4 debe aprender para desarmar a Solace y arrinconar a Kade.

| shard_id | palabra | forma | tema |
|----------|---------|-------|------|
| case02_scalpel | scalpel | countable noun | medical-tech |
| case02_consent | consent | uncountable noun; verb "to consent to" | corporate-legal |
| case02_waiver | waiver | countable noun; from "to waive" | corporate-legal |
| case02_undergo | undergo | irregular verb (underwent / undergone) | medical-tech |
| case02_hereby | hereby | formal adverb (legal register) | corporate-legal |
| case02_be_advised | be advised | passive imperative | corporate-legal |
| case02_whereas | whereas | subordinating conjunction | corporate-legal |
| case02_numb | numb | adjective; also verb | medical-tech |
| case02_vitals | vitals | plural-only noun | medical-tech |
| case02_side_effect | side effect | compound noun | medical-tech |
| case02_blackout | blackout | countable noun; verb "to black out" | street |
| case02_biometric_lock | biometric lock | compound noun | corporate-tech |
| case02_cold_storage | cold storage | noun phrase | corporate-tech |
| case02_protocol_delta | protocol delta | proper noun phrase | corporate-tech |

Descripciones completas en el JSON crudo del workflow (`shards[]`).

## Fuente

- Workflow ID: `wy2q80gbs` (dispatch `wf_88f13b54-af9`)
- Fecha: `2026-07-13`
- Output crudo: (ruta temporal local, no se conserva)
