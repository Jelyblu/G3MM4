"""Is this machine ready to make animations, and how to get it there. Reads the pinned versions from versiones.toml.
revisar(): checks everything and prints what to fix; returns 0 when ready, 1 otherwise.
montar():  clones ComfyUI and the nodes at the pinned commits into $COMFYUI_DIR and downloads the models."""
import os, sys, shutil, subprocess, tomllib, urllib.request, json
HERE = os.path.dirname(os.path.abspath(__file__))
from paths import COMFY, MODELS
V = tomllib.load(open(os.path.join(HERE, 'versiones.toml'), 'rb'))
REQ = V['requisitos']

def _git(d, *a):
    r = subprocess.run(['git', '-C', d, *a], capture_output=True, text=True)
    return r.stdout.strip() if r.returncode == 0 else None

def _gpu():
    """(name, total GB) of the first NVIDIA GPU, or None."""
    if not shutil.which('nvidia-smi'): return None
    r = subprocess.run(['nvidia-smi', '--query-gpu=name,memory.total', '--format=csv,noheader,nounits'], capture_output=True, text=True)
    if r.returncode: return None
    name, mb = r.stdout.strip().splitlines()[0].rsplit(',', 1); return name.strip(), int(mb) / 1024

def _ram_gb():
    try:
        for l in open('/proc/meminfo'):
            if l.startswith('MemTotal'): return int(l.split()[1]) / 2**20
    except OSError: pass
    try:  # Windows
        import ctypes
        class M(ctypes.Structure): _fields_ = [('l', ctypes.c_ulong), ('m', ctypes.c_ulong), ('t', ctypes.c_ulonglong)] + [(f'x{i}', ctypes.c_ulonglong) for i in range(6)]
        m = M(); m.l = ctypes.sizeof(M); ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m)); return m.t / 2**30
    except Exception: return None

def revisar():
    malos, avisos = [], []
    def ok(t): print(f'  ok     {t}')
    def mal(t, arreglo): print(f'  FALTA  {t}\n         -> {arreglo}'); malos.append(t)
    def aviso(t): print(f'  aviso  {t}'); avisos.append(t)
    print(f'ComfyUI en {COMFY} (cámbialo con la variable COMFYUI_DIR)')
    g = _gpu()
    if not g: mal('gráfica NVIDIA (nvidia-smi no responde)', 'Wan Animate necesita una NVIDIA con drivers instalados.')
    elif g[1] < REQ['vram_gb'] - 0.5: aviso(f'{g[0]} con {g[1]:.0f} GB: probado con {REQ["vram_gb"]} GB; con menos puede quedarse sin memoria.')
    else: ok(f'{g[0]}, {g[1]:.0f} GB')
    r = _ram_gb()
    if r and r < REQ['ram_gb'] - 1: aviso(f'{r:.0f} GB de RAM: probado con {REQ["ram_gb"]} o más; irá lento o se quedará sin memoria.')
    elif r: ok(f'{r:.0f} GB de RAM')
    c = V['comfyui']
    if not os.path.isdir(os.path.join(COMFY, '.git')): mal('ComfyUI', 'uv run wananimate.py montar-entorno')
    else:
        h = _git(COMFY, 'rev-parse', '--short', 'HEAD')
        (ok if h == c['commit'] else aviso)(f'ComfyUI {h}' + ('' if h == c['commit'] else f' (fijado: {c["commit"]}; ver ACTUALIZAR.md)'))
        for n, d in V['nodos'].items():
            p = os.path.join(COMFY, 'custom_nodes', n)
            if not os.path.isdir(p): mal(f'nodo {n}', 'uv run wananimate.py montar-entorno'); continue
            h = _git(p, 'rev-parse', '--short', 'HEAD')
            (ok if h == d['commit'] else aviso)(f'nodo {n} {h}' + ('' if h == d['commit'] else f' (fijado: {d["commit"]})'))
        vpy = os.path.join(COMFY, '.venv', 'Scripts' if os.name == 'nt' else 'bin', 'python')
        if not os.path.exists(vpy): mal('entorno de Python de ComfyUI (.venv)', 'uv run wananimate.py montar-entorno')
        else:
            t = subprocess.run([vpy, '-c', 'import torch;print(torch.__version__, torch.cuda.is_available())'], capture_output=True, text=True).stdout.strip()
            if not t.endswith('True'): mal(f'torch con CUDA en ComfyUI ({t or "no importa"})', f'reinstala torch {c["torch"]} desde {c["torch_index"]}')
            else: (ok if t.startswith(c['torch']) else aviso)(f'torch {t.split()[0]}' + ('' if t.startswith(c['torch']) else f' (fijado: {c["torch"]})'))
    for m in V['modelos']:
        f = os.path.join(MODELS, m['carpeta'], os.path.basename(m['ruta']))
        if not os.path.exists(f): mal(f'modelo {os.path.basename(f)}', 'uv run wananimate.py montar-entorno')
        elif os.path.getsize(f) != m['bytes']: mal(f'modelo {os.path.basename(f)} incompleto o distinto ({os.path.getsize(f)} bytes, se esperan {m["bytes"]})', f'bórralo y repite montar-entorno')
        else: ok(f'modelo {os.path.basename(f)}')
    try:
        urllib.request.urlopen('http://127.0.0.1:8188/system_stats', timeout=3); ok('ComfyUI en marcha en :8188')
    except OSError: aviso('ComfyUI no está en marcha: hace falta para «generar» (README, «Arrancar ComfyUI»).')
    print(f'\n{"Listo" if not malos else f"Faltan {len(malos)} cosas"}' + (f', {len(avisos)} avisos' if avisos else '') + '.')
    return 1 if malos else 0

