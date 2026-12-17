"""C# text helpers for event_scan.py, plus the editor connections stored in .tscn files."""

import re

CLASS_RE = re.compile(r"\b(?:class|struct|interface)\s+(\w+)(?:\s*<[^>{]*>)?(?:\s*:\s*([\w.<>, ]+?))?\s*(?:where\b|\{|$)")
ELEMENT_RE = re.compile(r"^(?:I?(?:List|ReadOnlyList|Collection|Enumerable|ReadOnlyCollection)|Array|HashSet)<(\w+)>$|^(\w+)\[\]$")
CONNECTION_RE = re.compile(r'^\[connection signal="(\w+)" from="([^"]*)" to="([^"]*)" method="(\w+)"', re.M)


def strip_comment(line):
    in_str = False
    for i, c in enumerate(line):
        if c == '"' and (i == 0 or line[i - 1] != "\\"):
            in_str = not in_str
        elif not in_str and line.startswith("//", i):
            return line[:i]
    return line


def join_continuations(lines):
    """A `+=`/`-=` whose right side is on the next line is moved onto the first line."""
    out = list(lines)
    for i in range(len(out) - 1):
        if out[i].rstrip().endswith(("+=", "-=")):
            out[i] = out[i].rstrip() + " " + out[i + 1].strip()
            out[i + 1] = ""
    return out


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


def call_args(line, start):
    """Splits the arguments of the call whose '(' is at line[start - 1], up to its ')'."""
    depth, args, cur = 1, [], ""
    for c in line[start:]:
        depth += (c in "([{") - (c in ")]}")
        if depth == 0:
            break
        if c == "," and depth == 1:
            args.append(cur)
            cur = ""
        else:
            cur += c
    return args + [cur]




def scene_connections(godot, include_tests=False):
    """[connection] entries the editor wrote into the scenes: (scene, signal, from, to, method)."""
    out = []
    for p in sorted((godot / "Scenes").rglob("*.tscn")):
        if not include_tests and "Test" in p.relative_to(godot / "Scenes").parts[:1]:
            continue
        for m in CONNECTION_RE.finditer(p.read_text(encoding="utf-8")):
            out.append((p.relative_to(godot.parent).as_posix(),) + m.groups())
    return out
