"""
Sky Glider - Original 2D Sprite Generator (PIC: Zidnii)
Generates crisp, anti-aliased minimalist sci-fi sky sprites (RGBA PNG <= 1024 px)
for Assets/Games/SkyGlider/Sprites/.
"""

import math
import os
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.normpath(os.path.join(HERE, "..", "Sprites"))
os.makedirs(OUT_DIR, exist_ok=True)

# Palette from PRD
BG_LIGHT = (228, 236, 239, 255)      # #E4ECEF
SURFACE = (207, 220, 226, 255)       # #CFDCE2
ACCENT_BLUE = (47, 110, 158, 255)    # #2F6E9E
DARK_INK = (31, 47, 58, 255)         # #1F2F3A
WHITE = (255, 255, 255, 255)
CYAN_GLOW = (77, 184, 232, 255)
CYAN_BRIGHT = (158, 232, 255, 255)
STONE_MAIN = (146, 161, 171, 255)
STONE_DARK = (103, 118, 130, 255)
STONE_LIGHT = (186, 198, 206, 255)
MOVING_MAIN = (47, 110, 158, 255)
MOVING_LIGHT = (89, 155, 204, 255)
MOVING_DARK = (32, 76, 112, 255)


def make_supersampled(w, h, scale, draw_fn):
    img = Image.new("RGBA", (w * scale, h * scale), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    draw_fn(draw, w * scale, h * scale, scale)
    return img.resize((w, h), Image.Resampling.LANCZOS)


def save_sprite(name, img):
    path = os.path.join(OUT_DIR, name)
    img.save(path, "PNG")
    print(f"Saved {name} ({img.width}x{img.height})")


# 1. Glider Idle (compact minimalist pilot + folded wing pack)
def draw_glider_idle(d, W, H, s):
    cx, cy = W // 2, H // 2
    # Subtle folded wing silhouette behind body
    wing_pts = [
        (cx - 58 * s, cy + 16 * s),
        (cx - 22 * s, cy - 28 * s),
        (cx + 22 * s, cy - 28 * s),
        (cx + 58 * s, cy + 16 * s),
        (cx + 30 * s, cy + 28 * s),
        (cx - 30 * s, cy + 28 * s),
    ]
    d.polygon(wing_pts, fill=ACCENT_BLUE, outline=DARK_INK)
    # Wing trim
    d.line([(cx - 52 * s, cy + 15 * s), (cx, cy - 16 * s), (cx + 52 * s, cy + 15 * s)],
           fill=SURFACE, width=5 * s)

    # Torso capsule
    d.rounded_rectangle([cx - 22 * s, cy - 16 * s, cx + 22 * s, cy + 44 * s],
                        radius=14 * s, fill=SURFACE, outline=DARK_INK, width=5 * s)
    # Chest accent stripe
    d.rounded_rectangle([cx - 12 * s, cy + 2 * s, cx + 12 * s, cy + 30 * s],
                        radius=6 * s, fill=ACCENT_BLUE)

    # Legs / boots
    d.rounded_rectangle([cx - 18 * s, cy + 38 * s, cx - 4 * s, cy + 64 * s],
                        radius=6 * s, fill=DARK_INK)
    d.rounded_rectangle([cx + 4 * s, cy + 38 * s, cx + 18 * s, cy + 64 * s],
                        radius=6 * s, fill=DARK_INK)

    # Helmet / head
    d.ellipse([cx - 24 * s, cy - 58 * s, cx + 24 * s, cy - 10 * s],
              fill=WHITE, outline=DARK_INK, width=5 * s)
    # Visor
    d.rounded_rectangle([cx - 15 * s, cy - 44 * s, cx + 15 * s, cy - 24 * s],
                        radius=8 * s, fill=ACCENT_BLUE, outline=DARK_INK, width=3 * s)
    # Visor glint
    d.line([(cx - 8 * s, cy - 38 * s), (cx + 6 * s, cy - 38 * s)], fill=CYAN_BRIGHT, width=3 * s)


# 2. Glider Glide (expanded sleek hang-glider wing + aerodynamic ribs)
def draw_glider_glide(d, W, H, s):
    cx, cy = W // 2, H // 2
    # Main wide delta wing
    wing_outer = [
        (cx, cy - 56 * s),
        (cx + 114 * s, cy + 8 * s),
        (cx + 96 * s, cy + 28 * s),
        (cx + 38 * s, cy + 14 * s),
        (cx, cy + 22 * s),
        (cx - 38 * s, cy + 14 * s),
        (cx - 96 * s, cy + 28 * s),
        (cx - 114 * s, cy + 8 * s),
    ]
    d.polygon(wing_outer, fill=ACCENT_BLUE, outline=DARK_INK)

    # Inner light sail panels
    left_panel = [
        (cx - 4 * s, cy - 42 * s),
        (cx - 96 * s, cy + 10 * s),
        (cx - 38 * s, cy + 8 * s),
    ]
    right_panel = [
        (cx + 4 * s, cy - 42 * s),
        (cx + 96 * s, cy + 10 * s),
        (cx + 38 * s, cy + 8 * s),
    ]
    d.polygon(left_panel, fill=MOVING_LIGHT)
    d.polygon(right_panel, fill=MOVING_LIGHT)

    # Wing leading edge highlight & outline
    d.line([(cx - 114 * s, cy + 8 * s), (cx, cy - 56 * s), (cx + 114 * s, cy + 8 * s)],
           fill=DARK_INK, width=6 * s)
    d.line([(cx - 102 * s, cy + 7 * s), (cx, cy - 49 * s), (cx + 102 * s, cy + 7 * s)],
           fill=WHITE, width=3 * s)

    # Pilot suspended underneath
    d.rounded_rectangle([cx - 16 * s, cy + 2 * s, cx + 16 * s, cy + 48 * s],
                        radius=10 * s, fill=SURFACE, outline=DARK_INK, width=4 * s)
    d.ellipse([cx - 18 * s, cy - 24 * s, cx + 18 * s, cy + 12 * s],
              fill=WHITE, outline=DARK_INK, width=4 * s)
    d.rounded_rectangle([cx - 11 * s, cy - 13 * s, cx + 11 * s, cy + 1 * s],
                        radius=5 * s, fill=ACCENT_BLUE)
    # Boots
    d.rounded_rectangle([cx - 13 * s, cy + 44 * s, cx - 3 * s, cy + 66 * s], radius=4 * s, fill=DARK_INK)
    d.rounded_rectangle([cx + 3 * s, cy + 44 * s, cx + 13 * s, cy + 66 * s], radius=4 * s, fill=DARK_INK)


# 3. Cloud Platform (white-bluish rounded, soft bottom shade)
def draw_platform_cloud(d, W, H, s):
    pad_x = 24 * s
    top_y = 64 * s
    bot_y = H - 18 * s
    outline = (165, 189, 204, 255)
    # Cloud puffs on top (kept comfortably inside canvas bounds)
    puffs = [
        (W * 0.24, top_y + 10 * s, 40 * s),
        (W * 0.43, top_y - 4 * s, 48 * s),
        (W * 0.64, top_y + 4 * s, 44 * s),
        (W * 0.79, top_y + 14 * s, 34 * s),
    ]
    for px, py, pr in puffs:
        d.ellipse([px - pr, py - pr, px + pr, py + pr], fill=WHITE, outline=outline, width=4 * s)

    # Main base pill
    d.rounded_rectangle([pad_x, top_y + 12 * s, W - pad_x, bot_y],
                        radius=40 * s, fill=WHITE, outline=outline, width=4 * s)
    # Re-fill interior to hide internal puff borders
    for px, py, pr in puffs:
        ir = pr - 4 * s
        d.ellipse([px - ir, py - ir, px + ir, py + ir], fill=WHITE)
    d.rounded_rectangle([pad_x + 4 * s, top_y + 16 * s, W - pad_x - 4 * s, bot_y - 4 * s],
                        radius=36 * s, fill=WHITE)
    # Soft bluish bottom shadow band
    d.rounded_rectangle([pad_x + 18 * s, bot_y - 26 * s, W - pad_x - 18 * s, bot_y - 6 * s],
                        radius=12 * s, fill=SURFACE)


# 4. Moving Platform (distinct steel-blue sci-fi glider bar with side chevrons)
def draw_platform_moving(d, W, H, s):
    pad_x = 22 * s
    top_y = 32 * s
    bot_y = H - 32 * s
    d.rounded_rectangle([pad_x, top_y, W - pad_x, bot_y],
                        radius=28 * s, fill=MOVING_MAIN, outline=DARK_INK, width=5 * s)
    # Top highlight deck
    d.rounded_rectangle([pad_x + 14 * s, top_y + 8 * s, W - pad_x - 14 * s, top_y + 26 * s],
                        radius=9 * s, fill=MOVING_LIGHT)
    # Bottom trim
    d.rounded_rectangle([pad_x + 36 * s, bot_y - 22 * s, W - pad_x - 36 * s, bot_y - 10 * s],
                        radius=6 * s, fill=MOVING_DARK)
    # Left/right arrow indicators
    cy = (top_y + bot_y) // 2
    for sign, ax in [(-1, pad_x + 48 * s), (1, W - pad_x - 48 * s)]:
        pts = [
            (ax + sign * 16 * s, cy),
            (ax - sign * 8 * s, cy - 14 * s),
            (ax - sign * 8 * s, cy + 14 * s),
        ]
        d.polygon(pts, fill=WHITE)
    # Center core bar
    d.rounded_rectangle([W // 2 - 48 * s, cy - 7 * s, W // 2 + 48 * s, cy + 7 * s],
                        radius=5 * s, fill=CYAN_BRIGHT)


# 5. Fragile Stone Platform (visible cracks, segmented slab)
def draw_platform_fragile(d, W, H, s):
    pad_x = 24 * s
    top_y = 32 * s
    bot_y = H - 28 * s
    # Slightly angular stone body
    pts = [
        (pad_x + 18 * s, top_y),
        (W - pad_x - 18 * s, top_y),
        (W - pad_x, top_y + 22 * s),
        (W - pad_x - 12 * s, bot_y),
        (pad_x + 12 * s, bot_y),
        (pad_x, top_y + 22 * s),
    ]
    d.polygon(pts, fill=STONE_MAIN, outline=DARK_INK)
    # Outline thicker
    d.line(pts + [pts[0]], fill=DARK_INK, width=5 * s, joint="curve")

    # Top bevel
    d.rounded_rectangle([pad_x + 24 * s, top_y + 7 * s, W - pad_x - 24 * s, top_y + 21 * s],
                        radius=6 * s, fill=STONE_LIGHT)
    # Bottom shadow
    d.rounded_rectangle([pad_x + 28 * s, bot_y - 22 * s, W - pad_x - 28 * s, bot_y - 8 * s],
                        radius=6 * s, fill=STONE_DARK)

    # Prominent cracks
    cracks = [
        [(W * 0.34, top_y + 2 * s), (W * 0.38, top_y + 34 * s), (W * 0.32, top_y + 56 * s), (W * 0.36, bot_y - 4 * s)],
        [(W * 0.56, top_y + 2 * s), (W * 0.52, top_y + 38 * s), (W * 0.59, top_y + 62 * s), (W * 0.55, bot_y - 4 * s)],
        [(W * 0.52, top_y + 38 * s), (W * 0.45, top_y + 50 * s)],
        [(W * 0.73, bot_y - 2 * s), (W * 0.70, top_y + 46 * s), (W * 0.75, top_y + 24 * s)],
    ]
    for c in cracks:
        d.line(c, fill=DARK_INK, width=5 * s, joint="curve")


# 6. Bounce Platform (spring / crystal pad)
def draw_platform_bounce(d, W, H, s):
    pad_x = 26 * s
    top_y = 44 * s
    bot_y = H - 22 * s
    # Base housing
    d.rounded_rectangle([pad_x, top_y + 18 * s, W - pad_x, bot_y],
                        radius=22 * s, fill=DARK_INK)
    d.rounded_rectangle([pad_x + 8 * s, top_y + 24 * s, W - pad_x - 8 * s, bot_y - 8 * s],
                        radius=16 * s, fill=ACCENT_BLUE)

    # Top glowing crystal/spring cushion
    d.rounded_rectangle([pad_x + 20 * s, top_y - 6 * s, W - pad_x - 20 * s, top_y + 32 * s],
                        radius=18 * s, fill=CYAN_GLOW, outline=DARK_INK, width=4 * s)
    d.rounded_rectangle([pad_x + 36 * s, top_y + 2 * s, W - pad_x - 36 * s, top_y + 16 * s],
                        radius=7 * s, fill=CYAN_BRIGHT)

    # Crystal / chevron prongs on top
    cx = W // 2
    for dx in [-95 * s, 0, 95 * s]:
        c_pts = [
            (cx + dx, top_y - 30 * s),
            (cx + dx + 22 * s, top_y - 4 * s),
            (cx + dx - 22 * s, top_y - 4 * s),
        ]
        d.polygon(c_pts, fill=CYAN_BRIGHT, outline=DARK_INK)
        d.line(c_pts + [c_pts[0]], fill=DARK_INK, width=3 * s)


# 7. Starting Wide Platform (for Ready state)
def draw_platform_start(d, W, H, s):
    pad_x = 16 * s
    top_y = 24 * s
    bot_y = H - 24 * s
    d.rounded_rectangle([pad_x, top_y, W - pad_x, bot_y],
                        radius=26 * s, fill=SURFACE, outline=DARK_INK, width=5 * s)
    # Landing strip deck
    d.rounded_rectangle([pad_x + 28 * s, top_y + 10 * s, W - pad_x - 28 * s, top_y + 28 * s],
                        radius=9 * s, fill=WHITE)
    # Steel-blue landing markers
    for frac in [0.18, 0.34, 0.5, 0.66, 0.82]:
        mx = W * frac
        d.rounded_rectangle([mx - 28 * s, (top_y + bot_y) // 2 - 4 * s, mx + 28 * s, (top_y + bot_y) // 2 + 12 * s],
                            radius=6 * s, fill=ACCENT_BLUE)


# 8. Updraft Zone (transparent vertical wind column + upward chevrons)
def draw_updraft_zone(d, W, H, s):
    # Soft vertical column glow
    d.rounded_rectangle([20 * s, 16 * s, W - 20 * s, H - 16 * s],
                        radius=44 * s, fill=(142, 202, 230, 52), outline=(47, 110, 158, 110), width=3 * s)
    # Wind vertical streaks
    for x_frac, y0, y1 in [(0.25, 0.14, 0.82), (0.50, 0.08, 0.90), (0.75, 0.18, 0.86)]:
        x = W * x_frac
        d.line([(x, H * y0), (x, H * y1)], fill=(255, 255, 255, 130), width=5 * s)
    # Upward chevrons
    cx = W // 2
    for y_frac in [0.25, 0.50, 0.75]:
        cy = H * y_frac
        pts = [(cx - 42 * s, cy + 20 * s), (cx, cy - 18 * s), (cx + 42 * s, cy + 20 * s)]
        d.line(pts, fill=(47, 110, 158, 175), width=8 * s, joint="curve")
        d.line(pts, fill=(255, 255, 255, 210), width=3 * s, joint="curve")


# 9. Record Line (dashed horizontal marker)
def draw_record_line(d, W, H, s):
    cy = H // 2
    dash_w = 28 * s
    gap_w = 18 * s
    x = 8 * s
    while x < W - 8 * s:
        x2 = min(x + dash_w, W - 8 * s)
        d.rounded_rectangle([x, cy - 4 * s, x2, cy + 4 * s], radius=4 * s, fill=(47, 110, 158, 210))
        x += dash_w + gap_w


# 10. Soft Particle (radial white alpha falloff, avoids built-in Default-Particle)
def make_particle_soft(size=64):
    img = Image.new("RGBA", (size, size), (255, 255, 255, 0))
    px = img.load()
    c = (size - 1) / 2.0
    for y in range(size):
        for x in range(size):
            r = math.hypot(x - c, y - c) / c
            a = max(0.0, 1.0 - r * r)
            a = a * a
            px[x, y] = (255, 255, 255, int(round(a * 255)))
    return img


# 11. Parallax Far Clouds (1024x512 seamless, clean bright mist with zero dark fringe)
def make_bg_clouds_far(W=1024, H=512):
    scale = 2
    mask = Image.new("L", (W * scale, H * scale), 0)
    d = ImageDraw.Draw(mask)
    clusters = [
        (160, 140, 1.0),
        (520, 260, 1.2),
        (860, 115, 0.9),
        (340, 390, 0.85),
        (760, 385, 1.0),
    ]
    for cx, cy, sc in clusters:
        for ox in [-W, 0, W]:
            x = (cx + ox) * scale
            y = cy * scale
            s = sc * scale
            parts = [
                (-65 * s, 10 * s, 45 * s),
                (-15 * s, -18 * s, 58 * s),
                (45 * s, -6 * s, 48 * s),
                (85 * s, 16 * s, 36 * s),
            ]
            for dx, dy, r in parts:
                d.ellipse([x + dx - r, y + dy - r, x + dx + r, y + dy + r], fill=255)
            d.rounded_rectangle([x - 105 * s, y - 8 * s, x + 115 * s, y + 52 * s],
                                radius=int(28 * s), fill=255)

    mask = mask.resize((W, H), Image.Resampling.LANCZOS)
    mask = mask.filter(ImageFilter.GaussianBlur(radius=1.2))
    # Scale alpha softly (~52% max opacity) with pure bright sky-white RGB (no black halo!)
    alpha = mask.point(lambda a: int(a * 0.52))
    img = Image.new("RGBA", (W, H), (250, 253, 255, 0))
    img.putalpha(alpha)
    return img


# 12. Parallax Mid Floating Structures (1024x512 seamless, clean minimalist silhouettes)
def make_bg_structures_mid(W=1024, H=512):
    scale = 2
    img = Image.new("RGBA", (W * scale, H * scale), (168, 194, 210, 0))
    d = ImageDraw.Draw(img)
    col_body = (168, 194, 210, 125)
    col_accent = (132, 168, 191, 145)
    col_highlight = (224, 238, 245, 130)
    islands = [
        (180, 320, 124, 34, 66),
        (560, 190, 152, 40, 88),
        (890, 360, 110, 30, 54),
    ]
    for cx, cy, iw, ih, spire_h in islands:
        for ox in [-W, 0, W]:
            x = (cx + ox) * scale
            y = cy * scale
            w = iw * scale
            h = ih * scale
            sp = spire_h * scale
            pts = [
                (x - w * 0.5, y),
                (x + w * 0.5, y),
                (x + w * 0.25, y + h),
                (x, y + h + 24 * scale),
                (x - w * 0.25, y + h),
            ]
            d.polygon(pts, fill=col_body)
            d.rectangle([x - 13 * scale, y - sp, x + 13 * scale, y], fill=col_body)
            d.rectangle([x - 4 * scale, y - sp - 26 * scale, x + 4 * scale, y - sp], fill=col_accent)
            d.rectangle([x - w * 0.44, y - 5 * scale, x + w * 0.44, y + 3 * scale], fill=col_highlight)
    return img.resize((W, H), Image.Resampling.LANCZOS)


# 13. White UI Sprites (compliant with SCN-010: Image must be pure white!)
def draw_ui_button_white(d, W, H, s):
    d.rounded_rectangle([4 * s, 4 * s, W - 4 * s, H - 4 * s], radius=16 * s, fill=WHITE)


def draw_ui_panel_white(d, W, H, s):
    d.rounded_rectangle([4 * s, 4 * s, W - 4 * s, H - 4 * s], radius=24 * s, fill=WHITE)


def main():
    save_sprite("glider_idle.png", make_supersampled(256, 256, 3, draw_glider_idle))
    save_sprite("glider_glide.png", make_supersampled(256, 256, 3, draw_glider_glide))
    save_sprite("platform_cloud.png", make_supersampled(512, 160, 2, draw_platform_cloud))
    save_sprite("platform_moving.png", make_supersampled(512, 160, 2, draw_platform_moving))
    save_sprite("platform_fragile.png", make_supersampled(512, 160, 2, draw_platform_fragile))
    save_sprite("platform_bounce.png", make_supersampled(512, 160, 2, draw_platform_bounce))
    save_sprite("platform_start.png", make_supersampled(1024, 160, 2, draw_platform_start))
    save_sprite("updraft_zone.png", make_supersampled(256, 512, 2, draw_updraft_zone))
    save_sprite("record_line.png", make_supersampled(512, 32, 2, draw_record_line))
    save_sprite("particle_soft.png", make_particle_soft(64))
    save_sprite("bg_clouds_far.png", make_bg_clouds_far(1024, 512))
    save_sprite("bg_structures_mid.png", make_bg_structures_mid(1024, 512))
    save_sprite("ui_button_white.png", make_supersampled(256, 96, 2, draw_ui_button_white))
    save_sprite("ui_panel_white.png", make_supersampled(256, 256, 2, draw_ui_panel_white))
    print("All Sky Glider sprites generated successfully.")


if __name__ == "__main__":
    main()