def montar():
    c = V['comfyui']
    if not shutil.which('git') or not shutil.which('uv'): print('Hacen falta git y uv (https://docs.astral.sh/uv/).'); return 1
    def clonar(repo, d, commit):
        if not os.path.isdir(d): subprocess.run(['git', 'clone', repo, d], check=True)
        subprocess.run(['git', '-C', d, 'fetch', '--quiet', 'origin'], check=False)
        subprocess.run(['git', '-C', d, 'checkout', '--quiet', commit], check=True); print(f'  {os.path.basename(d)} en {commit}')
    clonar(c['repo'], COMFY, c['commit'])
    for n, d in V['nodos'].items(): clonar(d['repo'], os.path.join(COMFY, 'custom_nodes', n), d['commit'])
    venv = os.path.join(COMFY, '.venv'); vpy = os.path.join(venv, 'Scripts' if os.name == 'nt' else 'bin', 'python')
    if not os.path.exists(vpy): subprocess.run(['uv', 'venv', '--python', c['python'], venv], check=True)
    pip = ['uv', 'pip', 'install', '--python', vpy]
    subprocess.run(pip + [f'torch=={c["torch"]}', 'torchvision', 'torchaudio', '--index-url', c['torch_index']], check=True)
    reqs = [os.path.join(COMFY, 'requirements.txt')] + [os.path.join(COMFY, 'custom_nodes', n, 'requirements.txt') for n in V['nodos']]
    for r in reqs:
        if os.path.exists(r): subprocess.run(pip + ['-r', r], check=True)
    from huggingface_hub import hf_hub_download
    for m in V['modelos']:
        d = os.path.join(MODELS, m['carpeta']); os.makedirs(d, exist_ok=True); dst = os.path.join(d, os.path.basename(m['ruta']))
        if os.path.exists(dst) and os.path.getsize(dst) == m['bytes']: print(f'  ya está {os.path.basename(dst)}'); continue
        shutil.copy(hf_hub_download(m['repo'], m['ruta']), dst); print(f'  descargado {os.path.basename(dst)}')
    print('\nHecho. Arranca ComfyUI (README, «Arrancar ComfyUI») y ejecuta: uv run wananimate.py revisar')
    return 0
