# G3MM4 — Game Design Document

> **Género:** RPG cyberpunk / detective / aventura narrativa educativa
> **Plataforma:** Móvil (Android / iOS) con inferencia LLM on-device
> **Motor:** Unity 6.7 LTS · C# · Universal Render Pipeline
> **Modelo:** Gemma (vía MediaPipe en dispositivo / Ollama en desarrollo)
> **Idioma objetivo:** Inglés · **Idioma nativo del jugador:** Español
> **Pilar de diseño:** *Aprender el idioma de la ciudad es calibrar tu software. No sabes inglés porque estás rota — y arreglarte es el juego.*

---

## 1. Premisa narrativa

G3MM4 es una unidad robot-detective en entrenamiento. Durante su evaluación final, su módulo de lenguaje sale defectuoso: no logra procesar las órdenes que recibe en el idioma de la ciudad (inglés). La corporación la declara inútil y la envía a desmantelamiento.

**Fade to black.**

Un detective independiente — cínico, viejo escuela, con gabardina y más deudas que principios — rescata el chasis del vertedero. Al diagnosticarla, descubre el problema: el módulo de lenguaje está corrupto. No tiene recursos para conseguir uno legítimo, así que **instala un módulo de segunda mano en español** (el idioma nativo del jugador). Funciona… pero solo para entenderse entre ellos dos. Afuera, en las calles de la ciudad, todo sigue siendo ruido.

El detective propone un trato: él la reprograma para su trabajo a cambio de que ella le ayude a resolver casos. Mientras G3MM4 procesa pistas, interroga sospechosos y reconstruye escenas del crimen, su módulo de lenguaje **aprende el idioma de la ciudad**. Cada caso resuelto es una calibración. Cada palabra entendida, un bug menos.

> **La pregunta de diseño que resuelve esta premisa:** "¿Por qué el jugador no entiende nada al principio?" → Porque G3MM4 no entiende. Y G3MM4 eres tú.

## 2. Personajes principales

### G3MM4 (el jugador)
Unidad robot-detective de segunda línea. Procesadora metódica, lógica, pero curiosa — el defecto que la hizo "defectuosa" puede ser el que la hace mejor detective que las demás. Su monólogo interno es en **español** (el jugador ve sus pensamientos en su idioma nativo). Su "voz" externa hacia NPCs va en inglés, con los errores y dudas que el jugador produce vía teclado o drag & drop.

### El Detective (compañero)
NPC constante, accesible solo por **comunicador**. No sale al mundo; trabaja desde su oficina. Funciones:
- **Tutor diegético:** puede dar pistas de traducción, consejos de contexto o dudas gramaticales cuando G3MM4 se atasca.
- **Narrador atmosférico:** comenta escenas, insulta a corpos, explica lore. Inmersión noir.
- **Gatekeeper narrativo:** asigna misiones, evalúa resultados, empuja la historia principal.

Su voz es pedagogía disfrazada de amistad de trabajo.

## 3. Dualidad lingüística (principio de interfaz)

La arquitectura visual y auditiva del juego se divide en dos dominios estrictos:

| Dominio | Idioma | Ejemplos |
|---|---|---|
| **Interno (G3MM4)** | Español (nativo del jugador) | Menús, inventario, árbol de habilidades, logs de sistema, pensamientos internos, comunicador con el detective |
| **Externo (mundo)** | Inglés (objetivo) | Diálogos de NPCs, señalética urbana, terminales de computadora, grafitis, recibos, registros corporativos, audio de cámaras |

Esta separación no es cosmética — es el **lenguaje visual del juego**. El jugador aprende a reconocer "zona segura" vs "zona exterior" por el idioma que ve. Con el tiempo, a medida que G3MM4 se calibra, ciertos elementos del mundo **empiezan a aparecer traducidos** dentro del HUD (p. ej., subtítulos opcionales para audio ya dominado). Progresar el idioma = progresar la accesibilidad del mundo.

