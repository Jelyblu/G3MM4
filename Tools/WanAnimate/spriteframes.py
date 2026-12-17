"""Installs a painted sheet in the Godot project and writes its animation into a SpriteFrames .tres.

The .tres is read and written back in the text layout Godot itself uses (one AtlasTexture per frame,
numbered in animation order), so animations the tool doesn't own (Dance, cycle_offsets metadata...)
come out byte for byte as they were. Only the installed animation is rebuilt, from the sheet's grid.
Stdlib only: rehacer_caminar.sh runs it with ComfyUI's Python, not the uv venv."""
import os, re, json, shutil, struct

GODOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'godot'))

def res_path(res, root):
    """res://Art/x.png -> <godot project>/Art/x.png"""
    if not res.startswith('res://'): raise ValueError(f'{res}: tiene que ser una ruta res:// del proyecto de Godot')
    return os.path.join(root, res[len('res://'):])

def png_size(path):
    with open(path, 'rb') as f: head = f.read(24)
    if head[:8] != b'\x89PNG\r\n\x1a\n': raise ValueError(f'{path} no es un PNG')
    return struct.unpack('>II', head[16:24])

def num(v):
    """Godot writes floats with at least one decimal (256.0) and at most what the value needs (27.74)."""
    v = round(float(v), 4); return repr(v)

# --- .tres <-> dict ----------------------------------------------------------------------------------

def parse(text):
    lines = text.split('\n')
    sf = {'header': lines[0], 'ext': [], 'subs': {}, 'anims': [], 'tail': []}
    i = 1
    while i < len(lines) and not lines[i].startswith('[resource]'):
        l = lines[i]
        if l.startswith('[ext_resource'):
            sf['ext'].append({'path': re.search(r'path="([^"]+)"', l).group(1), 'id': re.search(r' id="([^"]+)"', l).group(1), 'line': l})
        elif l.startswith('[sub_resource'):
            sid = re.search(r' id="([^"]+)"', l).group(1); body = []
            i += 1
            while lines[i]: body.append(lines[i]); i += 1
            atlas = re.fullmatch(r'atlas = ExtResource\("([^"]+)"\)', body[0])
            if not l.startswith('[sub_resource type="AtlasTexture"') or not atlas:
                raise ValueError(f'subrecurso no esperado: {l}')
            sf['subs'][sid] = {'ext': atlas.group(1), 'props': body[1:]}
        i += 1
    rest = lines[i + 1:]
    if not rest or not rest[0].startswith('animations = '): raise ValueError('falta «animations» en [resource]')
    end = rest.index('}]')
    src = '\n'.join(rest[:end + 1])[len('animations = '):]
    src = re.sub(r'SubResource\("([^"]+)"\)', r'"\1"', src).replace('&"', '"')
    for a in json.loads(src):
        a['frames'] = [{'duration': f['duration'], **sf['subs'][f['texture']]} for f in a['frames']]
        sf['anims'].append(a)
    sf['tail'] = rest[end + 1:]
    del sf['subs']
    return sf

def write(sf):
    used = []
    for a in sf['anims']:
        for f in a['frames']:
            if f['ext'] not in used: used.append(f['ext'])
    ext = [e for e in sf['ext'] if e['id'] in used]
    n = sum(len(a['frames']) for a in sf['anims'])
    out = [re.sub(r'load_steps=\d+', f'load_steps={1 + len(ext) + n}', sf['header']), '']
    out += [e['line'] for e in ext] + ['']
    k = 0
    for a in sf['anims']:
        for f in a['frames']:
            out += [f'[sub_resource type="AtlasTexture" id="AtlasTexture_{k}"]', f'atlas = ExtResource("{f["ext"]}")', *f['props'], '']
            f['_id'] = f'AtlasTexture_{k}'; k += 1
    anims = []
    for a in sf['anims']:
        frames = '}, {\n'.join(f'"duration": {num(f["duration"])},\n"texture": SubResource("{f["_id"]}")\n' for f in a['frames'])
        anims.append(f'"frames": [{{\n{frames}}}],\n"loop": {"true" if a["loop"] else "false"},\n'
                     f'"name": &"{a["name"]}",\n"speed": {num(a["speed"])}\n')
    out += ['[resource]', 'animations = [{\n' + '}, {\n'.join(anims) + '}]', *sf['tail']]
    return '\n'.join(out)

# --- install -----------------------------------------------------------------------------------------

def frames_from_sheet(ext_id, size, grid, pivot):
    """One frame per grid cell, row by row. A pivot other than the centre is kept with AtlasTexture
    margins: the frame is padded so that the pivot ends up at the centre, which is where a centred
    AnimatedSprite2D draws its texture. Pivot as fractions of the cell, x from the left, y from the bottom."""
    cols, rows = grid; cw, ch = size[0] / cols, size[1] / rows
    if cw != int(cw) or ch != int(ch): raise ValueError(f'la hoja de {size[0]}x{size[1]} no se reparte en {cols}x{rows} celdas enteras')
    def pad(p, w):
        d = 2 * p * w - w  # >0: pivot right of (below) the centre, pad after; <0: pad before
        return (0.0, d) if d >= 0 else (-d, -d)
    mx, mw = pad(pivot[0], cw); my, mh = pad(1 - pivot[1], ch)
    return [{'duration': 1.0, 'ext': ext_id,
             'props': [f'region = Rect2({num(c * cw)}, {num(r * ch)}, {num(cw)}, {num(ch)})',
                       f'margin = Rect2({num(mx)}, {num(my)}, {num(mw)}, {num(mh)})', 'filter_clip = true']}
            for r in range(rows) for c in range(cols)]

def set_animation(sf, tex_res, name, size, grid, pivot, speed, loop):
    e = next((e for e in sf['ext'] if e['path'] == tex_res), None)
    if not e:
        ids = [int(x['id']) for x in sf['ext'] if x['id'].isdigit()]
        nid = str(max(ids, default=0) + 1)
        e = {'path': tex_res, 'id': nid, 'line': f'[ext_resource type="Texture2D" path="{tex_res}" id="{nid}"]'}
        sf['ext'].append(e)
    a = next((a for a in sf['anims'] if a['name'] == name), None)
    if not a: a = {'name': name}; sf['anims'].append(a)
    a.update(frames=frames_from_sheet(e['id'], size, grid, pivot), loop=loop, speed=speed)

def empty(name):
    return {'header': '[gd_resource type="SpriteFrames" load_steps=1 format=3]', 'ext': [], 'anims': [],
            'tail': [f'metadata/default_animation = &"{name}"', '']}

def instalar(hoja, destino, godot, root=GODOT):
    """Copies the sheet to destino (res://) and rebuilds godot['animacion'] in godot['spriteframes'].
    godot: the anim.toml's [godot] table. Returns the two file paths written."""
    png, tres = res_path(destino, root), res_path(godot['spriteframes'], root)
    os.makedirs(os.path.dirname(png), exist_ok=True)
    if not (os.path.exists(png) and os.path.samefile(hoja, png)): shutil.copy(hoja, png)
    sf = parse(open(tres).read()) if os.path.exists(tres) else empty(godot['animacion'])
    set_animation(sf, destino, godot['animacion'], png_size(png), godot.get('rejilla', [6, 6]),
                  godot.get('pivote', [0.5, 0.5]), godot['velocidad'], godot.get('bucle', True))
    os.makedirs(os.path.dirname(tres), exist_ok=True)
    tmp = tres + '.tmp'; open(tmp, 'w').write(write(sf)); os.replace(tmp, tres)
    return png, tres
