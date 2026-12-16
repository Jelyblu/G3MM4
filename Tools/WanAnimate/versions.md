# Versions that produced the installed walk (13-dic-2026)

| piece | version |
|---|---|
| ComfyUI | `35415ae` |
| ComfyUI-WanVideoWrapper | `a7439db` |
| comfyui_controlnet_aux (DWPose) | `c2655d2` |
| ComfyUI-VideoHelperSuite | `775ae69` |
| ComfyUI-KJNodes | `2a64f59` |
| ComfyUI-GGUF | `6ea2651` |
| torch | 2.11.0+cu128 (RTX 5070, 12 GB) |
| models | `download_models.py` (Wan 2.2 Animate 14B fp8 KJ v2, lightx2v distill LoRA, umt5-xxl, Wan 2.1 VAE, clip_vision_h) |

To reproduce byte for byte, check out these commits in `$COMFYUI_DIR` and `$COMFYUI_DIR/custom_nodes/<node>`
(`git -C <dir> checkout <commit>`). Newer versions should still work; the poses are deterministic, the video
model only by seed on the same versions and GPU.
