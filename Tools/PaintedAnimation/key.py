import numpy as np
from PIL import Image, ImageFilter

def key_green(img):
    """Chroma key by chromaticity, not brightness: dark green shadows share the screen's
    chromaticity and go, a near-black suit is neutral and stays."""
    im = np.asarray(img.convert('RGB')).astype(np.float32)
    h, w, _ = im.shape
    border = np.concatenate([im[:4].reshape(-1, 3), im[-4:].reshape(-1, 3), im[:, :4].reshape(-1, 3), im[:, -4:].reshape(-1, 3)])
    bg = np.median(border, axis=0)
    s = im.sum(-1, keepdims=True) + 1e-3
    c = im / s
    cbg = bg / bg.sum()
    d = np.linalg.norm(c - cbg, axis=-1)
    # Green-dominant pixels are judged by distance to the screen colour; anything else is opaque.
    gdom = im[..., 1] - np.maximum(im[..., 0], im[..., 2])
    a = np.clip((d - 0.07) / 0.12, 0, 1)
    a = np.where(gdom <= 4, 1.0, a)
    a[a < 0.12] = 0
    A = Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.7))
    a = np.asarray(A).astype(np.float32) / 255
    # Despill: no pixel of the subject may be greener than its red or blue.
    im[..., 1] = np.minimum(im[..., 1], np.maximum(im[..., 0], im[..., 2]))
    # Bleed opaque colour into the transparent margin, so bilinear sampling has no dark/green fringe.
    pm = Image.fromarray((im * a[..., None]).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4))
    pa = Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4))
    bleed = np.asarray(pm).astype(np.float32) / (np.asarray(pa).astype(np.float32)[..., None] / 255 + 1e-3)
    rgb = np.where(a[..., None] > 0.5, im, bleed)
    return Image.fromarray(np.dstack([rgb, a * 255]).clip(0, 255).astype(np.uint8))
