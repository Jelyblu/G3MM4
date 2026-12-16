"""Builds ONE clean walk cycle (2 steps) from a detected pose sequence and renders it as pose images.
The pixel-art source holds 5 uneven steps in 36 frames, so no playback speed looks right. Here:
- one good step is taken between two passing poses (legs side by side),
- it is re-timed so the planted ankle moves back at constant speed (no hold-then-snap),
- the stride can be lengthened by opening hip/knee angles (arms are left as detected) (bone lengths kept), then the hips are
  lowered/raised so the lowest ankle stays on one ground line,
- the second step is the first with left/right swapped, so 2*N frames close the cycle exactly.
Usage: gaitcycle.py <smoothed.json> <out_dir> <frames_out> [frames_per_step=18] [stride=1.2] [step_a step_b]"""
import sys, os, json, numpy as np, cv2
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from paths import CONTROLNET_AUX
sys.path.insert(0, CONTROLNET_AUX)
from custom_controlnet_aux.dwpose.util import draw_bodypose
from custom_controlnet_aux.dwpose.types import Keypoint

src, out, n_out = sys.argv[1], sys.argv[2], int(sys.argv[3])
N = int(sys.argv[4]) if len(sys.argv) > 4 else 18
stride = float(sys.argv[5]) if len(sys.argv) > 5 else 1.2
S = np.array(json.load(open(src)), float); T = len(S); W, H = 544, 736
R_LEG, L_LEG, R_ARM, L_ARM = (8, 9, 10), (11, 12, 13), (2, 3, 4), (5, 6, 7)
SWAP = list(range(18))
for a, b in zip(R_LEG + R_ARM + (14, 16), L_LEG + L_ARM + (15, 17)): SWAP[a], SWAP[b] = b, a

def at(t):
    """Pose at fractional frame t (periodic Catmull-Rom)."""
    i = int(np.floor(t)); u = t - i
    p0, p1, p2, p3 = (S[(i + k) % T, :, :2] for k in (-1, 0, 1, 2))
    return 0.5 * ((2 * p1) + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (-p0 + 3 * p1 - 3 * p2 + p3) * u ** 3)

# Contact poses: the ankles are furthest apart (local maxima of their x distance). From one contact to
# the next the same foot is planted the whole time, which is the step we copy.
fine = np.arange(0, T, 0.05); sep = np.array([abs(at(t)[10, 0] - at(t)[13, 0]) for t in fine])
n = len(fine); cont = [fine[i] for i in range(n) if sep[i] >= sep[i - 1] and sep[i] > sep[(i + 1) % n] and sep[i] > 0.6 * sep.max()]
if len(sys.argv) > 7: a, b = float(sys.argv[6]), float(sys.argv[7])
else:
    a = min(cont, key=lambda c: abs(c - 27.1)); b = min([c for c in cont if c > a + 3], key=lambda c: c - a)
print('contacts', ' '.join('%.1f' % c for c in cont), '-> step', '%.2f..%.2f' % (a, b))

def open_leg(P, hip, knee, ank, k):
    """Scales the leg's swing angles around vertical by k, keeping thigh and shank lengths."""
    th = P[knee] - P[hip]; sh = P[ank] - P[knee]
    lt, ls = np.linalg.norm(th), np.linalg.norm(sh)
    at_ = np.arctan2(th[0], th[1]) * k; as_ = np.arctan2(sh[0], sh[1]) * k
    P[knee] = P[hip] + lt * np.array([np.sin(at_), np.cos(at_)])
    P[ank] = P[knee] + ls * np.array([np.sin(as_), np.cos(as_)])

def pose(t):
    P = at(t).copy()
    open_leg(P, 8, 9, 10, stride); open_leg(P, 11, 12, 13, stride)
    return P

