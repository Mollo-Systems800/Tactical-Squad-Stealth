#!/usr/bin/env python3
"""Create consistent, original Blackout Protocol menu illustrations with Pillow."""
from pathlib import Path
import math, random
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets" / "_Project" / "Art" / "MainMenu"
OUT.mkdir(parents=True, exist_ok=True)
NAVY = (5, 14, 24)
PANEL = (10, 26, 37)
TEAL = (59, 196, 190)
AMBER = (239, 168, 77)
WHITE = (220, 236, 233)


def gradient(size, top, bottom):
    w, h = size
    im = Image.new("RGB", size)
    px = im.load()
    for y in range(h):
        t = y / max(1, h - 1)
        c = tuple(round(a * (1-t) + b*t) for a, b in zip(top, bottom))
        for x in range(w): px[x, y] = c
    return im


def line_glow(draw, points, color, width=2):
    draw.line(points, fill=(*color, 26), width=width*8, joint="curve")
    draw.line(points, fill=(*color, 90), width=width*3, joint="curve")
    draw.line(points, fill=(*color, 230), width=width, joint="curve")


def make_backdrop():
    w, h = 1920, 1080
    base = gradient((w,h), (6,22,38), (8,18,27)).convert("RGBA")
    glow = Image.new("RGBA", (w,h), (0,0,0,0)); gd = ImageDraw.Draw(glow)
    for radius, alpha in ((520,8),(400,12),(270,18),(150,26)):
        gd.ellipse((1320-radius, 265-radius, 1320+radius, 265+radius), fill=(56,160,185,alpha))
    glow = glow.filter(ImageFilter.GaussianBlur(55)); base = Image.alpha_composite(base, glow)
    d = ImageDraw.Draw(base, "RGBA")
    # Distant industrial coastline and container stacks leave title space on the left.
    random.seed(31)
    for x in range(690, 1940, 98):
        height = random.randint(105, 255); y = 685-height
        shade = random.choice([(9,28,39,255),(12,34,45,255),(14,39,48,255)])
        d.rectangle((x,y,x+random.randint(76,112),687), fill=shade)
        d.line((x+4,y+13,x+70,y+13), fill=(46,118,128,80), width=2)
        for yy in range(y+30,675,34): d.line((x+6,yy,x+random.randint(44,90),yy), fill=(44,105,116,55), width=2)
        d.line((x+12,y+5,x+12,680), fill=(52,127,136,50), width=2)
    # Cranes frame the harbor skyline.
    for x, top, span in ((1080,250,380),(1480,170,330),(1750,300,280)):
        line_glow(d, [(x,690),(x,top),(x+span,top),(x+span-34,top+48)], TEAL, 4)
        line_glow(d, [(x-55,top+22),(x+span+45,top+22)], TEAL, 3)
        d.line((x+span-34,top+48,x+span-34,top+165), fill=(67,172,181,170), width=2)
        d.rectangle((x-12,top-8,x+12,top+7), fill=(89,196,194,180))
    # Floodlights and angled beams.
    for x, y in ((850,360),(1440,320),(1840,390)):
        d.ellipse((x-8,y-8,x+8,y+8), fill=(246,190,111,230))
        d.polygon([(x,y+5),(x-260,760),(x+160,760)], fill=(100,177,181,13))
        d.ellipse((x-26,y-26,x+26,y+26), outline=(247,192,120,70), width=2)
    # Waterline, wet reflections and subtle harbor grid.
    d.rectangle((0,690,w,h), fill=(4,16,26,180))
    for y in range(720,1070,42):
        d.line((0,y,w,y+random.randint(-8,8)), fill=(32,92,110,24), width=1)
    for _ in range(210):
        x=random.randint(720,w-20); y=random.randint(700,h-10); length=random.randint(3,42)
        d.line((x,y,x+length,y), fill=random.choice([(52,145,157,35),(216,158,87,32),(89,164,172,24)]), width=1)
    # Tactical grid and corner brackets.
    for x in range(48,w,96): d.line((x,0,x,h), fill=(99,164,178,8), width=1)
    for y in range(40,h,96): d.line((0,y,w,y), fill=(99,164,178,8), width=1)
    d.rectangle((28,28,w-28,h-28), outline=(76,167,178,45), width=2)
    for x,y,sx,sy in ((28,28,1,1),(w-28,28,-1,1),(28,h-28,1,-1),(w-28,h-28,-1,-1)):
        d.line((x,y,x+sx*48,y), fill=(76,207,196,170), width=3); d.line((x,y,x,y+sy*48), fill=(76,207,196,170), width=3)
    # Film grain keeps the gradient from feeling flat without affecting text readability.
    noise=Image.new("RGBA",(w,h),(0,0,0,0)); nd=ImageDraw.Draw(noise)
    for _ in range(24000):
        x=random.randrange(w); y=random.randrange(h); nd.point((x,y),fill=(165,205,208,random.randrange(3,14)))
    base=Image.alpha_composite(base,noise)
    base.save(OUT/"MenuBackdrop.png", optimize=True)


