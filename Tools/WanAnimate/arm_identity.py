"""Does the near arm (the one with the yellow elbow stud) alternate, or is it forward on every step?
Usage: arm_identity.py <raw frame prefix> <pose.smoothed.json> [start=36]
Pass: |corr| with ONE skeleton elbow > 0.9. Fail: corr with max(R,L) > 0.9 (stud always on the forward arm)."""
import sys, glob, json, numpy as np, cv2
from PIL import Image
prefix, pose = sys.argv[1:3]; start = int(sys.argv[3]) if len(sys.argv) > 3 else 36
fs = sorted(glob.glob(prefix + '*.png')); K = np.array(json.load(open(pose)))
sx = []
for f in range(36):
    im = np.asarray(Image.open(fs[start + f]).convert('RGB')).astype(int); r, g, b = im[..., 0], im[..., 1], im[..., 2]
    m = ((r > 150) & (g > 120) & (b < 110) & (r - b > 70) & (abs(r - g) < 70) & (g < r + 10)).astype(np.uint8); m[:225] = 0; m[330:] = 0
    n, lab, st, cen = cv2.connectedComponentsWithStats(m, 8)
    sx.append(cen[1 + np.argmax(st[1:, 4])][0] if n > 1 else np.nan)
sh = (K[:, 2, 0] + K[:, 5, 0]) / 2; d = np.array(sx) - sh; ok = ~np.isnan(d)
c = lambda a: np.corrcoef(d[ok], a[ok])[0, 1]
cr, cl, cm = c(K[:, 3, 0] - sh), c(K[:, 6, 0] - sh), c(np.maximum(K[:, 3, 0], K[:, 6, 0]) - sh)
print('stud x - shoulder: %.0f..%.0f raw px, hidden in %d frames' % (np.nanmin(d), np.nanmax(d), (~ok).sum()))
print('corr with R elbow %.2f, L elbow %.2f, whichever is forward %.2f' % (cr, cl, cm))
print('PASS: arms alternate' if max(abs(cr), abs(cl)) > 0.9 else 'FAIL: the studded arm is forward on every step' if cm > 0.9 else 'UNCLEAR')
