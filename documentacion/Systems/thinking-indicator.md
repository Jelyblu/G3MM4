---
type: architecture
project: G3MM4
status: maintained
summary: Línea animada «pensando / cargando» que se ve mientras un texto espera al LLM (comentario de Marius, comunicador, respuesta del NPC, ayuda del interrogatorio), con textos del mundo.
---

# Thinking Indicator

## Propósito

Mientras Gemma genera, los cuadros que esperan su texto se quedaban vacíos y parecía que el juego se había colgado. Angi (17-dic-2026): «en los textos donde el LLM esté pensando pon algo que haga entender que está pensando o cargando, pero que no se salga del lore». `ThinkingIndicator` es esa línea: tres barras de señal doradas que se encienden por turnos, un texto que dice qué está pasando dentro del mundo y unos puntos suspensivos que se escriben solos. Sale al pedir y se va con la primera palabra, con el resultado, con un error o al cancelar.

## Contrato público

- **`ThinkingIndicator`** ([`godot/Game/Shared/UI/ThinkingIndicator.cs`](../../godot/Game/Shared/UI/ThinkingIndicator.cs)) — `HBoxContainer`, raíz de `godot/Scenes/UI/ThinkingIndicator.tscn`.
  - `[Export] Caption`: el texto. `{NAME}` se cambia por lo que se pase a `ShowWaiting(subject)` (el interrogatorio pasa el nombre del NPC).
  - `ShowWaiting(string subject = null)`, `HideWaiting()` y `HideIfAlive(indicator)` (estático, para dueños que son clases planas o que viven más que la escena).
- La raíz está en el grupo `player_language`: el texto es de G3MM4 y está en español ([[GDD]] §3), así que el decodificador no le pone botón «Traducir» (ver [[translation]]).

## Arquitectura interna

```
ThinkingIndicator (HBoxContainer, visible = false)
  ├── SignalBars (Control 18×18) → Bar1, Bar2, Bar3 (ColorRect dorados)
  ├── Caption (Label, Rajdhani cursiva, cian)
  ├── Dots (Label "...", Rajdhani Bold, dorado; visible_characters animado)
  └── Pulse (AnimationPlayer, animación "receiving", 1,2 s en bucle)
```

Todo es un nodo de la escena y la animación es un recurso: el texto, los colores y el ritmo se cambian en el editor. Cada sitio que la usa instancia la escena y pone su propio `Caption`.

## Dónde se usa y por qué ese texto

El lore (`documentacion/G3mm4 world/`): Marius casi no sale del laboratorio y habla con G3MM4 por el enlace neural de su cuervo-dron ([[G3mm4 world/Tecnologia y Hardware/Familiar_Mecanico|Familiar Mecánico]]; en la novela se llama Hollín), y G3MM4 piensa en Bajo Dialecto con un módulo de segunda mano y oye la Lengua Ancestral con su [[G3mm4 world/Tecnologia y Hardware/Cristal_de_Memoria|Cristal de Memoria]]. El juego no nombra todavía a Hollín, por eso los textos dicen «el cuervo».

| Sitio | Escena / nodo | Texto | Se va con |
|---|---|---|---|
| Comentario de Marius en la tarjeta de inspección ([[detective-inspection]]) | `CaseInterestInspectionUI.tscn` → `DetectiveBox/MariusWaiting` | «Marius estudia la pieza por los ojos del cuervo» | primer token, fin, error, cerrar la tarjeta |
| Respuesta y briefing del comunicador ([[detective-communicator]]) | `DetectiveCommunicatorUI.tscn` → `Window/AnswerWaiting` | «Enlace del cuervo abierto · Marius piensa su respuesta» | primer token, fin, error, cerrar, línea local |
| Respuesta del NPC en el interrogatorio ([[interrogation]]) | `InterrogationUI.tscn` → `ChatScroll/Padding/Content/ReplyWaiting` | «{NAME} sopesa qué decirte · tu cristal escucha» | la respuesta estructurada, error, STOP, salir |
| Frases (Fácil) o palabras (Medio) de la ayuda ([[interrogation]]) | `InterrogationAssistArea.tscn` → `AssistPanel/AssistWaiting` | «Tu cristal de memoria rebusca en la Lengua Ancestral» | las opciones, error, cancelación |

- En la tarjeta y el comunicador lo enciende y apaga `DetectiveNarratorRequest`, también mientras espera a que el motor quede libre (el informe de Marius puede estar ocupándolo). Las llamadas de una petición ya cancelada no lo tocan: la petición nueva puede ser su dueña.
- En el chat del interrogatorio es un nodo más de `Content`: `InterrogationChatView.ShowPending` lo baja debajo de la última burbuja y `Clear()` no lo libera, porque no es una burbuja.
- En la ayuda ocupa el sitio de las frases o del banco de palabras, que se ocultan mientras espera; la cabecera dice qué se prepara («// Gemma redacta tres opciones», «// Gemma prepara palabras»). Gemma es como Marius llama a G3MM4.
- La traducción (`TranslationUI.tscn`) no lo usa todavía: se estaba rediseñando a la vez.
- `GemmaChat.tscn` (chat de desarrollo de `GemmaChatTest`) tampoco: no es parte del juego.

## Dependencias

- **Hacia arriba**: [[detective-inspection]], [[detective-communicator]], [[interrogation]].
- **Hacia abajo**: nodos de Godot (`AnimationPlayer`, `Label`, `ColorRect`), las fuentes Rajdhani de `godot/Fonts/`, `RequiredWire` ([[cases]], «Dependencias explícitas»).
- **Terceros**: ninguno.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Escena y script | ✅ | Comprobados con build, tests, `ValidateData`, smoke runs y los flow tests; capturas a mitad de espera. |
| Tarjeta, comunicador, interrogatorio | ✅ | Cableados por export (`RequiredWire`). Probados en vivo contra Ollama en ventana: la línea se ve durante la espera y se va con el primer token o la respuesta. |
| Ayuda (Fácil / Medio) | 🟡 | Cableada y vista en captura forzando la espera; no se ha ejecutado en vivo, igual que el resto de la ayuda en Godot. |
| Traducción | ⏳ | Pendiente de que termine el rediseño del decodificador. |
| Táctil / Android | ⏳ | Sin probar en el teléfono. |

## Decisiones vivas

- **2026-12-17** — Un solo componente con el texto como `[Export]`, en vez de un texto por código en cada sitio: así el diseño cambia las frases sin tocar C#.
- **2026-12-17** — Los textos son de G3MM4 (español) aunque esperen texto del mundo en inglés: lo que habla es su sistema, no el NPC.

## Referencias

- Código: `godot/Game/Shared/UI/ThinkingIndicator.cs`, `godot/Scenes/UI/ThinkingIndicator.tscn`
- Diseño: [[GDD]] §3 (dualidad lingüística)
- Lore: [[G3mm4 world/Characters/Detective_Veterano|Marius]], [[G3mm4 world/Characters/G3MM4|G3MM4]]
