"""The app icon (store art): the game's marimba and mallets, rendered by Unity's AppIconRenderer (ArtSource/Images/
AppIcon), composited by _icon.py into PEJEL's neon window on the brocade night. Exports to Assets/Art/Store/:

- AppIcon.png: 1024 px, opaque, the store master and Unity's default icon.
- Android/AdaptiveBack_<px>.png, Android/AdaptiveFore_<px>.png: the adaptive icon's layers at each size: the night
  (opaque) and the emblem (with alpha) inside the 66/108 safe zone, so no launcher mask cuts it.

The 2D art is drawn at every size; the renders are filtered down to it. Re-render the layers (Tools/NeonMarimba/Art/
Render App Icon Layers) after the marimba, the mallets or their shaders change, then build this. AppIconSetup (Run All,
Phase 0) assigns the exports to the Player Settings by size."""

import json
import os

import bpy
import numpy as np

import nm_blender as nm
import _icon as icon

SEED = 0
INPUTS = [
    "ArtSource/Images/AppIcon/Marimba.png",
    "ArtSource/Images/AppIcon/Mallets.png",
    "ArtSource/Images/AppIcon/Strikes.json",
]
LAYERS = os.path.join(nm.REPO_ROOT, "ArtSource", "Images", "AppIcon")
STORE_ROOT = os.path.join(nm.REPO_ROOT, "Assets", "Art", "Store")
MASTER = 1024
ADAPTIVE_SIZES = (432, 324, 216, 162, 108, 81)   # xxxhdpi .. ldpi (108 dp)


def load(name):
    """A layer PNG as its stored values (rows from the top; RGBA, sRGB colour, straight alpha)."""
    image = bpy.data.images.load(os.path.join(LAYERS, name), check_existing=False)
    image.colorspace_settings.name = "Non-Color"  # the stored values, not linearised
    width, height = image.size
    pixels = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    bpy.data.images.remove(image)
    return np.flipud(pixels.reshape(height, width, 4))  # Blender rows start at the bottom


def save(ctx, path, values):
    """Saves an array (rows from the top; rgb or rgba, linear colour, straight alpha) as an 8-bit sRGB PNG."""
    height, width, channels = values.shape
    rgb = icon.linear_to_srgb(values[..., :3])
    alpha = values[..., 3:] if channels == 4 else np.ones((height, width, 1))
    pixels = np.flipud(np.concatenate([rgb, np.clip(alpha, 0.0, 1.0)], axis=2))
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
    with open(os.path.join(LAYERS, "Strikes.json"), encoding="utf-8") as f:
        strikes = json.load(f)["strikes"]
    marimba = icon.Render(load("Marimba.png"), strikes)
    mallets = icon.Render(load("Mallets.png"), strikes)
    android = os.path.join(STORE_ROOT, "Android")
    save(ctx, os.path.join(STORE_ROOT, "AppIcon.png"), icon.flat(MASTER, marimba, mallets, strikes))
    for size in ADAPTIVE_SIZES:
        save(ctx, os.path.join(android, f"AdaptiveBack_{size}.png"), icon.adaptive_background(size))
        save(ctx, os.path.join(android, f"AdaptiveFore_{size}.png"), icon.adaptive_foreground(size, marimba, mallets, strikes)[0])
