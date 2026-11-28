from pathlib import Path
from PIL import Image,ImageDraw
import math, json, hashlib
P=Path(__file__).parent
A=Image.Resampling.NEAREST
O='#30212f'
deep='#103741'; water='#237a7b'; mint='#69b4a1'; glint='#a8dfbb'; ivory='#ffe6a2'; gold='#c19b59'
aub='#482b49'; plum='#69446a'; light='#8f6683'; moss='#6e9b7e'; violet='#ae7b9e'
darkstar='#773e48'; red='#d45d4c'; coral='#f88456'; peach='#ffc183'
SIZE={}
def new(n,s):
    SIZE[n]=s
    return Image.new('RGBA',s)
def PLY(d, pts,c):d.polygon(pts,fill=c)
def LN(d, pts,c,w=1):d.line(pts,fill=c,width=w)
def PT(d,pts,c):d.point(pts,fill=c)
def star(d,x,y,face='down',s=1):
    def ps(coords):return [(x+round(a*s),y+round(b*s)) for a,b in coords]
    if face=='right':
        shape=[(-1,-6),(1,-5),(2,-2),(6,-3),(7,-2),(4,1),(5,5),(4,6),(1,4),(-3,5),(-4,4),(-3,1),(-6,-1),(-6,-2),(-2,-2)]
    elif face=='left':
        star_tile=Image.new('RGBA',(17,17));star(ImageDraw.Draw(star_tile),8,8,'right',s)
        d._image.alpha_composite(star_tile.transpose(Image.Transpose.FLIP_LEFT_RIGHT),(x-8,y-8));return
    else:
        shape=[(0,-6),(1,-5),(2,-2),(6,-3),(7,-2),(6,0),(3,1),(5,5),(4,6),(1,5),(-1,3),(-4,6),(-5,5),(-4,2),(-7,0),(-7,-2),(-5,-3),(-2,-2),(-1,-5)]
    PLY(d,ps(shape),darkstar)
    PLY(d,ps([(0,-5),(1,-4),(2,-1),(6,-2),(5,0),(2,1),(4,5),(3,5),(-1,2),(-4,5),(-3,1),(-6,-1),(-5,-2),(-2,-1)]),red)
    PLY(d,ps([(0,-4),(1,-3),(1,0),(4,-1),(2,0),(1,1),(2,3),(0,2),(-2,3),(-1,1),(-4,-1),(-1,0)]),coral)
    PT(d,ps([(0,-3),(-4,-1),(4,-1),(-3,4),(3,4)]),peach)
    if face=='down':
        PT(d,ps([(-2,0),(2,0),(-1,1),(0,2),(1,1)]),darkstar)
        PT(d,ps([(0,1)]),peach)
    elif face=='right':
        PT(d,ps([(2,0),(4,0),(2,1),(3,2),(4,1)]),darkstar)
    else:
        PT(d,ps([(0,0),(-1,1),(1,1),(-2,2),(2,2)]),peach)
def eye(d,x,y,r):
    d.ellipse((x-r,y-r,x+r,y+r),fill=O)
    d.ellipse((x-r+1,y-r+1,x+r-1,y+r-1),fill=gold)
    if r>2:d.ellipse((x-r+2,y-r+1,x+r-2,y+r-2),fill=ivory)
    d.ellipse((x-1,y-1,x+1,y+1),fill=deep)
    PT(d,[(x-1,y-1)],glint)
def write(name,im):
    assert im.mode=='RGBA' and im.getbbox() and set(im.getchannel('A').get_flattened_data())=={0,255}
    im.save(P/name)
out={}
n='trophy-tidebeast.png';im=out[n]=new(n,(16,16));d=ImageDraw.Draw(im)
PLY(d,[(1,10),(1,7),(3,5),(4,3),(7,3),(9,2),(12,3),(13,5),(15,7),(15,10),(12,13),(11,15),(6,15),(5,13),(3,12)],O)
PLY(d,[(2,9),(2,7),(4,6),(5,4),(8,4),(9,3),(12,4),(12,6),(14,7),(14,10),(11,12),(10,14),(6,14),(5,12),(3,11)],light)
LN(d,[(3,8),(5,8),(7,10),(9,13),(12,10),(13,8)],aub,2)
LN(d,[(2,9),(4,10),(6,11)],violet)
LN(d,[(11,11),(13,10),(14,8)],moss)
eye(d,8,8,4)
PT(d,[(6,6),(8,5),(4,8),(12,6)],ivory)

