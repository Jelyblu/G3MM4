#!/usr/bin/env python3
"""Writes documentacion/Systems/eventos.md: who declares, raises and subscribes to
every C# event, [Signal] and Godot signal connection in godot/Game, godot/Core, godot/addons and
the scenes' editor connections.

    python3 godot/Tools/event_map.py                # regenerate the doc
    python3 godot/Tools/event_map.py --check        # exit 1 if its structure is stale
    python3 godot/Tools/event_map.py --include-diagnostics --out /tmp/e.md
    python3 godot/Tools/event_map_test.py           # the scanner's own tests
"""

import argparse
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from event_cs import scene_connections  # noqa: E402
from event_render import render  # noqa: E402
from event_scan import scan  # noqa: E402

GODOT = Path(__file__).resolve().parent.parent
REPO = GODOT.parent
DOC = REPO / "documentacion" / "Systems" / "eventos.md"
LINE_RE = re.compile(r"(\.(?:cs|tscn)):\d+")


def build(godot, include_diagnostics=False):
    s = scan(godot, ["Game", "Core", "addons"], include_diagnostics)
    return render(s, scene_connections(godot, include_diagnostics), include_diagnostics)


def same_structure(a, b):
    """Line numbers shift on every edit above an event; only a change of what is mapped counts."""
    return LINE_RE.sub(r"\1:N", a) == LINE_RE.sub(r"\1:N", b)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--check", action="store_true", help="exit 1 if the committed doc's structure is stale")
    ap.add_argument("--include-diagnostics", action="store_true",
                    help="also scan Diagnostics/ and Scenes/Test/ (needs --out)")
    ap.add_argument("--out", type=Path, help=f"output file (default: {DOC.relative_to(REPO)})")
    args = ap.parse_args()
    if args.include_diagnostics and args.out is None:
        ap.error("--include-diagnostics needs --out: the committed doc maps the game without test drivers")
    out = args.out or DOC
    text = build(GODOT, args.include_diagnostics)
    if args.check:
        current = out.read_text(encoding="utf-8") if out.exists() else ""
        if not same_structure(current, text):
            print(f"{out} is stale: run python3 godot/Tools/event_map.py", file=sys.stderr)
            return 1
        if current != text:
            print(f"{out}: only line numbers moved; regenerate when convenient", file=sys.stderr)
        return 0
    out.write_text(text, encoding="utf-8", newline="\n")
    print(f"wrote {out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
