"""Where ComfyUI lives: $COMFYUI_DIR, or ~/ComfyUI when it is not set."""
import os
COMFY = os.path.expanduser(os.environ.get('COMFYUI_DIR', '~/ComfyUI'))
OUTPUT = os.path.join(COMFY, 'output')
MODELS = os.path.join(COMFY, 'models')
