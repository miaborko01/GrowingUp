"""House textures (childhood + abandoned): albedo (+ normal) PNGs, procedurally generated.
All noise is periodic (FFT), so every texture tiles seamlessly.
usage: python3 -I house_tex.py <out_dir>"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
R = np.random.default_rng(1234)


# ---------------------------------------------------------------- helpers
def fbm(h, w, beta=2.0, seed=None, aniso=(1.0, 1.0)):
    """Periodic 1/f^beta noise, 0..1. aniso stretches features (y, x)."""
    rng = np.random.default_rng(seed) if seed is not None else R
    fy = np.fft.fftfreq(h)[:, None] * aniso[0]
    fx = np.fft.rfftfreq(w)[None, :] * aniso[1]
    f = np.sqrt(fx * fx + fy * fy)
    f[0, 0] = 1.0
    spec = (rng.standard_normal((h, w // 2 + 1)) + 1j * rng.standard_normal((h, w // 2 + 1))) / f ** (beta / 2)
    spec[0, 0] = 0
    n = np.fft.irfft2(spec, s=(h, w))
    n -= n.min()
    return n / max(n.max(), 1e-6)


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def blur(a, r):
    if a.ndim == 2:
        img = Image.fromarray((np.clip(a, 0, 1) * 65535).astype(np.uint16).astype(np.int32), "I")
        img = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
        return np.asarray(img.filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255
    return np.stack([blur(a[..., c], r) for c in range(a.shape[2])], -1)


def wrap_blur(a, r):
    """Gaussian blur that wraps around (keeps tiling)."""
    p = int(r * 3) + 1
    big = np.pad(a, ((p, p), (p, p)) + ((0, 0),) * (a.ndim - 2), mode="wrap")
    return blur(big, r)[p:-p, p:-p]


def lerp(a, b, t):
    t = np.asarray(t)
    if t.ndim == 2 and np.ndim(a) >= 1 and np.shape(a)[-1] == 3:
        t = t[..., None]
    return a + (np.asarray(b) - a) * t


def col(rgb):
    return np.array(rgb, dtype=np.float32)


def normal_from_height(h, strength):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-gx, gy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def save(name, rgb, alpha=None):
    rgb = np.clip(rgb, 0, 1)
    if alpha is not None:
        arr = np.dstack([rgb, np.clip(alpha, 0, 1)])
        Image.fromarray((arr * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, name + ".png"))
    else:
        Image.fromarray((rgb * 255).astype(np.uint8), "RGB").save(os.path.join(OUT, name + ".png"))
    print(name, rgb.shape[1], "x", rgb.shape[0], "mean", rgb.reshape(-1, 3).mean(0).round(3))


def draw_cracks(h, w, n, seed, length=(40, 160), width=1, branch=0.25, start_rows=None, wiggle=0.12, dirs=None):
    """Random-walk crack lines (periodic in x). Returns 0..1 mask."""
    rng = np.random.default_rng(seed)
    img = Image.new("L", (w * 3, h), 0)
    d = ImageDraw.Draw(img)

    def walk(x, y, ang, L, wdt):
        pts = [(x, y)]
        for _ in range(int(L / 4)):
            ang += rng.normal(0, wiggle)
            x += 4 * np.cos(ang); y += 4 * np.sin(ang)
            pts.append((x, y))
            if rng.random() < branch * 0.12 and L > 30:
                walk(x, y, ang + rng.choice([-1, 1]) * rng.uniform(0.5, 1.1), L * 0.45, max(1, wdt - 1))
        d.line([(px + w, py) for px, py in pts], fill=255, width=wdt)

    for _ in range(n):
        x = rng.uniform(0, w)
        y = rng.uniform(*(start_rows or (0, h)))
        a0 = rng.choice(dirs) + rng.normal(0, 0.25) if dirs is not None else rng.uniform(0, 2 * np.pi)
        walk(x, y, a0, rng.uniform(*length), width + int(rng.random() < 0.3))
    a = np.asarray(img).astype(np.float32) / 255
    return np.clip(a[:, :w] + a[:, w:2 * w] + a[:, 2 * w:], 0, 1)


# ================================================================ PLASTER (512 x 1024 = 2 m x 4.4 m; bottom row = ground)
H, W = 1024, 512
y_m = np.linspace(4.4, 0, H)[:, None] * np.ones((1, W))  # height in metres of each pixel
grain = fbm(H, W, 1.0, 11)
trowel = fbm(H, W, 2.6, 12, aniso=(1.0, 0.45))
blot = fbm(H, W, 3.2, 13)
height_p = 0.55 * trowel + 0.25 * grain + 0.2 * fbm(H, W, 1.6, 14)

# childhood: warm cream, softly trowelled, clean
cream = col([0.93, 0.85, 0.70])
c = cream * (0.93 + 0.10 * blot[..., None]) * (0.96 + 0.06 * trowel[..., None]) * (0.97 + 0.05 * grain[..., None])
c = lerp(c, c * col([0.92, 0.88, 0.82]), smoothstep(0.35, 0.0, y_m) * 0.6)  # a hint of splash dirt at the very bottom
save("T_Plaster_Childhood", c)
save("T_Plaster_Childhood_N", normal_from_height(height_p, 2.2))

# abandoned: grey-beige, discoloured, streaked, rising damp + moss, cracks, peeling patches with brick underneath
base = col([0.63, 0.59, 0.51])
a = base * (0.85 + 0.25 * blot[..., None]) * (0.95 + 0.08 * trowel[..., None]) * (0.95 + 0.07 * grain[..., None])
stain = smoothstep(0.55, 0.85, fbm(H, W, 3.0, 15))
a = lerp(a, a * col([0.86, 0.80, 0.62]), stain * 0.7)  # yellow-brown discolouration
# moisture streaks running down from the eaves (2.6 m) and from random points
streak_x = fbm(1, W, 1.2, 16)[0] if False else fbm(8, W, 1.4, 16)[0]
streaks = smoothstep(0.62, 0.9, streak_x)[None, :] * np.ones((H, 1))
fade = smoothstep(0.2, 2.6, y_m) * smoothstep(2.9, 2.4, y_m)
streaks = streaks * fade * (0.6 + 0.4 * fbm(H, W, 2.5, 17, aniso=(0.2, 1.0)))
a = lerp(a, a * col([0.62, 0.62, 0.56]), streaks * 0.75)
# rising damp, irregular top edge
edge = 0.55 + 0.45 * fbm(1 + 7, W, 1.8, 18)[0][None, :]
damp = smoothstep(edge + 0.1, edge - 0.35, y_m) * (0.7 + 0.3 * blot)
a = lerp(a, a * col([0.62, 0.64, 0.55]), damp * 0.85)
# moss growing up from the foundation (organic, densest at the bottom)
moss_n = fbm(H, W, 2.2, 19)
moss_h = 0.22 + 0.25 * fbm(8, W, 1.6, 20)[0][None, :]
moss = smoothstep(moss_h, moss_h - 0.2, y_m) * smoothstep(0.35, 0.65, moss_n + (0.35 - y_m) * 0.8)
moss_col = col([0.27, 0.34, 0.13]) * (0.75 + 0.5 * grain[..., None])
a = lerp(a, moss_col, moss * 0.95)
# dark mould spots, organic
mould = smoothstep(0.72, 0.9, fbm(H, W, 2.4, 21)) * (smoothstep(1.4, 0.2, y_m) + smoothstep(2.0, 2.6, y_m) * smoothstep(2.9, 2.6, y_m))
a = lerp(a, col([0.20, 0.22, 0.17]), np.clip(mould, 0, 1) * 0.6)
# peeling plaster: irregular patches revealing brick
peel_n = fbm(H, W, 2.8, 22)
peel_zone = smoothstep(0.35, 0.8, y_m) * smoothstep(2.5, 2.0, y_m)
peel = smoothstep(0.60, 0.63, peel_n) * peel_zone
rim = smoothstep(0.56, 0.60, peel_n) * (1 - peel) * peel_zone
# bricks: 0.22 x 0.07 m (pixels ~ 56 x 17), staggered
yy, xx = np.mgrid[0:H, 0:W]
row = (yy // 17)
bx = (xx + (row % 2) * 28) % 56
by = yy % 17
mortar = ((bx < 3) | (by < 3)).astype(np.float32)
brick_var = fbm(H, W, 1.2, 23)
brick = lerp(col([0.52, 0.28, 0.20]) * (0.8 + 0.35 * brick_var[..., None]), col([0.55, 0.52, 0.46]), mortar)
a = lerp(a, brick * 0.85, peel)
a = lerp(a, a * 0.78, rim * 0.8)
# cracks
cracks = draw_cracks(H, W, 12, 24, length=(80, 260), width=2, dirs=[1.2, 1.9, 1.57, 4.4, 5.0])
cracks = wrap_blur(cracks, 0.6)
a = lerp(a, col([0.16, 0.15, 0.13]), cracks * 0.85)
save("T_Plaster_Abandoned", a)
h_ab = height_p * 0.7 - peel * 0.9 + rim * 0.25 - cracks * 0.8 + moss * fbm(H, W, 1.2, 25) * 0.5 + mortar * peel * -0.3
save("T_Plaster_Abandoned_N", normal_from_height(h_ab, 3.0))

# ================================================================ ROOF TILES (1024 x 1024 = 2 m x 2 m), 8 tiles x 10 rows
S = 1024
yy, xx = np.mgrid[0:S, 0:S]
rows = 10; tw = S // 8; th = S // rows
r_i = (yy * rows) // S
off = (r_i % 2) * (tw // 2)
c_i = ((xx + off) // tw) % 8
tx = ((xx + off) % tw) / tw           # 0..1 across a tile
ty = ((yy * rows) % S) / S                    # 0 top (hidden under the row above) .. 1 bottom edge
tile_id = r_i * 8 + c_i
trng = np.random.default_rng(31)
tvar = trng.random(rows * 8)[tile_id]
tvar2 = trng.random(rows * 8)[tile_id]
# rounded bottom edge (beaver-tail shingle)
bottom = 1 - 0.18 * (1 - (2 * tx - 1) ** 2) ** 0.5
inside = (ty < bottom).astype(np.float32)
side_gap = ((tx < 0.025) | (tx > 0.975)).astype(np.float32)
tile_h = inside * (0.35 + 0.65 * ty) * (1 - side_gap)   # thicker at the bottom (overlap)
shadow = (1 - inside) + side_gap                         # the gap / shadow under a tile edge
tnoise = fbm(S, S, 1.4, 32)
# childhood: warm clay
clay = lerp(col([0.66, 0.36, 0.22]), col([0.55, 0.30, 0.20]), tvar)
clay = lerp(clay, col([0.62, 0.42, 0.28]), (tvar2 > 0.8) * 0.5)
cc = clay * (0.88 + 0.16 * tnoise[..., None]) * (0.85 + 0.2 * ty[..., None])
cc = lerp(cc, col([0.18, 0.11, 0.08]), np.clip(shadow, 0, 1) * 0.85)
save("T_Roof_Childhood", cc)
h_roof = tile_h + 0.05 * tnoise
save("T_Roof_N", normal_from_height(h_roof, 4.0))
# abandoned: dull, dirty, lichen, organic moss (more in gaps and lower tile edges), missing + cracked tiles
dull = lerp(col([0.42, 0.33, 0.28]), col([0.33, 0.29, 0.26]), tvar)
ab = dull * (0.8 + 0.3 * tnoise[..., None]) * (0.85 + 0.2 * ty[..., None])
dirt = fbm(S, S, 2.0, 33, aniso=(0.35, 1.0))
ab = lerp(ab, ab * 0.7, smoothstep(0.45, 0.8, dirt) * 0.8)
moss_n = fbm(S, S, 2.3, 34)
moss_r = smoothstep(0.45, 0.7, moss_n + shadow * 0.25 + ty * 0.12)
moss_c = col([0.30, 0.37, 0.14]) * (0.7 + 0.5 * fbm(S, S, 0.9, 35)[..., None])
ab = lerp(ab, moss_c, moss_r * 0.92)
lich = smoothstep(0.82, 0.86, fbm(S, S, 1.6, 36)) * (1 - moss_r)
ab = lerp(ab, col([0.62, 0.62, 0.45]), lich * 0.7)
ab = lerp(ab, col([0.10, 0.08, 0.07]), np.clip(shadow, 0, 1) * 0.8)
missing = (trng.random(rows * 8) < 0.016)[tile_id] & (ty < 0.98)
batten = (ty < 0.25).astype(np.float32)
hole = lerp(col([0.10, 0.08, 0.065]), col([0.27, 0.20, 0.13]), batten)  # dark gap with a wooden batten
ab = np.where(missing[..., None], hole, ab)
tcr = draw_cracks(S, S, 18, 37, length=(30, 90), width=2, wiggle=0.08)
ab = lerp(ab, col([0.08, 0.07, 0.06]), wrap_blur(tcr, 0.5) * (1 - missing) * 0.8)
save("T_Roof_Abandoned", ab)
h_rab = h_roof * (1 - missing) - missing * 0.6 + moss_r * 0.12 * moss_n - tcr * 0.3
save("T_Roof_Abandoned_N", normal_from_height(h_rab, 4.0))

# ================================================================ WOOD (512 x 512 = 1 m x 1 m, grain along U)
S = 512
yy, xx = np.mgrid[0:S, 0:S]
warp = fbm(S, S, 3.6, 41)
rings = (np.sin((yy / S * 18 + warp * 0.8) * np.pi * 2) * 0.5 + 0.5) ** 1.4
fibre = fbm(S, S, 1.0, 42, aniso=(1.0, 0.02))
grain_w = np.clip(0.75 * rings + 0.6 * (fibre - 0.5) + 0.12, 0, 1)
knots = smoothstep(0.93, 0.97, fbm(S, S, 3.5, 43))
wn = lerp(col([0.60, 0.40, 0.23]), col([0.44, 0.27, 0.14]), grain_w)
wn = lerp(wn, col([0.25, 0.14, 0.08]), knots)
save("T_Wood_Childhood", wn * (0.95 + 0.08 * fbm(S, S, 1.0, 44)[..., None]))
save("T_Wood_N", normal_from_height(grain_w * 0.6 + fibre * 0.4 - knots * 0.5, 2.0))
ww = lerp(col([0.53, 0.51, 0.47]), col([0.39, 0.37, 0.34]), grain_w)        # silver-grey, sun-bleached
wcr = draw_cracks(S, S, 9, 45, length=(80, 320), width=1, wiggle=0.04, branch=0.0, dirs=[0.0, np.pi])
wcr = wrap_blur(wcr * (np.abs(np.sin(np.arange(S) / S * np.pi * 7))[None, :] > -1), 0.4)
ww = lerp(ww, col([0.14, 0.12, 0.10]), np.maximum(wcr, knots) * 0.8)
green = smoothstep(0.6, 0.85, fbm(S, S, 2.2, 46))
ww = lerp(ww, ww * col([0.78, 0.86, 0.70]), green * 0.6)
save("T_Wood_Abandoned", ww)
save("T_Wood_Abandoned_N", normal_from_height(grain_w * 0.8 + fibre * 0.6 - wcr - knots * 0.5, 3.0))

# ================================================================ DOOR (512 x 1024, the whole door face; 4 vertical planks + Z brace)
H, W = 1024, 512
yy, xx = np.mgrid[0:H, 0:W]
plank = (xx // (W // 4))
pv = np.random.default_rng(51).random(4)[plank]
warp = fbm(H, W, 3.6, 52)
rings = (np.sin((xx / W * 12 + warp * 1.4 + pv * 3) * np.pi * 2) * 0.5 + 0.5) ** 1.4
fibre = fbm(H, W, 1.0, 53, aniso=(0.02, 1.0))
gd = np.clip(0.75 * rings + 0.6 * (fibre - 0.5) + 0.12, 0, 1)
seam = (((xx % (W // 4)) < 4) | ((xx % (W // 4)) > W // 4 - 3)).astype(np.float32)
img = Image.new("L", (W, H), 0); d = ImageDraw.Draw(img)
for y0 in (int(H * 0.16), int(H * 0.78)):
    d.rectangle([14, y0, W - 14, y0 + 70], fill=255)
d.line([(40, int(H * 0.78)), (W - 40, int(H * 0.16) + 70)], fill=255, width=64)
brace = np.asarray(img).astype(np.float32) / 255
brace_edge = np.clip(blur(brace, 2.5) * (1 - brace) * 4, 0, 1)
dc = lerp(col([0.64, 0.42, 0.23]), col([0.38, 0.22, 0.11]), gd) * (0.9 + 0.2 * pv[..., None])
dc = lerp(dc, dc * 0.85, brace * 0.4)
dc = lerp(dc, col([0.15, 0.09, 0.05]), np.maximum(seam, brace_edge) * 0.85)
save("T_Door_Childhood", dc)
h_door = gd * 0.4 + brace * 0.6 - seam * 0.8
save("T_Door_N", normal_from_height(h_door, 3.0))
da = lerp(col([0.52, 0.50, 0.45]), col([0.32, 0.30, 0.27]), gd)
paint = smoothstep(0.60, 0.64, fbm(H, W, 2.6, 54)) * (1 - seam)
paint_col = col([0.32, 0.44, 0.42]) * (0.8 + 0.3 * fbm(H, W, 1.5, 55)[..., None])   # faded old green-blue paint
chip = smoothstep(0.56, 0.60, fbm(H, W, 2.6, 54)) * (1 - paint)                    # dark edge around the chips
da = lerp(da, paint_col, paint)
da = lerp(da, da * 0.7, chip * 0.6)
scr = Image.new("L", (W, H), 0); d = ImageDraw.Draw(scr); rr = np.random.default_rng(56)
for _ in range(70):
    x, y = rr.uniform(0, W), rr.uniform(H * 0.25, H * 0.95); ang = rr.uniform(-0.6, 0.6) + np.pi / 2 * rr.choice([0, 1]); L = rr.uniform(10, 60)
    d.line([(x, y), (x + L * np.cos(ang), y + L * np.sin(ang))], fill=255, width=1)
scr = np.asarray(scr).astype(np.float32) / 255
da = lerp(da, col([0.68, 0.66, 0.60]), scr * 0.6)
yb = np.linspace(1, 0, H)[:, None] * np.ones((1, W))
da = lerp(da, col([0.22, 0.24, 0.16]), smoothstep(0.12, 0.0, yb + 0.05 * fbm(H, W, 1.8, 57)) * 0.8)  # damp, mossy bottom edge
da = lerp(da, col([0.12, 0.10, 0.08]), np.maximum(seam, brace_edge) * 0.85)
save("T_Door_Abandoned", da)
save("T_Door_Abandoned_N", normal_from_height(h_door + paint * 0.15 - scr * 0.2, 3.0))

# ================================================================ STONE (512 x 512 = 1 m x 1 m): irregular blocks + mortar
S = 512
pts = np.random.default_rng(61).random((26, 2)) * S
yy, xx = np.mgrid[0:S, 0:S]
dists = []
for px, py in pts:
    dx = np.abs(xx - px); dx = np.minimum(dx, S - dx)
    dy = np.abs(yy - py); dy = np.minimum(dy, S - dy)
    dists.append(np.sqrt(dx * dx * 0.55 + dy * dy * 1.4))
dists = np.sort(np.stack(dists), axis=0)
mort = smoothstep(9, 3, dists[1] - dists[0])
sid = np.argmin(np.stack([np.minimum(np.abs(xx - px), S - np.abs(xx - px)) ** 2 * 0.55 + np.minimum(np.abs(yy - py), S - np.abs(yy - py)) ** 2 * 1.4 for px, py in pts]), axis=0)
sv = np.random.default_rng(62).random(len(pts))[sid]
sn = fbm(S, S, 1.6, 63)
st = lerp(col([0.58, 0.55, 0.50]), col([0.46, 0.44, 0.41]), sv) * (0.85 + 0.25 * sn[..., None])
st = lerp(st, col([0.36, 0.34, 0.31]), mort * 0.9)
save("T_Stone_Childhood", st)
h_st = (1 - mort) * (0.6 + 0.4 * sn)
save("T_Stone_N", normal_from_height(h_st, 3.0))
sa = st * col([0.82, 0.82, 0.78])
mossy = smoothstep(0.4, 0.7, fbm(S, S, 2.2, 64) + mort * 0.35)
sa = lerp(sa, col([0.27, 0.35, 0.13]) * (0.7 + 0.5 * sn[..., None]), mossy * 0.9)
sa = lerp(sa, col([0.64, 0.64, 0.48]), smoothstep(0.85, 0.88, fbm(S, S, 1.6, 65)) * (1 - mossy) * 0.7)
save("T_Stone_Abandoned", sa)

# ================================================================ WINDOWS (512 x 512, the whole pane)
S = 512
yy, xx = np.mgrid[0:S, 0:S]
u = xx / S; v = 1 - yy / S
# childhood: warm lamp-lit room behind clean glass, soft curtains at the sides
glow = col([1.0, 0.72, 0.38]) * (0.55 + 0.45 * np.exp(-((u - 0.5) ** 2 * 3 + (v - 0.55) ** 2 * 4)))[..., None]
folds = np.sin(u * 70) * 0.5 + 0.5
cur = smoothstep(0.24, 0.16, np.minimum(u, 1 - u) - 0.03 * np.sin(v * 9))
cur_col = col([0.98, 0.88, 0.70]) * (0.75 + 0.25 * folds[..., None])
wi = lerp(glow, cur_col, cur * 0.9)
wi = lerp(wi, wi * 0.75, smoothstep(0.25, 0.0, v))  # sill shadow
save("T_Window_Childhood", wi)
# abandoned: dark, dusty glass; broken variant has holes (alpha) with cracks
dust = fbm(S, S, 1.8, 71)
corner = smoothstep(0.6, 1.0, np.maximum(np.abs(u - 0.5), np.abs(v - 0.5)) * 2) + smoothstep(0.3, 0.0, v) * 0.6
gl = col([0.06, 0.07, 0.07]) + col([0.30, 0.28, 0.24]) * (np.clip(dust * 0.55 + corner * 0.45, 0, 1) ** 1.6)[..., None]
streak = fbm(S, S, 2.0, 72, aniso=(0.15, 1.0))
gl = lerp(gl, gl * 1.35, smoothstep(0.55, 0.8, streak) * 0.5)
save("T_Window_Dusty", gl, np.ones((S, S)))
img = Image.new("L", (S, S), 255); d = ImageDraw.Draw(img); rr = np.random.default_rng(73)
cx, cy = S * 0.66, S * 0.38
poly = [(cx + r * np.cos(t), cy + r * np.sin(t)) for t, r in zip(np.linspace(0, 2 * np.pi, 13)[:-1], rr.uniform(30, 110, 12))]
d.polygon(poly, fill=0)
crk = Image.new("L", (S, S), 0); dc_ = ImageDraw.Draw(crk)
for t in np.linspace(0, 2 * np.pi, 9)[:-1] + rr.uniform(0, 0.4):
    L = rr.uniform(150, 300); pts_ = [(cx, cy)]
    x, y, a_ = cx, cy, t
    for _ in range(8):
        a_ += rr.normal(0, 0.15); x += L / 8 * np.cos(a_); y += L / 8 * np.sin(a_); pts_.append((x, y))
    dc_.line(pts_, fill=255, width=2)
alpha = np.asarray(img).astype(np.float32) / 255
crk = np.asarray(crk).astype(np.float32) / 255
gb = lerp(gl, col([0.55, 0.55, 0.52]), crk * 0.7 * alpha)
save("T_Window_Broken", gb, alpha)

# ================================================================ RUST (256 x 256)
S = 256
rn = fbm(S, S, 1.8, 81); pit = smoothstep(0.75, 0.8, fbm(S, S, 1.2, 82))
rust = lerp(col([0.45, 0.22, 0.10]), col([0.25, 0.13, 0.07]), rn)
rust = lerp(rust, col([0.12, 0.08, 0.06]), pit * 0.7)
rust = lerp(rust, col([0.55, 0.32, 0.16]), smoothstep(0.7, 0.9, fbm(S, S, 2.5, 83)) * 0.6)
save("T_Rust", rust)

# ================================================================ IVY leaf atlas (512 x 512, 2 x 2 leaves) + alpha
S = 256
leaves = []
for k in range(4):
    rr = np.random.default_rng(90 + k)
    yy, xx = np.mgrid[0:S, 0:S]
    u = (xx - S / 2) / (S / 2); v = (S * 0.92 - yy) / (S * 0.8)   # v: 0 at the stem, 1 at the tip
    ang = np.arctan2(u, np.maximum(v, 1e-3) - 0.25)
    rad = np.sqrt(u ** 2 + (v - 0.25) ** 2)
    lobes = 3 if k < 2 else 5
    shape = 0.62 + 0.25 * np.cos(ang * lobes) ** 2 * (np.abs(ang) < 2.4) - 0.1 * (np.abs(ang) > 2.2)
    shape *= rr.uniform(0.9, 1.05)
    m = (rad < shape).astype(np.float32) * (v > -0.05)
    m = blur(m, 1.0)
    vein = np.zeros((S, S), np.float32)
    for t in np.linspace(-1.8, 1.8, lobes):
        vein = np.maximum(vein, smoothstep(0.03, 0.0, np.abs(ang - t) * rad) * (rad < shape * 0.9))
    base_c = lerp(col([0.10, 0.22, 0.07]), col([0.20, 0.30, 0.10]), rr.random())
    lc = base_c * (0.85 + 0.3 * fbm(S, S, 1.6, 95 + k)[..., None]) * (0.75 + 0.35 * np.clip(rad / 0.8, 0, 1)[..., None])
    lc = lerp(lc, col([0.42, 0.48, 0.28]), vein * 0.65)
    leaves.append((lc, m))
atlas = np.zeros((512, 512, 3), np.float32); alpha = np.zeros((512, 512), np.float32)
for k, (lc, m) in enumerate(leaves):
    oy, ox = (k // 2) * S, (k % 2) * S
    atlas[oy:oy + S, ox:ox + S] = lc; alpha[oy:oy + S, ox:ox + S] = m
# bleed colour into the transparent area (no dark fringes in the mipmaps)
wsum = blur(alpha, 6) + 1e-4
bled = np.stack([blur(atlas[..., c] * alpha, 6) for c in range(3)], -1) / wsum[..., None]
atlas = np.where(alpha[..., None] > 0.02, atlas, np.clip(bled, 0, 1))
save("T_Ivy_Leaves", atlas, alpha)
