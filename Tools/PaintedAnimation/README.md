# Shared pieces for the painted character sheets

- `pixel/`: the original pixel-art sheets. Their motion drives every painted animation.
- `key.py`: removes a green screen by chromaticity (used by `Tools/WanAnimate/pack.py` for the edges).
- `propagate.py <pixel sheet> <out.png> '{"<frame>": "<painted master>"}'`: moves one painted master with
  the pixel art's optical flow. It was used for Aegis's idle (`masters/aegis_f29.png`, frame 29).

The walk and idle of G3MM4 are made with `Tools/WanAnimate/` instead.
