"""
Generate cartoon classroom character & avatar sprites matching the ClassroomQuiz art style:
  - TeacherAvatar.png (Giáo viên / Host)
  - 4 Student Characters (2 Nam, 2 Nữ) — full/half-body portrait cards for Character Selection:
      StudentCharA.png (Nam 1 — Minh)
      StudentCharB.png (Nữ 1 — Lan)
      StudentCharC.png (Nam 2 — Khang)
      StudentCharD.png (Nữ 2 — Vy)
  - 4 Matching Circular Student Avatars:
      StudentAvatarA.png (Nam 1 — A)
      StudentAvatarB.png (Nữ 1 — B)
      StudentAvatarC.png (Nam 2 — C)
      StudentAvatarD.png (Nữ 2 — D)
      StudentAvatar.png  (legacy alias of StudentAvatarA.png)
"""

import math
import os
from PIL import Image, ImageDraw, ImageFont

OUT_DIRS = [
    r"Assets\Resources\ClassroomQuiz\Sprites",
    r"Assets\Art\Sprites\ClassroomUI",
]

AVATAR_SIZE = 512
CHAR_W, CHAR_H = 384, 512
S = 2  # Supersampling factor for crisp anti-aliased cartoon linework

OUTLINE = (68, 42, 24, 255)
SKIN_LIGHT = (255, 224, 189, 255)
SKIN_WARM = (249, 212, 174, 255)
SKIN_SHADOW = (240, 194, 152, 255)
WHITE = (255, 255, 255, 255)
EYE_DARK = (46, 32, 26, 255)
MOUTH = (196, 76, 72, 255)
TONGUE = (238, 130, 126, 255)
SHOE_DARK = (58, 44, 38, 255)


def load_font(size):
    for path in (
        r"C:\Windows\Fonts\arialbd.ttf",
        r"C:\Windows\Fonts\segoeuib.ttf",
        r"C:\Windows\Fonts\tahomabd.ttf",
    ):
        if os.path.exists(path):
            try:
                return ImageFont.truetype(path, size)
            except OSError:
                pass
    return ImageFont.load_default()


def make_circle_mask(w, cx, cy, r):
    mask = Image.new("L", (w, w), 0)
    ImageDraw.Draw(mask).ellipse((cx - r, cy - r, cx + r, cy + r), fill=255)
    return mask


def draw_star(d, cx, cy, r_out, r_in, fill):
    pts = []
    for i in range(10):
        ang = -math.pi / 2 + i * math.pi / 5
        rad = r_out if i % 2 == 0 else r_in
        pts.append((cx + math.cos(ang) * rad, cy + math.sin(ang) * rad))
    d.polygon(pts, fill=fill)
    d.line(pts + [pts[0]], fill=OUTLINE, width=4 * S)


