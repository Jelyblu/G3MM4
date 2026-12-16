"""Lee la novela en voz alta con Kokoro-82M (modelo local de 82 M de parámetros) y monta el audiolibro.

    <venv de Kokoro>/bin/python audiolibro.py CARPETA_SALIDA [--solo N ...] [--voz ef_dora]

Deja un MP3 por capítulo y un M4B con marcas de capítulo. En la RTX 5070 va ~75 veces más rápido
que el tiempo real; en CPU, ~2 veces.
"""
import argparse, os, re, subprocess, tempfile
import numpy as np, soundfile as sf, torch
from kokoro import KPipeline
import texto

SR = 24000
PAUSA = {"p": 0.45, "h": 1.1, "corte": 1.6, "inicio": 0.8, "final": 2.0}


def frases(p, maximo=320):
    """Trozos de un párrafo que no pasen de `maximo` caracteres, cortados en final de frase."""
    trozos, actual = [], ""
    for f in re.split(r"(?<=[.!?…])\s+", p):
        if actual and len(actual) + len(f) > maximo:
            trozos.append(actual); actual = f
        else:
            actual = f"{actual} {f}".strip()
    return trozos + ([actual] if actual else [])


def silencio(s):
    return np.zeros(int(SR * s), dtype=np.float32)


def leer(pipe, voz, t):
    t = texto.para_voz(t)
    if not re.search(r"\w", t):
        return silencio(0.6)  # solo había Ancestral ilegible
    partes = [r.audio.numpy() for trozo in frases(t) for r in pipe(trozo, voice=voz) if r.audio is not None]
    return np.concatenate(partes) if partes else silencio(0.3)


def guion(num, tit, pre, cuerpo):
    """Bloques a leer para un capítulo, con la cabecera hablada."""
    b = []
    if num == 0:
        b.append(("h", f"{texto.TITULO_LIBRO}."))
    for k, s in texto.parrafos(pre):
        b.append(("h", s))
    b.append(("h", f"Prólogo. {tit}." if num == 0 else f"Capítulo {num}. {tit}."))
    cuerpo = re.sub(r"\A(\s*---\s*\n)+", "", cuerpo)
    for k, s in texto.parrafos(cuerpo):
        b.append(("corte", "") if k == "corte" else ("h" if k in ("h2", "h3") else "p", s))
    return b


def capitulo_wav(pipe, voz, cap, ruta):
    trozos = [silencio(PAUSA["inicio"])]
    for k, s in guion(*cap):
        if k == "corte":
            trozos.append(silencio(PAUSA["corte"])); continue
        trozos += [leer(pipe, voz, s), silencio(PAUSA[k])]
    trozos.append(silencio(PAUSA["final"]))
    audio = np.concatenate(trozos)
    sf.write(ruta, audio, SR)
    return len(audio) / SR


def ff(*a):
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", *a], check=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("salida")
    ap.add_argument("--solo", type=int, nargs="*")
    ap.add_argument("--voz", default="ef_dora")
    ap.add_argument("--velocidad", type=float, default=1.0)
    a = ap.parse_args()
    os.makedirs(os.path.join(a.salida, "capitulos"), exist_ok=True)
    dev = "cuda" if torch.cuda.is_available() else "cpu"
    pipe = KPipeline(lang_code="e", repo_id="hexgrad/Kokoro-82M", device=dev)
    if a.velocidad != 1.0:
        _orig = pipe.__call__
        pipe = lambda t, voice: _orig(t, voice=voice, speed=a.velocidad)
    caps = [c for c in texto.capitulos() if a.solo is None or c[0] in a.solo]
    tmp = tempfile.mkdtemp(prefix="audiolibro-")
    hechos = []
    for cap in caps:
        num, tit = cap[0], cap[1]
        wav = os.path.join(tmp, f"{num:02d}.wav")
        dur = capitulo_wav(pipe, a.voz, cap, wav)
        nombre = f"{num:02d} - " + ("Prólogo - " if num == 0 else "") + re.sub(r'[/\\:*?"<>|]', "", tit)
        mp3 = os.path.join(a.salida, "capitulos", nombre + ".mp3")
        ff("-i", wav, "-ac", "1", "-b:a", "64k", "-id3v2_version", "3",
           "-metadata", f"title={texto.nombre_cap(num, tit)}", "-metadata", f"album={texto.TITULO_LIBRO}",
           "-metadata", f"track={num + 1}/{len(caps)}", "-metadata", "artist=G3MM4", "-metadata", "genre=Audiolibro", mp3)
        hechos.append((cap, wav, dur))
        print(f"{nombre}: {dur / 60:.1f} min", flush=True)
    if a.solo is None:
        m4b(a.salida, hechos, tmp)


def m4b(salida, hechos, tmp):
    lista = os.path.join(tmp, "lista.txt")
    open(lista, "w").write("".join(f"file '{w}'\n" for _, w, _ in hechos))
    meta = [";FFMETADATA1", f"title={texto.TITULO_LIBRO}", "artist=G3MM4", "genre=Audiolibro"]
    t = 0.0
    for (num, tit, *_), _, dur in hechos:
        meta += ["[CHAPTER]", "TIMEBASE=1/1000", f"START={int(t * 1000)}", f"END={int((t + dur) * 1000)}",
                 f"title={texto.nombre_cap(num, tit)}"]
        t += dur
    mf = os.path.join(tmp, "meta.txt")
    open(mf, "w").write("\n".join(meta) + "\n")
    ff("-f", "concat", "-safe", "0", "-i", lista, "-i", mf, "-map_metadata", "1", "-map_chapters", "1",
       "-ac", "1", "-c:a", "aac", "-b:a", "64k", os.path.join(salida, f"{texto.TITULO_LIBRO} - Audiolibro.m4b"))
    print(f"Audiolibro completo: {t / 3600:.1f} h", flush=True)


if __name__ == "__main__":
    main()
