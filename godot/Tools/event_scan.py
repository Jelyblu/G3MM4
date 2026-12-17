"""Regex scanner behind event_map.py: finds C# event declarations, raises and
subscriptions in godot/Game and godot/Core. It is a heuristic, not a C# parser:
receivers are typed from declarations anywhere in the same class, so a name
reused for different types in two methods can resolve to the wrong one."""

import re
from dataclasses import dataclass, field
from pathlib import Path

# Godot signals (C# events of engine classes) the game subscribes to. Project
# events are discovered from the source; engine ones have to be listed because
# `Label.Text += token` looks exactly like a subscription.
GODOT_SIGNALS = {
    "AnimationFinished", "AnimationLooped", "Changed", "Draw", "Finished", "FocusEntered",
    "FocusExited", "GuiInput", "ItemRectChanged", "MouseEntered", "MouseExited", "Pressed",
    "Ready", "Resized", "SizeChanged", "SortChildren", "TextChanged", "TextSubmitted",
    "Timeout", "Toggled", "TreeEntered", "TreeExited", "TreeExiting", "ValueChanged",
    "VisibilityChanged",
}

CLASS_RE = re.compile(r"\b(?:class|struct|interface)\s+(\w+)(?:\s*<[^>{]*>)?(?:\s*:\s*([\w.<>, ]+?))?\s*(?:where\b|\{|$)")
EVENT_RE = re.compile(r"(?<![@\w])event\s+([\w.<>, \[\]?]+?)\s+(\w+)\s*[;{=]")
RAISE_RE = re.compile(r"\b(\w+)\s*\??\.Invoke\s*\(")
SUB_RE = re.compile(r"((?:[\w\[\]]+(?:\(\))?\s*\.\s*)*)(\w+)\s*([+-])=\s*([^;]+)")
CONNECT_RE = re.compile(r"(?:([\w.]+)\s*\.\s*)?(Connect|Disconnect)\s*\(\s*\"(\w+)\"\s*,\s*([^)]+)\)")
TYPE_DECL_RE = re.compile(r"\b([A-Z]\w*(?:<[\w<>, .]+>)?(?:\[\])?)\??\s+(@?\w+)\s*(?=[;=,){]|=>)")
VAR_RE = re.compile(r"\bvar\s+(\w+)\s*=\s*(?:new\s+(\w+)\b|[^;]*?(?:Instantiate|GetNode|GetNodeOrNull)<(\w+)>|[^;]*?\bas\s+(\w+)\b)")
FOREACH_RE = re.compile(r"\bforeach\s*\(\s*(?:var|(\w+))\s+(\w+)\s+in\s+([\w.]+)")
INSTANTIATED_RE = re.compile(r"\bvar\s+(\w+)\s*=\s*[^;]*?\.Instantiate<")
ELEMENT_RE = re.compile(r"^(?:I?(?:List|ReadOnlyList|Collection|Enumerable|ReadOnlyCollection)|Array|HashSet)<(\w+)>$|^(\w+)\[\]$")


@dataclass
class Hit:
    path: str          # repo-relative
    line: int
    cls: str
    member: str = ""   # event / signal name
    receiver: str = ""
    owner: str = ""    # resolved declaring type, "" if unknown
    op: str = ""       # "+", "-", "raise", "decl"
    handler: str = ""
    lambda_: bool = False
    instantiated: bool = False


@dataclass
class Scan:
    events: dict = field(default_factory=dict)      # name -> {class: Hit}
    raises: list = field(default_factory=list)
    subs: list = field(default_factory=list)
    bases: dict = field(default_factory=dict)       # class -> base class name
    types: dict = field(default_factory=dict)       # class -> {var: type}
    instantiated: dict = field(default_factory=dict)  # class -> {var}


def strip_comment(line):
    out, in_str, i = [], False, 0
    while i < len(line):
        c = line[i]
        if c == '"' and (i == 0 or line[i - 1] != "\\"):
            in_str = not in_str
        if not in_str and line.startswith("//", i):
            break
        out.append(c)
        i += 1
    return "".join(out)


def element_type(t):
    m = ELEMENT_RE.match(t or "")
    return (m.group(1) or m.group(2)) if m else t


