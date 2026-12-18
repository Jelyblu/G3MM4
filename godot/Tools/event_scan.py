"""Regex scanner behind event_map.py: finds C# events, [Signal] delegates, their raises
and the +=/-=/Connect subscriptions in godot/Game, godot/Core and godot/addons.

It is a heuristic, not a C# parser. Receivers are typed from declarations anywhere in
the same class, so a name reused for different types in two methods can resolve to the
wrong one. Only `//` comments are stripped; block comments, raw strings and braces inside
string literals are not handled (none of them matter in the code today). Raises are only
`Name?.Invoke(` / `Name.Invoke(` and `EmitSignal(SignalName.Name`."""

import re
from dataclasses import dataclass, field

from event_cs import call_args, class_spans, element_type, join_continuations, strip_comment

# Engine signals the game subscribes to. Anything else that looks like a subscription
# (PascalCase member, handler-shaped right side) is reported as unclassified rather
# than dropped, so a new `BodyEntered +=` shows up as a warning until it is listed here.
GODOT_SIGNALS = {
    "AnimationFinished", "AnimationLooped", "AreaEntered", "AreaExited", "BodyEntered",
    "BodyExited", "Canceled", "Changed", "Confirmed", "Draw", "EditingToggled", "Finished", "FocusEntered",
    "FocusExited", "GuiFocusChanged", "GuiInput", "IdPressed", "InputEvent", "ItemActivated", "ItemRectChanged", "ItemSelected",
    "MinimumSizeChanged", "MouseEntered", "MouseExited", "Pressed", "Ready", "Resized", "SizeChanged", "SortChildren",
    "TextChanged", "TextSubmitted", "Timeout", "Toggled", "TreeEntered", "TreeExited",
    "TreeExiting", "ValueChanged", "VisibilityChanged",
}
# Engine properties that take `+=` with an identifier on the right (`Label.Text += token`).
NOT_SIGNALS = {"Text", "X", "Y", "Z", "Position", "GlobalPosition", "Rotation", "Scale", "Value",
               "VolumeDb", "Modulate", "SelfModulate", "Size", "Offset", "Frame", "Zoom"}

EVENT_RE = re.compile(r"(?<![@\w])event\s+([\w.<>, \[\]?]+?)\s+(\w+)\s*[;{=]")
SIGNAL_RE = re.compile(r"\bdelegate\s+void\s+(\w+)EventHandler\s*\(")
RAISE_RE = re.compile(r"\b(\w+)\s*\??\.Invoke\s*\(|\bEmitSignal\s*\(\s*(?:\w+\.)?SignalName\.(\w+)")
SUB_RE = re.compile(r"((?:[\w\[\]]+(?:\(\))?\s*\.\s*)*)(\w+)\s*([+-])=\s*([^;]+)")
HANDLER_RE = re.compile(r"^(?:[\w.]+(?:\[[^\]]*\])?|.*=>.*|Callable\.From.*|new\s+\w+.*)$")
CONNECT_RE = re.compile(r"(?:([\w.]+)\s*\.\s*)?\b(Connect|Disconnect)\s*\(")
SIGNAL_ARG_RE = re.compile(r'^\s*(?:"(\w+)"|(?:[\w.]+\.)?SignalName\.(\w+)|new\s+StringName\(\s*"(\w+)"\s*\))\s*$')
TYPE_DECL_RE = re.compile(r"\b([A-Z]\w*(?:<[\w<>, .]+>)?(?:\[\])?)\??\s+(@?\w+)\s*(?=[;=,){]|=>)")
VAR_RE = re.compile(r"\bvar\s+(\w+)\s*=\s*(?:new\s+(\w+)\b|[^;]*?(?:Instantiate|GetNode|GetNodeOrNull)<(\w+)>|[^;]*?\bas\s+(\w+)\b)")
FOREACH_RE = re.compile(r"\bforeach\s*\(\s*(?:var|(\w+))\s+(\w+)\s+in\s+([\w.]+)")
INSTANTIATED_RE = re.compile(r"\bvar\s+(\w+)\s*=\s*[^;]*?\.Instantiate<")


@dataclass
class Hit:
    path: str          # repo-relative
    line: int
    cls: str
    member: str = ""   # event / signal name
    receiver: str = ""
    owner: str = ""    # declaring type; "" unknown engine emitter, "?" ambiguous project event
    op: str = ""       # "+", "-", "raise", "decl"
    handler: str = ""
    lambda_: bool = False
    instantiated: bool = False
    kind: str = ""     # "event" (project), "signal" (engine), "unknown"


@dataclass
class Scan:
    events: dict = field(default_factory=dict)      # name -> {class: Hit}
    raises: list = field(default_factory=list)
    subs: list = field(default_factory=list)
    bases: dict = field(default_factory=dict)       # class -> base class name
    types: dict = field(default_factory=dict)       # class -> {var: type}
    instantiated: dict = field(default_factory=dict)  # class -> {var}


