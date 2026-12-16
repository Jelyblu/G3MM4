"""Cleans the pose sequence of a standing loop (idle) before generating it: the source idle carries its own
foot slide and jerks into the skeleton (Aegis: ankles drifting 33 px, joints jumping 7 px between frames),
and the video model copies the skeleton. Here:
- every joint is smoothed cyclically, so the sway has no jerks and the loop closes;
- both ankles are pinned to their mean position (planted feet);
- knees are re-solved with 2-bone IK from hip to the pinned ankle, keeping the source's thigh and shin
  lengths and bending to the same side the source knee was on.
Usage: idlepose.py <pose.smoothed.json> <out dir> <frames_out> [sigma=2.5]
Writes <out dir>/NNN.png and <out dir>.smoothed.json (feed that one to facecrops.py)."""
import sys, os, json, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from paths import CONTROLNET_AUX
sys.path.insert(0, CONTROLNET_AUX)
from custom_controlnet_aux.dwpose.util import draw_bodypose
from custom_controlnet_aux.dwpose.types import Keypoint
import cv2

src, out, n_out = sys.argv[1], sys.argv[2], int(sys.argv[3]); sig = float(sys.argv[4]) if len(sys.argv) > 4 else 2.5
K = np.array(json.load(open(src))); T = len(K); P = K[:, :, :2].copy(); W, H = 544, 736
r = int(3 * sig) + 1; w = np.exp(-0.5 * (np.arange(-r, r + 1) / sig) ** 2); w /= w.sum()
P = np.array([sum(w[j] * P[(t + j - r) % T] for j in range(2 * r + 1)) for t in range(T)])
LEGS = ((8, 9, 10), (11, 12, 13))
def cross(a, b): return a[0] * b[1] - a[1] * b[0]
for hp, kn, an in LEGS:
    thl = np.median(np.linalg.norm(K[:, kn, :2] - K[:, hp, :2], axis=1))
    shl = np.median(np.linalg.norm(K[:, an, :2] - K[:, kn, :2], axis=1))
    foot = P[:, an].mean(0)
    # One bend side per leg for the whole loop: a nearly straight leg flips sign with noise, and a per-frame
    # choice made the knee jump 46 px.
    side = np.sign(sum(cross(P[t, an] - P[t, hp], P[t, kn] - P[t, hp]) for t in range(T))) or 1.0
    for t in range(T):
        P[t, an] = foot; d = foot - P[t, hp]; L = np.linalg.norm(d); u = d / L
        if L >= thl + shl: P[t, kn] = P[t, hp] + u * thl; continue
        a = (thl ** 2 - shl ** 2 + L ** 2) / (2 * L); h = np.sqrt(max(thl ** 2 - a ** 2, 0.0))
        perp = np.array([-u[1], u[0]])
        if np.sign(cross(u, perp)) != side: perp = -perp
        P[t, kn] = P[t, hp] + a * u + h * perp
# A leg that reaches full extension snaps from bent to straight in one frame (8-10 px at the knee). As in
# gaitcycle.py: a short cyclic blur of the knee path, then the thigh is restored to its length.
kw = np.exp(-np.arange(-4, 5) ** 2 / (2 * 2.0 ** 2)); kw /= kw.sum()
for hp, kn, an in LEGS:
    thl = np.median(np.linalg.norm(K[:, kn, :2] - K[:, hp, :2], axis=1))
    sm = np.array([sum(kw[j] * P[(t + j - 4) % T, kn] for j in range(9)) for t in range(T)])
    for t in range(T):
        v = sm[t] - P[t, hp]; P[t, kn] = P[t, hp] + v / np.linalg.norm(v) * thl
conf = K[:, :, 2].min(0)
os.makedirs(out, exist_ok=True)
for k in range(n_out):
    f = P[k % T]
    kps = [Keypoint(x / W, y / H) if conf[j] > 0.1 else None for j, (x, y) in enumerate(f)]
    cv2.imwrite(f'{out}/{k:03d}.png', draw_bodypose(np.zeros((H, W, 3), np.uint8), kps)[..., ::-1])
json.dump(np.concatenate([P, np.repeat(conf[None, :, None], T, 0)], 2).tolist(), open(out + '.smoothed.json', 'w'))
step = np.abs(np.diff(np.r_[P, P[:1]], axis=0)).max((0, 2))
print('ankles pinned; largest joint step per frame %.1f px (was %.1f)' % (step.max(), np.abs(np.diff(np.r_[K[:, :, :2], K[:1, :, :2]], axis=0)).max()))
