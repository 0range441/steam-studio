from PIL import Image, ImageDraw, ImageFont
import os

out = r"C:\Users\tturu\Downloads\O'Block\steam-studio\assets"
os.makedirs(out, exist_ok=True)
S = 1024
img = Image.new("RGBA", (S, S), (0,0,0,0))
d = ImageDraw.Draw(img)
r = 220
d.rounded_rectangle([40,40,S-40,S-40], radius=r, fill=(12,13,20,255))
ring = Image.new("RGBA", (S,S), (0,0,0,0))
rd = ImageDraw.Draw(ring)
for i in range(170):
    t = i/169
    col = (int(124+(34-124)*t), int(92+(211-92)*t), int(246+(238-246)*t), 255)
    inset = 120 + i*2
    rd.rounded_rectangle([inset,inset,S-inset,S-inset], radius=max(40,r-inset//2), outline=col, width=4)
img.alpha_composite(ring)
glow = Image.new("RGBA",(S,S),(0,0,0,0))
gd = ImageDraw.Draw(glow)
for rad in range(420, 120, -6):
    a = int(1.4 * (420-rad))
    gd.ellipse([S//2-rad,S//2-rad,S//2+rad,S//2+rad], fill=(124,92,246,min(a,40)))
img.alpha_composite(glow)
try:
    font = ImageFont.truetype(r"C:\Windows\Fonts\seguisb.ttf", 560)
except:
    font = ImageFont.truetype(r"C:\Windows\Fonts\segoeuib.ttf", 560)
text = "S"
bbox = d.textbbox((0,0), text, font=font)
w = bbox[2]-bbox[0]; h = bbox[3]-bbox[1]
x = (S-w)//2 - bbox[0]
y = (S-h)//2 - bbox[1] - 30
d.text((x+8,y+12), text, font=font, fill=(0,0,0,120))
mask = Image.new("L",(S,S),0)
md = ImageDraw.Draw(mask)
md.text((x,y), text, font=font, fill=255)
grad = Image.new("RGBA",(S,S),(0,0,0,0))
gdr = ImageDraw.Draw(grad)
for yy in range(S):
    t = yy/S
    col = (int(255*(1-t)+170*t), int(255*(1-t)+230*t), 255, 255)
    gdr.line([(0,yy),(S,yy)], fill=col)
img.paste(grad, (0,0), mask)
d.ellipse([S-260,S-260,S-160,S-160], fill=(34,211,238,255))
img.save(os.path.join(out,"app.png"))
img.save(os.path.join(out,"app.ico"), sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
print("saved", os.path.join(out,"app.ico"))

