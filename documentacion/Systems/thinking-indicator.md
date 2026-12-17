---
type: architecture
project: G3MM4
status: maintained
summary: Línea animada «pensando / cargando» que se ve mientras un texto espera al LLM (comentario de Marius, comunicador, respuesta del NPC, ayuda del interrogatorio, decodificador), con textos del mundo.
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

El lore (`documentacion/G3mm4 world/`): Marius casi no sale del laboratorio y habla con G3MM4 por el enlace neural de su cuervo-dron ([[G3mm4 world/Tecnologia y Hardware/Familiar_Mecanico|Familiar Mecánico]]; en la novela se llama Hollín), y, como el [[G3mm4 world/Tecnologia y Hardware/Cristal_de_Memoria|Cristal de Memoria]] de G3MM4 está dañado, es el cuervo el que lleva y traduce la Lengua Ancestral; el cristal, mientras tanto, la está re-indexando ([[G3mm4 world/Characters/G3MM4|G3MM4]]: «Re-indexando la Lengua Ancestral»). Por eso la espera del NPC la escucha el cuervo y la de la ayuda la hace el cristal rebuscando. El juego no nombra todavía a Hollín, por eso los textos dicen «el cuervo». En español, la tarjeta puede ser la primera vez que el jugador oye hablar del cuervo (hasta ahora solo lo nombra el objetivo en inglés de Case02); si hace falta presentarlo, el sitio natural es el informe de Case01.

| Sitio | Escena / nodo | Texto | Se va con |
|---|---|---|---|
| Comentario de Marius en la tarjeta de inspección ([[detective-inspection]]) | `CaseInterestInspectionUI.tscn` → `DetectiveBox/MariusWaiting` | «Marius estudia la pieza por los ojos del cuervo» | primer token, fin, error, cerrar la tarjeta |
| Respuesta y briefing del comunicador ([[detective-communicator]]) | `DetectiveCommunicatorUI.tscn` → `Window/AnswerWaiting` | «Enlace del cuervo abierto · Marius piensa su respuesta» | primer token, fin, error, cerrar, línea local |
| Respuesta del NPC en el interrogatorio ([[interrogation]]) | `InterrogationUI.tscn` → `ChatScroll/Padding/Content/ReplyWaiting` | «{NAME} sopesa qué decirte · el cuervo escucha» | la respuesta estructurada, error, STOP, salir |
| Frases (Fácil) o palabras (Medio) de la ayuda ([[interrogation]]) | `InterrogationAssistArea.tscn` → `AssistPanel/AssistWaiting` | «Tu cristal de memoria rebusca en la Lengua Ancestral» | las opciones, error, cancelación |
| Puzzle del decodificador ([[translation]]) | `PrototypeUI/TranslationUI.tscn` → `MainPanel/LayoutFrame/Layout/SourceArea/SignalWaiting` | «El cuervo desarma la señal en fragmentos» | el puzzle, petición fallida, cerrar (✕, CERRAR, Escape) |