def poster(name, kind, accent):
    w,h=960,450; im=gradient((w,h),(10,31,44),(5,15,24)).convert("RGBA"); d=ImageDraw.Draw(im,"RGBA")
    random.seed(100+kind)
    # Atmospheric glow and ground plane.
    glow=Image.new("RGBA",(w,h),(0,0,0,0)); g=ImageDraw.Draw(glow)
    g.ellipse((480,-120,1040,430),fill=(*accent,48)); glow=glow.filter(ImageFilter.GaussianBlur(45)); im=Image.alpha_composite(im,glow); d=ImageDraw.Draw(im,"RGBA")
    d.rectangle((0,330,w,h),fill=(3,12,20,190))
    # A distinct readable silhouette for each campaign environment.
    if kind in (0,1):  # harbor/customs containers and cranes
        for i in range(6):
            x=30+i*155; y=190+(i%2)*48
            d.rectangle((x,y,x+145,340),fill=(10+i*2,43+i*2,54+i,255),outline=(64,136,142,180),width=3)
            for yy in range(y+18,333,28):d.line((x+8,yy,x+135,yy),fill=(57,120,129,75),width=2)
        for x in (610,830):
            d.line((x,55,x,294,x+100,294),fill=(139,186,183,200),width=7);d.line((x-70,70,x+170,70),fill=(139,186,183,200),width=6)
            d.line((x+100,70,x+100,150),fill=(*accent,180),width=3)
    elif kind==2:  # warehouse racks
        for x in range(50,900,135):
            d.rectangle((x,70,x+12,348),fill=(98,131,135,180))
            for y in (130,210,290):
                d.rectangle((x,y,x+118,y+11),fill=(110,147,150,190))
                for j in range(3):d.rectangle((x+18+j*32,y-45,x+44+j*32,y),fill=(22+j*4,73+j*3,82+j*3,235))
        d.polygon([(0,350),(960,310),(960,450),(0,450)],fill=(5,17,26,240))
    elif kind==3: # railway cars
        d.polygon([(25,176),(765,176),(850,220),(850,350),(25,350)],fill=(20,56,67,255),outline=(104,155,158,220))
        for x in range(60,790,120):d.line((x,184,x,342),fill=(74,131,138,150),width=4)
        d.rectangle((80,110,335,169),fill=(17,46,57,255),outline=(123,169,168,200),width=3)
        d.ellipse((140,330,210,400),fill=(4,12,18,255));d.ellipse((650,330,720,400),fill=(4,12,18,255))
        for x in range(40,960,180):d.line((x,405,x+120,350),fill=(98,132,137,150),width=4)
    elif kind==4: # prison cell block and tower
        for x in range(55,770,95):
            d.line((x,70,x,360),fill=(123,149,151,200),width=5)
        d.line((30,140,800,140),fill=(123,149,151,190),width=6);d.line((30,270,800,270),fill=(123,149,151,190),width=6)
        d.rectangle((780,145,905,356),fill=(18,43,52,250),outline=(119,158,160,200),width=3)
        d.polygon([(755,145),(840,83),(930,145)],fill=(29,61,69,255))
        d.ellipse((817,167,872,222),fill=(*accent,170))
    elif kind==5: # communications array
        for x,y,r in ((240,220,82),(500,195,100),(760,236,70)):
            d.line((x,y+20,x-25,360),fill=(130,161,164,220),width=5);d.line((x,y+20,x+25,360),fill=(130,161,164,220),width=5)
            d.arc((x-r,y-r,x+r,y+r),190,350,fill=(*accent,220),width=7);d.line((x,y,x+7,360),fill=(180,205,200,200),width=3)
            d.arc((x-r-24,y-r-24,x+r+24,y+r+24),210,320,fill=(*accent,100),width=3)
    elif kind==6: # bunker blast walls
        for x in (-40,190,430,675,860):
            d.polygon([(x,450),(x+15,165),(x+74,95),(x+135,165),(x+150,450)],fill=(25,48,58,255),outline=(101,133,137,180))
            d.line((x+78,150,x+78,430),fill=(53,101,109,150),width=4)
        d.rectangle((395,235,555,450),fill=(5,17,26,245),outline=(*accent,180),width=4)
    elif kind==7: # lab glass and clean rooms
        for x in range(130,900,190):
            d.rounded_rectangle((x,75,x+120,360),radius=18,fill=(14,54,65,130),outline=(114,190,188,210),width=4)
            d.rectangle((x+15,238,x+105,344),fill=(*accent,55));d.line((x+60,90,x+60,345),fill=(147,207,204,90),width=3)
            d.ellipse((x+42,190,x+78,226),outline=(*accent,220),width=4)
    elif kind==8: # chemical tanks / pipes
        for x,y,r in ((140,120,80),(370,78,105),(640,133,88),(850,99,72)):
            d.rectangle((x-r,y,x+r,y+235),fill=(18,55,62,255),outline=(104,162,160,210),width=4)
            d.ellipse((x-r,y-22,x+r,y+22),fill=(29,79,84,255),outline=(124,177,169,220),width=3)
            d.arc((x-r,y+205,x+r,y+255),0,180,fill=(124,177,169,180),width=4)
        d.line((0,280,960,280),fill=(*accent,190),width=8)
    else: # final command base / defensive wall
        for x,hgt in ((35,200),(200,285),(425,225),(670,315),(860,235)):
            d.rectangle((x,350-hgt,x+105,360),fill=(19,44,56,255),outline=(98,139,146,195),width=3)
            d.rectangle((x+37,350-hgt,x+68,375-hgt),fill=(5,15,23,255))
            d.line((x+50,350-hgt,x+50,350),fill=(*accent,180),width=4)
        d.ellipse((415,115,545,245),outline=(*accent,160),width=4)
    # Horizon, subtle perspective and common frame.
    d.line((0,350,w,315),fill=(77,147,151,120),width=2)
    for i in range(10):d.line((i*110,360,480+(i-5)*33,450),fill=(70,127,137,30),width=1)
    d.rectangle((10,10,w-10,h-10),outline=(100,190,187,130),width=2)
    d.rectangle((0,0,w,8),fill=(*accent,210))
    im.save(OUT/f"Mission_{kind+1:02d}.png",optimize=True)


