"""Markdown for event_map.py: turns an event_scan.Scan into documentacion/Systems/eventos.md."""

SYSTEM_DOCS = {
    "Cases": "cases", "Detective": "detective-communicator", "Inference": "inference",
    "Interrogation": "interrogation", "Lobby": "lobby", "Player": "player", "Prompts": "prompts",
    "Reconstruction": "reconstruction", "Shards": "shards", "Translation": "translation",
    "g3mm4_mobile_sim": "mobile-sim", "g3mm4_android_llm": "android-device-test",
}

# Warnings a person already reviewed: (subscriber class, receiver, member) -> why it is fine.
# The reason is printed next to the warning; a new warning without one needs a look.
KNOWN = {
    ("InterrogationChatView", "_scroll.GetVScrollBar()", "Changed"):
        "la barra es hija de la UI que crea y conserva esta vista; mueren juntas",
    ("CaseDebugPanel", "button", "Pressed"):
        "botón de una fila que el panel instancia y libera al redibujar",
    ("ButtonClickAudioBus", "(expr)", "Timeout"):
        "`SceneTreeTimer` de un solo uso: el motor lo libera después de emitir",
    ("CameraFollow2D", "GetViewport()", "SizeChanged"): "el `-=` usa el mismo `GetViewport()` guardado en una variable",
    ("InterrogationAssistController", "PhraseButtons[i]", "Pressed"):
        "el manejador se guarda en `_phraseHandlers[i]` y ese es el que se quita",
    ("InterrogationHackButton", "Decoder", "PuzzleChecked"): "`_subscribedDecoder` guarda el `Decoder` suscrito",
    ("LobbyUI", "button", "SelectionRequested"): "cada botón va a `_spawned`, y el `-=` recorre esa lista",
    ("Room404EntranceButton", "InterrogationUI", "InterrogationClosed"): "`_subscribedUi` guarda la UI suscrita",
    ("Room404EntranceButton", "InterrogationUI", "InterrogationSucceeded"): "`_subscribedUi` guarda la UI suscrita",
    ("AndroidSetupChecker", "dialog", "Confirmed"): "el diálogo se libera a sí mismo con ese manejador",
    ("AndroidSetupChecker", "dialog", "Canceled"): "el diálogo se libera a sí mismo con ese manejador",
    ("KeyboardAvoider", "OnScreenKeyboard", "Changed"):
        "evento estático de la clase `OnScreenKeyboard`; el `-=` está en `_ExitTree`",
    ("MobileKeyboard", "button", "Tapped"): "cada tecla va a `_keys`, y el `-=` recorre esa lista",
}

HEADER = """---
type: reference
project: G3MM4
status: maintained
summary: Mapa generado de los eventos de C# y las señales de Godot conectadas desde código y en el editor — quién los declara, quién los lanza y quién se suscribe.
---

# Mapa de eventos

> [!warning] Archivo generado
> Lo escribe `python3 godot/Tools/event_map.py`; no se edita a mano. Hay que regenerarlo al
> añadir, quitar o cambiar un `event`, un `[Signal]`, un `?.Invoke(` o una suscripción
> (`+=`/`-=`, `Connect`, conexiones del editor). `python3 godot/Tools/event_map.py --check` sale
> con 1 si la estructura cambió; los números de línea pueden quedar corridos sin que falle.

Los sistemas hablan entre sí con eventos de C# (`event Action<T>`), y la UI con señales de
Godot (`Pressed += …`). Esta página responde a «cuando pasa X, ¿quién reacciona?».

El escáner es heurístico (expresiones regulares, no un compilador), así que es una ayuda para
revisar, no una garantía:

- Resuelve la clase del emisor por el tipo declarado de la variable en la misma clase; `?` es un
  evento del proyecto que no pudo atribuir y `—` un emisor del motor de tipo desconocido.
- Solo ve lanzamientos con `Nombre?.Invoke(` / `Nombre.Invoke(` y `EmitSignal(SignalName.Nombre`.
  Los ganchos estáticos que no son `event` (`InferenceLog.Warning`/`Error`, asignados en
  `InferenceEngineBase`) no salen.
- Escanea `godot/Game`, `godot/Core` y `godot/addons`; quedan fuera los conductores de prueba de
  `Diagnostics/` y `Scenes/Test/` (`--include-diagnostics --out <archivo>` los incluye).

Estado de cada suscripción:

- **ok**: hay un `-=` del mismo manejador sobre el mismo emisor, en la misma clase.
- **ok ≈**: hay un `-=` que coincide solo en el manejador o solo en el emisor. Suele ser el mismo
  objeto con otro nombre (`_bound` y `_subscribedUi`), pero hay que mirarlo.
- **propio**: no hay `-=`, pero el emisor lo instancia el propio suscriptor y muere con él.
- **lambda**: se suscribe una lambda, que no se puede quitar. Solo es aceptable si el emisor muere antes o a la vez que el suscriptor.
- **sin -=**: falta el `-=`. Si el emisor vive más que el suscriptor (un autoload, un `CaseController` persistente), es una fuga y el manejador corre sobre un nodo liberado.
- **BUG -= lambda**: `x -= (…) => …` crea un delegado nuevo y no quita nada.

Un aviso ya revisado lleva el motivo al lado (tabla `KNOWN` de `godot/Tools/event_render.py`).
Las reglas de ciclo de vida (conectar en `_EnterTree`, desconectar en `_ExitTree`) están en
[[CONTRIBUTING]] y en `CLAUDE.md`.
"""


