"""Measures a 6x6 animation sheet, so every change to the pipeline is judged by numbers before eyes:
- jumps: mean frame-to-frame difference, the worst jump and the loop seam relative to it (a pop shows up
  as a high max/mean even when the mean is fine);
- boots: each boot is found separately on the sole band (connected components), and its x and y travel
  over the loop is reported. In a standing loop both should stay near 0. In a walk the planted boot moves
  back at a steady speed, so the spread of the lowest boot's speed is reported instead (0 = no skating).
Usage: medir.py <sheet.png> [<sheet.png> ...] [--json]"""
import sys, json, numpy as np, cv2
from PIL import Image

def cells(path):
    s = Image.open(path).convert('RGBA'); cw, ch = s.width // 6, s.height // 6
    return [np.asarray(s.crop(((i % 6) * cw, (i // 6) * ch, (i % 6 + 1) * cw, (i // 6 + 1) * ch))).astype(np.float32) for i in range(36)]

def boots(c, band=14):
    """Centroids (x, y) of the boot blobs on the lowest `band` opaque rows, left to right, largest two."""
    a = c[..., 3] > 127; ys = np.where(a.any(1))[0]; y0 = ys.max() - band + 1
    n, lab, st, cen = cv2.connectedComponentsWithStats(a[y0:].astype(np.uint8), 8)
    blobs = sorted(range(1, n), key=lambda k: -st[k, cv2.CC_STAT_AREA])[:2]
    return sorted((cen[k][0], cen[k][1] + y0) for k in blobs)

def measure(path):
    f = cells(path)
    d = np.array([np.abs(f[i] - f[(i + 1) % 36]).mean() for i in range(36)])
    r = {'sheet': path, 'jump_mean': round(float(d.mean()), 2), 'jump_max/mean': round(float(d.max() / d.mean()), 2),
         'loop/mean': round(float(d[35] / d.mean()), 2)}
    b = [boots(c) for c in f]
    if all(len(x) == 2 for x in b):
        for k, name in ((0, 'boot_left'), (1, 'boot_right')):
            xs = np.array([x[k][0] for x in b]); ys = np.array([x[k][1] for x in b])
            r[name + '_travel_x'] = round(float(xs.max() - xs.min()), 2)
            r[name + '_travel_y'] = round(float(ys.max() - ys.min()), 2)
    # Walk: the boot touching the ground is the lowest one; its x speed should be constant while planted.
    low = np.array([max(boots(c), key=lambda p: p[1])[0] for c in f])
    v = np.diff(np.r_[low, low[0]]); planted = np.abs(v) < 3 * np.median(np.abs(v)) + 1e-6
    r['planted_speed_spread'] = round(float(v[planted].std()), 2)
    return r

if __name__ == '__main__':
    paths = [p for p in sys.argv[1:] if p != '--json']
    rs = [measure(p) for p in paths]
    if '--json' in sys.argv: print(json.dumps(rs, indent=1))
    else:
        for r in rs: print(' '.join(f'{k}={v}' for k, v in r.items()))
