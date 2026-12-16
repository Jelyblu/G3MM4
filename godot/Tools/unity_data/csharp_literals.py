"""Evaluates the literal C# expressions the Unity seeders keep their data in.

Covers what the seeder data files use: string literals joined with '+',
numbers (0.15f), true/false, null, enum members (NPCRole.Witness, kept as the
dotted name), `new X { A = ..., }` object initializers (-> dict),
`new[] { ... }` / `new T[] { ... }` / bare `{ ... }` arrays (-> list),
`new T[0]` (-> []) and tuples `( ... )` (-> tuple).
"""
import re

_ESCAPES = {"n": "\n", "t": "\t", "r": "\r", "0": "\0", '"': '"', "'": "'", "\\": "\\"}
_TOKEN = re.compile(r"""
    (?P<ws>\s+|//[^\n]*|/\*.*?\*/)
  | (?P<verbatim>@"(?:[^"]|"")*")
  | (?P<string>"(?:[^"\\\n]|\\.)*")
  | (?P<number>-?\d+(?:\.\d+)?[fFdDmM]?)
  | (?P<name>[A-Za-z_][A-Za-z_0-9]*(?:\.[A-Za-z_][A-Za-z_0-9]*)*)
  | (?P<punct>[{}()\[\],=+;:<>])
""", re.X | re.S)


def tokenize(src):
    pos, out = 0, []
    while pos < len(src):
        m = _TOKEN.match(src, pos)
        if not m:
            raise SyntaxError(f"unexpected C# text: {src[pos:pos + 40]!r}")
        pos = m.end()
        kind = m.lastgroup
        if kind != "ws":
            out.append((kind, m.group()))
    return out


def _unescape(lit):
    body, out, i = lit[1:-1], [], 0
    while i < len(body):
        c = body[i]
        if c != "\\":
            out.append(c)
            i += 1
            continue
        nxt = body[i + 1]
        if nxt == "u":
            out.append(chr(int(body[i + 2:i + 6], 16)))
            i += 6
        else:
            out.append(_ESCAPES[nxt])
            i += 2
    return "".join(out)


class _Parser:
    def __init__(self, tokens, consts=None):
        self.t, self.i = tokens, 0
        self.consts = consts or {}

    def peek(self, k=0):
        return self.t[self.i + k] if self.i + k < len(self.t) else (None, None)

    def take(self, text=None):
        tok = self.t[self.i]
        if text is not None and tok[1] != text:
            raise SyntaxError(f"expected {text!r}, got {tok[1]!r}")
        self.i += 1
        return tok

    def expr(self):
        value = self.atom()
        while self.peek()[1] == "+":
            self.take("+")
            value = value + self.atom()
        return value

    def atom(self):
        kind, text = self.peek()
        if kind == "string":
            self.take()
            return _unescape(text)
        if kind == "verbatim":
            self.take()
            return text[2:-1].replace('""', '"')
        if kind == "number":
            self.take()
            body = text.rstrip("fFdDmM")
            return float(body) if ("." in body or text[-1] in "fFdDmM") else int(body)
        if text == "(":
            self.take("(")
            if self.peek()[1] == "int" and self.peek(1)[1] == ")":  # (int)Enum.Member cast
                self.take(); self.take(")")
                return self.atom()
            items = self.items(")")
            return tuple(items)
        if text == "{":
            self.take("{")
            return self.items("}")
        if text == "new":
            return self.new()
        if kind == "name":
            self.take()
            if text in self.consts:
                return self.consts[text]
            return {"true": True, "false": False, "null": None}.get(text, text)
        raise SyntaxError(f"unexpected token {text!r}")

    def new(self):
        self.take("new")
        type_name = None
        if self.peek()[0] == "name":
            type_name = self.take()[1]
        if self.peek()[1] == "[":
            self.take("[")
            if self.peek()[0] == "number":  # new string[0]
                size = int(self.take()[1])
                self.take("]")
                if size:
                    raise SyntaxError("only empty sized arrays are supported")
                return []
            self.take("]")
            self.take("{")
            return self.items("}")
        self.take("{")
        fields = {}
        while self.peek()[1] != "}":
            name = self.take()[1]
            self.take("=")
            fields[name] = self.expr()
            if self.peek()[1] == ",":
                self.take(",")
        self.take("}")
        fields["__type__"] = type_name
        return fields

    def items(self, close):
        out = []
        while self.peek()[1] != close:
            out.append(self.expr())
            if self.peek()[1] == ",":
                self.take(",")
        self.take(close)
        return out


def evaluate(src, consts=None):
    """Value of the first C# expression in `src` (trailing text ignored).
    Names found in `consts` are replaced by their values."""
    return _Parser(tokenize_prefix(src), consts).expr()


def tokenize_prefix(src):
    # Stop at the first ';' outside brackets so the rest of the file is never tokenized.
    depth, in_str, i = 0, False, 0
    while i < len(src):
        c = src[i]
        if in_str:
            if c == "\\":
                i += 1
            elif c == '"':
                in_str = False
        elif c == '"':
            in_str = True
        elif c in "({[":
            depth += 1
        elif c in ")}]":
            depth -= 1
        elif c == ";" and depth == 0:
            return tokenize(src[:i])
        i += 1
    return tokenize(src)


def after(src, anchor, consts=None, start=0):
    """Expression right after the first occurrence of `anchor` at or after `start`."""
    idx = src.find(anchor, start)
    if idx < 0:
        raise KeyError(anchor)
    return evaluate(src[idx + len(anchor):], consts)


def string_consts(src, consts=None):
    """Every `const string NAME = expr;` in the file, evaluated in order."""
    consts = dict(consts or {})
    for m in re.finditer(r"const\s+string\s+(\w+)\s*=", src):
        consts[m.group(1)] = evaluate(src[m.end():], consts)
    return consts