def loc(h):
    return f"`{h.path}:{h.line}`"


def system_link(path):
    parts = path.split("/")
    doc = SYSTEM_DOCS.get(parts[2]) if len(parts) > 2 else None
    return f"[[{doc}]]" if doc else "—"


def pair_status(plus, minuses):
    if plus.lambda_:
        return "lambda", None
    same = [m for m in minuses if m.cls == plus.cls and m.member == plus.member and not m.lambda_]
    real_receiver = plus.receiver != "(expr)"
    for m in same:
        if m.handler == plus.handler and m.receiver == plus.receiver and real_receiver:
            return "ok", m
    for m in same:
        if m.handler == plus.handler or (m.receiver == plus.receiver and real_receiver):
            return "ok ≈", m
    return ("propio" if plus.instantiated else "sin -="), None


def sub_rows(subs, minuses, with_signal):
    rows = []
    for h in sorted(subs, key=lambda h: (h.path, h.line)):
        status, m = pair_status(h, minuses)
        handler = h.handler if len(h.handler) <= 40 else h.handler[:37] + "…"
        sig = f"`{h.member}` | {h.owner or '—'} | " if with_signal else ""
        rows.append(f"| {sig}{h.cls} | `{handler}` | {loc(h)} | {loc(m) if m else '—'} | {status} |")
    return rows


def warnings(s, plus, minus):
    out = [(f"BUG -= lambda", h) for h in minus if h.lambda_]
    for h in plus:
        status, _ = pair_status(h, minus)
        if status in ("sin -=", "lambda", "ok ≈"):
            out.append((status, h))
        if h.owner == "?":
            out.append(("emisor sin resolver", h))
        if h.kind == "unknown":
            out.append(("sin clasificar", h))
    lines = set()
    for label, h in out:
        reason = KNOWN.get((h.cls, h.receiver, h.member))
        note = f" — revisado: {reason}" if reason else ""
        lines.add(f"- **{label}**: {h.cls} → `{h.receiver}.{h.member}` en {loc(h)}{note}")
    return sorted(lines)


TABLE = ["| Señal | Emisor | Suscriptor | Manejador | `+=` | `-=` | Estado |", "|---|---|---|---|---|---|---|"]


def render(s, connections, include_diagnostics):
    plus = [h for h in s.subs if h.op == "+"]
    minus = [h for h in s.subs if h.op == "-"]
    out = [HEADER]
    if include_diagnostics:
        out.append("> Generado con `--include-diagnostics`.\n")
    out.append("## Avisos\n")
    out.append("\n".join(warnings(s, plus, minus)) or "Ninguno.")
    out.append("\n## Eventos del proyecto\n")
    out.append("Eventos de C# y señales `[Signal]` declarados en el código del juego.\n")
    decls = sorted(((cls, name, d) for name, by in s.events.items() for cls, d in by.items()),
                   key=lambda x: (x[0], x[1]))
    for cls, name, d in decls:
        out.append(f"### `{cls}.{name}`{' (`[Signal]`)' if d.kind == 'signal' else ''}\n")
        out.append(f"Declarado en {loc(d)} · sistema {system_link(d.path)}\n")
        raises = [r for r in s.raises if r.member == name and r.owner == cls]
        out.append("Se lanza en: " + (", ".join(loc(r) for r in raises) if raises else "**ningún sitio**") + "\n")
        subs = [h for h in plus if h.member == name and h.owner == cls]
        if subs:
            out += ["| Suscriptor | Manejador | `+=` | `-=` | Estado |", "|---|---|---|---|---|"]
            out += sub_rows(subs, minus, False)
        else:
            out.append("Sin suscriptores desde código.")
        out.append("")
    sections = [
        ("Suscripciones sin emisor resuelto", "", [h for h in plus if h.owner == "?"]),
        ("Suscripciones sin clasificar",
         "Parecen suscripciones a algo que no es un evento del proyecto ni una señal conocida del motor. "
         "Si es una señal del motor, añádela a `GODOT_SIGNALS` en `godot/Tools/event_scan.py`; si no lo es, a `NOT_SIGNALS`.\n",
         [h for h in plus if h.kind == "unknown"]),
        ("Señales del motor conectadas desde código",
         "Señales de clases de Godot (`Pressed`, `Resized`…) y señales por nombre de plugins (`Connect(\"…\")`).\n",
         [h for h in plus if h.kind == "signal" and h.owner != "?"]),
    ]
    for title, intro, hits in sections:
        if hits:
            out += [f"## {title}\n"] + ([intro] if intro else []) + TABLE + sub_rows(hits, minus, True) + [""]
    out.append("## Conexiones hechas en el editor\n")
    out.append("Entradas `[connection]` de los `.tscn`: no hay `+=` en el código y el editor las desconecta solo.\n")
    if connections:
        out += ["| Escena | Señal | Desde | Hacia | Método |", "|---|---|---|---|---|"]
        out += [f"| `{sc}` | `{sig}` | `{src}` | `{dst}` | `{meth}` |" for sc, sig, src, dst, meth in connections]
    else:
        out.append("Ninguna.")
    return "\n".join(out).rstrip() + "\n"