n='part-tidebeast-tentacle.png';im=out[n]=new(n,(16,16));d=ImageDraw.Draw(im)
PLY(d,[(2,13),(2,11),(4,9),(7,9),(10,6),(10,4),(8,3),(7,4),(7,6),(5,7),(3,6),(3,3),(5,1),(8,0),(12,1),(14,3),(14,7),(12,10),(10,12),(8,15),(4,15)],O)
PLY(d,[(3,13),(3,11),(5,10),(8,10),(11,7),(11,4),(9,2),(7,2),(6,3),(6,6),(4,6),(4,3),(6,2),(8,1),(12,2),(13,4),(13,7),(11,10),(9,12),(8,14),(4,14)],plum)
LN(d,[(4,13),(6,13),(8,12),(11,9),(12,7),(12,5)],moss,2)
PT(d,[(5,13),(8,12),(11,9),(12,6)],glint)
PT(d,[(6,2),(9,2),(12,3),(12,4),(5,10),(7,10)],violet)

n='part-tidebeast-lens.png';im=out[n]=new(n,(16,16));d=ImageDraw.Draw(im)
PLY(d,[(1,7),(4,3),(11,2),(15,5),(15,9),(13,12),(9,14),(4,13),(1,10)],deep)
PLY(d,[(2,7),(5,4),(11,3),(14,5),(14,9),(12,11),(9,13),(5,12),(2,10)],water)
PLY(d,[(3,8),(6,5),(11,4),(13,6),(13,8),(11,9),(9,11),(5,11)],mint)
LN(d,[(3,7),(5,5),(8,4),(11,4)],glint)
LN(d,[(5,9),(7,7),(10,6)],'#d5f5d8')
PT(d,[(11,7),(9,9),(11,11),(4,10)],glint)

n='weapon-abyssal-trident.png';im=out[n]=new(n,(16,16));d=ImageDraw.Draw(im)
# Diagonal shaft and three individually readable north-east prongs.
LN(d,[(1,14),(11,5)],O,3); LN(d,[(1,13),(11,4)],'#8d634b')
LN(d,[(2,14),(11,5)],gold); LN(d,[(5,11),(8,8)],water,2)
PLY(d,[(7,6),(6,4),(6,2),(8,1),(8,4),(9,4),(10,1),(12,0),(12,2),(11,4),(12,5),(14,4),(15,2),(15,6),(13,8),(10,8),(9,10),(7,8)],deep)
PLY(d,[(7,3),(7,2),(7,5),(9,6),(10,4),(11,1),(11,3),(10,5),(11,6),(13,6),(14,5),(14,6),(13,7),(10,7),(8,9),(8,7)],mint)
LN(d,[(10,6),(11,4),(11,2)],glint)
# Coral star clasp on the shaft.
PT(d,[(5,9),(4,10),(5,10),(6,10),(5,11)],coral);PT(d,[(5,10)],peach)

n='boots-tidewalker-boots.png';im=out[n]=new(n,(16,16));d=ImageDraw.Draw(im)
PLY(d,[(1,2),(7,2),(7,8),(9,9),(9,13),(8,14),(3,14),(1,12)],O)
PLY(d,[(2,3),(6,3),(6,9),(8,10),(8,12),(7,13),(3,13),(2,12)],plum)
LN(d,[(2,4),(6,4)],violet); LN(d,[(3,6),(3,9),(5,10)],light);LN(d,[(2,12),(8,12)],aub)
for px,py in [(4,7),(5,9)]:PT(d,[(px,py)],mint)
PLY(d,[(8,4),(14,4),(14,10),(15,11),(15,14),(14,15),(8,15),(7,14),(7,11)],O)
PLY(d,[(9,5),(13,5),(13,10),(14,11),(14,13),(13,14),(8,14),(8,11)],plum)
LN(d,[(9,6),(13,6)],violet); LN(d,[(9,7),(9,10),(11,11)],light)
PT(d,[(10,8),(12,9),(10,10)],glint);LN(d,[(8,13),(14,13)],aub)

