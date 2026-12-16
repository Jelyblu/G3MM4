# Case03 · El Robo en el Distrito de Vapor / The Steam District Heist

> Documento pineado del diseño del tercer caso: narrativa, shards y NPCs.
> Es la fuente de verdad del `Case03Seeder`. Cualquier ajuste creativo pasa
> por aquí antes de tocar los `.asset`.
>
> Sale de la fase **Sospecha** de [[Historia_Principal_Gemma]]: "Logs de
> transacciones de 'Chasis de Descarte' hacia un comprador fantasma. Alguien
> está comprando autómatas defectuosos antes de que lleguen a la fundición."

---

## Identidad del caso

- **case_id**: `case03_robo_distrito_vapor`
- **título**: El Robo en el Distrito de Vapor / The Steam District Heist
- **location_id**: `steam_district_seven_cauldrons`
- **faction_tag**: `forjadores_de_vapor`
- **dificultad sugerida**: Medium
- **prerrequisito**: Case02 (`Case02_EcosEnLaCarne.asset`)
- **escena**: `Case03Test`

## Briefing

Kade tenía razón en algo: alguien grande está comprando en el Substrato. Una
empleada asustada de la **Fundición de las Siete Calderas**, el horno del
Gremio de los Forjadores de Vapor donde la Orden manda a fundir a todo
autómata defectuoso, le pasó a Marius un recibo anónimo de la báscula. El mes
pasado entraron cuarenta unidades y el horno solo fundió el peso de
veintiséis. Alguien compra chasis descartados antes de que lleguen al fuego,
y G3MM4 salió de ese mismo Vertedero de Hierro.

G3MM4 entra como unidad averiada que busca trabajo de chatarra. Escanea el
libro de registro y la compuerta de escoria, interroga al capataz, a la
empleada de la báscula y a un comprador que nadie conoce, y decide si cierra
el horno o sigue a los chasis perdidos.

### Línea de Marius (voz)

> *"Kid, that broker from La Válvula was right about one thing: somebody big
> is shopping down here. Forty units went into the Seven Cauldrons last month
> and the furnace melted the weight of twenty-six. You came out of that same
> dump. Go in as scrap looking for work. Read their ledger. Don't let them
> weigh you."*

## Verdad oculta

Durante ocho meses el capataz **Brask Holloway** firmó catorce chasis como
"fundidos" y los vendió a una cuenta compradora llamada **ASH-0**. El
comprador son **Los Fragmentadores**: su Quebrador **Cinder Vale** recoge
las carretas en la compuerta de escoria cada novena noche y las lleva a un
taller escondido donde arman gólems silenciados con firmware de obediencia.
Holloway cree que le vende a un coleccionista de arte con chatarra.

## Twist

El manifiesto encriptado del comprador (el shard `SHATTER MANIFEST`) tiene
una reserva para un chasis del Vertedero de Hierro con fecha de **tres horas
antes de que Marius encontrara a G3MM4**. Los Fragmentadores no solo
compraban chatarra: la habían pedido a ella.

## Pista de Hilo Rojo

`case03_shatter_manifest` es el shard Épico del caso, sellado con el símbolo
de la mano cerrada quebrando un glifo rúnico. Marius solo puede empezar a
descifrarlo. Queda en manos de Marius en los dos finales (en `cold_furnace`
la Orden se lleva el original pero él copió la primera página).

## Conexión con Case02

En Case02, Kade cree que los Fragmentadores lo van a reclutar, y el final
`wire_the_loom` dice que "los Fragmentadores toman nota". Case03 abre con
Marius reconociendo que Kade tenía razón en una cosa. El caso funciona con
cualquier final de Case02.

## Escalado gramatical

Sigue el GDD §5.3 (simple → compuesto → pasiva → condicionales). Case02 ya
cubrió pasiva y condicionales; Case03 trabaja el siguiente escalón de nivel
B1/B2, el del Distrito de Transmutación:

- **Presente perfecto vs pasado simple** (Holloway): "has been melted" no
  dice cuándo; "When did you melt it?" obliga a dar una fecha.
- **Estilo indirecto** (Nim): said that / told me that, con cambio de tiempo.
- **Modales de deducción** (Cinder): must have / might have / can't have +
  participio. Es el tiempo del detective.

## Objetivos (6)

| # | id | tipo | título |
|---|----|------|--------|
| 1 | `obj_briefing` | Briefing | Escuchar a Marius |
| 2 | `obj_scan_ledger` | ScanShard | Escanear el libro de registro de la báscula |
| 3 | `obj_scan_slag_gate` | ScanShard | Escanear la compuerta de escoria |
| 4 | `obj_interrogate_cinder` | InterrogateNpc | Interrogar al comprador de chatarra |
| 5 | `obj_interrogate_holloway` | InterrogateNpc | Acorralar al capataz Holloway |
| 6 | `obj_decide_ending` | MakeDecision | Decidir qué pasa con el horno |

La secuencia de tipos es la misma de Case02, así que el avance funciona con
las mismas piezas (`CaseRelevantObjectGate`, `CaseInterrogationBinder`,
`CaseDecisionRunner`).

## Finales (2)

### `cold_furnace` · Cold Furnace

