from PIL import Image,ImageDraw
from pathlib import Path
import json,hashlib
D=Path(__file__).parent
P=dict(i='#322429',s='#5d3e32',b='#83573d',a='#b58053',h='#d6a56b',c='#ecd19b',w='#fff0bf',g='#556437',m='#85904a',v='#afab5f',z='#d78355',r='#7d413b')
def make(w=16,h=16):
 im=Image.new('RGBA',(w,h));d=ImageDraw.Draw(im)
 def p(k,*v):d.polygon(v,fill=P[k])
 def l(k,*v,width=1):d.line(v,fill=P[k],width=width)
 def t(k,*v):d.point(v,fill=P[k])
 return im,p,l,t
def bird(p,l,t,x,y,wing=0,small=False):
 def a(seq):return tuple((x+u,y+v) for u,v in seq)
 if not small:
  l('i',*a([(-2,1),(-2,2),(-3,2)]));l('i',*a([(1,1),(1,2),(2,2)]))
 p('i',*a([(-4,0),(-3,-3),(-1,-4),(1,-4),(3,-3),(3,-2),(4,-2),(5,-1),(3,0),(2,1),(-2,2),(-4,1)]))
 p('a',*a([(-3,0),(-2,-2),(0,-3),(1,-3),(2,-2),(2,0),(0,1),(-2,1)]))
 p('c',*a([(0,-2),(2,-2),(2,-1),(1,0),(0,1),(-1,0)]))
 t('z',*a([(3,-1),(4,-1)]));t('i',*a([(1,-2)]))
 if wing==0:
  p('s',*a([(-3,-1),(-1,-2),(0,-1),(-1,0),(-3,1)]));t('b',*a([(-2,-1)]))
 elif wing==1:
  p('i',*a([(-1,-1),(-5,-3),(-6,-6),(-4,-5),(-2,-4),(0,-2)]));l('b',*a([(-5,-5),(-4,-4),(-2,-3),(-1,-2)]));t('h',*a([(-4,-4)]))
 else:
  p('i',*a([(-1,-2),(-5,0),(-6,3),(-4,2),(-2,1),(0,-1)]));l('b',*a([(-5,2),(-4,1),(-2,0)]))
out={}
alert=[]
for i,y in enumerate((14,12,10)):
 im,p,l,t=make()
 bird(p,l,t,7,y,0,True)
 if i:
  p('i',(10,1),(12,0),(14,1),(14,7),(12,8),(10,7))
  l('w',(12,2),(12,4));t('w',(12,6))
  if i==2:t('h',(9,2),(15,3),(9,6))
 alert.append(im)
out['gerald-alert']=alert
f=[]
for i,(x,y) in enumerate(((6,12),(7,11),(7,9),(8,8),(9,7),(10,6))):
 im,p,l,t=make();bird(p,l,t,x,y,1 if i%2 else -1,True)
 if i in (1,2):t('c',(2,12),(1,11),(3,10))
 if i>2:t('h',(1,12),(3,10))
 f.append(im)
out['gerald-leaves']=f
def rope(l,path,wide=2):
 l('s',*path,width=wide+1);l('a',*path,width=wide)
 im=P # the line colors below alternate to suggest twisted fibre
 for i,(x,y) in enumerate(path):
  if i%2==0:l('c',(x,y),(x,y))