def operator(name, role, accent, variant):
    w,h=420,520; im=gradient((w,h),(11,31,43),(4,14,23)).convert("RGBA");d=ImageDraw.Draw(im,"RGBA")
    # Cut-corner portrait frame and unit rings.
    d.polygon([(24,12),(396,12),(408,24),(408,496),(396,508),(24,508),(12,496),(12,24)],fill=(8,22,33,255),outline=(*accent,220))
    for r in (118,146,174):d.arc((210-r,206-r,210+r,206+r),205,335,fill=(*accent,50),width=2)
    d.ellipse((92,54,328,290),outline=(*accent,120),width=3)
    # Torso and shoulder plate.
    d.polygon([(85,475),(95,365),(145,308),(178,288),(242,288),(277,308),(325,365),(337,475)],fill=(18,38,48,255),outline=(90,133,138,220))
    d.polygon([(126,392),(151,323),(187,302),(234,302),(269,323),(294,392),(265,450),(155,450)],fill=(25+variant*2,51+variant*2,58+variant*2,255))
    d.rectangle((178,325,242,360),fill=(9,21,30,255),outline=(*accent,180),width=2)
    for x in (163,257):d.rectangle((x,372,x+22,424),fill=(*accent,135))
    # Neck, helmet, visor and face are silhouetted with restrained highlights.
    d.rectangle((181,260,239,322),fill=(44,60,63,255))
    d.ellipse((127,99,293,280),fill=(31,48,55,255),outline=(126,158,156,220),width=3)
    d.pieslice((112,65,308,230),180,360,fill=(17,35,45,255),outline=(111,154,157,210),width=3)
    d.rectangle((112,142,308,171),fill=(12,25,34,255),outline=(*accent,180),width=2)
    d.rectangle((147,145,191,163),fill=(*accent,180));d.rectangle((229,145,273,163),fill=(*accent,180))
    d.polygon([(207,170),(194,236),(210,244),(226,236),(215,170)],fill=(25,38,44,255))
    d.line((111,92,310,92),fill=(*accent,205),width=6)
    d.rectangle((30,452,390,490),fill=(5,16,24,225));d.rectangle((30,452,37,490),fill=(*accent,255))
    im.save(OUT/f"Operator_{role}.png",optimize=True)


