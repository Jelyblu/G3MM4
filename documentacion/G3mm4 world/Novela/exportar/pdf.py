"""Monta la novela en un PDF de tamaño libro (A5).

    uv run --with weasyprint --with markdown pdf.py SALIDA.pdf
"""
import re, sys, html
import markdown
from weasyprint import HTML
import texto

CSS = """
@page { size: A5; margin: 20mm 17mm 22mm 17mm;
  @bottom-center { content: counter(page); font: 9pt 'Noto Serif'; color: #555; }
  @top-center { content: string(cap); font: italic 8.5pt 'Noto Serif'; color: #777; } }
@page :blank { @top-center { content: none } @bottom-center { content: none } }
@page portada { margin: 0; @top-center { content: none } @bottom-center { content: none } }
@page inicio { @top-center { content: none } }
html { font-family: 'Noto Serif', 'DejaVu Sans', serif; font-size: 10.2pt; line-height: 1.45;
  hyphens: auto; text-align: justify; color: #111; }
.portada { page: portada; height: 210mm; background: #0d0f14; color: #e8e2d0; text-align: center;
  display: flex; flex-direction: column; justify-content: center; }
.portada h1 { font-size: 46pt; letter-spacing: .18em; margin: 0; font-weight: 700; }
.portada .sub { font-size: 11pt; letter-spacing: .3em; margin-top: 8mm; color: #8fd3d0; }
.portada .pie { font-size: 8.5pt; margin-top: 60mm; color: #888; }
.indice { page: inicio; break-before: page; }
.indice h2 { text-align: center; font-size: 13pt; letter-spacing: .2em; margin-bottom: 8mm; }
.indice a { display: block; color: inherit; text-decoration: none; margin: 1.2mm 0; }
.indice a::after { content: leader('.') target-counter(attr(href), page); }
.indice .caso { font-size: 8pt; letter-spacing: .15em; color: #666; margin: 4mm 0 1mm; text-align: left; }
section.cap { break-before: right; }
.ante { page: inicio; text-align: center; font-size: 8.5pt; letter-spacing: .2em; color: #555;
  margin-top: 18mm; }
.ante p { margin: 1mm 0; text-indent: 0; }
h1.titulo { page: inicio; string-set: cap attr(data-cap); text-align: center; font-weight: 400;
  font-size: 17pt; margin: 6mm 0 14mm; }
section.cap:not(:has(.ante)) h1.titulo { margin-top: 30mm; }
.num { display: block; font-size: 10pt; letter-spacing: .3em; color: #777; margin-bottom: 3mm; }
p { margin: 0; text-indent: 1.3em; orphans: 2; widows: 2; }
h2 + p, hr + p, .corte + p, h3 + p, section > p:first-of-type { text-indent: 0; }
hr { border: 0; text-align: center; margin: 4mm 0; height: auto; }
hr::after { content: '⁂'; color: #666; }
h2 { font-size: 10.5pt; font-style: italic; font-weight: 400; text-align: center; margin: 6mm 0 3mm; }
h3 { font-size: 8.5pt; letter-spacing: .2em; font-weight: 400; text-align: center; margin: 8mm 0 3mm; color: #555; }
"""


def md(s):
    return markdown.markdown(s, extensions=["sane_lists"])


def main(salida):
    caps = texto.capitulos()
    indice, cuerpo = [], []
    for num, tit, pre, body in caps:
        ancla = f"cap{num}"
        for m in re.findall(r"^#{2,3} (.+)$", pre, re.M):
            indice.append(f'<div class="caso">{html.escape(re.sub(r"[▶■]\s*", "", m))}</div>')
        indice.append(f'<a href="#{ancla}">{html.escape(texto.nombre_cap(num, tit))}</a>')
        body = re.sub(r"\A(\s*---\s*\n)+", "", body)
        num_txt = "Prólogo" if num == 0 else f"Capítulo {num}"
        ante = f'<div class="ante">{md(re.sub(r"^#+ ", "", pre, flags=re.M))}</div>' if pre else ""
        cuerpo.append(f'<section class="cap" id="{ancla}">{ante}<h1 class="titulo" data-cap="{html.escape(texto.nombre_cap(num, tit))}">'
                      f'<span class="num">{num_txt}</span>{html.escape(tit)}</h1>{md(body)}</section>')
    doc = f"""<!DOCTYPE html><html lang="es"><head><meta charset="utf-8"><title>{texto.TITULO_LIBRO}</title>
<style>{CSS}</style></head><body>
<div class="portada"><h1>{texto.TITULO_LIBRO}</h1><div class="sub">NOVELA</div>
<div class="pie">Prólogo y {len(caps) - 1} capítulos</div></div>
<div class="indice"><h2>ÍNDICE</h2>{''.join(indice)}</div>
{''.join(cuerpo)}</body></html>"""
    HTML(string=doc).write_pdf(salida)


if __name__ == "__main__":
    main(sys.argv[1])