## 4. Bucle principal

1. **Recibir caso** (oficina del detective, comunicador): briefing en español.
2. **Ir a la escena** (ciudad): explorar en inglés — NPCs, terminales, objetos.
3. **Investigar**:
   - Recolectar pistas (vocabulario nuevo).
   - Interrogar sospechosos (duelo dialectal).
   - Decodificar comunicaciones interceptadas (translation puzzle).
   - Hackear terminales (hacking sintáctico).
4. **Reconstruir escena** (dentro de G3MM4, modo simulación): ordenar gramática.
5. **Reportar al detective**: cerrar el caso, recompensa en Data Shards.
6. **Mejorar loadout**: instalar nuevo conocimiento, prepararse para el siguiente caso.

## 5. Mecánicas

### 5.1 Interrogatorios (duelo dialectal con LLM) — *mecánica estrella*

Los sospechosos no se golpean, se interrogan. Cada turno es un intercambio en inglés evaluado por Gemma en tiempo real.

- **Turno del jugador:** responde al NPC por texto o (futuro) speech-to-text.
- **Evaluación del modelo:** Gemma recibe un system prompt estructurado con personalidad, hostilidad base y objetivo gramatical del caso. Devuelve JSON:

    ```json
    {
      "npc_dialogue": "You got some nerve walking in here, tin can.",
      "tension_level": -0.2,
      "grammar_feedback": "Use 'could you' instead of 'can you me'."
    }
    ```

- **Resolución:**
  - `tension_level` acumulado → +1.0: el NPC confiesa / suelta la pista.
  - `tension_level` acumulado → −1.0: el NPC se cierra, huye, o ataca.
  - Errores gramaticales restan confianza aunque el tono sea correcto — en la ciudad, hablar mal te delata como forastero.

### 5.2 Recolección de pistas (vocabulario)

En cada escena del crimen, G3MM4 escanea objetos del mundo: un grafiti, un recibo de bar, una etiqueta de evidencia, el audio de una cámara de seguridad. Cada escaneo entrega una o varias palabras/frases en inglés al **banco de datos de G3MM4** (inventario de vocabulario).

- Las palabras se categorizan por **topic_tag**: `corporate`, `street`, `technical`, `medical`, `military`.
- Algunas palabras son **Data Shards** equipables; otras son "ambientales" (suman a comprensión pasiva pero no al loadout).
- El detective puede comentar una palabra recién escaneada por comunicador, en español, con contexto cultural.

### 5.3 Reconstrucción de escena (gramática) — evolución del Hacking Sintáctico

Con las pistas recolectadas, G3MM4 entra en **Modo Simulación**: una reconstrucción holográfica del crimen. Para que la simulación se reproduzca correctamente, el jugador debe ordenar sujetos, verbos y objetos capturados de las pistas en inglés sintácticamente correcto.

*Ejemplo:* pistas capturadas → `["the", "broke", "suspect", "window", "the"]` → el jugador debe componer `"The suspect broke the window."` para que el holograma reproduzca al sospechoso rompiendo la ventana. Si la gramática está mal, la simulación falla o muestra algo absurdo (feedback visual cómico: el sospechoso rompe al sospechoso, etc.).

- **Tracer (presión de tiempo):** la escena del crimen se degrada con el tiempo (testigos se van, pruebas se contaminan).
- **Virus / palabras trampa:** en casos altos aparecen palabras plantadas para despistar.
- **Escalado gramatical:** tiempos simples → compuestos → voz pasiva → condicionales.

### 5.4 Translation Puzzle (comunicaciones interceptadas)

El detective obtiene audio o texto en inglés interceptado de corpos o bandas. G3MM4 debe traducirlo al español para que el detective entienda la amenaza.

