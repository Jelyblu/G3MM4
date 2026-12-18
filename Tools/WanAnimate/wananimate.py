"""One command for a painted animation: reads the animation's anim.toml and runs its steps in order.

  uv run wananimate.py hacer <anim.toml> [--desde PASO] [--hasta PASO] [--semillas 7,21] [--prueba] [--trabajo DIR]
  uv run wananimate.py instalar-hoja <anim.toml> (--semilla N [--trabajo DIR] | --hoja PNG) [--godot DIR]
  uv run wananimate.py medir <hoja.png> ...
  uv run wananimate.py revisar            (is this machine ready? see entorno.py)
  uv run wananimate.py montar-entorno     (installs ComfyUI, nodes and models at the pinned versions)

Steps: poses, caras, generar, montar, limpiar, tiras. Each one checks what it needs and says what to do when
something is missing, so a run can resume from any step (--desde montar) after fixing it.
The existing scripts do the work unchanged; this file only chains them with the anim.toml's values."""
import sys, os, json, time, glob, shutil, subprocess, tomllib, argparse, urllib.request
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from paths import COMFY, OUTPUT

PASOS = ['poses', 'caras', 'generar', 'montar', 'limpiar', 'tiras']

class Fallo(Exception):
    """A step can't go on. The message says what is wrong and what to do; no traceback for the user."""

def cargar(toml_path):
    base = os.path.dirname(os.path.abspath(toml_path))
    c = tomllib.load(open(toml_path, 'rb'))
    def ruta(v): return os.path.normpath(os.path.join(base, v))
    def texto(v): return open(ruta(v)).read().strip() if os.path.exists(ruta(v)) else v
    a = {'nombre': c['nombre'], 'base': base, 'referencia': ruta(c['referencia']), 'guia': ruta(c['guia']),
         'puntos': ruta(c['puntos']) if 'puntos' in c else None, 'indicacion': texto(c['indicacion']),
         'negativo': texto(c['negativo']) if 'negativo' in c else None, 'semillas': c.get('semillas', [7]),
         'fotogramas': c.get('fotogramas', 77), 'hoja_pixel': ruta(c['hoja_pixel']),
         'destino': c.get('destino'), 'godot': c.get('godot'), 'fps': c.get('fps', 12),
         'poses': c.get('poses', {}), 'limpieza': c.get('limpieza', {}).get('pasos', []),
         'comprobar': c.get('comprobar', {})}
    for k in ('referencia', 'guia', 'hoja_pixel'):
        if not os.path.exists(a[k]): raise Fallo(f'{toml_path}: «{k}» apunta a {a[k]}, que no existe.')
    return a

def py(script, *args, env=None):
    """Runs one of the pipeline scripts with this tool's Python (the uv venv), stops on failure."""
    t = time.time()
    r = subprocess.run([sys.executable, os.path.join(HERE, script), *map(str, args)], env={**os.environ, **(env or {})},
                       capture_output=True, text=True)
    if r.returncode: raise Fallo(f'{script} falló:\n{r.stderr.strip()[-1500:]}')
    out = [l for l in r.stdout.strip().splitlines() if l]
    print(f'   {script}: {out[-1] if out else "ok"} ({time.time() - t:.1f} s)')
    return r.stdout

def comfy_vivo():
    try: urllib.request.urlopen('http://127.0.0.1:8188/system_stats', timeout=3); return True
    except OSError: return False

def ram_libre_gb():
    for l in open('/proc/meminfo'):
        if l.startswith('MemAvailable'): return int(l.split()[1]) / 2**20
    return 99.0

def liberar_comfy():
    """Asks ComfyUI to drop its models from RAM/VRAM (they reload on the next generation)."""
    body = json.dumps({'unload_models': True, 'free_memory': True}).encode()
    urllib.request.urlopen(urllib.request.Request('http://127.0.0.1:8188/free', body, {'Content-Type': 'application/json'}))
    time.sleep(5)

# --- steps -------------------------------------------------------------------------------------------

def paso_poses(a, w, op):
    p = a['poses']; kps = a['puntos']
    if not kps or not os.path.exists(kps):
        if not comfy_vivo(): raise Fallo('No hay puntos guardados (puntos=) y ComfyUI no está en marcha para detectarlos. Arráncalo (README, «Arrancar ComfyUI»).')
        out = py('dwpose.py', a['guia'], a['nombre']).strip().splitlines()[-1]
        kps = os.path.join(a['base'], 'dwpose_kps.json'); shutil.copy(out, kps)
        print(f'   puntos detectados y guardados en {kps}: añade  puntos = "dwpose_kps.json"  al anim.toml')
    env = {'MIRROR_ARM': '1'} if p.get('brazo_espejo') else {}
    py('fixposes.py', kps, os.path.join(w, 'pose'), a['fotogramas'], p.get('suavizado', 1.0), env=env)
    ciclo = p.get('ciclo', 'ninguno')
    if ciclo == 'caminar':
        py('gaitcycle.py', os.path.join(w, 'pose.smoothed.json'), os.path.join(w, 'ciclo'), a['fotogramas'],
           p.get('fotogramas_por_paso', 18), p.get('zancada', 1.2))
    elif ciclo == 'reposo':
        py('idlepose.py', os.path.join(w, 'pose.smoothed.json'), os.path.join(w, 'ciclo'), a['fotogramas'], p.get('reposo_suavizado', 2.5))
    elif ciclo != 'ninguno': raise Fallo(f'poses.ciclo = "{ciclo}": tiene que ser "caminar", "reposo" o "ninguno".')

