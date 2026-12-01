# 메인 화면 배경 움짤: Tools/art_src/menu/lab_bg_src.mp4 → Assets/Resources/Art/Menu/lab_N.png (초당 12장, 끝↔처음 이어지게)
#  - 마지막 몇 장(색이 바뀜)은 빼고 960×540 으로 (KEEP = 앞에서부터 쓸 원본 장 수)
#  - 끝부분 FADE 장을 처음 장면에 서서히 겹쳐서 반복할 때 튀지 않게
# 실행: python3 Tools/make_menu_bg.py   (ffmpeg 필요)
import glob
import os
import shutil
import subprocess
import tempfile

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'art_src', 'menu', 'lab_bg_src.mp4')
OUT = os.path.join(HERE, '..', 'Assets', 'Resources', 'Art', 'Menu')
FPS, W, H, FADE = 12, 960, 540, 10
KEEP = 119   # 원본(24fps) 0~118장만. 119장부터 색이 살짝 바뀜


def main():
    tmp = tempfile.mkdtemp()
    subprocess.run(['ffmpeg', '-v', 'error', '-i', SRC, '-vf', 'select=lt(n\\,%d),setpts=N/24/TB,fps=%d' % (KEEP, FPS), os.path.join(tmp, 'f_%03d.png')], check=True)
    frames = [np.asarray(Image.open(f).convert('RGB').resize((W, H), Image.LANCZOS)).astype(np.float32)
              for f in sorted(glob.glob(os.path.join(tmp, 'f_*.png')))]
    n = len(frames)
    out = []
    for i in range(n - FADE):
        f = frames[i]
        if i < FADE:
            t = i / FADE
            f = f * t + frames[n - FADE + i] * (1 - t)
        out.append(f)
    for old in glob.glob(os.path.join(OUT, 'lab_*.png')):
        os.remove(old)
    for i, f in enumerate(out):
        Image.fromarray(np.clip(f, 0, 255).astype(np.uint8)).quantize(256, method=Image.Quantize.MEDIANCUT).save(os.path.join(OUT, 'lab_%d.png' % i), optimize=True)
    shutil.rmtree(tmp)
    print(len(out), 'frames')


if __name__ == '__main__':
    main()
