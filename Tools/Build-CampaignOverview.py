"""Compose the orthographic layout captures; this is not a gameplay screenshot."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

directory = Path(__file__).resolve().parent.parent / "Logs/Campaign/Layouts"
titles = (
    "Muelle frío (original)", "Puerto de aduanas", "Almacenes del distrito",
    "Terminal ferroviaria", "Prisión del norte", "Centro de comunicaciones",
    "Búnker de mando", "Laboratorio Helix", "Planta química", "Base Blackout",
)
canvas = Image.new("RGB", (1280, 2340), (8, 16, 23))
draw = ImageDraw.Draw(canvas)
font = ImageFont.truetype("C:/Windows/Fonts/segoeui.ttf", 23)
for index, title in enumerate(titles):
    x, y = (index % 2) * 640, (index // 2) * 468
    with Image.open(directory / f"L{index + 1:02}.png") as capture:
        canvas.paste(capture.resize((640, 427)), (x, y + 40))
    draw.text((x + 18, y + 7), f"{index + 1:02}  {title}", font=font, fill=(222, 235, 242))
canvas.save(directory / "CampaignOverview.jpg", quality=92)