- **Fuente:** frase en inglés (generada por LLM según tema y dificultad).
- **Tarea:** arrastrar palabras en español en orden correcto, descartando distractores.
- **Distractores pedagógicos:** false friends, tiempos verbales equivocados, casi-sinónimos — nunca aleatorios.
- **Etiquetas temáticas:** alineadas con Data Shards (`corporate`, `street`, etc.).

### 5.5 Data Shards y Loadout

El "equipo" de G3MM4 no son armas sino **módulos de lenguaje instalados**.

- **Data Shards** = verbos, sustantivos, estructuras gramaticales. Rareza: Común / Raro / Épico.
- **Slots limitados:** RAM del sistema. El jugador configura el loadout antes de cada caso.
- **Sinergia:**
  - Llevar shards `corporate` → ventajas en hackeo a servidores empresariales.
  - Llevar shards `street` → opciones de diálogo en bares y callejones.
  - Shards de gramática específica (pasado perfecto, voz pasiva) → desbloquean reconstrucciones de escena más complejas.

## 6. Sistema de NPCs

Cada NPC es un `ScriptableObject` (`NPCProfile`) con:

- Nombre, avatar, facción.
- Hostilidad base (−1.0 a +1.0).
- System prompt que define voz, motivaciones, jerga.
- Regla gramatical objetivo del caso que lo involucra.
- Tabla de recompensas al vencer la negociación.

Ventaja: crear NPCs nuevos = crear assets. Sin recompilar.

## 7. Arquitectura técnica

### 7.1 Capa de inferencia LLM

```
IInferenceEngine (interfaz)
    ├── InferenceEngineBase       (lógica común: threading, streaming, retry)
    │     ├── OllamaEngine        (Editor: HTTP a localhost:11434)
    │     ├── MediaPipeEngine     (Android: on-device, JNI)
    │     └── StubEngine          (respuestas enlatadas para UI-only tests)
    └── GenerateStructuredAsync<T>  (contrato universal para JSON estructurado)
```

**Principio clave:** el gameplay llama siempre a la interfaz. La plataforma determina qué implementación corre. Cambiar de Ollama a MediaPipe (o a llama.cpp en el futuro) no toca una línea de gameplay.

### 7.2 Salida estructurada (Function Calling)

Gemma nunca devuelve texto plano al gameplay. Devuelve un DTO C# tipado:

- `InterrogationResponse` — duelos dialectales.
- `TranslationPuzzle` — minijuego de traducción.
- `CrimeReconstruction` — reconstrucción de escena generada por LLM (futuro; hoy los puzzles son ScriptableObjects de autoría).
- `CluePayload` — pistas escaneadas en la escena (futuro).
- `NPCProfile`, `MissionBriefing`, etc. — iteraciones posteriores.

Cada DTO tiene un **JSON Schema** embebido como constante. El engine lo usa:

- **Ollama (Editor):** vía `format: <schema>` — constrained decoding real, JSON matemáticamente garantizado.
- **MediaPipe (Android):** prompt engineering + parser robusto + retry hasta 3 veces, inyectando el error previo como contexto.

**Técnicas aplicadas en prompts para modelos pequeños (Gemma 2B):**
- Schemas con `pattern`, `enum`, `minItems`/`maxItems` para restricciones hard.
- Few-shot examples dentro del prompt para fijar la forma del output.
- `topic_tag` y `difficulty` como enums validados → imposible generar valores inesperados.

### 7.3 Patrones aplicados

- **Dependency Inversion:** `IInferenceEngine` desacopla plataforma de gameplay.
- **FSM** para escenas: Oficina / Calle / Investigación / Simulación / Interrogatorio.
- **ScriptableObjects** para System Prompts, NPCProfiles, Cases — iteración sin recompilar.
- **KISS:** scripts de gameplay ignoran JSON y HTTP. Solo ven tipos C#.
- **Threading:** toda inferencia corre off main thread; callbacks se marshallan a Unity sync context.

## 8. Estado actual de implementación