def draw_head_features(d, fcx, fcy, rx, ry, skin, style):
    """Draw ears, face oval, hair, eyes, blush, nose, glasses, mouth."""
    # Ears
    for side in (-1, 1):
        ex = fcx + side * (rx - 6 * S)
        ey = fcy + 14 * S
        d.ellipse((ex - 24 * S, ey - 30 * S, ex + 24 * S, ey + 30 * S), fill=skin, outline=OUTLINE, width=5 * S)
        d.arc((ex - 11 * S, ey - 13 * S, ex + 11 * S, ey + 13 * S),
              start=260 if side == 1 else 80, end=100 if side == 1 else 280,
              fill=SKIN_SHADOW, width=4 * S)

    # Face oval
    d.ellipse((fcx - rx, fcy - ry, fcx + rx, fcy + ry), fill=skin, outline=OUTLINE, width=6 * S)

    # Front hair by character style
    hair = style["hair"]
    hair_hi = style["hair_hi"]
    if style["key"] == "GV":
        d.chord((fcx - rx - 4 * S, fcy - ry - 8 * S, fcx + rx + 4 * S, fcy - 18 * S), start=180, end=360, fill=hair, outline=OUTLINE, width=5 * S)
        d.pieslice((fcx - rx + 2 * S, fcy - ry + 15 * S, fcx + 28 * S, fcy - 30 * S), start=175, end=345, fill=hair)
        d.arc((fcx - 76 * S, fcy - 106 * S, fcx + 38 * S, fcy - 58 * S), start=200, end=320, fill=hair_hi, width=6 * S)
    elif style["key"] == "A":
        # Boy 1: Spiky athletic short hair
        pts = [
            (fcx - rx - 8 * S, fcy - 18 * S),
            (fcx - rx - 18 * S, fcy - 74 * S),
            (fcx - 98 * S, fcy - ry - 8 * S),
            (fcx - 56 * S, fcy - ry - 34 * S),
            (fcx - 16 * S, fcy - ry - 52 * S),
            (fcx + 18 * S, fcy - ry - 26 * S),
            (fcx + 68 * S, fcy - ry - 44 * S),
            (fcx + 102 * S, fcy - ry - 2 * S),
            (fcx + rx + 14 * S, fcy - 76 * S),
            (fcx + rx + 6 * S, fcy - 16 * S),
            (fcx + rx - 12 * S, fcy - 52 * S),
            (fcx + 56 * S, fcy - 40 * S),
            (fcx + 14 * S, fcy - 66 * S),
            (fcx - 24 * S, fcy - 38 * S),
            (fcx - 68 * S, fcy - 64 * S),
            (fcx - 98 * S, fcy - 46 * S),
        ]
        d.polygon(pts, fill=hair)
        d.line(pts + [pts[0]], fill=OUTLINE, width=6 * S)
        d.arc((fcx - 78 * S, fcy - ry - 18 * S, fcx + 38 * S, fcy - 80 * S), start=195, end=325, fill=hair_hi, width=7 * S)
    elif style["key"] == "B":
        # Girl 1: Soft bob with bangs and yellow ribbon bow
        d.chord((fcx - rx - 10 * S, fcy - ry - 16 * S, fcx + rx + 10 * S, fcy - 16 * S), start=180, end=360, fill=hair, outline=OUTLINE, width=6 * S)
        d.pieslice((fcx - rx - 2 * S, fcy - ry + 12 * S, fcx - 4 * S, fcy - 20 * S), start=170, end=355, fill=hair)
        d.pieslice((fcx - 12 * S, fcy - ry + 12 * S, fcx + rx + 2 * S, fcy - 24 * S), start=185, end=370, fill=hair)
        d.arc((fcx - 82 * S, fcy - ry, fcx + 52 * S, fcy - 66 * S), start=200, end=330, fill=hair_hi, width=7 * S)
        bx, by = fcx + int(rx * 0.78), fcy - int(ry * 0.7)
        d.polygon([(bx, by), (bx - 34 * S, by - 24 * S), (bx - 40 * S, by + 18 * S)], fill=(250, 204, 46, 255))
        d.polygon([(bx, by), (bx + 34 * S, by - 24 * S), (bx + 40 * S, by + 18 * S)], fill=(250, 204, 46, 255))
        d.line([(bx, by), (bx - 34 * S, by - 24 * S), (bx - 40 * S, by + 18 * S), (bx, by)], fill=OUTLINE, width=4 * S)
        d.line([(bx, by), (bx + 34 * S, by - 24 * S), (bx + 40 * S, by + 18 * S), (bx, by)], fill=OUTLINE, width=4 * S)
        d.ellipse((bx - 12 * S, by - 12 * S, bx + 12 * S, by + 12 * S), fill=(238, 128, 72, 255), outline=OUTLINE, width=4 * S)
    elif style["key"] == "C":
        # Boy 2: Cool wavy short boy hair with side sweep + baseball visor accent
        pts = [
            (fcx - rx - 6 * S, fcy - 18 * S),
            (fcx - rx - 10 * S, fcy - 86 * S),
            (fcx - 84 * S, fcy - ry - 20 * S),
            (fcx - 20 * S, fcy - ry - 32 * S),
            (fcx + 48 * S, fcy - ry - 24 * S),
            (fcx + 102 * S, fcy - ry + 4 * S),
            (fcx + rx + 10 * S, fcy - 72 * S),
            (fcx + rx + 4 * S, fcy - 16 * S),
            (fcx + rx - 10 * S, fcy - 54 * S),
            (fcx + 48 * S, fcy - 78 * S),
            (fcx - 10 * S, fcy - 56 * S),
            (fcx - 66 * S, fcy - 74 * S),
            (fcx - rx + 10 * S, fcy - 50 * S),
        ]
        d.polygon(pts, fill=hair)
        d.line(pts + [pts[0]], fill=OUTLINE, width=6 * S)
        # Hair highlight
        d.arc((fcx - 74 * S, fcy - ry - 10 * S, fcx + 46 * S, fcy - 76 * S), start=198, end=325, fill=hair_hi, width=7 * S)
        # Small boyish cowlick tuft
        d.arc((fcx - 18 * S, fcy - ry - 52 * S, fcx + 34 * S, fcy - ry - 6 * S), start=120, end=320, fill=hair, width=9 * S)
    elif style["key"] == "D":
        # Girl 2: Side-parted cute bangs (twin buns & teal scrunchies drawn behind/above)
        d.chord((fcx - rx - 6 * S, fcy - ry - 14 * S, fcx + rx + 6 * S, fcy - 16 * S), start=180, end=360, fill=hair, outline=OUTLINE, width=6 * S)
        d.polygon([
            (fcx - rx + 2 * S, fcy - 72 * S),
            (fcx - 38 * S, fcy - 40 * S),
            (fcx - 10 * S, fcy - 92 * S),
            (fcx + 44 * S, fcy - 38 * S),
            (fcx + rx - 2 * S, fcy - 72 * S),
            (fcx + rx - 10 * S, fcy - 112 * S),
            (fcx - rx + 10 * S, fcy - 112 * S),
        ], fill=hair)
        d.arc((fcx - 78 * S, fcy - 118 * S, fcx + 48 * S, fcy - 68 * S), start=200, end=330, fill=hair_hi, width=7 * S)

    eye_y = fcy + (4 * S if style["key"] == "GV" else 10 * S)
    eye_dx = int(rx * 0.38)
    # Blush cheeks
    for side in (-1, 1):
        bx = fcx + side * (eye_dx + 20 * S)
        by = eye_y + 32 * S
        d.ellipse((bx - 20 * S, by - 11 * S, bx + 20 * S, by + 11 * S), fill=(250, 178, 170, 255))

    # Eyes & eyebrows
    for side in (-1, 1):
        ex = fcx + side * eye_dx
        if style["lashes"]:
            d.line([(ex + side * 13 * S, eye_y - 10 * S), (ex + side * 23 * S, eye_y - 18 * S)], fill=EYE_DARK, width=5 * S)
            d.line([(ex + side * 15 * S, eye_y - 2 * S), (ex + side * 25 * S, eye_y - 6 * S)], fill=EYE_DARK, width=4 * S)
        d.ellipse((ex - 15 * S, eye_y - 19 * S, ex + 15 * S, eye_y + 19 * S), fill=EYE_DARK)
        d.ellipse((ex - 7 * S, eye_y - 12 * S, ex + 2 * S, eye_y - 3 * S), fill=WHITE)
        d.ellipse((ex + 3 * S, eye_y + 3 * S, ex + 8 * S, eye_y + 8 * S), fill=WHITE)

        by = fcy - (40 * S if style["key"] == "GV" else 30 * S)
        # Slightly thicker brows for boys
        bw = 7 * S if style["gender"] == "male" else 5 * S
        d.arc((ex - 19 * S, by - 10 * S, ex + 19 * S, by + 16 * S), start=200, end=340, fill=hair, width=bw)

    # Nose
    d.arc((fcx - 7 * S, fcy + 16 * S, fcx + 7 * S, fcy + 28 * S), start=20, end=160, fill=SKIN_SHADOW, width=4 * S)

    # Glasses
    if style["glasses"]:
        gcol = style["glasses_color"]
        gr = int(rx * 0.27)
        for side in (-1, 1):
            gx = fcx + side * eye_dx
            if style["key"] == "C":
                # Rectangular sporty glasses for Boy 2
                d.rounded_rectangle((gx - gr - 3 * S, eye_y - gr + 5 * S, gx + gr + 3 * S, eye_y + gr - 5 * S), radius=10 * S, outline=gcol, width=7 * S)
            else:
                d.ellipse((gx - gr, eye_y - gr, gx + gr, eye_y + gr), outline=gcol, width=7 * S)
            d.line([(gx - 15 * S, eye_y - 10 * S), (gx - 5 * S, eye_y - 19 * S)], fill=(255, 255, 255, 210), width=4 * S)
        d.line([(fcx - eye_dx + gr, eye_y), (fcx + eye_dx - gr, eye_y)], fill=gcol, width=7 * S)
        d.line([(fcx - eye_dx - gr, eye_y), (fcx - rx + 2 * S, eye_y - 6 * S)], fill=gcol, width=5 * S)
        d.line([(fcx + eye_dx + gr, eye_y), (fcx + rx - 2 * S, eye_y - 6 * S)], fill=gcol, width=5 * S)

    # Mouth
    my = fcy + int(ry * 0.39)
    if style["smile_open"]:
        d.pieslice((fcx - 32 * S, my - 16 * S, fcx + 32 * S, my + 28 * S), start=0, end=180, fill=MOUTH)
        d.pieslice((fcx - 18 * S, my + 6 * S, fcx + 18 * S, my + 24 * S), start=0, end=180, fill=TONGUE)
        d.rectangle((fcx - 27 * S, my + 4 * S, fcx + 27 * S, my + 11 * S), fill=WHITE)
        d.line([(fcx - 32 * S, my + 5 * S), (fcx + 32 * S, my + 5 * S)], fill=OUTLINE, width=4 * S)
        d.arc((fcx - 32 * S, my - 16 * S, fcx + 32 * S, my + 28 * S), start=0, end=180, fill=OUTLINE, width=5 * S)
    else:
        d.arc((fcx - 32 * S, my - 20 * S, fcx + 32 * S, my + 20 * S), start=18, end=162, fill=MOUTH, width=7 * S)