def poses_finales(w):
    return os.path.join(w, 'ciclo') if os.path.isdir(os.path.join(w, 'ciclo')) else os.path.join(w, 'pose')

def paso_caras(a, w, op):
    pf = poses_finales(w)
    if not os.path.exists(pf + '.smoothed.json'): raise Fallo('Faltan las poses: empieza desde el paso «poses».')
    # facecrops follows the pose file the generation will use; the walk's re-timed cycle also passes its times.
    src = os.path.join(w, 'pose.smoothed.json') if os.path.exists(pf + '.times.json') else pf + '.smoothed.json'
    extra = [pf + '.times.json'] if os.path.exists(pf + '.times.json') else []
    py('facecrops.py', a['guia'], src, os.path.join(w, 'caras'), a['fotogramas'], *extra)

def paso_generar(a, w, op):
    import animate
    from comfy import run
    if not comfy_vivo(): raise Fallo('ComfyUI no responde en :8188. Arráncalo (README, «Arrancar ComfyUI») y repite con --desde generar.')
    pf, caras = poses_finales(w), os.path.join(w, 'caras')
    if not os.path.isdir(caras): raise Fallo('Faltan las caras: empieza desde el paso «caras».')
    ref = f'wananimate_{a["nombre"]}_ref.png'; shutil.copy(a['referencia'], os.path.join(COMFY, 'input', ref))
    W, H, n = (272, 368, a['fotogramas']) if op.prueba else (544, 736, a['fotogramas'])
    tiempos = {}
    for s in op.semillas or a['semillas']:
        dst = os.path.join(w, f'gen_s{s}')
        if os.path.isdir(dst) and len(glob.glob(dst + '/*.png')) >= n and not op.rehacer:
            print(f'   semilla {s}: ya generada en {dst} (usa --rehacer para repetirla)'); continue
        g = animate.graph(a['nombre'], ref, pf, caras, a['indicacion'], s, n, a['negativo'], W, H,
                          prefix=f'wananimate/{a["nombre"]}/s{s}_{int(time.time())}')
        files, t, nodos = run(g)
        shutil.rmtree(dst, ignore_errors=True); os.makedirs(dst)
        for i, f in enumerate(sorted(files)): shutil.move(f, os.path.join(dst, f'{i:03d}.png'))
        tiempos[s] = {'total': round(t), 'nodos': nodos}
        lento = sorted(nodos.items(), key=lambda kv: -kv[1])[:3]
        print(f'   semilla {s}: {len(files)} fotogramas en {t:.0f} s  (lo más lento: {", ".join(f"{k} {v:.0f} s" for k, v in lento)})')
    if tiempos: json.dump(tiempos, open(os.path.join(w, f'tiempos_{int(time.time())}.json'), 'w'), indent=1)

def paso_montar(a, w, op):
    from entorno import REQ
    if ram_libre_gb() < REQ['ram_libre_montar_gb'] and comfy_vivo():
        print(f'   solo {ram_libre_gb():.0f} GB de RAM libres: le pido a ComfyUI que suelte los modelos'); liberar_comfy()
    if ram_libre_gb() < REQ['ram_libre_montar_gb']:
        raise Fallo(f'Hacen falta {REQ["ram_libre_montar_gb"]} GB de RAM libres para montar y hay {ram_libre_gb():.0f}. Cierra algo (o ComfyUI) y repite con --desde montar.')
    for s in op.semillas or a['semillas']:
        g = os.path.join(w, f'gen_s{s}')
        if not os.path.isdir(g): raise Fallo(f'No está generada la semilla {s} ({g}): empieza desde «generar».')
        py('pack.py', g + '/', a['hoja_pixel'], os.path.join(w, f'hoja_s{s}.png'))

def paso_limpiar(a, w, op):
    hechos = {'smoothsway': 'smoothsway.py', 'plantfeet': 'plantfeet.py'}
    for s in op.semillas or a['semillas']:
        cur = os.path.join(w, f'hoja_s{s}.png')
        if not os.path.exists(cur): raise Fallo(f'Falta {cur}: empieza desde «montar».')
        for p in a['limpieza']:
            if p not in hechos: raise Fallo(f'limpieza: «{p}» no existe. Hay: {", ".join(hechos)}.')
            nxt = os.path.join(w, f'hoja_s{s}.{p}.png'); py(hechos[p], cur, nxt); cur = nxt
        shutil.copy(cur, os.path.join(w, f'final_s{s}.png'))

