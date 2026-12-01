# 설정 창 켜기/끄기 스위치 그림 → Assets/Resources/Art/UI/toggle_track_off.png, toggle_track_on.png, toggle_knob.png
# 버튼(frame_button)과 같은 색: 검은 테두리 + 금속 테두리, 켜지면 안쪽이 주인공 보라
import os
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Assets', 'Resources', 'Art', 'UI')
W, H = 26, 13
OUTL = (14, 12, 24, 255); RIM = (92, 90, 110, 255); RIMH = (150, 148, 170, 255)
OFF_IN = (30, 28, 44, 255); OFF_INH = (44, 41, 62, 255)
ON_IN = (122, 82, 204, 255); ON_INH = (164, 123, 230, 255)


def pill(w, h, inside, insideh):
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); px = im.load()
    r = (h - 1) / 2
    for y in range(h):
        for x in range(w):
            cx = min(max(x, r), w - 1 - r)
            d = ((x - cx) ** 2 + (y - r) ** 2) ** 0.5
            if d <= r + 0.3: px[x, y] = OUTL
            if d <= r - 0.8: px[x, y] = RIMH if y < r else RIM
            if d <= r - 1.9: px[x, y] = insideh if y < r - 1.5 else inside
    return im


def knob():
    s = 9; im = Image.new('RGBA', (s, s), (0, 0, 0, 0)); px = im.load(); r = (s - 1) / 2
    for y in range(s):
        for x in range(s):
            d = ((x - r) ** 2 + (y - r) ** 2) ** 0.5
            if d <= r + 0.75: px[x, y] = OUTL
            if d <= r - 0.45: px[x, y] = (214, 210, 228, 255) if y <= r else (164, 158, 184, 255)
    px[3, 2] = (255, 255, 255, 255); px[2, 3] = (240, 238, 248, 255)
    return im


pill(W, H, OFF_IN, OFF_INH).save(os.path.join(OUT, 'toggle_track_off.png'))
pill(W, H, ON_IN, ON_INH).save(os.path.join(OUT, 'toggle_track_on.png'))
knob().save(os.path.join(OUT, 'toggle_knob.png'))
print('ok')
