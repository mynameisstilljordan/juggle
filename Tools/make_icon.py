"""Draws the app icon: a glossy cherry ball floating over its shadow.

    python Tools/make_icon.py

Writes the Play Store icon (Store/icon-512.png) and the Android adaptive icon layers
(Assets/Icon). Needs numpy and Pillow.
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.join(os.path.dirname(__file__), "..")
BALL = (232, 48, 62)
SKY = ((255, 128, 122), (232, 84, 92))     # background, top to bottom
X, Y, R = .5, .50, .28                    # the ball, as a share of the icon
SHADOW = (.5, .86, .21, .04)              # centre x, y and radii of its shadow


def render(n, scale=1.0, sky=True):
    """The icon at n x n pixels. scale < 1 shrinks the art around the centre (adaptive layers)."""
    yy, xx = np.mgrid[0:n, 0:n] / n
    to = lambda v: .5 + (v - .5) * scale
    t = yy[..., None]
    rgb = np.array(SKY[0]) * (1 - t) + np.array(SKY[1]) * t
    alpha = np.full((n, n), 1.0 if sky else 0.0)

    # Shadow
    sx, sy, srx, sry = to(SHADOW[0]), to(SHADOW[1]), SHADOW[2] * scale, SHADOW[3] * scale
    m = Image.new("L", (n, n), 0)
    ImageDraw.Draw(m).ellipse([(sx - srx) * n, (sy - sry) * n, (sx + srx) * n, (sy + sry) * n], fill=89)
    shade = np.array(m.filter(ImageFilter.GaussianBlur(.03 * scale * n))) / 255. * .75
    if sky:
        rgb = rgb * (1 - shade[..., None])
    else:
        rgb = rgb * 0
        alpha = shade.copy()

    # Ball: lit from the top left, with a soft highlight and a warm rim
    cx, cy, r = to(X), to(Y), R * scale
    dx, dy = (xx - cx) / r, (yy - cy) / r
    d2 = dx * dx + dy * dy
    z = np.sqrt(np.clip(1 - d2, 0, 1))
    light = np.array([-.35, -.45, .8]); light /= np.linalg.norm(light)
    diffuse = np.clip(dx * light[0] + dy * light[1] + z * light[2], 0, 1)
    col = np.array(BALL) * (.42 + .68 * diffuse[..., None])
    rim = np.clip((np.sqrt(d2) - .82) / .18, 0, 1) * np.clip(dy, 0, 1) * .25
    col += np.array([255, 170, 170]) * rim[..., None] * .4
    col += 255 * .55 * np.exp(-(((dx + .38) / .22) ** 2 + ((dy + .42) / .16) ** 2))[..., None]
    edge = np.clip((1 - np.sqrt(d2)) * r * n / 1.5, 0, 1)
    rgb = rgb * (1 - edge[..., None]) + np.clip(col, 0, 255) * edge[..., None]
    if not sky:
        # Un-premultiply so the shadow stays dark and the ball keeps its colour.
        a = edge + alpha * (1 - edge)
        rgb = np.where(a[..., None] > 0, rgb / np.maximum(a, 1e-6)[..., None], 0)
        alpha = a
    out = np.dstack([np.clip(rgb, 0, 255), alpha * 255]).astype("uint8")
    return Image.fromarray(out, "RGBA")


def main():
    big = render(2048).resize((512, 512), Image.LANCZOS)
    big.save(os.path.join(ROOT, "Store", "icon-512.png"))
    big.convert("RGB").save(os.path.join(ROOT, "Assets", "Icon", "icon.png"))
    # Adaptive icons: a 108dp canvas of which the middle 72dp shows, so the art is 2/3 size.
    render(1728, 2 / 3, sky=False).resize((432, 432), Image.LANCZOS).save(os.path.join(ROOT, "Assets", "Icon", "adaptive-foreground.png"))
    # The background layer is only the sky.
    yy = np.mgrid[0:432, 0:432][0] / 432
    t = yy[..., None]
    Image.fromarray((np.array(SKY[0]) * (1 - t) + np.array(SKY[1]) * t).astype("uint8")).save(os.path.join(ROOT, "Assets", "Icon", "adaptive-background.png"))


if __name__ == "__main__":
    main()