G3MM4 manda el libro de registro, el recibo de la báscula y los números de
serie a los auditores del Gremio y a la Orden. Holloway es arrestado y la
fundición sellada; los chasis que quedan se funden bajo inspección. La
cuenta ASH-0 se cierra esa misma noche y Cinder Vale desaparece. La Orden
confisca el manifiesto, pero Marius copió la primera página. Nim conserva su
trabajo y el Gremio le debe un favor a G3MM4.

### `follow_the_ash` · Follow the Ash

G3MM4 escribe una runa rastreadora en el cristal de memoria de un chasis,
redactada en el inglés de registro de Holloway para que pase los controles
del comprador, y deja salir la última carreta. El rastro termina en un taller
bajo el Vertedero donde Marius ve gólems con visores de estática roja. Once
unidades son reprogramadas antes de que nadie pueda actuar, Nim es despedida
como chivo expiatorio, y los Fragmentadores marcan a G3MM4 como una cosecha
que todavía piensan recoger.

## NPCs (3)

### Foreman Brask Holloway (Gatekeeper · Suspicious · cooperación 0.15)

- **grammar_focus**: present perfect vs past simple (finished time)
- **faction_tag**: `forjadores_de_vapor`
- **cómo se quiebra**: preguntas en pasado simple con tiempo terminado
  ("When did you melt unit 4471?"). A 0.8 admite la venta a ASH-0.
- **bio**: capataz nocturno con brazo de latón que pierde vapor ámbar cuando
  se pone nervioso. Firma cada página con "ha sido fundido" y nunca pone la
  fecha. Está detrás de la compuerta (se desbloquea al escanear todo).

### Nim Tallow (Witness · Friendly · cooperación 0.4)

- **grammar_focus**: reported speech (said that / told me that, tense backshift)
- **faction_tag**: `los_sin_gremio`
- **cómo ayuda**: solo cuenta lo que otros dijeron. A 0.75 repite que el
  comprador pagaba el doble por unidades del Vertedero y que una ya estaba
  reservada.
- **bio**: empleada de la báscula sin contrato del Gremio. Mandó el recibo
  anónimo y teme perder el único trabajo que encontró fuera del Vertedero.

### Cinder Vale (Suspect · Hostile · cooperación 0.05)

- **grammar_focus**: modal verbs of deduction (must have / might have / can't have)
- **faction_tag**: `los_fragmentadores`
- **cómo se quiebra**: una deducción correcta con evidencia ("You must have
  collected the carts at the slag gate. There is slag on your boots."). A
  0.7 admite que "la mano" recoge chasis cada novena noche. Nunca nombra el
  taller.
- **bio**: Quebrador de los Fragmentadores disfrazado de comprador de
  chatarra artística, con collar que distorsiona la voz y el tatuaje de la
  mano cerrada bajo el guante.

## RuneShards (14)

| shard_id | palabra | forma | tema | rareza |
|----------|---------|-------|------|--------|
| case03_ledger | ledger | countable noun | corporate-legal | Common |
| case03_tonnage | tonnage | uncountable noun | corporate-legal | Common |
| case03_discrepancy | discrepancy | countable noun | corporate-legal | Rare |
| case03_already | already | adverb, present perfect | corporate-legal | Common |
| case03_yet | yet | adverb, present perfect questions/negatives | corporate-legal | Common |
| case03_since | since | since + punto en el tiempo vs for + duración | corporate-legal | Common |
| case03_furnace | furnace | countable noun | foundry-tech | Common |
| case03_melt | melt | regular verb | foundry-tech | Common |
| case03_scrap | scrap | uncountable noun; verb "to scrap" | street | Common |
| case03_serial_number | serial number | compound noun | foundry-tech | Rare |
| case03_shipment | shipment | countable noun | corporate-legal | Common |
| case03_must_have | must have | modal of deduction | street | Rare |
| case03_slag_gate | slag gate | compound noun | foundry-tech | Common |
| case03_shatter_manifest | shatter manifest | proper noun phrase, encriptado | corporate-tech | Epic |

**Requeridos**: ledger, discrepancy, serial_number, must_have, shatter_manifest.

**Escaneables en la escena** (6): libro de registro (LEDGER), recibo de la
báscula (DISCREPANCY), nota de tiza en la báscula (MUST HAVE), placa de
chasis (SERIAL NUMBER), huellas de carreta en la compuerta (SLAG GATE) y
manifiesto sellado (SHATTER MANIFEST). Como en Case02, el resto de los shards
quedan en `AvailableShards` para el prompt de interrogatorio y para futuras
escenas.

## Cómo probarlo en Unity

1. `G3MM4/Data/Seed Case02 (full)` si Case02 no existe todavía (es
   prerrequisito y el seeder de Case03 se niega a seguir sin él).
2. `G3MM4/Data/Seed Case03 (full)`: crea 14 shards, 3 prompts, 3 NPCs y
   `Case03_RoboDistritoVapor.asset`.
3. `G3MM4/Data/Seed Lobby Case Registry`: agrega Case03 al Lobby.
4. `G3MM4/Scenes/Build Case03Test (safe)`: construye la escena y la agrega a
   la lista de escenas del build.
5. Play desde `Lobby.unity`. Case03 aparece bloqueado hasta completar Case02.

## Pendiente

- Arte propio para la fundición: hoy la escena reusa los fondos del Hotel
  con un tinte ámbar.
- Sinergias de shards para las facciones nuevas (`forjadores_de_vapor`,
  `los_fragmentadores`) cuando el loadout del PR de efectos esté en main.
