"""Environment textures: forest-floor detail, riverbed, muddy bank, stone (dry + wet use the same maps), bark normal
and a bark-with-moss variant of the trees' own bark (Fantasy Forest bark01_bottom). All tile seamlessly.
usage: python3 -I env_textures.py <out_dir> <bark01_bottom.tga>"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT, BARK = sys.argv[1], sys.argv[2]
os.makedirs(OUT, exist_ok=True)


def fbm(h, w, beta, seed, aniso=(1.0, 1.0)):
    rng = np.random.default_rng(seed)
    fy = np.fft.fftfreq(h)[:, None] * aniso[0]
    fx = np.fft.rfftfreq(w)[None, :] * aniso[1]
    f = np.sqrt(fx * fx + fy * fy); f[0, 0] = 1
    spec = (rng.standard_normal((h, w // 2 + 1)) + 1j * rng.standard_normal((h, w // 2 + 1))) / f ** (beta / 2)
    spec[0, 0] = 0
    n = np.fft.irfft2(spec, s=(h, w)); n -= n.min()
    return n / max(n.max(), 1e-6)


def ss(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def col(c):
    return np.array(c, np.float32)


def lerp(a, b, t):
    t = np.asarray(t, np.float32)
    if t.ndim == 2:
        t = t[..., None]
    return a + (np.asarray(b, np.float32) - a) * t


def normal(h, s):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * s
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * s
    n = np.dstack([-gx, gy, np.ones_like(h)])
    return n / np.linalg.norm(n, axis=2, keepdims=True) * 0.5 + 0.5


def save(name, rgb):
    Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB").save(os.path.join(OUT, name + ".png"))
    print(name, np.clip(rgb, 0, 1).reshape(-1, 3).mean(0).round(3))


def wrap_draw(S, draw_fn, seed):
    """Draw on a 3x3 canvas and fold it back, so shapes crossing an edge wrap around (seamless)."""
    big = Image.new("L", (S * 3, S * 3), 0)
    draw_fn(ImageDraw.Draw(big), np.random.default_rng(seed), S)
    a = np.asarray(big).astype(np.float32) / 255
    out = np.zeros((S, S), np.float32)
    for i in range(3):
        for j in range(3):
            out = np.maximum(out, a[i * S:(i + 1) * S, j * S:(j + 1) * S])
    return out


def blobs(n, rmin, rmax, aspect=(0.4, 1.0)):
    def fn(d, rng, S):
        for _ in range(n):
            x, y = rng.uniform(S, 2 * S), rng.uniform(S, 2 * S)
            r = rng.uniform(rmin, rmax); a = rng.uniform(0, np.pi); asp = rng.uniform(*aspect)
            pts = [(x + np.cos(t) * r * np.cos(a) - np.sin(t) * r * asp * np.sin(a) + rng.normal(0, r * 0.08),
                    y + np.cos(t) * r * np.sin(a) + np.sin(t) * r * asp * np.cos(a) + rng.normal(0, r * 0.08)) for t in np.linspace(0, 2 * np.pi, 14)[:-1]]
            d.polygon(pts, fill=int(rng.uniform(150, 255)))
    return fn


# ================================================================ FOREST FLOOR detail (1024 = 2 m), used as a URP detail map
# (detail albedo is multiplied x2, so it is centred around 0.5 grey; the colour of the ground comes from the macro map)
S = 1024
soil_n = fbm(S, S, 1.6, 1)
h = 0.35 * soil_n + 0.15 * fbm(S, S, 1.0, 2)
c = lerp(col([0.50, 0.47, 0.44]), col([0.44, 0.40, 0.36]), soil_n)
moss = ss(0.5, 0.75, fbm(S, S, 2.4, 3))
c = lerp(c, col([0.44, 0.52, 0.33]) * (0.85 + 0.3 * fbm(S, S, 0.8, 4)[..., None]), moss * 0.85)
h += moss * 0.15 * fbm(S, S, 0.6, 5)
# fallen leaves (muted browns, a few ochre), each a small elongated shape
leaves = wrap_draw(S, blobs(300, 14, 30, (0.35, 0.6)), 6)
lid = leaves  # same shapes; brightness = per-leaf tone
tone = np.random.default_rng(7).random((S, S))
leaf_col = lerp(col([0.47, 0.38, 0.29]), col([0.55, 0.45, 0.31]), (lid > 0.85).astype(np.float32))
leaf_col = leaf_col * (0.8 + 0.3 * lid[..., None])
lm = ss(0.05, 0.2, leaves) * (1 - moss * 0.7) * 0.85
c = lerp(c, leaf_col, lm)
h += lm * 0.25
# small stones
stones = wrap_draw(S, blobs(140, 4, 11, (0.6, 1.0)), 8)
sm = ss(0.05, 0.15, stones)
c = lerp(c, col([0.58, 0.57, 0.54]) * (0.75 + 0.35 * stones[..., None]), sm)
h += sm * 0.45
# twigs
def twigs(d, rng, S):
    for _ in range(60):
        x, y = rng.uniform(S, 2 * S), rng.uniform(S, 2 * S); a = rng.uniform(0, np.pi); L = rng.uniform(25, 90)
        d.line([(x, y), (x + L * np.cos(a), y + L * np.sin(a))], fill=255, width=int(rng.integers(2, 5)))
tw = wrap_draw(S, twigs, 9)
c = lerp(c, col([0.38, 0.30, 0.24]), tw * 0.9)
h += tw * 0.3
c *= (0.9 + 0.2 * fbm(S, S, 0.7, 10))[..., None]
save("T_ForestFloor_Detail", c)
save("T_ForestFloor_Detail_N", normal(h, 6.0))

# ================================================================ RIVERBED (512 = 1 m): sand, gravel and rounded pebbles
S = 512
sand = fbm(S, S, 1.2, 21)
c = lerp(col([0.40, 0.37, 0.30]), col([0.33, 0.31, 0.26]), sand)
peb = wrap_draw(S, blobs(260, 5, 18, (0.6, 1.0)), 22)
pm = ss(0.05, 0.15, peb)
pebc = lerp(col([0.42, 0.40, 0.36]), col([0.30, 0.29, 0.27]), np.random.default_rng(23).random((S, S)) * 0 + peb)
c = lerp(c, pebc * (0.8 + 0.4 * fbm(S, S, 1.0, 24)[..., None]), pm)
algae = ss(0.6, 0.85, fbm(S, S, 2.0, 25))
c = lerp(c, col([0.24, 0.29, 0.17]), algae * 0.6)
save("T_RiverBed", c)
save("T_RiverBed_N", normal(sand * 0.2 + pm * (0.5 + 0.5 * peb), 5.0))

# ================================================================ BANK MUD (512 = 1 m): damp dark soil, roots, a few pebbles
S = 512
m = fbm(S, S, 1.8, 31)
c = lerp(col([0.27, 0.21, 0.16]), col([0.20, 0.16, 0.12]), m)
wet = ss(0.4, 0.7, fbm(S, S, 2.5, 32))
c = lerp(c, c * 0.75, wet)
peb = wrap_draw(S, blobs(70, 4, 10, (0.6, 1.0)), 33)
c = lerp(c, col([0.40, 0.38, 0.34]), ss(0.05, 0.15, peb))
c = lerp(c, col([0.27, 0.33, 0.16]), ss(0.65, 0.85, fbm(S, S, 2.2, 34)) * 0.7)
save("T_BankMud", c)
save("T_BankMud_N", normal(m * 0.5 + ss(0.05, 0.15, peb) * 0.5, 4.0))

# ================================================================ STONE (512): grey-brown granite-like, cracks, lichen; moss variant
S = 512
base = fbm(S, S, 1.9, 41); grain = fbm(S, S, 0.9, 42)
c = lerp(col([0.50, 0.48, 0.45]), col([0.38, 0.36, 0.33]), base)
c = lerp(c, col([0.45, 0.40, 0.34]), ss(0.55, 0.8, fbm(S, S, 2.4, 43)) * 0.6)  # brown iron stains
c *= (0.88 + 0.24 * grain)[..., None]
def cracks(d, rng, S):
    for _ in range(14):
        x, y = rng.uniform(S, 2 * S), rng.uniform(S, 2 * S); a = rng.uniform(0, 2 * np.pi); pts = [(x, y)]
        for _ in range(int(rng.uniform(8, 25))):
            a += rng.normal(0, 0.25); x += 6 * np.cos(a); y += 6 * np.sin(a); pts.append((x, y))
        d.line(pts, fill=255, width=int(rng.integers(1, 3)))
cr = wrap_draw(S, cracks, 44)
c = lerp(c, col([0.16, 0.15, 0.14]), cr * 0.85)
lich = ss(0.82, 0.86, fbm(S, S, 1.5, 45))
c = lerp(c, col([0.66, 0.66, 0.55]), lich * 0.55)
hs = base * 0.6 + grain * 0.3 - cr * 0.5
save("T_Stone", c)
save("T_Stone_N", normal(hs, 5.0))
moss = ss(0.52, 0.7, fbm(S, S, 2.2, 46) + (np.linspace(0.25, -0.25, S)[:, None]))  # more moss on the upper half (v = n.y)
cm = lerp(c, col([0.26, 0.34, 0.13]) * (0.75 + 0.45 * grain[..., None]), moss * 0.92)
save("T_Stone_Mossy", cm)

# ================================================================ BARK: normal from the trees' bark + a mossy variant
b = np.asarray(Image.open(BARK).convert("RGB")).astype(np.float32) / 255
H, W = b.shape[:2]
lum = b.mean(2)
hb = np.asarray(Image.fromarray((lum * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32) / 255
save("T_Bark_N", normal(hb, 7.0))
mz = ss(0.74, 0.88, fbm(H, W, 2.0, 51, aniso=(2.0, 1.0)) + (0.5 - hb) * 0.15)  # small patches (the texture is tall)   # moss settles in the furrows first
mc = col([0.27, 0.35, 0.13]) * (0.7 + 0.5 * fbm(H, W, 0.8, 52)[..., None])
save("T_Bark_Mossy", lerp(b, mc, mz * 0.9))

# ================================================================ FOREST BACKDROP (2048 x 512, tiles horizontally): tree-line silhouettes
def treeline(seed, base_col, top_col, density):
    W2, H2 = 2048, 512
    rng = np.random.default_rng(seed)
    a = Image.new("L", (W2 * 2, H2), 0); d = ImageDraw.Draw(a)
    shade = Image.new("L", (W2 * 2, H2), 0); ds = ImageDraw.Draw(shade)
    for _ in range(density):
        x = rng.uniform(0, W2); h = rng.uniform(0.45, 0.95) * H2; r = rng.uniform(30, 75)
        pine = rng.random() < 0.3
        for off in (0, W2):
            cx = x + off
            d.rectangle([cx - r * 0.08, H2 - h * 0.55, cx + r * 0.08, H2], fill=255)            # trunk
            if pine:
                d.polygon([(cx, H2 - h), (cx - r * 0.9, H2 - h * 0.3), (cx + r * 0.9, H2 - h * 0.3)], fill=255)
            else:
                for k in range(7):                                                          # leafy crown from blobs
                    bx = cx + rng.normal(0, r * 0.5); by = H2 - h + r + rng.normal(0, r * 0.45); br = r * rng.uniform(0.45, 0.8)
                    d.ellipse([bx - br, by - br, bx + br, by + br], fill=255)
                    ds.ellipse([bx - br * 0.6, by - br * 0.7, bx + br * 0.5, by + br * 0.2], fill=int(rng.uniform(60, 140)))
    d.rectangle([0, H2 * 0.72, W2 * 2, H2], fill=255)                                       # dense undergrowth at the bottom
    A = np.asarray(a).astype(np.float32)[:, :W2] / 255
    A = np.maximum(A, np.asarray(a).astype(np.float32)[:, W2:] / 255)
    L = np.maximum(np.asarray(shade).astype(np.float32)[:, :W2], np.asarray(shade).astype(np.float32)[:, W2:]) / 255
    v = np.linspace(1, 0, H2)[:, None] * np.ones((1, W2))
    c = lerp(col(base_col), col(top_col), np.clip(v * 1.3, 0, 1)) * (0.85 + 0.3 * fbm(H2, W2, 1.4, seed + 1)[..., None])
    c = lerp(c, c * 1.25, L * 0.6)
    Image.fromarray((np.dstack([np.clip(c, 0, 1), A]) * 255).astype(np.uint8), "RGBA").save(os.path.join(OUT, "T_Backdrop_%d.png" % seed))
    print("T_Backdrop_%d" % seed)

treeline(1, [0.10, 0.12, 0.07], [0.22, 0.27, 0.14], 150)   # near layer: darker, greener
treeline(2, [0.20, 0.23, 0.18], [0.33, 0.37, 0.30], 190)   # far layer: lighter, hazier
