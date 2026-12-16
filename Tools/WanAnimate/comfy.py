"""Minimal ComfyUI API client: submit a graph, wait, return output image paths and how long each node took.
Per-node times come from ComfyUI's websocket ('executing' events); without it, only the total is known."""
import json, time, urllib.request, os, uuid, asyncio
URL = 'http://127.0.0.1:8188'
import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from paths import OUTPUT as OUT

def _submit(graph, client_id):
    body = json.dumps({'prompt': graph, 'client_id': client_id}).encode()
    return json.load(urllib.request.urlopen(urllib.request.Request(URL + '/prompt', body, {'Content-Type': 'application/json'})))['prompt_id']

def _outputs(pid):
    h = json.load(urllib.request.urlopen(f'{URL}/history/{pid}'))
    if pid not in h: return None
    st = h[pid]['status']
    if st.get('status_str') == 'error': raise RuntimeError(json.dumps(st)[:3000])
    return [os.path.join(OUT, im.get('subfolder', ''), im['filename'])
            for o in h[pid]['outputs'].values() for im in o.get('images', [])]

async def _watch(graph, timeout):
    import aiohttp
    cid = uuid.uuid4().hex; times, cur, t_cur = {}, None, None
    async with aiohttp.ClientSession() as s, s.ws_connect(f"{URL.replace('http', 'ws')}/ws?clientId={cid}", max_msg_size=0) as ws:
        pid = _submit(graph, cid); t0 = time.time()
        while time.time() - t0 < timeout:
            msg = await ws.receive(timeout=timeout)
            if msg.type != aiohttp.WSMsgType.TEXT: continue
            m = json.loads(msg.data); d = m.get('data', {})
            if d.get('prompt_id') not in (None, pid): continue
            if m['type'] in ('executing', 'execution_success', 'execution_error'):
                now = time.time()
                if cur is not None: times[cur] = times.get(cur, 0) + now - t_cur
                cur, t_cur = d.get('node'), now
                if m['type'] != 'executing' or cur is None: break
        files = None
        for _ in range(30):  # the history is written a moment after the success event
            files = _outputs(pid)
            if files is not None: break
            await asyncio.sleep(1)
        if files is None: raise TimeoutError(pid)
        return files, time.time() - t0, {k: round(v, 1) for k, v in times.items()}

def run(graph, timeout=7200):
    """Returns (files, seconds, {node id: seconds}). Nodes missing from the dict were cached by ComfyUI."""
    try:
        import aiohttp  # noqa: F401  (present in every ComfyUI venv)
        return asyncio.run(_watch(graph, timeout))
    except ImportError:
        pid = _submit(graph, uuid.uuid4().hex); t0 = time.time()
        while time.time() - t0 < timeout:
            files = _outputs(pid)
            if files is not None: return files, time.time() - t0, {}
            time.sleep(3)
        raise TimeoutError(pid)