def draw_back_hair(d, fcx, fcy, rx, ry, style):
    hair = style["hair"]
    hair_hi = style["hair_hi"]
    if style["key"] == "GV":
        d.ellipse((fcx - rx - 14 * S, fcy - ry + 8 * S, fcx + rx + 14 * S, fcy + 58 * S), fill=hair, outline=OUTLINE, width=6 * S)
    elif style["key"] == "B":
        # Girl 1 side ponytail + soft bob back hair
        d.ellipse((fcx + rx - 28 * S, fcy - 86 * S, fcx + rx + 92 * S, fcy + 80 * S), fill=hair, outline=OUTLINE, width=6 * S)
        d.ellipse((fcx - rx - 24 * S, fcy - ry - 4 * S, fcx + rx + 24 * S, fcy + ry + 6 * S), fill=hair, outline=OUTLINE, width=6 * S)
    elif style["key"] == "D":
        # Girl 2 twin buns + scrunchies
        for side in (-1, 1):
            bx = fcx + side * (rx + 2 * S)
            by = fcy - ry + 12 * S
            d.ellipse((bx - 48 * S, by - 48 * S, bx + 48 * S, by + 48 * S), fill=hair, outline=OUTLINE, width=6 * S)
            d.arc((bx - 28 * S, by - 30 * S, bx + 22 * S, by + 18 * S), start=200, end=315, fill=hair_hi, width=6 * S)
        d.ellipse((fcx - rx - 12 * S, fcy - ry - 2 * S, fcx + rx + 12 * S, fcy + 62 * S), fill=hair, outline=OUTLINE, width=6 * S)
        for side in (-1, 1):
            scx = fcx + side * int(rx * 0.78)
            scy = fcy - int(ry * 0.74)
            d.ellipse((scx - 22 * S, scy - 18 * S, scx + 22 * S, scy + 18 * S), fill=(52, 192, 176, 255), outline=OUTLINE, width=5 * S)
            d.arc((scx - 13 * S, scy - 10 * S, scx + 13 * S, scy + 7 * S), start=200, end=330, fill=(172, 242, 232, 255), width=4 * S)


