"""Realistic grass texture from the Polytope blade atlas: same alpha (blade shapes), realistic colour.
Palette sampled from the Fantasy Forest tree foliage (muted olive greens)."""
import sys
import numpy as np
from PIL import Image, ImageFilter

src, out = sys.argv[1], sys.argv[2]
rng = np.random.default_rng(7)
im = Image.open(src).convert("RGBA")
a = np.asarray(im).astype(np.float32)[..., 3] / 255.0
H, W = a.shape
mask = a > 0.02


def smooth_noise_1d(n, corr):
    k = rng.standard_normal(n // corr + 3)
    xs = np.arange(n) / corr
    i = xs.astype(int)
    f = xs - i
    f = f * f * (3 - 2 * f)
    return k[i] * (1 - f) + k[i + 1] * f


def blur(arr, r):
    img = Image.fromarray(np.clip(arr * 255, 0, 255).astype(np.uint8))
    return np.asarray(img.filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255.0


ys, xs = np.where(a > 0.5)
y0, y1 = ys.min(), ys.max()
t = np.clip((y1 - np.arange(H)) / (y1 - y0), 0, 1)[:, None] * np.ones((1, W))  # 0 = base, 1 = tip

# palette (sRGB 0..1) - matches the tree foliage (mean ~ .26 .28 .10)
base = np.array([0.09, 0.12, 0.045])
mid = np.array([0.24, 0.28, 0.10])
tip = np.array([0.38, 0.39, 0.16])
dry = np.array([0.52, 0.47, 0.25])   # sun-dried tips
fresh = np.array([0.20, 0.30, 0.10])  # a fresher blade

# base -> mid -> tip gradient
g = np.where(t[..., None] < 0.55,
             base + (mid - base) * (t[..., None] / 0.55),
             mid + (tip - mid) * ((t[..., None] - 0.55) / 0.45))

# per-blade variation (columns ~ blade width), smooth along x
v_dry = np.clip(smooth_noise_1d(W, 34) * 0.45 + 0.1, 0, 1)[None, :, None]
v_fresh = np.clip(smooth_noise_1d(W, 41) * 0.5, 0, 1)[None, :, None]
bright = (1 + 0.12 * smooth_noise_1d(W, 27))[None, :, None]
tipw = (t[..., None] ** 2.2)
col = g * (1 - v_fresh * 0.5) + fresh * (v_fresh * 0.5) * (0.6 + 0.6 * t[..., None])
col = col * (1 - tipw * v_dry) + dry * (tipw * v_dry)
col *= bright

# veins: fine streaks along the blades (high frequency across, stretched lengthwise)
streak = np.asarray(Image.fromarray((rng.random((H // 16, W)) * 255).astype(np.uint8))
                    .resize((W, H), Image.BICUBIC)).astype(np.float32) / 255.0
col *= (0.93 + 0.14 * streak)[..., None]

# edge darkening + slightly lighter midrib (from the blurred alpha)
inner = blur(a, 3.0)
col *= (0.80 + 0.28 * np.clip(inner, 0, 1))[..., None]

# fine speckle + ambient occlusion at the base
col *= (0.97 + 0.06 * rng.random((H, W)))[..., None]
col *= (0.55 + 0.45 * np.clip(t * 1.6, 0, 1))[..., None]

col *= 1.22  # overall brightness, to sit with the tree foliage
col = np.clip(col, 0, 1)

# bleed colour into the transparent area so mipmaps don't get dark fringes
rgb = col * a[..., None]
wsum = blur(a, 8.0)[..., None] + 1e-4
bled = np.stack([blur(rgb[..., c], 8.0) for c in range(3)], -1) / wsum
final = np.where(mask[..., None], col, np.clip(bled, 0, 1))

outimg = np.dstack([final, a]).clip(0, 1)
Image.fromarray((outimg * 255).astype(np.uint8), "RGBA").save(out)
opaque = final[a > 0.5]
print("mean colour", opaque.mean(0).round(3), "alpha coverage", (a > 0.5).mean().round(3))