def class_spans(lines):
    """Returns (owning class per line, [(class, base)]), following braces so code
    after a nested type's closing brace goes back to the outer class."""
    owners, decls, stack, pending, depth = [], [], [], None, 0
    for line in lines:
        m = CLASS_RE.search(line)
        if m:
            base = (m.group(2) or "").split(",")[0].strip().split("<")[0]
            decls.append((m.group(1), base))
            pending = m.group(1)
        owners.append(pending or (stack[-1][0] if stack else ""))
        for c in line:
            if c == "{":
                depth += 1
                if pending:
                    stack.append((pending, depth))
                    pending = None
            elif c == "}":
                if stack and stack[-1][1] == depth:
                    stack.pop()
                depth -= 1
    return owners, decls


def scan(root, dirs, include_diagnostics=False):
    s = Scan()
    files = []
    for d in dirs:
        for p in sorted((root / d).rglob("*.cs")):
            if not include_diagnostics and "Diagnostics" in p.parts:
                continue
            files.append(p)
    parsed = []
    for p in files:
        lines = [strip_comment(l) for l in p.read_text(encoding="utf-8").splitlines()]
        owners, decls = class_spans(lines)
        rel = p.relative_to(root.parent).as_posix()
        parsed.append((rel, lines, owners))
        for cls, base in decls:
            if base:
                s.bases.setdefault(cls, base)
        for i, line in enumerate(lines):
            cls = owners[i]
            types = s.types.setdefault(cls, {})
            for m in EVENT_RE.finditer(line):
                s.events.setdefault(m.group(2), {})[cls] = Hit(rel, i + 1, cls, m.group(2), op="decl")
            for m in TYPE_DECL_RE.finditer(line):
                if m.group(1) not in ("return", "new"):
                    types.setdefault(m.group(2), m.group(1))
            for m in VAR_RE.finditer(line):
                types.setdefault(m.group(1), m.group(2) or m.group(3) or m.group(4))
            for m in FOREACH_RE.finditer(line):
                coll = types.get(m.group(3).split(".")[-1])
                types.setdefault(m.group(2), m.group(1) or element_type(coll))
            for m in INSTANTIATED_RE.finditer(line):
                s.instantiated.setdefault(cls, set()).add(m.group(1))
    for rel, lines, owners in parsed:
        for i, line in enumerate(lines):
            cls = owners[i]
            for m in RAISE_RE.finditer(line):
                owner = own_event_owner(s, cls, m.group(1))
                if owner:
                    s.raises.append(Hit(rel, i + 1, cls, m.group(1), owner=owner, op="raise"))
            collect_subs(s, rel, i, line, cls)
    return s


def own_event_owner(s, cls, name):
    """The class (cls or a base) that declares event `name`, if any."""
    seen = set()
    while cls and cls not in seen:
        seen.add(cls)
        if cls in s.events.get(name, {}):
            return cls
        cls = s.bases.get(cls)
    return ""


def collect_subs(s, rel, i, line, cls):
    for m in CONNECT_RE.finditer(line):
        op = "+" if m.group(2) == "Connect" else "-"
        s.subs.append(Hit(rel, i + 1, cls, m.group(3), (m.group(1) or "this"), "", op, m.group(4).strip()))
    for m in SUB_RE.finditer(line):
        member, op, rhs = m.group(2), m.group(3), m.group(4).strip()
        if member not in s.events and member not in GODOT_SIGNALS:
            continue
        receiver = re.sub(r"\s+", "", m.group(1)).rstrip(".") or "this"
        if receiver == "this" and line[:m.start()].rstrip().endswith(")."):
            receiver = "(expr)"
        hit = Hit(rel, i + 1, cls, member, receiver, "", op, rhs, lambda_="=>" in rhs)
        hit.owner = resolve_owner(s, cls, receiver, member)
        last = receiver.split(".")[-1].split("[")[0]
        hit.instantiated = last in s.instantiated.get(cls, set())
        s.subs.append(hit)


def resolve_owner(s, cls, receiver, member):
    declared = s.events.get(member, {})
    if receiver == "this":
        return own_event_owner(s, cls, member) or ("?" if declared else s.bases.get(cls, ""))
    last = receiver.split(".")[-1]
    if last.endswith("]"):
        t = element_type(s.types.get(cls, {}).get(last.split("[")[0], ""))
    elif last.endswith("()"):
        t = {"GetViewport()": "Viewport"}.get(last, "")
    elif receiver.endswith(".Active"):
        t = receiver.split(".")[-2]
    else:
        t = s.types.get(cls, {}).get(last, "")
    t = (t or "").split("<")[0]
    if declared:
        cur, seen = t, set()
        while cur and cur not in seen:
            seen.add(cur)
            if cur in declared:
                return cur
            cur = s.bases.get(cur)
        return next(iter(declared)) if len(declared) == 1 else "?"
    return t
