"""Cleans a DWPose keypoint sequence of a looping animation and renders it back as pose images.
- Tracks limbs frame to frame so left/right never swap (side views confuse the detector).
- Fills missing points and smooths in time with a CYCLIC filter, so frame 35 flows into frame 0.
Usage: fixposes.py <kps.json> <out_dir> <frames_out> [sigma]"""
import sys, os, json, numpy as np, cv2
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from paths import CONTROLNET_AUX
sys.path.insert(0, CONTROLNET_AUX)
from custom_controlnet_aux.dwpose.util import draw_bodypose
from custom_controlnet_aux.dwpose.types import Keypoint

src, out, n_out = sys.argv[1], sys.argv[2], int(sys.argv[3]); sigma = float(sys.argv[4]) if len(sys.argv) > 4 else 1.0
data = json.load(open(src)); W, H = data[0]['canvas_width'], data[0]['canvas_height']
K = np.array([np.array(f['people'][0]['pose_keypoints_2d'], float).reshape(18, 3) for f in data])  # T,18,3
T = len(K)
GROUPS = [((8, 9, 10), (11, 12, 13), (9, 10)), ((2, 3, 4), (5, 6, 7), (3, 4))]  # (right, left, decision points)

def fill_missing(K):
    for j in range(18):
        ok = K[:, j, 2] > 0.3
        if ok.all() or not ok.any(): continue
        idx = np.where(ok)[0]
        for t in np.where(~ok)[0]:
            # nearest valid neighbours on the cycle
            d = (idx - t) % T; nxt = idx[np.argmin(d)]; d2 = (t - idx) % T; prv = idx[np.argmin(d2)]
            a, b = d2.min(), d.min(); w = a / (a + b) if a + b else 0
            K[t, j, :2] = K[prv, j, :2] * (1 - w) + K[nxt, j, :2] * w; K[t, j, 2] = 0.5
    return K

K = fill_missing(K)
def apply(Kt, R, L, flip):
    out = Kt.copy()
    if flip: out[list(R) + list(L)] = Kt[list(L) + list(R)]
    return out

def label_cycle(K, R, L, dec):
    """Best left/right labelling of one limb pair over the whole cycle: each limb must keep going the
    way it was going (constant-velocity prediction), and the labels must close the loop."""
    pts = list(dec) + [L[R.index(d)] for d in dec]
    P = [[apply(K[t], R, L, f)[pts, :2] for f in (0, 1)] for t in range(T)]
    best = None
    for f0 in (0, 1):
        for f1 in (0, 1):
            # state = (flip at t-1, flip at t); cost of predicting t+1 from t-1 and t.
            cost = {(f0, f1): np.linalg.norm(P[1][f1] - P[0][f0], axis=1).sum()}; back = [{}]
            for t in range(2, T + 2):
                new, bk = {}, {}
                for (a, b), c in cost.items():
                    for nf in ((0, 1) if t < T else ((f0,) if t == T else (f1,))):
                        pred = 2 * P[(t - 1) % T][b] - P[(t - 2) % T][a]
                        cc = c + np.linalg.norm(P[t % T][nf] - pred, axis=1).sum()
                        if (b, nf) not in new or cc < new[(b, nf)]: new[(b, nf)] = cc; bk[(b, nf)] = (a, b)
                cost = new; back.append(bk)
            key = min(cost, key=cost.get)
            if best is None or cost[key] < best[0]:
                flips = [None] * (T + 2); flips[T + 1] = key[1]; flips[T] = key[0]; st = key
                for t in range(T + 1, 1, -1): st = back[t - 1][st]; flips[t - 2] = st[0]
                best = (cost[key], flips[:T])
    return best[1]

swaps = 0
for R, L, dec in GROUPS:
    flips = label_cycle(K, R, L, dec)
    for t, f in enumerate(flips):
        if f: K[t] = apply(K[t], R, L, 1); swaps += 1
# Did the cycle come back with the same labels?
for R, L, dec in GROUPS:
    Ld = tuple(L[R.index(d)] for d in dec)
    keep = sum(np.linalg.norm(K[0, a, :2] - K[T - 1, a, :2]) for a in dec + Ld)
    swap = sum(np.linalg.norm(K[0, a, :2] - K[T - 1, b, :2]) for a, b in zip(dec + Ld, Ld + dec))
    print('group', R, 'loop consistent' if keep <= swap else 'LOOP SWAPS LABELS', round(keep), round(swap))
# Cyclic temporal smoothing.
r = int(3 * sigma) + 1; w = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2); w /= w.sum()
S = K.copy()
for t in range(T):
    S[t, :, :2] = sum(w[k] * K[(t + k - r) % T, :, :2] for k in range(2 * r + 1))
K_s = S.copy()
if os.environ.get('MIRROR_ARM'):
    # The far arm is mostly hidden in a side view and the detector guesses it badly. In a walk each arm
    # repeats the other half a cycle later, so rebuild it from the near (right) arm, shifted by T/2.
    for t in range(T):
        u = (t + T // 2) % T
        for rj, lj in ((3, 6), (4, 7)):
            S[t, lj, :2] = S[t, 5, :2] + (K_s[u, rj, :2] - K_s[u, 2, :2])
            S[t, lj, 2] = 1.0
os.makedirs(out, exist_ok=True)
for k in range(n_out):
    f = S[k % T]
    kps = [Keypoint(x / W, y / H) if c > 0.1 else None for x, y, c in f]
    canvas = draw_bodypose(np.zeros((H, W, 3), np.uint8), kps)
    cv2.imwrite(f'{out}/{k:03d}.png', canvas[..., ::-1])
json.dump(S.tolist(), open(out + '.smoothed.json', 'w'))
print('frames', T, 'swaps fixed', swaps, '->', n_out, 'images in', out)