# Which leg is planted during the step: its ankle moves backward relative to the hips.
hipc = lambda P: (P[8] + P[11]) / 2
# The planted foot is the one in front at the first contact.
stance = 10 if pose(a)[10, 0] > pose(a)[13, 0] else 13
# Re-time: planted ankle x (relative to hips) linear in frame index.
ts = np.linspace(a, b, 400); xs = np.array([pose(t)[stance, 0] - hipc(pose(t))[0] for t in ts])
xs = np.minimum.accumulate(xs)  # monotone backward
targets = np.linspace(xs[0], xs[-1], N + 1)
tk = [ts[min(np.searchsorted(-xs, -x), len(ts) - 1)] for x in targets]
step = [pose(t) for t in tk]
LEGS = ((8, 9, 10), (11, 12, 13)); ARMS = (R_ARM, L_ARM)
def limbswap(P):
    """The other step: each limb takes the other side's shape relative to its own root. Torso, shoulders,
    hips and face stay put (swapping those too turns the body around every step)."""
    Q = P.copy()
    for side_a, side_b in (LEGS, ARMS):
        for ja, jb in zip(side_a[1:], side_b[1:]):
            Q[ja] = P[side_a[0]] + (P[jb] - P[side_b[0]]); Q[jb] = P[side_b[0]] + (P[ja] - P[side_a[0]])
    return Q
rel = [p - hipc(p) for p in step]
# Close the step: frame N must equal frame 0 with the limbs swapped; spread the residual linearly.
err = rel[N] - limbswap(rel[0])
rel = [r - err * (k / N) for k, r in enumerate(rel)]
cyc = np.array([rel[k] for k in range(N)] + [limbswap(rel[k]) for k in range(N)])
other = 10 if stance == 13 else 13
st_of = [stance] * N + [other] * N; sw_of = [other] * N + [stance] * N
# Hips: seated so the PLANTED ankle is on the ground line; smoothed cyclically so the bob has no corner.
G = 661.0; hx = np.mean([hipc(p)[0] for p in step])
hy = np.array([G - cyc[k, st_of[k], 1] for k in range(2 * N)])
M = 2 * N; kk = np.arange(-8, 9); w = np.exp(-kk ** 2 / (2 * 2.5 ** 2)); w /= w.sum()
hy = hy.mean() + 0.6 * (hy - hy.mean())  # a softer bob: the full one read as a dip at every footfall
hy = np.array([sum(w[j] * hy[(i + kk[j]) % M] for j in range(len(kk))) for i in range(M)])
cyc[:, :, 0] += hx; cyc[:, :, 1] += hy[:, None]
# Double support: the back foot keeps its toe on the floor for the first part of the next step, so there is
# a moment with both feet down instead of a float between heel-off and heel strike.
TOE_OFF = 0.12
for k in range(M):
    # The planted foot stays on the line; the swinging foot keeps clearance until it lands at contact.
    cyc[k, st_of[k], 1] = G
    # Swing height: a smooth arc that rises early and lands exactly at contact (the source's own height
    # lifts the rear foot 24 px in one frame at toe-off).
    ph = (k % N) / N; q = max(ph - TOE_OFF, 0.0) / (1 - TOE_OFF)
    lift = 70 * np.sin(np.pi * q ** 0.7)  # a real swing: the foot clears the planted leg at passing
    knee = 9 if sw_of[k] == 10 else 12
    dy = (G - lift) - cyc[k, sw_of[k], 1]
    cyc[k, sw_of[k], 1] += dy; cyc[k, knee, 1] += 0.5 * dy
# Shoulders: in a side view they overlap; the source has them 64 px apart (a half-front torso),
# which made one arm swing wider than the other.
for f in cyc:
    mid = (f[2] + f[5]) / 2; f[2, 0] = mid[0]; f[5, 0] = mid[0]
# Arms: the detected arms of the source don't oppose the legs (the far arm was guessed), so each arm is
# rebuilt to swing against the thigh of its own side: nearly straight when it swings back, bending only
# as it comes forward. A strongly bent elbow reads as aiming (forward) or drawing from the holster (back),
# and the video model then paints a pistol in the hand.
ua = np.median(np.linalg.norm(S[:, 3, :2] - S[:, 2, :2], axis=1)); fa = np.median(np.linalg.norm(S[:, 4, :2] - S[:, 3, :2], axis=1))
for f in cyc:
    for (hip_, knee), (sh, el, wr) in (((8, 9), R_ARM), ((11, 12), L_ARM)):
        th = f[knee] - f[hip_]; thigh = np.arctan2(th[0], th[1])
        u = -0.75 * thigh; lo = u + 0.2 + 0.6 * max(u, 0.0)
        f[el] = f[sh] + ua * np.array([np.sin(u), np.cos(u)])
        f[wr] = f[el] + fa * np.array([np.sin(lo), np.cos(lo)])
