"""Builds a painted sprite sheet whose frames all come from painted KEY frames, moved by the
optical flow of the original pixel-art animation. Continuity comes from the pixel art's own
motion, not from the generator agreeing with itself frame after frame."""
import sys, json
import numpy as np, cv2
from PIL import Image
sys.path.insert(0, '.')
from key import key_green

UP = 3  # working scale over the pixel-art cell

def cells(sheet_path):
    im = Image.open(sheet_path).convert('RGBA'); cw, ch = im.width // 6, im.height // 6
    out = []
    for i in range(36):
        c = im.crop(((i % 6) * cw, (i // 6) * ch, (i % 6 + 1) * cw, (i // 6 + 1) * ch)).resize((cw * UP, ch * UP), Image.LANCZOS)
        out.append(np.asarray(c).astype(np.float32))
    return out, cw, ch

def gray(rgba):
    a = rgba[..., 3:4] / 255
    rgb = rgba[..., :3] * a + 128 * (1 - a)  # flat backdrop so the silhouette edge carries motion
    # Blurred: the pixel art's dithered sparkles change every frame and would read as motion.
    return cv2.GaussianBlur(cv2.cvtColor(rgb.astype(np.uint8), cv2.COLOR_RGB2GRAY), (0, 0), 2.5)

DIS = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)

def flow_to(src_gray, dst_gray):
    flow = DIS.calc(dst_gray, src_gray, None)  # for each dst pixel, where it sits in src
    return cv2.GaussianBlur(flow, (0, 0), 6)  # keep body motion, drop local swirls

def warp(painted, src_gray, dst_gray, flow=None):
    """Moves `painted` (drawn over src) onto dst's pose."""
    flow = flow_to(src_gray, dst_gray) if flow is None else flow
    h, w = dst_gray.shape
    gx, gy = np.meshgrid(np.arange(w), np.arange(h))
    mx = (gx + flow[..., 0]).astype(np.float32); my = (gy + flow[..., 1]).astype(np.float32)
    # Premultiplied, so transparent pixels never bleed colour into the edge.
    pm = painted.copy(); pm[..., :3] *= pm[..., 3:4] / 255
    w_ = cv2.remap(pm, mx, my, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT, borderValue=0)
    return w_

def unpremultiply(pm):
    out = pm.copy(); a = np.maximum(pm[..., 3:4], 1e-3) / 255
    out[..., :3] = np.where(pm[..., 3:4] > 0.5, pm[..., :3] / a, 0)
    return out

def build(sheet_path, keys, out_path):
    """keys: {frame_index: painted RGBA image path (green screen or keyed), cropped to the cell}."""
    pix, cw, ch = cells(sheet_path)
    grays = [gray(c) for c in pix]
    painted = {}
    for k, path in keys.items():
        img = Image.open(path)
        img = key_green(img) if img.mode != 'RGBA' else img
        painted[k] = np.asarray(img.resize((cw * UP, ch * UP), Image.LANCZOS)).astype(np.float32)
    ks = sorted(painted)
    sheet = Image.new('RGBA', (cw * 2 * 6, ch * 2 * 6), (0, 0, 0, 0))
    for i in range(36):
        if len(ks) == 1:
            k = ks[0]; flow = flow_to(grays[k], grays[i])
            # Close the loop: the last frames lean towards frame 0's pose, so 35 -> 0 has no jump.
            CLOSE = 6
            if i >= 36 - CLOSE:
                t = (i - (36 - CLOSE) + 1) / (CLOSE + 1)
                flow = flow * (1 - t) + flow_to(grays[k], grays[0]) * t
            pm = warp(painted[k], grays[k], grays[i], flow)
        else:
            # Cyclic neighbours: blend the warps of the key before and the key after.
            prev = max([k for k in ks if k <= i], default=ks[-1]); nxt = min([k for k in ks if k > i], default=ks[0])
            span = (nxt - prev) % 36 or 36; t = ((i - prev) % 36) / span
            a = warp(painted[prev], grays[prev], grays[i]); b = warp(painted[nxt], grays[nxt], grays[i])
            pm = a * (1 - t) + b * t
        frame = Image.fromarray(unpremultiply(pm).clip(0, 255).astype(np.uint8)).resize((cw * 2, ch * 2), Image.LANCZOS)
        sheet.paste(frame, ((i % 6) * cw * 2, (i // 6) * ch * 2))
    sheet.save(out_path); print(out_path, sheet.size)

if __name__ == '__main__':
    spec = json.loads(sys.argv[3])
    build(sys.argv[1], {int(k): v for k, v in spec.items()}, sys.argv[2])