| Sistema | Estado |
|---|---|
| `IInferenceEngine` + `InferenceEngineBase` | ✅ Implementado |
| `OllamaEngine` (Editor, HTTP streaming + structured output) | ✅ Implementado y validado |
| `MediaPipeEngine` (Android, JNI) | ✅ Código escrito, **pendiente validar en dispositivo** |
| `StubEngine` | ✅ Implementado |
| `GenerateStructuredAsync<T>` (contrato + fallback + Ollama override) | ✅ Implementado y validado |
| `InterrogationResponse` DTO + test | ✅ Validado end-to-end en inglés |
| `TranslationPuzzle` DTO + test | ✅ Implementado (iterando prompt para tokenización correcta) |
| Reconstrucción de escena (puzzles de autoría, `Systems/reconstruction.md`) | ✅ Implementado, pendiente validar en Play Mode |
| `CrimeReconstruction` DTO (puzzles generados por LLM) | ⏳ Pendiente |
| `CluePayload` DTO (escaneo de escena) | ⏳ Pendiente |
| `NPCProfile` ScriptableObject | ⏳ Pendiente |
| Sistema de turnos persistente (memoria conversacional) | ⏳ Pendiente |
| Comunicador del detective (tutor diegético) | ✅ Implementado: briefing gratis y 3 consultas por caso (ver `Systems/detective-communicator.md`) |
| FSM de escenas | ⏳ Pendiente |
| UI de drag & drop (Hacking / Translation / Reconstrucción) | ⏳ Pendiente |
| Data Shards / Loadout | 🟡 Loadout con RAM y sinergias en el Lobby; las sinergias por ahora solo cambian el prompt del interrogatorio |

## 9. Roadmap

**Fase 1 — Motor (en curso):** validar MediaPipe en dispositivo Android real.

**Fase 2 — Contenido editable:** `NPCProfile` y `CaseData` como ScriptableObjects, Prompt Library.

**Fase 3 — Vertical slice del primer caso:** un caso completo end-to-end — comunicador del detective → ir a escena → escanear pistas → interrogar sospechoso → reconstruir escena → reportar. Todas las mecánicas principales tocadas una vez.

**Fase 4 — Memoria conversacional:** turnos persistentes dentro de una misma negociación. Tension acumulada. El NPC recuerda.

**Fase 5 — Contenido y progresión:** 5-10 casos, árbol de habilidades de G3MM4, balance de dificultad, onboarding.

**Fase 6 — Producción:** arte, audio, localización adicional si aplica, tienda.

## 10. Principios de diseño no negociables

1. **Dualidad lingüística diegética.** El interior de G3MM4 en español; el exterior de la ciudad en inglés. Nunca mezclar arbitrariamente. Si una UI está "dentro" de G3MM4, va en nativo; si es parte del mundo, va en objetivo.
2. **El idioma es la mecánica, no el decorado.** Si una mecánica puede resolverse sin usar inglés, está mal diseñada.
3. **Aprender = progresar.** Cada mejora lingüística debe traducirse en una mejora tangible de gameplay (nueva opción de diálogo, nuevo terminal hackeable, subtítulo desbloqueado, Data Shard equipable).
4. **Gameplay nunca ve JSON.** Si un sistema nuevo necesita LLM, se crea un DTO tipado con schema. Punto.
5. **Cero features innecesarias on-device.** Cada MB de APK cuenta. Funcionalidades "cloud-enhanced" son opt-in y nunca bloquean gameplay.
6. **Prompt engineering como disciplina.** Los system prompts viven en assets editables y se versionan. Cada cambio se evalúa con tests reproducibles (seed fijo).
7. **El detective es pedagogía, no muleta.** Sus pistas por comunicador deben acelerar el aprendizaje, no reemplazarlo. Si el jugador le pregunta todo, el sistema debe cobrarle (créditos, tiempo, reputación).
