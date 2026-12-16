"""Wan 2.2 Animate: the reference painting moved by a pose sequence. Every frame is generated jointly,
so the video model keeps the design consistent across frames.
Usage: animate.py <name> <ref image in ComfyUI/input> <pose dir> <face dir> <prompt> [seed] [frames]"""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from comfy import run
# Base negative of WanVideoWrapper's wanvideo_WanAnimate_example_01.json (commit a7439db), kept here so an
# update of the node can't change the result.
NEG = '色调艳丽，过曝，静态，细节模糊不清，字幕，风格，作品，画作，画面，静止，整体发灰，最差质量，低质量，JPEG压缩残留，丑陋的，残缺的，多余的手指，画得不好的手部，画得不好的脸部，畸形的，毁容的，形态畸形的肢体，手指融合，静止不动的画面，杂乱的背景，三条腿，背景人很多，倒着走'
# Added to the base negative. The default fought G3MM4's painted pistol; a character who should hold
# something (Aegis's sword) passes its own through NEG_EXTRA.
NEG_EXTRA_DEFAULT = (', 3d render, plastic doll, toy figure, glossy cgi, holding gun, weapon in hand, pistol, handgun, object in hand, blurry, deformed limbs, extra limbs, missing limbs, flicker, changing clothes, background change')

def graph(name, ref, pose, face, prompt, seed=42, frames=77, neg_extra=None, W=544, H=736, prefix=None, swap=40):
    # swap: transformer blocks kept in RAM instead of VRAM. Only moves weights; with 40 the 14B model fits a 12 GB card.
    neg = NEG + (NEG_EXTRA_DEFAULT if neg_extra is None else neg_extra)
    return {
     'model': {'class_type': 'WanVideoModelLoader', 'inputs': {'model': 'WanVideo/Wan2_2-Animate-14B_fp8_scaled_e4m3fn_KJ_v2.safetensors', 'base_precision': 'bf16', 'quantization': 'disabled', 'load_device': 'offload_device', 'attention_mode': 'sdpa'}},
     'loras': {'class_type': 'WanVideoLoraSelectMulti', 'inputs': {'lora_0': 'WanVideo/lightx2v_I2V_14B_480p_cfg_step_distill_rank64_bf16.safetensors', 'strength_0': 1.0, 'lora_1': 'none', 'strength_1': 1, 'lora_2': 'none', 'strength_2': 1, 'lora_3': 'none', 'strength_3': 1, 'lora_4': 'none', 'strength_4': 1, 'merge_loras': False}},
     'setlora': {'class_type': 'WanVideoSetLoRAs', 'inputs': {'model': ['model', 0], 'lora': ['loras', 0]}},
     'swapargs': {'class_type': 'WanVideoBlockSwap', 'inputs': {'blocks_to_swap': swap, 'offload_img_emb': True, 'offload_txt_emb': True, 'use_non_blocking': True, 'vace_blocks_to_swap': 0, 'prefetch_blocks': 1, 'block_swap_debug': False}},
     'swap': {'class_type': 'WanVideoSetBlockSwap', 'inputs': {'model': ['setlora', 0], 'block_swap_args': ['swapargs', 0]}},
     'vae': {'class_type': 'WanVideoVAELoader', 'inputs': {'model_name': 'wanvideo/Wan2_1_VAE_bf16.safetensors', 'precision': 'bf16'}},
     'clipv': {'class_type': 'CLIPVisionLoader', 'inputs': {'clip_name': 'clip_vision_h.safetensors'}},
     'refload': {'class_type': 'LoadImage', 'inputs': {'image': ref}},
     'ref': {'class_type': 'ImageResizeKJv2', 'inputs': {'image': ['refload', 0], 'width': W, 'height': H, 'upscale_method': 'lanczos', 'keep_proportion': 'stretch', 'pad_color': '0, 255, 0', 'crop_position': 'center', 'divisible_by': 16}},
     'clipenc': {'class_type': 'WanVideoClipVisionEncode', 'inputs': {'clip_vision': ['clipv', 0], 'image_1': ['ref', 0], 'strength_1': 1.0, 'strength_2': 1.0, 'crop': 'center', 'combine_embeds': 'average', 'force_offload': True, 'tiles': 0, 'ratio': 0.5}},
     'pose': {'class_type': 'VHS_LoadImagesPath', 'inputs': {'directory': pose, 'image_load_cap': frames}},
     'face': {'class_type': 'VHS_LoadImagesPath', 'inputs': {'directory': face, 'image_load_cap': frames}},
     'text': {'class_type': 'WanVideoTextEncodeCached', 'inputs': {'model_name': 'umt5-xxl-enc-bf16.safetensors', 'precision': 'bf16', 'positive_prompt': prompt, 'negative_prompt': neg, 'quantization': 'disabled', 'use_disk_cache': True, 'device': 'cpu'}},
     'embeds': {'class_type': 'WanVideoAnimateEmbeds', 'inputs': {'vae': ['vae', 0], 'width': W, 'height': H, 'num_frames': frames, 'force_offload': True, 'frame_window_size': 77, 'colormatch': 'disabled', 'pose_strength': 1.0, 'face_strength': 1.0, 'clip_embeds': ['clipenc', 0], 'ref_images': ['ref', 0], 'pose_images': ['pose', 0], 'face_images': ['face', 0], 'tiled_vae': False}},
     'sampler': {'class_type': 'WanVideoSampler', 'inputs': {'model': ['swap', 0], 'image_embeds': ['embeds', 0], 'steps': 6, 'cfg': 1.0, 'shift': 5.0, 'seed': seed, 'force_offload': True, 'scheduler': 'dpm++_sde', 'riflex_freq_index': 0, 'text_embeds': ['text', 0]}},
     'decode': {'class_type': 'WanVideoDecode', 'inputs': {'vae': ['vae', 0], 'samples': ['sampler', 0], 'enable_vae_tiling': False, 'tile_x': 272, 'tile_y': 272, 'tile_stride_x': 144, 'tile_stride_y': 128}},
     'save': {'class_type': 'SaveImage', 'inputs': {'images': ['decode', 0], 'filename_prefix': prefix or f'g3mm4/anim_{name}_s{seed}'}},
    }
if __name__ == '__main__':
    name, ref, pose, face, prompt = sys.argv[1:6]
    seed = int(sys.argv[6]) if len(sys.argv) > 6 else 42
    frames = int(sys.argv[7]) if len(sys.argv) > 7 else 77
    files, t, nodes = run(graph(name, ref, pose, face, prompt, seed, frames, os.environ.get('NEG_EXTRA')))
    print(name, len(files), 'frames in', round(t), 's'); print(files[0] if files else '')
    if nodes: print('per node (s):', json.dumps(nodes))