def paso_tiras(a, w, op):
    from medir import measure
    for s in op.semillas or a['semillas']:
        f = os.path.join(w, f'final_s{s}.png')
        if not os.path.exists(f): raise Fallo(f'Falta {f}: empieza desde «limpiar».')
        py('preview.py', f, os.path.join(w, f'tira_s{s}.png'), os.path.join(w, f'anim_s{s}.gif'), a['fps'])
        r = measure(f); json.dump(r, open(os.path.join(w, f'medidas_s{s}.json'), 'w'), indent=1)
        print('   ' + ' '.join(f'{k}={v}' for k, v in r.items() if k != 'sheet'))
        if a['comprobar'].get('brazos'):
            print('   ' + py('arm_identity.py', os.path.join(w, f'gen_s{s}') + '/', poses_finales(w) + '.smoothed.json').strip().splitlines()[-1])
    print(f'\n   Tiras y GIF en {w}. Antes de instalar: pide el informe del juez y ábrelas a revisión en un PR (README, «Juez independiente»).')

# --- commands ----------------------------------------------------------------------------------------

def hacer(op):
    a = cargar(op.anim)
    w = op.trabajo or os.path.join(OUTPUT, 'wananimate', a['nombre'] + ('_prueba' if op.prueba else ''))
    os.makedirs(w, exist_ok=True)
    i0 = PASOS.index(op.desde); i1 = PASOS.index(op.hasta)
    print(f'{a["nombre"]}: pasos {", ".join(PASOS[i0:i1 + 1])}  ->  {w}')
    for p in PASOS[i0:i1 + 1]:
        t = time.time(); print(f'== {p}')
        globals()['paso_' + p](a, w, op)
        print(f'   ({time.time() - t:.0f} s)')

def instalar_hoja(op):
    """Sheet -> godot/<destino>, and its animation rebuilt in the [godot] SpriteFrames (spriteframes.py)."""
    import spriteframes
    a = cargar(op.anim)
    if op.hoja is None and op.semilla is None: raise Fallo('Di qué hoja instalar: --semilla N (la de «hacer») o --hoja ruta.png')
    f = op.hoja or os.path.join(op.trabajo or os.path.join(OUTPUT, 'wananimate', a['nombre']), f'final_s{op.semilla}.png')
    if not os.path.exists(f): raise Fallo(f'Falta {f}: haz antes  hacer {op.anim} --semillas {op.semilla}')
    if not a['destino'] or not a['godot']: raise Fallo('El anim.toml necesita «destino» (res://...) y una tabla [godot].')
    g = {'velocidad': a['fps'], **a['godot']}
    try: png, tres = spriteframes.instalar(f, a['destino'], g, op.godot or spriteframes.GODOT)
    except (ValueError, KeyError) as e: raise Fallo(f'{op.anim}: {e}')
    print(f'instalada {f}\n      -> {png}\n      -> {tres} (animación «{g["animacion"]}»)\nImporta (godot --headless --path godot --import) y actualiza «semillas» en el anim.toml y documentacion/Systems/cases.md.')

def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest='cmd', required=True)
    h = sub.add_parser('hacer'); h.add_argument('anim')
    h.add_argument('--desde', choices=PASOS, default=PASOS[0]); h.add_argument('--hasta', choices=PASOS, default=PASOS[-1])
    h.add_argument('--semillas', type=lambda v: [int(x) for x in v.split(',')])
    h.add_argument('--prueba', action='store_true', help='mitad de resolución, solo para elegir semilla (carpeta de trabajo aparte)')
    h.add_argument('--rehacer', action='store_true', help='vuelve a generar semillas ya generadas')
    h.add_argument('--trabajo')
    i = sub.add_parser('instalar-hoja'); i.add_argument('anim'); i.add_argument('--semilla', type=int); i.add_argument('--trabajo')
    i.add_argument('--hoja', help='instala esta hoja en vez de final_sN.png'); i.add_argument('--godot', help='proyecto de Godot (por defecto godot/ del repo)')
    m = sub.add_parser('medir'); m.add_argument('hojas', nargs='+')
    sub.add_parser('revisar'); sub.add_parser('montar-entorno')
    op = ap.parse_args()
    try:
        if op.cmd == 'hacer': hacer(op)
        elif op.cmd == 'instalar-hoja': instalar_hoja(op)
        elif op.cmd == 'medir':
            from medir import measure
            for f in op.hojas: print(' '.join(f'{k}={v}' for k, v in measure(f).items()))
        else:
            import entorno; sys.exit(entorno.revisar() if op.cmd == 'revisar' else entorno.montar())
    except Fallo as e:
        print(f'\nFALLO: {e}', file=sys.stderr); sys.exit(1)

if __name__ == '__main__':
    main()