def scan(root, dirs, include_diagnostics=False):
    s = Scan()
    parsed = []
    for d in dirs:
        for p in sorted((root / d).rglob("*.cs")):
            if not include_diagnostics and "Diagnostics" in p.parts:
                continue
            lines = join_continuations(strip_comment(l) for l in p.read_text(encoding="utf-8").splitlines())
            owners, decls = class_spans(lines)
            rel = p.relative_to(root.parent).as_posix()
            parsed.append((rel, lines, owners))
            for cls, base in decls:
                if base:
                    s.bases.setdefault(cls, base)
            for i, line in enumerate(lines):
                collect_declarations(s, rel, i, line, owners[i], lines[i - 1] if i else "")
    for rel, lines, owners in parsed:
        for i, line in enumerate(lines):
            cls = owners[i]
            for m in RAISE_RE.finditer(line):
                name = m.group(1) or m.group(2)
                owner = own_event_owner(s, cls, name)
                if owner:
                    s.raises.append(Hit(rel, i + 1, cls, name, owner=owner, op="raise"))
            collect_connects(s, rel, i, line, cls)
            collect_subs(s, rel, i, line, cls)
    return s


def collect_declarations(s, rel, i, line, cls, previous):
    types = s.types.setdefault(cls, {})
    for m in EVENT_RE.finditer(line):
        s.events.setdefault(m.group(2), {})[cls] = Hit(rel, i + 1, cls, m.group(2), op="decl")
    m = SIGNAL_RE.search(line)
    if m and "[Signal]" in previous + line:
        s.events.setdefault(m.group(1), {})[cls] = Hit(rel, i + 1, cls, m.group(1), op="decl", kind="signal")
    for m in TYPE_DECL_RE.finditer(line):
        if m.group(1) not in ("return", "new"):
            types.setdefault(m.group(2), m.group(1))
    for m in VAR_RE.finditer(line):
        t = m.group(2) or m.group(3) or m.group(4)
        if t:
            types.setdefault(m.group(1), t)
    for m in FOREACH_RE.finditer(line):
        t = m.group(1) or element_type(types.get(m.group(3).split(".")[-1]))
        if t:
            types.setdefault(m.group(2), t)
    for m in INSTANTIATED_RE.finditer(line):
        s.instantiated.setdefault(cls, set()).add(m.group(1))


def own_event_owner(s, cls, name):
    """The class (cls or a base) that declares event `name`, if any."""
    seen = set()
    while cls and cls not in seen:
        seen.add(cls)
        if cls in s.events.get(name, {}):
            return cls
        cls = s.bases.get(cls)
    return ""


def collect_connects(s, rel, i, line, cls):
    for m in CONNECT_RE.finditer(line):
        args = call_args(line, m.end())
        if len(args) < 2:
            continue
        sig = SIGNAL_ARG_RE.match(args[0])
        name = next((g for g in sig.groups() if g), "") if sig else "(expr)"
        handler = ",".join(args[1:]).strip()
        hit = Hit(rel, i + 1, cls, name, m.group(1) or "this", "", "+" if m.group(2) == "Connect" else "-",
                  handler, lambda_="=>" in handler)
        hit.owner = resolve_owner(s, cls, hit.receiver, name)
        hit.kind = "event" if hit.owner in s.events.get(name, {}) or hit.owner == "?" else "signal"
        s.subs.append(hit)


def collect_subs(s, rel, i, line, cls):
    for m in SUB_RE.finditer(line):
        member, op, rhs = m.group(2), m.group(3), m.group(4).strip()
        if member in s.events:
            kind = "event"
        elif member in GODOT_SIGNALS:
            kind = "signal"
        elif member[0].isupper() and member not in NOT_SIGNALS and HANDLER_RE.match(rhs):
            kind = "unknown"
        else:
            continue
        receiver = re.sub(r"\s+", "", m.group(1)).rstrip(".") or "this"
        if receiver == "this" and line[:m.start()].rstrip().endswith(")."):
            receiver = "(expr)"
        hit = Hit(rel, i + 1, cls, member, receiver, "", op, rhs, lambda_="=>" in rhs, kind=kind)
        hit.owner = resolve_owner(s, cls, receiver, member)
        if kind == "event" and hit.owner not in s.events[member] and hit.owner != "?":
            hit.kind = "signal"
        hit.instantiated = receiver.split(".")[-1].split("[")[0] in s.instantiated.get(cls, set())
        s.subs.append(hit)


def resolve_owner(s, cls, receiver, member):
    declared = s.events.get(member, {})
    if receiver == "this":
        own = own_event_owner(s, cls, member)
        return own or (s.bases.get(cls, "") if not declared or member in GODOT_SIGNALS else "?")
    last = receiver.split(".")[-1]
    if last.endswith("]"):
        t = element_type(s.types.get(cls, {}).get(last.split("[")[0], ""))
    elif last.endswith("()") or last == "(expr)":
        t = {"GetViewport()": "Viewport"}.get(last, "")
    elif receiver.endswith(".Active"):
        t = receiver.split(".")[-2]
    else:
        t = s.types.get(cls, {}).get(last, "")
    t = (t or "").split("<")[0]
    if not declared:
        return t
    cur, seen = t, set()
    while cur and cur not in seen:
        seen.add(cur)
        if cur in declared:
            return cur
        cur = s.bases.get(cur)
    if member in GODOT_SIGNALS:
        return t or "?"  # an engine signal, or unknown: never guess the project event of that name
    return next(iter(declared)) if len(declared) == 1 else "?"
