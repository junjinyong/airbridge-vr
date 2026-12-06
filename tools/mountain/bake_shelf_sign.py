"""Paint the front of the operations bay supply sign onto the existing cedar texture."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageEnhance, ImageFont, ImageOps

art = Path("Assets/_AirBridge/Environment/Mountain")
wood = Image.open(art / "wood_planks_dirt.jpg").convert("L").resize((1024, 112))
board = ImageOps.colorize(ImageEnhance.Contrast(wood).enhance(.65), "#42372c", "#897156")
draw = ImageDraw.Draw(board)
face = ImageFont.truetype("DejaVuSans-Bold.ttf", 60)
draw.rounded_rectangle((18, 13, 188, 99), radius=4, fill="#814336")
draw.text((102, 56), "119", font=face, anchor="mm", fill="#f1e6c8")
draw.text((590, 56), "MEDICAL SUPPLIES", font=face, anchor="mm", fill="#f1e6c8")
for x in (8, 1015):
    for y in (9, 102):
        draw.ellipse((x-3, y-3, x+3, y+3), fill="#514d41", outline="#ada99a")
board.save(art / "Supply board.jpg", quality=90)
