# 대화창 인물 그림(Tools/art_src/portrait/*_src.png) 가장자리에 남은 분홍 배경색 지우기 → Assets/Resources/Art/Portrait
#  - 투명한 곳과 맞닿은 분홍빛 픽셀을 투명하게 (몇 번 반복해서 두 겹짜리 테두리도)
#  - 남은 가장자리 픽셀의 분홍 기운 빼기 (r·b 를 낮춤)
#  - 연구원(researcher_*)·군인(soldier_*)은 왼쪽을 보게 좌우 반전 (대화창 오른쪽에 서는 쪽)
# 실행: python3 Tools/clean_portrait_fringe.py
import glob
import os

import numpy as np
from PIL import Image, ImageOps

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, 'art_src', 'portrait')
OUT = os.path.join(HERE, '..', 'Assets', 'Resources', 'Art', 'Portrait')


def pinkish(a):
    r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
    return (np.abs(r - b) < 70) & (r - g > 45) & (b - g > 35) & (r > 90)


def edge(op):
    p = np.pad(op, 1)
    inner = p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
    return op & ~inner


def clean(a, holes=True):
    a = a.copy()
    if holes:   # 머리카락·손가락 사이처럼 안쪽에 갇힌 분홍 배경도 투명하게
        a[pinkish(a) & (a[..., 3] > 0)] = 0
    for _ in range(3):
        op = a[..., 3] > 0
        kill = edge(op) & pinkish(a)
        if not kill.any():
            break
        a[kill] = 0
    # 반투명 픽셀 정리 (뚜렷하게)
    a[..., 3] = np.where(a[..., 3] > 100, 255, 0)
    # 가장자리 2겹의 남은 분홍 기운: r·b 를 g 쪽으로 당김
    op = a[..., 3] > 0
    e = edge(op)
    p = np.pad(e, 1)
    near = e | p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
    near &= op
    r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
    spill = near & (r - g > 25) & (b - g > 25) & (np.abs(r - b) < 70)
    m = np.minimum(r, b)
    k = np.clip(m - g, 0, None)
    a[..., 0] = np.where(spill, np.clip(r - k, 0, 255), r)
    a[..., 2] = np.where(spill, np.clip(b - k, 0, 255), b)
    return a


def main():
    for f in sorted(glob.glob(os.path.join(SRC, '*_src.png'))):
        name = os.path.basename(f).replace('_src', '')
        a = clean(np.asarray(Image.open(f).convert('RGBA')), holes=name != 'senior_5.png')   # senior_5 는 보라 시약병이 분홍과 비슷해서 안쪽은 건드리지 않음
        im = Image.fromarray(a)
        bb = Image.fromarray((a[..., 3] > 0).astype('uint8') * 255).getbbox()
        im = im.crop(bb)
        if name.startswith('researcher_') or name.startswith('soldier_'):
            im = ImageOps.mirror(im)
        im.save(os.path.join(OUT, name))
        left = (pinkish(np.asarray(im)) & (np.asarray(im)[..., 3] > 0)).sum()
        print(name, im.size, '남은 분홍', left)


if __name__ == '__main__':
    main()