# Feet: the body skeleton has no foot points, so the video model drew every boot flat and low. Each foot
# gets a pitch through the step (heel strike with the toe up, flat, heel-off rolling over the toe, toe
# pointing down early in the swing) and the ankle rises just enough that heel and toe stay above the floor.
HEEL, TOE, SOLE = np.array([-14.0, 18.0]), np.array([40.0, 20.0]), 20.0
def rot(v, a): return np.array([v[0] * np.cos(a) + v[1] * np.sin(a), -v[0] * np.sin(a) + v[1] * np.cos(a)])
def ss(x): x = min(max(x, 0.0), 1.0); return x * x * (3 - 2 * x)
def pitch(stance, p):
    if stance:
        return np.radians(20 * (1 - ss(p / 0.18)) - 28 * ss((p - 0.55) / 0.45))
    if p < TOE_OFF:  # still rolling over the pinned toe
        return np.radians(-28 - 27 * ss(p / TOE_OFF))
    return np.radians(-55 + 75 * ss(((p - TOE_OFF) / (1 - TOE_OFF)) ** 1.2))
feet = np.zeros((M, 2, 2, 2))  # frame, foot (right=10, left=13), heel/toe, xy
for k in range(M):
    p = (k % N) / N
    for fi, (ank, knee) in enumerate(((10, 9), (13, 12))):
        a = pitch(st_of[k] == ank, p)
        h, t = rot(HEEL, a), rot(TOE, a)
        floor_y = G + SOLE - max(h[1], t[1])
        dy = min(cyc[k, ank, 1], floor_y) - cyc[k, ank, 1]
        cyc[k, ank, 1] += dy; cyc[k, knee, 1] += 0.5 * dy
        feet[k, fi] = h, t  # relative to the ankle, which the knee solve may still nudge
# Toe-off: the pinned toe must also keep moving back with the floor, or it slides forward while the heel
# rises. Its x follows the planted-foot speed through the toe-off window; the offset this opens against the
# swing path is then faded out over the early swing.
v = np.median([cyc[(k + 1) % M, st_of[k], 0] - cyc[k, st_of[k], 0] for k in range(M) if 0.2 < (k % N) / N < 0.8])
for k in range(M):
    if (k % N) != 0: continue
    ank = sw_of[k]; fi = 0 if ank == 10 else 1; prev = (k - 1) % M
    toe0 = cyc[prev, ank, 0] + feet[prev, fi, 1, 0]
    for j in range(int(np.ceil(0.4 * N))):
        kk_ = (k + j) % M; p = j / N
        want = toe0 + v * (j + 1) - feet[kk_, fi, 1, 0]
        fade = 1.0 if p <= TOE_OFF else 1 - ss((p - TOE_OFF) / (0.4 - TOE_OFF))
        cyc[kk_, ank, 0] += fade * (want - cyc[kk_, ank, 0])
# Knees: solved from hip and ankle with the source's thigh and shin lengths, bending forward. Moving the
# knee only vertically kept the swinging leg nearly straight, so it dragged past the planted one.
thl = np.median(np.r_[np.linalg.norm(S[:, 9, :2] - S[:, 8, :2], axis=1), np.linalg.norm(S[:, 12, :2] - S[:, 11, :2], axis=1)])
shl = np.median(np.r_[np.linalg.norm(S[:, 10, :2] - S[:, 9, :2], axis=1), np.linalg.norm(S[:, 13, :2] - S[:, 12, :2], axis=1)])
# The seated hips left the planted knee bent 23-29 degrees (a crouch); raise the body so mid-stance is ~10.
d10 = np.sqrt(thl ** 2 + shl ** 2 + 2 * thl * shl * np.cos(np.radians(10)))
need = []
for k in range(M):
    if 0.25 <= (k % N) / N <= 0.6:
        hp = 8 if st_of[k] == 10 else 11; dx = cyc[k, st_of[k], 0] - cyc[k, hp, 0]
        need.append(cyc[k, hp, 1] - (cyc[k, st_of[k], 1] - np.sqrt(max(d10 ** 2 - dx ** 2, 0.0))))
