# 오프닝 대화의 '연구원'(Art/Portrait/researcher_*) 과 비슷하게: 갈색 머리 + 안경 쓴 연구원 = researcher_g
#  - Tools/art_src/researcher_frames (안경 쓴 원본) 을 그대로 researcher_g 로 복사
#  - 대각선 아래(frontside)는 원본에 안경이 없어서 두 눈 위에 안경을 그려 넣는다
# 실행: python3 Tools/make_junior_glasses.py  → 그다음 python3 Tools/gen_sprite_heights.py
import glob
import os

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'art_src', 'researcher_frames')
ART = os.path.join(HERE, '..', 'Assets', 'Resources', 'Art')
FRAME = (28, 22, 30, 255)
LENS = (196, 214, 224, 255)
GLARE = (240, 248, 252, 255)


def eyes(a):
    # 피부 사이의 세로 2픽셀 검은 점 = 눈. 왼쪽 눈 (x, 위 y)
    H, W = a.shape[:2]
    dark = (a[..., 3] > 0) & (a[..., :3].max(2) < 70)
    found = []
    for y in range(4, H // 2):
        for x in range(1, W - 1):
            if dark[y, x] and dark[y + 1, x] and a[y, x - 1, 3] and a[y, x + 1, 3] and a[y, x - 1, 0] > 170 and a[y, x + 1, 0] > 170:   # 양옆이 밝은 피부
                found.append((x, y))
    # 같은 줄에 5~9칸 떨어진 두 점 = 두 눈 (머리카락 끝의 검은 점은 짝이 없어서 걸러짐)
    pts = set(found)
    for x, y in sorted(found, key=lambda p: (p[1], p[0])):
        for dx in range(5, 10):
            if (x + dx, y) in pts:
                return x, x + dx, y
    if found:   # 한쪽 눈만 보이면 (반대쪽은 머리카락에 가림) 7칸 옆을 다른 눈으로
        x, y = sorted(found, key=lambda p: (p[1], p[0]))[0]
        return x, x + 7, y
    return None


def put(a, x, y, c):
    if 0 <= y < a.shape[0] and 0 <= x < a.shape[1] and a[y, x, 3]:
        a[y, x] = c


def glasses(a):
    e = eyes(a)
    if e is None:
        return a, False
    xl, xr, y = e
    a = a.copy()
    for cx in (xl, xr):
        for x in range(cx - 2, cx + 3):
            put(a, x, y - 1, FRAME); put(a, x, y + 2, FRAME)
        for yy in (y, y + 1):
            put(a, cx - 2, yy, FRAME); put(a, cx + 2, yy, FRAME)
            for x in range(cx - 1, cx + 2):
                put(a, x, yy, LENS)
        put(a, cx - 1, y, GLARE)
    for x in range(xl + 3, xr - 2):
        put(a, x, y, FRAME)          # 코받침
    put(a, xl - 3, y, FRAME)         # 안경다리
    return a, True


def main():
    n = 0
    for f in sorted(glob.glob(os.path.join(SRC, '*_researcher_*.png'))):
        name = os.path.basename(f).replace('_researcher_', '_researcher_g_')
        a = np.asarray(Image.open(f).convert('RGBA'))
        if '_frontside' in name:
            a, ok = glasses(a)
            if not ok:
                print('눈을 못 찾음:', name)
        Image.fromarray(a).save(os.path.join(ART, name))
        n += 1
    print(n, '장 → researcher_g')


if __name__ == '__main__':
    main()
