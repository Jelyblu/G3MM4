"""Contact sheet of frames [a, b) of a generated sequence, plus frame-to-frame jump stats."""
import sys, glob, numpy as np
from PIL import Image
prefix, a, b, out = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), sys.argv[4]
fs = sorted(glob.glob(prefix + '*.png'))[a:b]
ims = [Image.open(f).convert('RGB') for f in fs]; w, h = ims[0].size; s = 3
cols = 12; rows = -(-len(ims) // cols)
st = Image.new('RGB', (w // s * cols, h // s * rows))
for k, im in enumerate(ims): st.paste(im.resize((w // s, h // s)), ((k % cols) * (w // s), (k // cols) * (h // s)))
st.save(out)
arr = [np.asarray(i).astype(float) for i in ims]
d = [np.abs(arr[i] - arr[i + 1]).mean() for i in range(len(arr) - 1)]
print('frames', len(ims), 'mean jump %.2f max %.2f at %d' % (np.mean(d), max(d), a + int(np.argmax(d))))