im,p,l,t=make()
# Wood peg is visibly staked through the coiled rope.
p('i',(8,11),(12,2),(14,1),(15,3),(13,6),(10,12),(8,14))
p('b',(9,11),(12,3),(14,2),(14,4),(12,7),(9,12))
l('h',(12,3),(13,2));l('a',(11,5),(10,8))
rope(l,[(10,5),(8,4),(5,5),(3,7),(1,10),(2,12),(5,13),(8,12),(10,10),(10,8),(8,7),(6,8),(5,10),(6,11)])
l('c',(9,6),(10,7));t('h',(8,8),(4,7),(3,11));out['item-snare']=[im]
im,p,l,t=make()
p('i',(2,11),(2,8),(5,6),(9,6),(11,8),(13,9),(13,12),(12,14),(8,15),(5,14),(3,14))
p('r',(3,11),(3,9),(5,7),(9,7),(10,9),(12,9),(12,12),(11,13),(8,14),(5,13),(4,13))
p('z',(4,9),(6,7),(8,7),(9,8),(8,9),(6,10),(5,11),(4,11))
p('a',(9,10),(11,10),(12,11),(10,13),(8,13),(7,12))
t('h',(5,9),(7,8),(10,11),(11,11),(8,12));t('m',(3,11),(5,13),(10,13))
l('g',(6,6),(5,4),(7,2),(7,1));t('m',(6,3),(7,2))
l('g',(10,6),(10,4),(11,3),(11,1));t('v',(11,1),(10,4));out['item-smelly-lure']=[im]
def trap(stage):
 im,p,l,t=make()
 p('i',(11,11),(12,5),(13,4),(15,5),(14,8),(14,12),(12,13))
 l('b',(12,11),(13,6),(14,5));t('h',(13,5))
 paths=[
 [(13,8),(11,7),(8,6),(5,6),(2,7),(1,9),(1,11),(3,13),(6,14),(10,13),(12,11),(11,9),(9,8),(6,8),(4,9),(4,11),(6,12),(8,11)],
 [(13,8),(11,6),(8,4),(5,3),(3,4),(1,7),(1,9),(3,11),(7,11),(10,10),(11,8),(10,6),(7,5),(5,5),(4,7)],
 [(13,8),(10,9),(9,7),(9,3),(8,2),(7,3),(6,8),(7,11),(9,12),(11,10),(10,8),(8,7),(8,5)],
 [(13,8),(11,9),(9,10),(7,9),(7,7),(8,6),(10,7),(10,9),(9,10),(8,8),(9,7)]]
 rope(l,paths[stage],1)
 if stage in (1,2):
  l('w',(2,5),(3,4));t('h',(1,6),(5,2),(10,3),(12,5))
 if stage==3:t('h',(6,8),(10,6))
 return im
out['snare-placed']=[trap(0)]
out['snare-snap']=[trap(i) for i in (1,2,3)]
f=[]
for i in range(4):
 im,p,l,t=make(48,32);b=(0,1,0,-1)[i]
 # Two low duplex loops straddle the bottom-center 24,31 attach point.
 rope(l,[(3,28),(6,25),(11,23+b),(17,22+b),(23,23+b),(29,24+b),(36,22+b),(43,23+b),(46,26),(44,29),(39,30),(34,29),(28,28),(23,29),(16,30),(10,30),(6,29),(3,28)],2)
 rope(l,[(4,27),(9,27),(14,28),(20,27),(26,25+b),(32,25+b),(37,27),(42,27),(46,25)],2)
 rope(l,[(28,26),(26,23+b),(24,24),(23,27),(24,29),(27,28),(28,26)],2)
 l('a',(26,28),(30,31),(34,31));l('h',(16,24+b),(19,24+b),(21,25+b))
 t('c',(7,26),(14,27),(38,26),(25,26),(31,30),(8+i*2,28));f.append(im)
out['snare-hold']=f
manifest={}
for k,frames in out.items():
 w,h=frames[0].size;s=Image.new('RGBA',(w*len(frames),h))
 assert len(set(f.tobytes() for f in frames))==len(frames)
 for i,x in enumerate(frames):
  assert set(x.getchannel('A').get_flattened_data())=={0,255};s.paste(x,(i*w,0))
 q=D/(k+'.png');s.save(q);assert Image.open(q).tobytes()==s.tobytes()
 manifest[q.name]={'cell':[w,h],'frames':len(frames),'size':list(s.size),'sha256':hashlib.sha256(q.read_bytes()).hexdigest()}
(D/'gerald-kit-layout.json').write_text(json.dumps(manifest,indent=2)+'\n')
board=Image.new('RGB',(720,500),'#2e2331');d=ImageDraw.Draw(board)
d.text((15,10),'BARTHOLOMEW / GERALD & HUNTER KIT',fill='#ffe3b0');y=34
for k,frames in out.items():
 d.text((15,y+8),k,fill='#d4bea8')
 for j,f in enumerate(frames):
  z=2 if f.width==48 else 3
  f=f.resize((f.width*z,f.height*z),Image.Resampling.NEAREST)
  board.paste(f,(155+j*(f.width+10),y),f)
 y+=64 if frames[0].width==16 else 68
board.save(D/'gerald-kit-review.png')
print('Validated',len(out),'strips /',sum(len(x) for x in out.values()),'frames')



