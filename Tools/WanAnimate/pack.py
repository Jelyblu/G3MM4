"""Generated frames -> 6x6 Unity sheet that loops seamlessly and keeps the old sheet's size and footing.
Usage: pack.py <frame prefix> <old sheet (pixel art)> <out sheet> [start=36] [period=36] [blend=5]"""
import sys, glob, os, numpy as np, cv2
from PIL import Image
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'PaintedAnimation'))
from key import key_green
prefix, old, out = sys.argv[1:4]
start = int(sys.argv[4]) if len(sys.argv) > 4 else 36
period = int(sys.argv[5]) if len(sys.argv) > 5 else 36
blend = int(sys.argv[6]) if len(sys.argv) > 6 else 5
fs = sorted(glob.glob(prefix + '*.png'))
F = [np.asarray(Image.open(f).convert('RGB')).astype(np.float32) for f in fs]
DIS = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)
def gray(f): return cv2.cvtColor(f.clip(0, 255).astype(np.uint8), cv2.COLOR_RGB2GRAY)
def warp(img, flow, k):
    h, w = flow.shape[:2]; gx, gy = np.meshgrid(np.arange(w), np.arange(h))
    return cv2.remap(img, (gx + k * flow[..., 0]).astype(np.float32), (gy + k * flow[..., 1]).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
def morph(a, b, t):
    """Frame between a (t=0) and b (t=1): both are moved part of the way along the optical flow before
    blending, so nothing shows twice (a plain crossfade ghosts the legs)."""
    fab = DIS.calc(gray(a), gray(b), None); fba = DIS.calc(gray(b), gray(a), None)
    return warp(a, fba, t) * (1 - t) + warp(b, fab, 1 - t) * t
# A generated video can jump between two frames (whole body shifts at once). Rebuild the frame after
# such a spike from its neighbours, so the jump is spread over two normal-sized steps.
def jump(i): return np.abs(F[i] - F[i + 1]).mean()
for _ in range(2):
    J = [jump(i) for i in range(start - 1, start + period)]
    med = float(np.median(J))
    for k, j in enumerate(J):
        i = start - 1 + k
        if j > 1.6 * med and i + 2 < len(F):
            F[i + 1] = morph(F[i], F[i + 2], 0.5); print('despiked frame', i + 1, '%.2f -> %.2f' % (j, jump(i)))
cyc = []
for i in range(period):
    f = F[start + i]
    # The cycle's first frames start from the next lap's (what the last frame really flows into) and
    # morph into this lap's, so there's no jump from the last frame back to the first.
    if i < blend and start + period + i < len(F):
        f = morph(F[start + period + i], f, (i + 1) / (blend + 1))
    cyc.append(f)

from rembg import new_session, remove
SEG = new_session('birefnet-general')
def matte(f):
    im = Image.fromarray(f.clip(0, 255).astype(np.uint8))
    chroma = np.asarray(key_green(im)).astype(np.float32)
    seg = np.asarray(remove(im, session=SEG, only_mask=True)).astype(np.float32)
    inner = cv2.erode(seg, np.ones((7, 7), np.uint8)); outer = cv2.dilate(seg, np.ones((5, 5), np.uint8))
    # Solid where the segmenter is sure (the black suit reflects the green screen and fools the key);
    # the edges come from the chroma key, and nothing outside the silhouette survives.
    a = np.maximum(np.minimum(chroma[..., 3], outer), inner)
    chroma[..., 3] = a; return chroma
keyed = [matte(c) for c in cyc]

def union_bbox(alphas):
    m = np.max(np.stack(alphas), 0) > 40; ys, xs = np.where(m); return xs.min(), ys.min(), xs.max(), ys.max()
o = Image.open(old).convert('RGBA'); ocw, och = o.width // 6, o.height // 6
oa = [np.asarray(o.crop(((i % 6) * ocw, (i // 6) * och, (i % 6 + 1) * ocw, (i // 6 + 1) * och)))[..., 3] for i in range(36)]
CW, CH = ocw * 2, och * 2  # the sheets are 2x the pixel art
ox0, oy0, ox1, oy1 = [v * 2 for v in union_bbox(oa)]
nx0, ny0, nx1, ny1 = union_bbox([k[..., 3] for k in keyed])
s = (oy1 - oy0) / (ny1 - ny0)
dx = (ox0 + ox1) / 2 - s * (nx0 + nx1) / 2; dy = oy1 - s * ny1
sheet = Image.new('RGBA', (CW * 6, CH * 6), (0, 0, 0, 0))
for i, k in enumerate(keyed):
    im = Image.fromarray(k.astype(np.uint8)); W2, H2 = round(im.width * s), round(im.height * s)
    im = im.resize((W2, H2), Image.LANCZOS)
    cell = Image.new('RGBA', (CW, CH), (0, 0, 0, 0)); cell.alpha_composite(im, (round(dx), round(dy))) if dx >= 0 and dy >= 0 else cell.paste(im, (round(dx), round(dy)), im)
    a = np.asarray(cell).copy(); a[:2, :, 3] = 0; a[-2:, :, 3] = 0; a[:, :2, 3] = 0; a[:, -2:, 3] = 0
    sheet.paste(Image.fromarray(a), ((i % 6) * CW, (i // 6) * CH))
sheet.save(out); print(out, sheet.size, 'scale %.3f' % s)
