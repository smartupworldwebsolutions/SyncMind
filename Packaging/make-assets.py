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

def gradient(w, h, diagonal=True):
    c1, c2 = (20, 26, 40), (14, 72, 132)
    img = Image.new("RGB", (w, h)); px = img.load()
    for y in range(h):
        for x in range(w):
            t = ((x / max(w - 1, 1)) + (y / max(h - 1, 1))) / 2 if diagonal else x / max(w - 1, 1)
            px[x, y] = tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(3))
    return img.convert("RGBA")

def square(size):
    img = gradient(size, size); d = ImageDraw.Draw(img)
    pad = max(2, size // 10)
    d.ellipse([pad, pad, size - pad, size - pad], outline=(96, 192, 255), width=max(2, size // 24))
    f = font(max(8, int(size * 0.34)))
    d.text((size / 2, size / 2), "OH", font=f, fill="white", anchor="mm")
    return img

def wide(w, h):
    img = gradient(w, h, False); d = ImageDraw.Draw(img)
    d.text((w / 2, h / 2), "OmniAI Hub", font=font(int(h * 0.23)), fill="white", anchor="mm")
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
