#!/usr/bin/env python3
"""Writes documentacion/Systems/eventos.md: who declares, raises and subscribes to
every C# event and code-connected Godot signal in godot/Game and godot/Core.

    python3 godot/Tools/event_map.py                # regenerate the doc
    python3 godot/Tools/event_map.py --check        # exit 1 if the doc is stale
    python3 godot/Tools/event_map.py --include-diagnostics --out /tmp/e.md
"""

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from event_scan import scan  # noqa: E402

GODOT = Path(__file__).resolve().parent.parent
REPO = GODOT.parent
DOC = REPO / "documentacion" / "Systems" / "eventos.md"
SYSTEM_DOCS = {
    "Cases": "cases", "Detective": "detective-communicator", "Inference": "inference",
    "Interrogation": "interrogation", "Lobby": "lobby", "Player": "player", "Prompts": "prompts",
    "Reconstruction": "reconstruction", "Shards": "shards", "Translation": "translation",
}

HEADER = """---
type: reference
project: G3MM4
status: maintained
summary: Mapa generado de los eventos de C# y las señales de Godot conectadas desde código — quién los declara, quién los lanza y quién se suscribe.
---

# Mapa de eventos

> [!warning] Archivo generado
> Lo escribe `python3 godot/Tools/event_map.py`; no se edita a mano. Hay que regenerarlo al
> añadir, quitar o mover un `event`, un `?.Invoke(` o un `+=`/`-=` (también si solo cambian
> las líneas). `python3 godot/Tools/event_map.py --check` sale con 1 si está desactualizado.

Los sistemas hablan entre sí con eventos de C# (`event Action<T>`), y la UI con señales de
Godot conectadas desde código (`Pressed += …`). Esta página responde a «cuando pasa X, ¿quién
reacciona?». El escáner es heurístico (expresiones regulares, no un compilador): resuelve la
clase del emisor por el tipo declarado de la variable en la misma clase, y marca con `?` lo que
no puede decidir. Quedan fuera los conductores de prueba de `Diagnostics/` (`--include-diagnostics`
los incluye).

Estado de cada `+=`:

- **ok**: hay un `-=` del mismo manejador (o sobre el mismo emisor) en la misma clase.
- **propio**: no hay `-=`, pero el emisor lo instancia el propio suscriptor y muere con él.
- **lambda**: se suscribe una lambda, que no se puede quitar. Solo es aceptable si el emisor muere antes o a la vez que el suscriptor.
- **sin -=**: falta el `-=`. Si el emisor vive más que el suscriptor (un autoload, un `CaseController` persistente), es una fuga y el manejador corre sobre un nodo liberado.
- **BUG -= lambda**: `x -= (…) => …` crea un delegado nuevo y no quita nada.

Las reglas de ciclo de vida (conectar en `_EnterTree`, desconectar en `_ExitTree`) están en
[[CONTRIBUTING]] y en `godot/PORTING.md`.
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
    for m in minuses:
        if m.cls == plus.cls and m.member == plus.member and not m.lambda_ and (
                m.handler == plus.handler or m.receiver == plus.receiver):
            return "ok", m
    return ("propio" if plus.instantiated else "sin -="), None


def sub_rows(subs, minuses, with_signal):
    rows = []
    for h in sorted(subs, key=lambda h: (h.path, h.line)):
        status, m = pair_status(h, minuses)
        handler = h.handler if len(h.handler) <= 40 else h.handler[:37] + "…"
        sig = f"`{h.member}` | {h.owner or '?'} | " if with_signal else ""
        rows.append(f"| {sig}{h.cls} | `{handler}` | {loc(h)} | {loc(m) if m else '—'} | {status} |")
    return rows


def render(s, include_diagnostics):
    plus = [h for h in s.subs if h.op == "+"]
    minus = [h for h in s.subs if h.op == "-"]
    out = [HEADER]
    if include_diagnostics:
        out.append("> Generado con `--include-diagnostics`.\n")
    out.append("## Avisos\n")
    warnings = [f"- **BUG -= lambda**: {h.cls}.{h.member} en {loc(h)}" for h in minus if h.lambda_]
    for h in plus:
        status, _ = pair_status(h, minus)
        if status in ("sin -=", "lambda"):
            warnings.append(f"- **{status}**: {h.cls} → `{h.receiver}.{h.member}` en {loc(h)}")
    warnings += [f"- **emisor sin resolver**: {h.cls} → `{h.receiver}.{h.member}` en {loc(h)}"
                 for h in plus if h.owner == "?"]
    out.append("\n".join(sorted(set(warnings))) if warnings else "Ninguno.")
    out.append("\n## Eventos de C#\n")
    decls = sorted(((cls, name, d) for name, by in s.events.items() for cls, d in by.items()),
                   key=lambda x: (x[0], x[1]))
    for cls, name, d in decls:
        out.append(f"### `{cls}.{name}`\n")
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
    unresolved = [h for h in plus if h.owner == "?"]
    if unresolved:
        out.append("## Suscripciones sin emisor resuelto\n")
        out += ["| Evento | Emisor | Suscriptor | Manejador | `+=` | `-=` | Estado |", "|---|---|---|---|---|---|---|"]
        out += sub_rows(unresolved, minus, True)
        out.append("")
    out.append("## Señales de Godot conectadas desde código\n")
    out.append("Señales del motor (`Pressed`, `Resized`…) y señales por nombre de plugins (`Connect(\"…\")`). "
               "Las conectadas en el editor (en los `.tscn`) no salen aquí.\n")
    signals = [h for h in plus if h.member not in s.events]
    out += ["| Señal | Emisor | Suscriptor | Manejador | `+=` | `-=` | Estado |", "|---|---|---|---|---|---|---|"]
    out += sub_rows(signals, minus, True)
    return "\n".join(out).rstrip() + "\n"


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--check", action="store_true", help="exit 1 if the committed doc is stale")
    ap.add_argument("--include-diagnostics", action="store_true", help="also scan Diagnostics/ test drivers")
    ap.add_argument("--out", type=Path, default=DOC, help="output file (default: %(default)s)")
    args = ap.parse_args()
    text = render(scan(GODOT, ["Game", "Core"], args.include_diagnostics), args.include_diagnostics)
    if args.check:
        current = args.out.read_text(encoding="utf-8") if args.out.exists() else ""
        if current != text:
            print(f"{args.out} is stale: run python3 godot/Tools/event_map.py", file=sys.stderr)
            return 1
        return 0
    args.out.write_text(text, encoding="utf-8")
    print(f"wrote {args.out.relative_to(REPO) if args.out.is_relative_to(REPO) else args.out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