- En la tarjeta y el comunicador lo enciende y apaga `DetectiveNarratorRequest`, también mientras espera a que el motor quede libre (el informe de Marius puede estar ocupándolo). Las llamadas de una petición ya cancelada no lo tocan: la petición nueva puede ser su dueña.
- En el chat del interrogatorio es un nodo más de `Content`: `InterrogationChatView.ShowPending` lo baja debajo de la última burbuja y `Clear()` no lo libera, porque no es una burbuja.
- En la ayuda ocupa el sitio de las frases o del banco de palabras, que se ocultan mientras espera, también mientras la ayuda espera a que el motor quede libre. La cabecera dice solo «// AYUDA» (export `WaitingStatus`) para no contar la espera dos veces; antes decía «// Gemma está redactando opciones...», y el juego aún no explica que Gemma es el apodo que le pone Marius (eso solo está en la novela).
- El sonido de tecleo empieza con la primera palabra, no al pedir: mientras se ve la línea no se escribe nada.
- El texto no se sale de su caja: el `Caption` ocupa lo que mide su texto, nunca más que el hueco de la fila (`FitCaption`), y termina en «…» si no cabe (un nombre de NPC largo, un `Caption` más largo).
- La línea de estado de la cabecera del interrogatorio ya no dice «NPC is thinking...»: era la misma espera, en inglés y sin nombre.
- En el decodificador ocupa el recuadro de la señal (el texto de la señal se vacía) y el tablero vacío de debajo se atenúa (export `WaitingDimmed`, `WaitingDimAlpha` = 0,3), también mientras espera a que el motor quede libre. Lo enciende `TranslationDecoderView.ShowLoading` y lo apagan `ShowPuzzle`, `ShowLoadFailed` y `Reset` (cerrar). Una respuesta de una petición cerrada o sustituida se descarta antes de tocar la vista (número de petición), así que no apaga la línea de la petición nueva; REINTENTAR no pide nada al modelo y no la enseña. El texto: el cuervo lleva la Lengua Ancestral y es quien parte la señal en las fichas que el jugador ordena; sirve igual para NUEVA SEÑAL, «Traducir» y HACKEAR (ES→EN). La cabecera solo dice «Señal entrante» (antes «Descifrando la transmisión interceptada...») y, con el motor ocupado, «Señal entrante · el cuervo atiende otro enlace» (antes «Esperando al motor de lenguaje...», fuera del mundo). `TranslationCanvasVisibility` no reactiva la línea al mostrarse.
- **Mientras el modelo del teléfono carga, o si su carga falló**, la línea no dice que Gemma piensa: cambia su texto por el de `OnDeviceModel.WaitingCaption()` («El enlace del cuervo aún se está estableciendo · 0:42» o «El enlace del cuervo está caído · reinténtalo en el aviso del enlace»), y vuelve al suyo en cuanto el modelo está listo. Lo revisa cuatro veces por segundo mientras se ve. En el PC no cambia nunca. Los textos están en `godot/Data/Inference/ModelLoadTexts.tres` ([[inference]]).
- `GemmaChat.tscn` (chat de desarrollo de `GemmaChatTest`) tampoco: no es parte del juego.

## Dependencias

- **Hacia arriba**: [[detective-inspection]], [[detective-communicator]], [[interrogation]], [[translation]].
- **Hacia abajo**: nodos de Godot (`AnimationPlayer`, `Label`, `ColorRect`), las fuentes Rajdhani de `godot/Fonts/`, `RequiredWire` ([[cases]], «Dependencias explícitas»).
- **Terceros**: ninguno.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Escena y script | ✅ | Comprobados con build, tests, `ValidateData`, smoke runs y los flow tests; capturas a mitad de espera. |
| Tarjeta, comunicador, interrogatorio | ✅ | Cableados por export (`RequiredWire`). Probados en vivo contra Ollama en ventana: la línea se ve durante la espera y se va con el primer token o la respuesta. Los flow tests (Case01/02/03, `CaseSystemsTest`, `InterrogationLiveCheck`) fallan si una línea sigue visible después de la respuesta. |
| Ayuda (Fácil / Medio) | 🟡 | Cableada y vista en captura forzando la espera; no se ha ejecutado en vivo, igual que el resto de la ayuda en Godot. |
| Decodificador | ✅ | `DecoderFromCardCheck` contra Ollama: la línea se ve y el tablero se atenúa en todos los fotogramas de la espera (también al reabrir con la petición vieja en marcha, cuya respuesta llega en medio), y se va con el puzzle, al cerrar y con una petición fallida. Captura a mitad de espera. |
| Táctil / Android | ⏳ | Sin probar en el teléfono. |

## Decisiones vivas

- **2026-12-17** — Un solo componente con el texto como `[Export]`, en vez de un texto por código en cada sitio: así el diseño cambia las frases sin tocar C#.
- **2026-12-17** — Tras la revisión: el NPC lo «escucha el cuervo», no «tu cristal», porque en el lore el cristal dañado no procesa la Lengua Ancestral y es el cuervo el que la lleva. Los textos siguen siendo propuesta para que Angi los cambie.
- **2026-12-17** — Los textos son de G3MM4 (español) aunque esperen texto del mundo en inglés: lo que habla es su sistema, no el NPC.
- **2026-12-17** — En el teléfono, la espera de la carga del modelo se dice aparte («el enlace aún se está estableciendo»): antes esas peticiones se tiraban en silencio ([[inference]], post-mortem del 17-dic).

## Referencias

- Código: `godot/Game/Shared/UI/ThinkingIndicator.cs`, `godot/Scenes/UI/ThinkingIndicator.tscn`
- Diseño: [[GDD]] §3 (dualidad lingüística)
- Lore: [[G3mm4 world/Characters/Detective_Veterano|Marius]], [[G3mm4 world/Characters/G3MM4|G3MM4]]
