from huggingface_hub import hf_hub_download
import shutil, os
import sys; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from paths import MODELS as M
jobs = [
 ("Kijai/WanVideo_comfy_fp8_scaled", "Wan22Animate/Wan2_2-Animate-14B_fp8_scaled_e4m3fn_KJ_v2.safetensors", "diffusion_models/WanVideo"),
 ("Kijai/WanVideo_comfy", "Lightx2v/lightx2v_I2V_14B_480p_cfg_step_distill_rank64_bf16.safetensors", "loras/WanVideo"),
 ("Kijai/WanVideo_comfy", "umt5-xxl-enc-bf16.safetensors", "text_encoders"),
 ("Kijai/WanVideo_comfy", "Wan2_1_VAE_bf16.safetensors", "vae/wanvideo"),
 ("Comfy-Org/Wan_2.1_ComfyUI_repackaged", "split_files/clip_vision/clip_vision_h.safetensors", "clip_vision"),
]
for repo, f, sub in jobs:
    d = os.path.join(M, sub); os.makedirs(d, exist_ok=True)
    dst = os.path.join(d, os.path.basename(f))
    if os.path.exists(dst): print('ya está', dst, flush=True); continue
    p = hf_hub_download(repo, f); shutil.copy(p, dst) if not os.path.exists(dst) else None
    print('ok', dst, os.path.getsize(dst) // 2**20, 'MB', flush=True)
print('TODO DESCARGADO')
