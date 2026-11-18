"""The app icon (store art, drawn by _icon.py): a marimba's bars and two mallets over PEJEL, the Chiapas brocade
rhombus, in neon. Exports to Assets/Art/Store/:

- AppIcon.png: 1024 px, opaque, the store master and Unity's default icon.
- Android/Legacy_<px>.png: the full icon, opaque, at each of Android's legacy icon sizes.
- Android/Round_<px>.png: the full icon in a circle, transparent outside it, at each round icon size.
- Android/AdaptiveBack_<px>.png, Android/AdaptiveFore_<px>.png: the adaptive icon's layers at each size: the
  background (opaque) and the emblem (with alpha) inside the 66/108 safe zone, so no launcher mask cuts it.

Every size is drawn at that size (never resampled), so small icons stay sharp. AppIconSetup (Run All, Phase 0)
assigns them to the Player Settings by size."""

import os

import bpy
import numpy as np

import nm_blender as nm
import _icon as icon

SEED = 0
STORE_ROOT = os.path.join(nm.REPO_ROOT, "Assets", "Art", "Store")
MASTER = 1024
LEGACY_SIZES = (192, 144, 96, 72, 48, 36)        # xxxhdpi .. ldpi (48 dp)
ADAPTIVE_SIZES = (432, 324, 216, 162, 108, 81)   # xxxhdpi .. ldpi (108 dp)


def save(ctx, path, values):
    """Saves an array (rows from the top; rgb or rgba, linear colour, straight alpha) as an 8-bit sRGB PNG."""
    height, width, channels = values.shape
    rgb = icon.linear_to_srgb(values[..., :3])
    alpha = values[..., 3:] if channels == 4 else np.ones((height, width, 1))
    pixels = np.flipud(np.concatenate([rgb, np.clip(alpha, 0.0, 1.0)], axis=2))  # Blender rows start at the bottom
    image = bpy.data.images.new(os.path.splitext(os.path.basename(path))[0], width, height, alpha=channels == 4)
    image.pixels.foreach_set(pixels.astype(np.float32).ravel())
    os.makedirs(os.path.dirname(path), exist_ok=True)
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    ctx.record(path)
    bpy.data.images.remove(image)
    print(f"[AppIcon] {os.path.relpath(path, nm.REPO_ROOT)}")


def build(ctx):
    android = os.path.join(STORE_ROOT, "Android")
    save(ctx, os.path.join(STORE_ROOT, "AppIcon.png"), icon.flat(MASTER))
    for size in LEGACY_SIZES:
        save(ctx, os.path.join(android, f"Legacy_{size}.png"), icon.flat(size))
        save(ctx, os.path.join(android, f"Round_{size}.png"), icon.rounded(size))
    for size in ADAPTIVE_SIZES:
        save(ctx, os.path.join(android, f"AdaptiveBack_{size}.png"), icon.adaptive_background(size))
        save(ctx, os.path.join(android, f"AdaptiveFore_{size}.png"), icon.adaptive_foreground(size)[0])
