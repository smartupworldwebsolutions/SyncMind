# Regenerates all icon/tile files in ../Assets (run: python Packaging/make-assets.py). Needs: pip install pillow
import os
from PIL import Image, ImageDraw, ImageFont
out = os.path.join(os.path.dirname(__file__), "..", "Assets")
os.makedirs(out, exist_ok=True)

def font(px):
    for f in ("segoeuib.ttf", "C:/Windows/Fonts/segoeuib.ttf", "DejaVuSans-Bold.ttf",
              "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"):
        try: return ImageFont.truetype(f, px)
        except Exception: pass
    return ImageFont.load_default()

MASTER = Image.open(os.path.join(os.path.dirname(__file__), "logo-master.jpg")).convert("RGB")
BG = MASTER.getpixel((8, 8))   # the logo's own navy background

def square(size):
    # small sizes: crop in closer so the two bubbles stay readable
    zoom = 1.30 if size <= 48 else (1.15 if size <= 150 else 1.0)
    w = MASTER.width; c = w / 2; half = w / 2 / zoom
    box = (c - half, c - half + w * 0.01, c + half, c + half + w * 0.01)
    return MASTER.crop(tuple(int(v) for v in box)).resize((size, size), Image.LANCZOS).convert("RGBA")

def wide(w, h):
    img = Image.new("RGBA", (w, h), BG + (255,)); d = ImageDraw.Draw(img)
    s = int(h * 0.90); logo = square(s)
    f = font(int(h * 0.16)); tw = d.textlength("SyncMind", font=f)
    gap = int(h * 0.04); total = s + gap + tw; x0 = (w - total) / 2
    img.paste(logo, (int(x0), (h - s) // 2))
    d.text((x0 + s + gap, h / 2), "SyncMind", font=f, fill="white", anchor="lm")
    return img

def save(img, name): img.save(os.path.join(out, name), "PNG")

for scale, k in ((100, 1), (200, 2), (400, 4)):
    save(square(44 * k), f"Square44x44Logo.scale-{scale}.png")
    save(square(150 * k), f"Square150x150Logo.scale-{scale}.png")
    save(wide(310 * k, 150 * k), f"Wide310x150Logo.scale-{scale}.png")
for scale, k in ((100, 1), (200, 2), (400, 4)):
    save(square(50 * k), f"StoreLogo.scale-{scale}.png")
for t in (16, 24, 32, 48, 256):
    for alt in ("", "_altform-unplated", "_altform-lightunplated"):
        save(square(t), f"Square44x44Logo.targetsize-{t}{alt}.png")
# plain names the app itself reads (tray + window icon)
save(square(150), "Square150x150Logo.png"); save(square(44), "Square44x44Logo.png")
save(wide(310, 150), "Wide310x150Logo.png"); save(square(50), "StoreLogo.png")
square(256).save(os.path.join(out, "app.ico"), sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
print("done")
