"""Bake the wall and desk lettering for the Solgae operations center."""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ART = Path("Assets/_AirBridge/Environment/Mountain")
TYPEFACE = "DejaVuSans-Bold.ttf"
LETTERING = "#f1eee3"


def screws(draw, width, height, inset, radius):
    for x in (inset, width - inset):
        for y in (inset, height - inset):
            draw.ellipse((x - radius, y - radius, x + radius, y + radius),
                         fill="#424a48", outline="#828983")
            draw.line((x - radius + 1, y + 1, x + radius - 1, y - 1), fill="#323b3a")


def desk_plate(filename, caption, background, edge):
    width, height = 512, 96
    image = Image.new("RGB", (width, height), background)
    draw = ImageDraw.Draw(image)
    draw.rectangle((4, 4, width - 5, height - 5), outline=edge, width=2)
    screws(draw, width, height, 14, 3)
    draw.text((width // 2, height // 2), caption, font=ImageFont.truetype(TYPEFACE, 49),
              anchor="mm", fill=LETTERING)
    image.save(ART / filename)


def operations_board():
    width, height = 1024, 296
    image = Image.new("RGB", (width, height), "#253438")
    draw = ImageDraw.Draw(image)
    draw.rectangle((9, 9, width - 10, height - 10), outline="#596461", width=3)
    screws(draw, width, height, 22, 4)
    draw.text((56, 112), "119 / AIR OPERATIONS", font=ImageFont.truetype(TYPEFACE, 72),
              anchor="lm", fill=LETTERING)
    draw.line((57, 172, width - 58, 172), fill="#728580", width=2)
    draw.text((56, 222), "SOLGAE MOUNTAIN DISTRICT", font=ImageFont.truetype(TYPEFACE, 40),
              anchor="lm", fill="#b7cac1")
    image.save(ART / "Operations board lettering.png")


if __name__ == "__main__":
    operations_board()
    desk_plate("Dispatch desk lettering.png", "DISPATCH", "#523b33", "#847163")
    desk_plate("Pilot console lettering.png", "PILOT CONSOLE", "#273c42", "#667878")
