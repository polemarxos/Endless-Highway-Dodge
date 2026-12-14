"""Generates the Endless Highway Dodge app icon: a red car seen from behind on a highway at sunset.

Writes Assets/Highway/Icon/icon.png (full icon), icon_bg.png and icon_fg.png
(Android adaptive icon layers). Run: python3 tools/make_icon.py
"""
import os

from PIL import Image, ImageDraw

S = 1024
SS = 3
W = S * SS
OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Highway", "Icon")


def hexc(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def lerp(a, b, t):
    return tuple(int(a[i] * (1 - t) + b[i] * t) for i in range(4))


HOR = int(W * 0.46)


def background():
    img = Image.new("RGBA", (W, W))
    d = ImageDraw.Draw(img)
    for y in range(HOR):
        t = y / HOR
        c = lerp(hexc("#2B2E6B"), hexc("#F2784B"), t ** 1.4) if t < 0.85 else lerp(hexc("#F2784B"), hexc("#FFC46B"), (t - 0.85) / 0.15)
        d.line([(0, y), (W, y)], fill=c)
    # sun
    cx, cy, r = W // 2, HOR - int(W * 0.02), int(W * 0.13)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=hexc("#FFE08A"))
    for i in range(5):  # sun stripes
        yy = cy + int(r * 0.2) + i * int(r * 0.17)
        d.rectangle([cx - r, yy, cx + r, yy + int(r * 0.06) + i * 4], fill=lerp(hexc("#F2784B"), hexc("#FFC46B"), 0.4))
    # hills
    d.polygon([(0, HOR), (int(W * 0.18), HOR - int(W * 0.06)), (int(W * 0.38), HOR)], fill=hexc("#5B3A6E"))
    d.polygon([(int(W * 0.6), HOR), (int(W * 0.82), HOR - int(W * 0.08)), (W, HOR - int(W * 0.03)), (W, HOR)], fill=hexc("#5B3A6E"))
    # grass
    d.rectangle([0, HOR, W, W], fill=hexc("#3E7D3A"))
    # road (perspective trapezoid)
    vx = W // 2
    top_w, bot_w = int(W * 0.02), int(W * 1.3)
    d.polygon([(vx - top_w, HOR), (vx + top_w, HOR), (vx + bot_w // 2, W), (vx - bot_w // 2, W)], fill=hexc("#3A3D45"))
    # edge lines
    for s in (-1, 1):
        d.polygon([(vx + s * top_w, HOR), (vx + s * (top_w + 4)), (vx + s * (bot_w // 2 - 20), W), (vx + s * (bot_w // 2 - 80), W)] if False else
                  [(vx + s * top_w, HOR), (vx + s * (top_w + 6), HOR), (vx + s * (bot_w // 2 - 40), W), (vx + s * (bot_w // 2 - 110), W)],
                  fill=hexc("#F6C445") if s < 0 else hexc("#F2F2F2"))
    # dashed lane lines (two lanes split into thirds)
    for lane in (-1, 1):
        for k in range(7):
            t0 = (k / 7.0) ** 1.8
            t1 = ((k + 0.5) / 7.0) ** 1.8
            y0, y1 = HOR + (W - HOR) * t0, HOR + (W - HOR) * t1
            def xat(y, off):
                t = (y - HOR) / (W - HOR)
                half = top_w + (bot_w / 2 - top_w) * t
                return vx + off * half / 3
            w0, w1 = 2 + 10 * t0, 2 + 10 * t1
            d.polygon([(xat(y0, lane) - w0, y0), (xat(y0, lane) + w0, y0), (xat(y1, lane) + w1, y1), (xat(y1, lane) - w1, y1)], fill=hexc("#F2F2F2"))
    return img


def car_layer():
    layer = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    cx = W // 2
    base = int(W * 0.80)
    bw, bh = int(W * 0.40), int(W * 0.13)
    red, dark, glass = hexc("#E53935"), hexc("#9E1F1C"), hexc("#2B3A4A")
    # shadow
    d.ellipse([cx - bw * 0.62, base - 30, cx + bw * 0.62, base + 70], fill=(0, 0, 0, 90))
    # tyres
    for s in (-1, 1):
        x = cx + s * (bw // 2 - 70)
        d.rounded_rectangle([x - 70, base - 90, x + 70, base + 40], 30, fill=hexc("#1A1A1A"))
    # body
    d.rounded_rectangle([cx - bw // 2, base - bh - 40, cx + bw // 2, base - 10], 60, fill=red)
    d.rounded_rectangle([cx - bw // 2, base - 90, cx + bw // 2, base - 10], 50, fill=dark)
    # cabin
    cw = int(bw * 0.74)
    d.polygon([(cx - cw // 2, base - bh - 40), (cx + cw // 2, base - bh - 40), (cx + cw // 2 - 70, base - bh - 260), (cx - cw // 2 + 70, base - bh - 260)], fill=red)
    d.polygon([(cx - cw // 2 + 45, base - bh - 60), (cx + cw // 2 - 45, base - bh - 60), (cx + cw // 2 - 100, base - bh - 235), (cx - cw // 2 + 100, base - bh - 235)], fill=glass)
    d.polygon([(cx - cw // 2 + 120, base - bh - 80), (cx - cw // 2 + 210, base - bh - 80), (cx - cw // 2 + 170, base - bh - 220), (cx - cw // 2 + 140, base - bh - 220)], fill=(255, 255, 255, 50))
    # tail lights
    for s in (-1, 1):
        x0 = cx + s * (bw // 2 - 40)
        d.rounded_rectangle([min(x0, x0 - s * 190), base - bh - 10, max(x0, x0 - s * 190), base - bh + 50], 18, fill=hexc("#FF3B30"))
        d.rounded_rectangle([min(x0, x0 - s * 190) + 20, base - bh, max(x0, x0 - s * 190) - 20, base - bh + 20], 10, fill=hexc("#FFB3AD"))
    # plate
    d.rounded_rectangle([cx - 110, base - 80, cx + 110, base - 30], 10, fill=hexc("#F5F5F5"))
    # speed streaks
    for i, (x, y, l) in enumerate([(0.12, 0.62, 0.16), (0.08, 0.72, 0.2), (0.82, 0.6, 0.14), (0.86, 0.7, 0.18)]):
        d.rounded_rectangle([W * x, W * y, W * (x + l * (1 if x < 0.5 else 0.7)), W * y + 18], 9, fill=(255, 255, 255, 140))
    return layer


def main():
    os.makedirs(OUT, exist_ok=True)
    bg = background()
    car = car_layer()
    full = Image.alpha_composite(bg, car)
    full.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon.png"))
    bg.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_bg.png"))
    # adaptive foreground: car shrunk to the 66% safe zone
    fg = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    small = car.resize((int(W * 0.78), int(W * 0.78)), Image.LANCZOS)
    fg.alpha_composite(small, (int(W * 0.11), int(W * 0.06)))
    fg.resize((S, S), Image.LANCZOS).save(os.path.join(OUT, "icon_fg.png"))


if __name__ == "__main__":
    main()