n='hat-sea-star-hat.png';im=out[n]=new(n,(20,80))
for i,face in enumerate(('down','right','left','up')):
    tile=Image.new('RGBA',(20,20));star(ImageDraw.Draw(tile),9,8,face)
    assert tile.getbbox()[3]<=15
    im.paste(tile,(0,20*i))
assert len({im.crop((0,i*20,20,i*20+20)).tobytes() for i in range(4)})==4
n='wall-trophy-tidebeast.png';im=out[n]=new(n,(48,32));d=ImageDraw.Draw(im)
PLY(d,[(1,15),(4,11),(2,8),(11,7),(12,4),(33,4),(35,6),(45,7),(45,10),(47,13),(45,18),(46,23),(40,25),(37,28),(9,28),(5,26),(2,26),(3,22),(1,20)],'#38262a')
PLY(d,[(2,15),(6,11),(4,9),(12,8),(13,5),(32,5),(35,7),(44,8),(43,11),(46,13),(44,17),(44,23),(39,24),(36,27),(10,27),(6,25),(4,25),(5,21),(2,20)],'#996f53')
PLY(d,[(4,14),(10,11),(15,10),(20,8),(34,8),(40,10),(44,13),(42,22),(36,25),(12,25),(7,22),(4,20)],'#845b48')
for y in [8,12,16,21,25]:
    LN(d,[(5+(y%3),y),(13,y-1),(33,y-1),(42,y)],'#b38e66')
LN(d,[(9,22),(17,21),(22,22),(31,21),(37,22)],'#654337')
LN(d,[(12,9),(11,7),(12,4),(15,2),(21,2),(24,4),(27,2),(32,2),(35,5),(36,7),(34,9)],deep)
LN(d,[(13,7),(14,5),(17,3),(21,3),(24,5),(27,3),(32,3),(34,5)],mint)
for x,y,r in [(9,16,4),(14,10,3),(33,9,3),(39,15,4),(33,22,3),(15,22,3)]:eye(d,x,y,r)
star(d,24,16,'down')
PT(d,[(7,23),(11,24),(39,20),(42,19)],moss)

n='wanted-tidebeast.png';im=out[n]=new(n,(64,48));d=ImageDraw.Draw(im)
paper='#eac391';ink='#724d4b';chalk='#f4dbab'
PLY(d,[(2,7),(5,5),(5,2),(14,2),(18,1),(44,2),(58,1),(59,5),(62,6),(60,10),(62,15),(61,32),(63,36),(60,39),(61,45),(56,47),(5,46),(6,43),(2,42),(3,36),(1,34),(3,26),(2,18),(4,14)],'#9c6d62')
PLY(d,[(3,7),(6,6),(6,3),(14,3),(18,2),(43,3),(58,2),(58,6),(61,7),(59,10),(61,15),(60,32),(62,36),(59,39),(60,44),(56,46),(6,45),(7,43),(3,41),(4,35),(2,34),(4,26),(3,18),(5,14)],paper)
LN(d,[(6,7),(11,5),(20,5)],chalk);LN(d,[(5,40),(13,43),(27,43)],chalk)
# Tiny hand-lettered WANTED banner at the letter size.
font_bits=['10101/10101/10101/11011/10001','0110/1001/1111/1001/1001','1001/1101/1011/1001/1001','111/010/010/010/010','111/100/110/100/111','110/101/101/101/110']
x0=17
for glyph in font_bits:
    rows=glyph.split('/')
    for y,row in enumerate(rows):
        for x,v in enumerate(row):
            if v=='1': PT(d,[(x0+x,6+y)],ink)
    x0+=len(rows[0])+1
