"""DWPose keypoints of the driving frames through ComfyUI, saved as JSON for fixposes.py.
Usage: dwpose.py <drive dir> <name> [frames=36]  ->  $COMFYUI_DIR/output/g3mm4/<name>_kps_00001.json"""
import sys, os
sys.path.insert(0, os.path.dirname(__file__))
from comfy import run
from paths import OUTPUT
drive, name = os.path.abspath(sys.argv[1]), sys.argv[2]
cap = int(sys.argv[3]) if len(sys.argv) > 3 else 36
g = {
 '1': {'class_type': 'VHS_LoadImagesPath', 'inputs': {'directory': drive, 'image_load_cap': cap}},
 '2': {'class_type': 'DWPreprocessor', 'inputs': {'image': ['1', 0], 'detect_hand': 'enable', 'detect_body': 'enable', 'detect_face': 'enable', 'resolution': 736, 'bbox_detector': 'yolox_l.torchscript.pt', 'pose_estimator': 'dw-ll_ucoco_384_bs5.torchscript.pt', 'scale_stick_for_xinsr_cn': 'disable'}},
 '3': {'class_type': 'SavePoseKpsAsJsonFile', 'inputs': {'pose_kps': ['2', 1], 'filename_prefix': f'g3mm4/{name}_kps'}},
}
run(g)
print(os.path.join(OUTPUT, 'g3mm4', f'{name}_kps_00001.json'))
