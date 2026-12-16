"""Minimal ComfyUI API client: submit a graph, wait, return output image paths."""
import json, time, urllib.request, os
URL = 'http://127.0.0.1:8188'
import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from paths import OUTPUT as OUT
def run(graph, timeout=7200):
    r = json.load(urllib.request.urlopen(urllib.request.Request(URL + '/prompt', json.dumps({'prompt': graph}).encode(), {'Content-Type': 'application/json'})))
    pid = r['prompt_id']; t0 = time.time()
    while time.time() - t0 < timeout:
        h = json.load(urllib.request.urlopen(f'{URL}/history/{pid}'))
        if pid in h:
            st = h[pid]['status']
            if st.get('status_str') == 'error': raise RuntimeError(json.dumps(st)[:3000])
            files = []
            for o in h[pid]['outputs'].values():
                for im in o.get('images', []): files.append(os.path.join(OUT, im.get('subfolder', ''), im['filename']))
            return files, time.time() - t0
        time.sleep(3)
    raise TimeoutError(pid)