raise_px = float(np.median(need))
upper = [j for j in range(18) if j not in (9, 10, 12, 13)]
cyc[:, upper, 1] -= raise_px
for f in cyc:
    for hp, kn, an in ((8, 9, 10), (11, 12, 13)):
        d = f[an] - f[hp]; L = np.linalg.norm(d)
        if L >= thl + shl:  # out of reach: straight leg, the foot stays where it is (never lifted off the floor)
            f[kn] = f[hp] + d * thl / (thl + shl); continue
        a = (thl ** 2 - shl ** 2 + L ** 2) / (2 * L); h = np.sqrt(max(thl ** 2 - a ** 2, 0.0))
        u = d / L; perp = np.array([u[1], -u[0]])
        if perp[0] < 0: perp = -perp  # knees point forward (she faces +x)
        f[kn] = f[hp] + a * u + h * perp
# The knee breaks before the toe leaves the floor in a real step; without this it snaps 22 degrees in one
# frame at toe-off. A short cyclic blur, then the thigh is restored to its length.
kw = np.exp(-np.arange(-3, 4) ** 2 / (2 * 1.5 ** 2)); kw /= kw.sum()
for hp, kn in ((8, 9), (11, 12)):
    sm = np.array([sum(kw[j] * cyc[(i + j - 3) % M, kn] for j in range(7)) for i in range(M)])
    for i in range(M):
        v = sm[i] - cyc[i, hp]; cyc[i, kn] = cyc[i, hp] + v / np.linalg.norm(v) * thl
# Swing foot: in the air the ankle is not rigid; the sole stays roughly square to the shin (toe trailing
# early, levelling at passing) and only near landing turns into the heel-first pose of the ground schedule.
for k in range(M):
    p = (k % N) / N; fi = 0 if sw_of[k] == 10 else 1; ank, kn = sw_of[k], (9 if sw_of[k] == 10 else 12)
    sh = cyc[k, ank] - cyc[k, kn]; phi = np.arctan2(sh[0], sh[1])
    w = ss((p - TOE_OFF) / 0.15) * (1 - ss((p - 0.6) / 0.35))
    a = (1 - w) * pitch(False, p) + w * (phi - np.radians(10))
    feet[k, fi] = rot(HEEL, a), rot(TOE, a)
spread = np.abs(cyc[:, 10, 0] - cyc[:, 13, 0]).max()
print('hips raised %.1f px' % raise_px)
print('cycle frames', len(cyc), 'max ankle spread px %.0f' % spread, 'planted leg', stance)
conf = np.array(S[:, :, 2]).min(0)
os.makedirs(out, exist_ok=True)
for k in range(n_out):
    f = cyc[k % len(cyc)]
    kps = [Keypoint(x / W, y / H) if conf[j] > 0.1 else None for j, (x, y) in enumerate(f)]
    canvas = draw_bodypose(np.zeros((H, W, 3), np.uint8), kps)
    # Same stick style as draw_bodypose, in each lower leg's colour (right 9-10, left 12-13).
    for fi, (ank, col) in enumerate(((10, (0, 255, 170)), (13, (0, 85, 255)))):
        hx, tx = f[ank] + feet[k % len(cyc), fi, 0], f[ank] + feet[k % len(cyc), fi, 1]
        for a_, b_ in ((f[ank], hx), (hx, tx), (tx, f[ank])):
            cv2.line(canvas, tuple(int(v) for v in a_), tuple(int(v) for v in b_), col, 4, cv2.LINE_AA)
    cv2.imwrite(f'{out}/{k:03d}.png', canvas[..., ::-1])
full = np.concatenate([cyc, np.repeat(conf[None, :, None], len(cyc), 0)], 2)
json.dump(full.tolist(), open(out + '.smoothed.json', 'w'))
json.dump((cyc[:, [10, 13], None, :] + feet).tolist(), open(out + '.feet.json', 'w'))
json.dump([float(t) for t in tk[:N]] * 2, open(out + '.times.json', 'w'))