def icon(name, kind, accent):
    size=128;im=Image.new("RGBA",(size,size),(0,0,0,0));d=ImageDraw.Draw(im)
    c=(*accent,235);bg=(6,20,30,180)
    d.rounded_rectangle((5,5,123,123),radius=22,fill=bg,outline=(*accent,140),width=2)
    if kind==0: # sliders
        for y,x in ((39,48),(64,83),(89,59)):
            d.line((28,y,100,y),fill=(*accent,110),width=4);d.ellipse((x-8,y-8,x+8,y+8),fill=bg,outline=c,width=4)
    elif kind==1: # keyboard
        d.rounded_rectangle((24,35,104,92),radius=8,outline=c,width=4)
        for y in (50,68,84):
            for x in (38,56,74,92):d.rounded_rectangle((x-4,y-4,x+4,y+4),radius=2,fill=c)
    elif kind==2: # credits / insignia
        d.polygon([(64,25),(74,48),(99,50),(80,66),(86,92),(64,78),(42,92),(48,66),(29,50),(54,48)],fill=(*accent,80),outline=c)
        d.ellipse((55,54,73,72),outline=WHITE,width=2)
    else: # shield / difficulty
        d.polygon([(64,24),(98,36),(94,72),(80,93),(64,105),(48,93),(34,72),(30,36)],outline=c,fill=(*accent,45))
        d.line((46,64,59,77,84,49),fill=WHITE,width=6)
    im.save(OUT/f"Icon_{name}.png",optimize=True)


if __name__ == "__main__":
    make_backdrop()
    levels=["Harbor","Customs","Warehouse","Rail","Prison","Comms","Bunker","Lab","Chemical","FinalBase"]
    accents=[(51,201,190),(72,177,197),(111,195,164),(222,169,91),(194,113,99),(75,163,212),(161,166,180),(84,208,194),(193,167,86),(224,123,83)]
    for i,(name,accent) in enumerate(zip(levels,accents)):poster(name,i,accent)
    operator("Alpha","Alpha",(232,158,72),0)
    operator("Bravo","Bravo",(71,190,210),1)
    operator("Charlie","Charlie",(69,197,139),2)
    for i,(name,accent) in enumerate((("Options",TEAL),("Controls",WHITE),("Credits",AMBER),("Difficulty",(126,204,146)))):icon(name,i,accent)
    print(f"Generated 18 menu illustrations in {OUT}")
