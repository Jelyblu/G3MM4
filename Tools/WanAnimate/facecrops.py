"""Face crops (512x512) of the driving frames, centred on the smoothed face keypoints.
Usage: facecrops.py <drive dir> <pose .smoothed.json> <out dir> <frames> [times.json]
With gaitcycle's times.json, frame k is cut from the source frame its pose was taken from, so the face
follows the re-timed cycle instead of the original 36-frame order."""
import sys, json, os, numpy as np
from PIL import Image
drive, kps_json, out, n = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4])
S = np.array(json.load(open(kps_json))); T = len(S); os.makedirs(out, exist_ok=True)
times = json.load(open(sys.argv[5])) if len(sys.argv) > 5 else None
for k in range(n):
    i = int(round(times[k % len(times)])) % T if times else k % T
    f = S[i]; face = f[[0, 14, 15, 16, 17]]; face = face[face[:, 2] > 0.1][:, :2]
    c = face.mean(0); size = max(2.6 * np.linalg.norm(f[0, :2] - f[1, :2]), 60)
    im = Image.open(f'{drive}/{i:03d}.png').convert('RGB'); pad = 200
    big = Image.new('RGB', (im.width + 2 * pad, im.height + 2 * pad), im.getpixel((2, 2))); big.paste(im, (pad, pad))
    big.crop((int(c[0] - size / 2) + pad, int(c[1] - size / 2) + pad, int(c[0] + size / 2) + pad, int(c[1] + size / 2) + pad)).resize((512, 512), Image.LANCZOS).save(f'{out}/{k:03d}.png')
print('faces', n)
