"""Lee los capítulos de la novela y los deja limpios para el PDF y para la voz."""
import re, glob, os

CAPS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Capitulos")
TITULO_LIBRO = "G3MM4"


def capitulos():
    """[(numero, titulo, antetitulo_md, cuerpo_md)] en orden, sin enlaces de Obsidian."""
    out = []
    for f in sorted(glob.glob(os.path.join(CAPS, "[0-9][0-9]_*.md"))):
        t = open(f, encoding="utf-8").read()
        fm, cuerpo = re.match(r"---\n(.*?)\n---\n(.*)", t, re.S).groups()
        num = int(re.search(r"^capitulo:\s*(\d+)", fm, re.M).group(1))
        tit = re.search(r"^titulo:\s*(.+)$", fm, re.M).group(1).strip()
        cuerpo = sin_enlaces(cuerpo)
        # Lo que va antes del título (acto, caso) se queda como antetítulo; el título lo ponemos nosotros.
        pre, _, cuerpo = cuerpo.partition(re.search(r"^# .*$", cuerpo, re.M).group(0))
        out.append((num, tit, pre.strip(), cuerpo.strip()))
    return out


def sin_enlaces(s):
    s = re.sub(r"\[\[[^\]|]*?\\?\|([^\]]*)\]\]", r"\1", s)
    s = re.sub(r"\[\[([^\]]*/)?([^\]/]*)\]\]", lambda m: m.group(2).replace("_", " "), s)
    return s


def nombre_cap(num, tit):
    return f"Prólogo · {tit}" if num == 0 else f"{num} · {tit}"


def parrafos(md):
    """Bloques del markdown: ('h2'|'h3'|'corte'|'p', texto), con las líneas de cada párrafo unidas."""
    bloques, actual = [], []
    def cerrar():
        if actual:
            bloques.append(("p", " ".join(x.strip() for x in actual)))
            actual.clear()
    for linea in md.split("\n"):
        l = linea.rstrip()
        if not l.strip():
            cerrar()
        elif re.fullmatch(r"\s*(---|\*\*\*)\s*", l):
            cerrar(); bloques.append(("corte", ""))
        elif l.startswith("### "):
            cerrar(); bloques.append(("h3", l[4:].strip()))
        elif l.startswith("## "):
            cerrar(); bloques.append(("h2", l[3:].strip()))
        else:
            actual.append(l)
    cerrar()
    return bloques


# ---- Normalización para la voz -------------------------------------------------

_NUM = {"0": "cero", "1": "uno", "2": "dos", "3": "tres", "4": "cuatro", "5": "cinco",
        "6": "seis", "7": "siete", "8": "ocho", "9": "nueve"}
_SIGLAS = {"G3MM4": "Gemma", "ASH-0": "Ash cero", "ORI-8": "Ori ocho", "ORI-6": "Ori seis",
           "SILENCE_ALL": "Silence all"}


def _mayus(m):
    w = m.group(0)
    return w.capitalize() if len(w) > 1 else w


def para_voz(s):
    s = re.sub(r"[*_]{1,3}(?=\S)|(?<=\S)[*_]{1,3}", "", s.replace("SILENCE_ALL", "SILENCEALL"))
    s = s.replace("SILENCEALL", "SILENCE_ALL")
    for k, v in _SIGLAS.items():
        s = s.replace(k, v)
    s = re.sub(r"▒[▒\s.,;:]*", "… ", s)              # Ancestral que ella no entiende: un silencio
    s = re.sub(r"[▶■]\s*", "", s)
    s = re.sub(r"\bCASO 0?(\d)\b", lambda m: "Caso " + _NUM[m.group(1)], s)
    s = re.sub(r"(?<=[A-Za-z])-(\d)\b", lambda m: " " + _NUM[m.group(1)], s)   # Aegis-7, Ori-6
    s = re.sub(r"(\d{1,2}):(\d{2})", r"\1 \2", s)    # horas
    s = re.sub(r"\b[A-ZÁÉÍÓÚÑ]{2,}\b", _mayus, s)    # rótulos en mayúsculas: que no los deletree
    s = s.replace("·", ".").replace("«", "").replace("»", "")
    s = re.sub(r"\s+", " ", s)
    return s.strip()