def draw_role_pill(img, text, bg_color, y_bottom_pad=18, width_px=None, text_color=WHITE, font_px=30):
    w, h = img.size
    cx = w // 2
    d = ImageDraw.Draw(img)
    font = load_font(font_px * S)
    bbox = d.textbbox((0, 0), text, font=font)
    tw, th = bbox[2] - bbox[0], bbox[3] - bbox[1]
    pw = max((width_px or 176) * S, tw + 64 * S)
    ph = 56 * S
    px = cx - pw // 2
    py = h - ph - y_bottom_pad * S
    d.rounded_rectangle((px, py + 5 * S, px + pw, py + ph + 5 * S), radius=ph // 2, fill=(40, 24, 12, 90))
    d.rounded_rectangle((px, py, px + pw, py + ph), radius=ph // 2, fill=bg_color, outline=OUTLINE, width=5 * S)
    d.rounded_rectangle((px + 18 * S, py + 6 * S, px + pw - 18 * S, py + 11 * S), radius=3 * S, fill=(255, 255, 255, 75))
    d.text((cx - tw / 2 - bbox[0], py + (ph - th) / 2 - bbox[1] + 1 * S), text, fill=text_color, font=font)


def build_avatar_sprite(style):
    w = AVATAR_SIZE * S
    cx, cy = w // 2, w // 2
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    r_outer = int(w * 0.46)
    r_inner = int(w * 0.415)

    shadow = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).ellipse((cx - r_outer, cy - r_outer + 10 * S, cx + r_outer, cy + r_outer + 10 * S), fill=(40, 26, 14, 70))
    img.alpha_composite(shadow)

    d = ImageDraw.Draw(img)
    d.ellipse((cx - r_outer - 5 * S, cy - r_outer - 5 * S, cx + r_outer + 5 * S, cy + r_outer + 5 * S), fill=OUTLINE)
    d.ellipse((cx - r_outer, cy - r_outer, cx + r_outer, cy + r_outer), fill=style["ring_dark"])
    d.ellipse((cx - r_outer, cy - r_outer, cx + r_outer, cy + r_outer - 10 * S), fill=style["ring"])
    d.arc((cx - r_outer + 10 * S, cy - r_outer + 10 * S, cx + r_outer - 10 * S, cy + r_outer - 10 * S),
          start=205, end=315, fill=style["ring_hi"], width=8 * S)

    grad = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    gd = ImageDraw.Draw(grad)
    y0, y1 = cy - r_inner, cy + r_inner
    for y in range(y0, y1 + 1):
        t = (y - y0) / max(1, y1 - y0)
        c = tuple(int(style["bg_top"][i] * (1 - t) + style["bg_bot"][i] * t) for i in range(3)) + (255,)
        gd.line((cx - r_inner, y, cx + r_inner, y), fill=c)

    img.paste(grad, (0, 0), make_circle_mask(w, cx, cy, r_inner))
    d = ImageDraw.Draw(img)
    d.ellipse((cx - r_inner, cy - r_inner, cx + r_inner, cy + r_inner), outline=OUTLINE, width=4 * S)

    layer = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    fcx, fcy = cx, cy - 8 * S
    rx, ry = 120 * S, 128 * S

    draw_back_hair(ld, fcx, fcy, rx, ry, style)

    # Neck + Shoulders
    ld.rounded_rectangle((cx - 32 * S, cy + 90 * S, cx + 32 * S, cy + 178 * S), radius=14 * S, fill=style["skin"], outline=OUTLINE, width=5 * S)
    ld.ellipse((cx - 28 * S, cy + 98 * S, cx + 28 * S, cy + 130 * S), fill=SKIN_SHADOW)
    top_y = cy + 136 * S
    ld.ellipse((cx - 196 * S, top_y, cx + 196 * S, top_y + 260 * S), fill=style["outfit"], outline=OUTLINE, width=6 * S)
    if style["vest"]:
        v = [(cx - 52 * S, top_y + 8 * S), (cx + 52 * S, top_y + 8 * S), (cx, top_y + 110 * S)]
        ld.polygon(v, fill=WHITE)
        ld.line(v, fill=OUTLINE, width=5 * S)
    # Collar
    for side in (-1, 1):
        poly = [(cx + side * 36 * S, top_y - 2 * S), (cx + side * 74 * S, top_y + 24 * S), (cx + side * 26 * S, top_y + 60 * S), (cx, top_y + 30 * S)]
        ld.polygon(poly, fill=WHITE)
        ld.line(poly + [poly[0]], fill=OUTLINE, width=4 * S)
    # Tie / bow tie
    if style["gender"] == "male" or style["key"] == "GV":
        ld.rounded_rectangle((cx - 14 * S, top_y + 22 * S, cx + 14 * S, top_y + 46 * S), radius=6 * S, fill=style["accent"], outline=OUTLINE, width=4 * S)
        blade = [(cx - 10 * S, top_y + 45 * S), (cx + 10 * S, top_y + 45 * S), (cx + 18 * S, top_y + 120 * S), (cx, top_y + 140 * S), (cx - 18 * S, top_y + 120 * S)]
        ld.polygon(blade, fill=style["accent"])
        ld.line(blade + [blade[0]], fill=OUTLINE, width=4 * S)
    else:
        # Cute school ribbon bow
        ry0 = top_y + 36 * S
        ld.polygon([(cx, ry0), (cx - 32 * S, ry0 - 18 * S), (cx - 30 * S, ry0 + 20 * S)], fill=style["accent"])
        ld.polygon([(cx, ry0), (cx + 32 * S, ry0 - 18 * S), (cx + 30 * S, ry0 + 20 * S)], fill=style["accent"])
        ld.line([(cx, ry0), (cx - 32 * S, ry0 - 18 * S), (cx - 30 * S, ry0 + 20 * S), (cx, ry0)], fill=OUTLINE, width=4 * S)
        ld.line([(cx, ry0), (cx + 32 * S, ry0 - 18 * S), (cx + 30 * S, ry0 + 20 * S), (cx, ry0)], fill=OUTLINE, width=4 * S)
        ld.ellipse((cx - 11 * S, ry0 - 11 * S, cx + 11 * S, ry0 + 11 * S), fill=style["accent_dark"], outline=OUTLINE, width=4 * S)

    draw_head_features(ld, fcx, fcy, rx, ry, style["skin"], style)

    clipped = Image.new("RGBA", (w, w), (0, 0, 0, 0))
    clipped.paste(layer, (0, 0), make_circle_mask(w, cx, cy, r_inner - 2 * S))
    img.alpha_composite(clipped)

    # Teacher graduation cap extends above rim
    if style["key"] == "GV":
        cd = ImageDraw.Draw(img)
        cap_dark, cap_top = (42, 46, 56, 255), (62, 68, 82, 255)
        cd.rounded_rectangle((fcx - 102 * S, fcy - 150 * S, fcx + 102 * S, fcy - 98 * S), radius=18 * S, fill=cap_dark, outline=OUTLINE, width=5 * S)
        cd.rectangle((fcx - 98 * S, fcy - 114 * S, fcx + 98 * S, fcy - 104 * S), fill=(244, 198, 38, 255))
        board = [(fcx, fcy - 228 * S), (fcx + 188 * S, fcy - 156 * S), (fcx, fcy - 104 * S), (fcx - 188 * S, fcy - 156 * S)]
        cd.polygon(board, fill=cap_top)
        cd.line(board + [board[0]], fill=OUTLINE, width=6 * S)
        tx, ty = fcx + 126 * S, fcy - 144 * S
        cd.line([(fcx, fcy - 160 * S), (tx, ty), (tx + 6 * S, ty + 88 * S)], fill=(248, 206, 46, 255), width=8 * S)
        cd.ellipse((fcx - 14 * S, fcy - 168 * S, fcx + 14 * S, fcy - 152 * S), fill=(248, 206, 46, 255), outline=OUTLINE, width=4 * S)
        cd.polygon([(tx + 6 * S, ty + 78 * S), (tx + 24 * S, ty + 128 * S), (tx - 12 * S, ty + 128 * S)], fill=(248, 206, 46, 255))
        cd.line([(tx + 6 * S, ty + 78 * S), (tx + 24 * S, ty + 128 * S), (tx - 12 * S, ty + 128 * S), (tx + 6 * S, ty + 78 * S)], fill=OUTLINE, width=4 * S)

    draw_role_pill(img, style["avatar_pill"], style["pill_bg"], y_bottom_pad=18, width_px=188)
    return img.resize((AVATAR_SIZE, AVATAR_SIZE), Image.Resampling.LANCZOS)


def build_character_card(style):
    """Build a full-body cartoon student character card (384x512) for the Character Selection screen."""
    w, h = CHAR_W * S, CHAR_H * S
    cx = w // 2
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    # Rounded vertical card backdrop
    pad = 14 * S
    d.rounded_rectangle((pad, pad + 8 * S, w - pad, h - pad + 8 * S), radius=34 * S, fill=(38, 24, 12, 70))
    d.rounded_rectangle((pad, pad, w - pad, h - pad), radius=34 * S, fill=style["bg_top"], outline=OUTLINE, width=6 * S)
    # Bottom gradient band
    inner_card = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    idraw = ImageDraw.Draw(inner_card)
    y0, y1 = pad + 6 * S, h - pad - 6 * S
    for y in range(y0, y1 + 1):
        t = (y - y0) / max(1, y1 - y0)
        c = tuple(int(style["bg_top"][i] * (1 - t) + style["bg_bot"][i] * t) for i in range(3)) + (255,)
        idraw.line((pad + 6 * S, y, w - pad - 6 * S, y), fill=c)
    cmask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(cmask).rounded_rectangle((pad + 6 * S, pad + 6 * S, w - pad - 6 * S, h - pad - 6 * S), radius=28 * S, fill=255)
    img.paste(inner_card, (0, 0), cmask)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((pad + 4 * S, pad + 4 * S, w - pad - 4 * S, h - pad - 4 * S), radius=30 * S, outline=style["ring"], width=7 * S)

    # Top-left gender badge pill (NAM / NỮ)
    gender_text = "NAM" if style["gender"] == "male" else "NỮ"
    gender_bg = (52, 132, 214, 255) if style["gender"] == "male" else (224, 88, 132, 255)
    gfont = load_font(19 * S)
    gbbox = d.textbbox((0, 0), gender_text, font=gfont)
    gw, gh = gbbox[2] - gbbox[0], gbbox[3] - gbbox[1]
    gpx, gpy = 28 * S, 26 * S
    d.rounded_rectangle((gpx, gpy, gpx + gw + 28 * S, gpy + 34 * S), radius=17 * S, fill=gender_bg, outline=OUTLINE, width=4 * S)
    d.text((gpx + 14 * S - gbbox[0], gpy + (34 * S - gh) / 2 - gbbox[1] - 1 * S), gender_text, fill=WHITE, font=gfont)

    # Top-right letter badge (A/B/C/D)
    lpx, lpy, lr = w - 50 * S, 43 * S, 19 * S
    d.ellipse((lpx - lr, lpy - lr, lpx + lr, lpy + lr), fill=(250, 206, 56, 255), outline=OUTLINE, width=4 * S)
    lfont = load_font(22 * S)
    lbbox = d.textbbox((0, 0), style["key"], font=lfont)
    lw, lh = lbbox[2] - lbbox[0], lbbox[3] - lbbox[1]
    d.text((lpx - lw / 2 - lbbox[0], lpy - lh / 2 - lbbox[1] - 1 * S), style["key"], fill=OUTLINE, font=lfont)

    # Soft floor shadow ellipse
    d.ellipse((cx - 88 * S, 404 * S, cx + 88 * S, 430 * S), fill=(90, 68, 48, 55))

    # --- FULL BODY CHARACTER ---
    # Legs & Shoes
    for side in (-1, 1):
        lx = cx + side * 28 * S
        # Leg
        d.rounded_rectangle((lx - 13 * S, 336 * S, lx + 13 * S, 398 * S), radius=10 * S, fill=style["skin"], outline=OUTLINE, width=4 * S)
        # White socks
        d.rectangle((lx - 12 * S, 376 * S, lx + 12 * S, 398 * S), fill=WHITE, outline=OUTLINE, width=3 * S)
        # Shoes
        d.ellipse((lx - 20 * S, 390 * S, lx + 20 * S, 418 * S), fill=SHOE_DARK, outline=OUTLINE, width=4 * S)
        d.line([(lx - 10 * S, 398 * S), (lx + 10 * S, 398 * S)], fill=(120, 96, 82, 255), width=3 * S)

    # Shorts (Boys) or Pleated Skirt (Girls)
    if style["gender"] == "male":
        d.rounded_rectangle((cx - 56 * S, 308 * S, cx + 56 * S, 360 * S), radius=12 * S, fill=style["bottom"], outline=OUTLINE, width=5 * S)
        d.line([(cx, 330 * S), (cx, 360 * S)], fill=OUTLINE, width=5 * S)
    else:
        skirt = [(cx - 48 * S, 306 * S), (cx + 48 * S, 306 * S), (cx + 76 * S, 364 * S), (cx - 76 * S, 364 * S)]
        d.polygon(skirt, fill=style["bottom"])
        d.line(skirt + [skirt[0]], fill=OUTLINE, width=5 * S)
        for px in (-28, 0, 28):
            d.line([(cx + px * S, 312 * S), (cx + int(px * 1.45) * S, 362 * S)], fill=OUTLINE, width=3 * S)

    # Arms (friendly pose)
    for side in (-1, 1):
        # Slightly raised waving arm on right for energy
        if side == 1 and style["key"] in ("A", "D"):
            arm_pts = [(cx + 46 * S, 240 * S), (cx + 96 * S, 198 * S)]
            d.line(arm_pts, fill=OUTLINE, width=36 * S, joint="curve")
            d.line(arm_pts, fill=style["outfit"], width=26 * S, joint="curve")
            hx, hy = cx + 98 * S, 194 * S
            d.ellipse((hx - 16 * S, hy - 16 * S, hx + 16 * S, hy + 16 * S), fill=style["skin"], outline=OUTLINE, width=4 * S)
        else:
            ax1, ay1 = cx + side * 52 * S, 242 * S
            ax2, ay2 = cx + side * 78 * S, 302 * S
            d.line([(ax1, ay1), (ax2, ay2)], fill=OUTLINE, width=36 * S, joint="curve")
            d.line([(ax1, ay1), (ax2, ay2)], fill=style["outfit"], width=26 * S, joint="curve")
            d.ellipse((ax2 - 15 * S, ay2 - 15 * S, ax2 + 15 * S, ay2 + 15 * S), fill=style["skin"], outline=OUTLINE, width=4 * S)

    # Torso / Shirt / Cardigan
    d.rounded_rectangle((cx - 56 * S, 224 * S, cx + 56 * S, 318 * S), radius=24 * S, fill=style["outfit"], outline=OUTLINE, width=5 * S)
    if style["vest"]:
        v = [(cx - 28 * S, 228 * S), (cx + 28 * S, 228 * S), (cx, 286 * S)]
        d.polygon(v, fill=WHITE)
        d.line(v, fill=OUTLINE, width=4 * S)
    # Shirt collar
    for side in (-1, 1):
        poly = [(cx + side * 20 * S, 222 * S), (cx + side * 42 * S, 238 * S), (cx + side * 14 * S, 256 * S), (cx, 238 * S)]
        d.polygon(poly, fill=WHITE)
        d.line(poly + [poly[0]], fill=OUTLINE, width=3 * S)
    if style["gender"] == "male":
        d.rounded_rectangle((cx - 8 * S, 236 * S, cx + 8 * S, 248 * S), radius=4 * S, fill=style["accent"], outline=OUTLINE, width=3 * S)
        blade = [(cx - 6 * S, 248 * S), (cx + 6 * S, 248 * S), (cx + 10 * S, 288 * S), (cx, 298 * S), (cx - 10 * S, 288 * S)]
        d.polygon(blade, fill=style["accent"])
        d.line(blade + [blade[0]], fill=OUTLINE, width=3 * S)
    else:
        ry0 = 244 * S
        d.polygon([(cx, ry0), (cx - 20 * S, ry0 - 11 * S), (cx - 18 * S, ry0 + 13 * S)], fill=style["accent"])
        d.polygon([(cx, ry0), (cx + 20 * S, ry0 - 11 * S), (cx + 18 * S, ry0 + 13 * S)], fill=style["accent"])
        d.line([(cx, ry0), (cx - 20 * S, ry0 - 11 * S), (cx - 18 * S, ry0 + 13 * S), (cx, ry0)], fill=OUTLINE, width=3 * S)
        d.line([(cx, ry0), (cx + 20 * S, ry0 - 11 * S), (cx + 18 * S, ry0 + 13 * S), (cx, ry0)], fill=OUTLINE, width=3 * S)
        d.ellipse((cx - 7 * S, ry0 - 7 * S, cx + 7 * S, ry0 + 7 * S), fill=style["accent_dark"], outline=OUTLINE, width=3 * S)

    # Small book prop held on left hand for classroom vibe
    if style["key"] in ("B", "C"):
        bx, by = cx - 84 * S, 286 * S
        d.rounded_rectangle((bx - 22 * S, by - 16 * S, bx + 22 * S, by + 28 * S), radius=6 * S, fill=style["accent"], outline=OUTLINE, width=4 * S)
        d.line([(bx - 12 * S, by - 10 * S), (bx - 12 * S, by + 22 * S)], fill=WHITE, width=4 * S)

    # Neck
    d.rounded_rectangle((cx - 20 * S, 204 * S, cx + 20 * S, 236 * S), radius=8 * S, fill=style["skin"], outline=OUTLINE, width=4 * S)

    # Head (slightly chibi proportion so faces read clearly at card size)
    head_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    hd = ImageDraw.Draw(head_layer)
    fcx, fcy = cx, 146 * S
    rx, ry = 84 * S, 88 * S

    # Scale helper by drawing head on centered 512*S canvas then compositing scaled
    hw = 512 * S
    himg = Image.new("RGBA", (hw, hw), (0, 0, 0, 0))
    hdraw = ImageDraw.Draw(himg)
    draw_back_hair(hdraw, hw // 2, hw // 2 + 12 * S, 120 * S, 128 * S, style)
    draw_head_features(hdraw, hw // 2, hw // 2 + 12 * S, 120 * S, 128 * S, style["skin"], style)
    head_scaled = himg.resize((320 * S, 320 * S), Image.Resampling.LANCZOS)
    img.alpha_composite(head_scaled, (cx - 160 * S, 10 * S))

    # Bottom character name pill
    draw_role_pill(img, style["char_name"], style["pill_bg"], y_bottom_pad=26, width_px=248, font_px=25)
    return img.resize((CHAR_W, CHAR_H), Image.Resampling.LANCZOS)


STYLES = [
    {
        "key": "GV",
        "gender": "male",
        "char_name": "Giáo viên",
        "avatar_pill": "HOST • GV",
        "skin": SKIN_LIGHT,
        "hair": (92, 58, 36, 255),
        "hair_hi": (132, 86, 52, 255),
        "outfit": (36, 98, 62, 255),
        "bottom": (42, 46, 56, 255),
        "vest": True,
        "accent": (206, 68, 62, 255),
        "accent_dark": (152, 42, 38, 255),
        "glasses": True,
        "glasses_color": (98, 60, 32, 255),
        "lashes": False,
        "smile_open": True,
        "bg_top": (255, 250, 228),
        "bg_bot": (246, 232, 186),
        "ring": (244, 198, 38),
        "ring_dark": (202, 146, 16),
        "ring_hi": (255, 242, 178),
        "pill_bg": (32, 114, 68, 255),
    },
    {
        "key": "A",
        "gender": "male",
        "char_name": "Minh • Nam 1",
        "avatar_pill": "NAM • A",
        "skin": SKIN_LIGHT,
        "hair": (72, 46, 30, 255),
        "hair_hi": (114, 78, 52, 255),
        "outfit": (56, 134, 214, 255),
        "bottom": (44, 66, 108, 255),
        "vest": False,
        "accent": (244, 194, 48, 255),
        "accent_dark": (198, 148, 22, 255),
        "glasses": False,
        "glasses_color": OUTLINE,
        "lashes": False,
        "smile_open": True,
        "bg_top": (230, 245, 255),
        "bg_bot": (192, 224, 250),
        "ring": (64, 146, 220),
        "ring_dark": (40, 102, 168),
        "ring_hi": (182, 222, 255),
        "pill_bg": (44, 116, 194, 255),
    },
    {
        "key": "B",
        "gender": "female",
        "char_name": "Lan • Nữ 1",
        "avatar_pill": "NỮ • B",
        "skin": SKIN_LIGHT,
        "hair": (64, 42, 54, 255),
        "hair_hi": (112, 76, 94, 255),
        "outfit": (44, 162, 132, 255),
        "bottom": (52, 82, 92, 255),
        "vest": True,
        "accent": (248, 200, 56, 255),
        "accent_dark": (218, 124, 64, 255),
        "glasses": False,
        "glasses_color": OUTLINE,
        "lashes": True,
        "smile_open": False,
        "bg_top": (226, 252, 242),
        "bg_bot": (184, 238, 218),
        "ring": (44, 174, 134),
        "ring_dark": (26, 128, 96),
        "ring_hi": (172, 242, 218),
        "pill_bg": (30, 142, 112, 255),
    },
    {
        "key": "C",
        "gender": "male",
        "char_name": "Khang • Nam 2",
        "avatar_pill": "NAM • C",
        "skin": SKIN_WARM,
        "hair": (52, 38, 32, 255),
        "hair_hi": (96, 74, 60, 255),
        "outfit": (116, 86, 196, 255),
        "bottom": (46, 54, 78, 255),
        "vest": True,
        "accent": (64, 196, 176, 255),
        "accent_dark": (34, 142, 128, 255),
        "glasses": True,
        "glasses_color": (64, 42, 118, 255),
        "lashes": False,
        "smile_open": True,
        "bg_top": (240, 234, 255),
        "bg_bot": (212, 198, 248),
        "ring": (122, 92, 204),
        "ring_dark": (84, 56, 158),
        "ring_hi": (216, 198, 255),
        "pill_bg": (98, 66, 174, 255),
    },
    {
        "key": "D",
        "gender": "female",
        "char_name": "Vy • Nữ 2",
        "avatar_pill": "NỮ • D",
        "skin": SKIN_LIGHT,
        "hair": (44, 34, 34, 255),
        "hair_hi": (92, 72, 68, 255),
        "outfit": (234, 126, 56, 255),
        "bottom": (96, 62, 48, 255),
        "vest": False,
        "accent": (52, 192, 176, 255),
        "accent_dark": (32, 138, 128, 255),
        "glasses": False,
        "glasses_color": OUTLINE,
        "lashes": True,
        "smile_open": True,
        "bg_top": (255, 240, 224),
        "bg_bot": (252, 214, 182),
        "ring": (232, 124, 58),
        "ring_dark": (186, 86, 30),
        "ring_hi": (255, 218, 178),
        "pill_bg": (206, 98, 38, 255),
    },
]


def main():
    outputs = {}
    for st in STYLES:
        if st["key"] == "GV":
            outputs["TeacherAvatar.png"] = build_avatar_sprite(st)
        else:
            key = st["key"]
            outputs[f"StudentAvatar{key}.png"] = build_avatar_sprite(st)
            outputs[f"StudentChar{key}.png"] = build_character_card(st)
    outputs["StudentAvatar.png"] = outputs["StudentAvatarA.png"]

    for out_dir in OUT_DIRS:
        os.makedirs(out_dir, exist_ok=True)
        for name, img in outputs.items():
            path = os.path.join(out_dir, name)
            img.save(path, "PNG")
            print(f"Saved {path} ({img.size[0]}x{img.size[1]})")


if __name__ == "__main__":
    main()