LN(d,[(16,12),(45,12)],'#b9846c')
# Pencil on parchment: thin irregular contours, tide-water, asymmetric limbs and the open eye.
PLY(d,[(11,36),(14,33),(17,27),(22,21),(27,19),(35,18),(41,20),(45,24),(50,32),(54,35),(54,37),(48,40),(17,40)],'#b48788')
LN(d,[(11,36),(14,33),(17,27),(22,21),(27,19),(35,18),(41,20),(45,24),(50,32),(54,35),(54,37),(48,40),(17,40),(11,36)],ink)
for pts in [[(12,33),(8,30),(7,26),(9,22),(14,21),(17,22),(16,24),(12,23),(10,26),(12,28),(15,29)],[(17,26),(15,20),(15,16),(18,14),(22,15),(23,17),(21,18),(19,16),(17,17),(17,20),(20,23)],[(46,27),(49,26),(51,21),(52,17),(50,15),(47,16),(47,18),(49,17),(50,19),(48,23),(45,24)],[(51,32),(55,29),(58,30),(58,33),(55,35)]]:
    LN(d,pts,ink);LN(d,[(x+1,y+1) for x,y in pts[1:-1]],'#a27178')
d.ellipse((22,22,40,34),fill=ink)
d.ellipse((23,23,39,33),fill=chalk)
d.ellipse((28,24,35,32),fill='#896658')
d.ellipse((30,25,35,31),fill=ink)
PT(d,[(31,26),(30,26)],chalk)
for x,y in [(20,31),(44,28),(43,33),(19,26)]:d.ellipse((x-1,y-1,x+1,y+1),outline=ink);PT(d,[(x,y)],chalk)
x,y=42,21
LN(d,[(x-3,y),(x+3,y)],'#bf7556');LN(d,[(x,y-3),(x,y+1),(x-2,y+3)],'#bf7556');LN(d,[(x,y+1),(x+2,y+3)],'#bf7556')
for x,y in [(8,38),(6,39),(16,42),(36,42),(49,41),(53,39),(54,40),(22,36),(24,37),(37,37),(45,36),(48,35)]:
    LN(d,[(x,y),(min(60,x+3),y)],'#b28571')

manifest={}
for name,im in out.items():
    assert im.size==SIZE[name]
    write(name,im)
    reread=Image.open(P/name)
    assert reread.tobytes()==im.tobytes()
    manifest[name]={'size':im.size,'sha256':hashlib.sha256((P/name).read_bytes()).hexdigest()}
(P/'reward-art-qa.json').write_text(json.dumps({'assets':manifest,'hat_order':['down','right','left','up'],'hat_blink':'No extra cel in the specified static 20 x 80 delivery; runtime optional.'},indent=2),encoding='utf-8')
board=Image.new('RGB',(1040,720),'#332738')
d=ImageDraw.Draw(board)
from PIL import ImageFont
def tag(x,y,text,size=15):
    d.text((x,y),text,font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',size),fill='#f4d9bf')
tag(30,21,'TIDEBEAST / REWARDS & WANTED ART',28)
for i,(name,im) in enumerate(out.items()):
    if im.size!=(16,16):continue
    x=33+i*202;y=79
    d.rounded_rectangle((x,y,x+172,y+147),8,fill='#4e4150')
    s=im.resize((96,96),A);board.paste(s,(x+36,y+9),s)
    tag(x+9,y+111,name[:-4].replace('tidebeast-',''))
for i,face in enumerate(['DOWN','RIGHT','LEFT','UP']):
    x=34+i*145;y=245
    d.rounded_rectangle((x,y,x+122,y+144),8,fill='#4e4150')
    s=out['hat-sea-star-hat.png'].crop((0,i*20,20,i*20+20)).resize((100,100),A);board.paste(s,(x+11,y+6),s)
    tag(x+11,y+110,face)
for x,y,name,label,k in [(37,426,'wanted-tidebeast.png','WANTED LETTER',5),(440,450,'wall-trophy-tidebeast.png','MOUNTED TIDEBEAST',5)]:
    im=out[name];s=im.resize((im.width*k,im.height*k),A);board.paste(s,(x,y),s);tag(x,y-23,label)
board.save(P/'tidebeast-rewards-review.png')
print('Verified eight Tidebeast reward / wanted sprites.')


