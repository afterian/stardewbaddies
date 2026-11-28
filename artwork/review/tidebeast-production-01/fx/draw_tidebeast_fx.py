from PIL import Image,ImageDraw
from pathlib import Path
import math,json,hashlib
D=Path(__file__).parent
P=dict(i='#291c2d',v='#492a4a',p='#744871',l='#ad7294',g='#517965',m='#83ae87',s='#c6d59d',d='#104a53',t='#25767a',a='#61aea6',c='#a9e4cf',w='#fff1c7',u='#c18961',q='#e6b47b',r='#a45145',o='#f1804e')
def C(k):return P[k]
def render(name,w,h,i,n):
 a=Image.new('RGBA',(w,h));d=ImageDraw.Draw(a)
 def p(k,*v):d.polygon(v,fill=C(k))
 def l(k,*v,width=1):d.line(v,fill=C(k),width=width)
 def e(k,x,y,rx,ry):d.ellipse((x-rx,y-ry,x+rx,y+ry),fill=C(k))
 def s(k,*v):d.point(v,fill=C(k))
 def bubbles(points):
  for x,y,r in points:
   d.ellipse((x-r,y-r,x+r,y+r),outline=C('a'))
   s('c',(x-r+1,y-r+1))
 def arm(v):
  l('i',*v,width=9);l('v',*v,width=7);l('p',*[(x+1,y) for x,y in v],width=5);l('g',*[(x-1,y) for x,y in v],width=3)
  for x,y in v[1:-1]:
   e('m',x-1,y,2,1);s('s',(x-2,y-1));s('l',(x+2,y-2))
 def eye(x,y,closed=False,rr=5):
  e('i',x,y,rr+1,rr);e('u',x,y,rr,rr-1);e('w',x,y-1,rr-1,rr-2)
  if closed:l('v',(x-rr+1,y-1),(x,y+1),(x+rr-1,y-1),width=2)
  else:e('t',x+1,y-1,2,2);s('i',(x+1,y-1));s('c',(x,y-2))
 if name in ('tentacle-burst','fish-grab'):
  ys=[38,28,18,9] if name=='tentacle-burst' else [26,14,23,33]
  y=ys[i];dx=[0,1,-1,0][i]
  arm([(8,47),(6,41),(6,(40+y)//2),(9,y+9),(10+dx,y+5),(8+dx,y),(5+dx,y+1)])
  if name=='fish-grab':
   xx,yy=(4,43) if not i else (5+dx,y+3)
   p('i',(xx-3,yy),(xx-1,yy-2),(xx+3,yy-2),(xx+5,yy-4),(xx+5,yy+3),(xx+3,yy+1),(xx-1,yy+2))
   p('a',(xx-2,yy),(xx,yy-1),(xx+3,yy-1),(xx+4,yy-2),(xx+4,yy+1),(xx,yy+1));s('i',(xx-1,yy))
 elif name=='tentacle-sweep':
  k=3*i
  arm([(3,13),(9,10),(15,9-k//3),(24,9-k//3),(34,8+k//5),(41,7+k//4),(44,4+k//4)])
  l('a',(19+i,13),(28+i,14),(38+i,13));s('c',(39+i,12),(9+2*i,15))
 elif name in ('grab','grab-free'):
  u=(0,1,2,-1)[i]
  if name=='grab':
   pts=[(7,46),(3,41),(4,34),(10,31+u),(22,31+u),(27,28),(27,20),(22,16),(9,16),(5,19)]
  else:
   z=(0,5,12,20)[i]
   pts=[(7,46),(3,42),(6,38),(16,34+z//4),(23,31+z//3),(26,25+z//2),(24,19+z),(20,16+z)]
  arm(pts)
 elif name=='gaze-beam':
  for x in range(16):
   wave=(x+i*3)%15 if x not in (0,15) else 0
   for y,k in [(4,'d'),(5,'t'),(6,'a'),(7,'c'),(8,'w'),(9,'c'),(10,'a'),(11,'t'),(12,'d')]: s(k if wave%4 else {'t':'a','a':'c'}.get(k,k),(x,y))
   if wave in (4,5,9):s('c',(x,3));s('t',(x,13))
 elif name in ('ink-wave','tide-line','tide-shimmer'):
  for x in range(w):
   u=x if x<w-1 else 0
   y=6+i%3+round(2*math.sin((u*2+i*3)*math.pi/8))
   if name=='tide-shimmer':
    s('a',(x,y));s('c',(x,y+1))
    if (u+i*4)%8 in (2,3):s('w',(x,y));s('c',(x,y-2))
   else:
    dark='i' if name=='ink-wave' else 'd'
    mid='v' if name=='ink-wave' else 't'
    l(dark,(x,y+2),(x,15));l(mid,(x,y+2),(x,y+6));s('t' if name=='ink-wave' else 'a',(x,y+1))
    s('c',(x,y))
    if (u+i)%5<2:s('w',(x,y));s('a',(x,y+2))
 elif name=='ink-ring':
  R=[14,25,34,43][i]
  # Open safe lane: leave one 64-degree gap at 3 o'clock through every outline.
  for j,co,wd in [(0,'i',7),(-2,'v',4),(2,'d',3),(4,'t',2),(5,'a',1)]:
   r=R+j;d.arc((48-r,48-r,48+r,48+r),32,328,fill=C(co),width=wd)
  for j in range(20):
   deg=36+j*15;rad=math.radians(deg);r=R+3+(j%3)
   x,y=48+round(r*math.cos(rad)),48+round(r*math.sin(rad))
   if 0<=x<96 and 0<=y<96:s('a' if j%3 else 'c',(x,y))
  for yy in (32,64):s('w',(48+round(R*.83),yy+(8 if yy==32 else -8)))
 elif name=='rock':
  top=[23,15,5][i]; shift=top-5
  q=[(2,29),(3,21),(6,16),(9,9),(16,5),(24,7),(30,14),(31,23),(29,29),(21,31),(11,30)]
  def move(q):return [(x,min(31,y+shift)) for x,y in q]
  p('i',*move(q));p('v',*move([(4,27),(5,20),(9,14),(10,10),(16,6),(22,8),(27,14),(29,20),(28,28),(22,29),(12,29)]))
  p('g',*move([(6,20),(10,12),(16,7),(22,9),(26,14),(21,18),(16,16),(12,20),(8,23)]))
  p('m',*move([(10,13),(16,8),(20,10),(15,11),(13,16),(10,18)]));l('p',*move([(18,17),(16,22),(20,25),(24,24),(26,22)]))
  s('q',(1,30),(28,31),(3+i,30))
 elif name=='bubbles':
  bubbles([(4+((j*8+i)%25),13-((j*3+i*2)%10),1+((j+i)%3==0)) for j in range(4)])
  l('t',(6+i,14),(21+i,14));s('a',(11+i,15),(24+i,13))
 elif name in ('sand-spray','splash','part-break'):
  px,py=w//2,h-3
  ink=name=='part-break';sand=name=='sand-spray'
  if ink:py=h//2
  dark='p' if ink else 'u' if sand else 't';high='l' if ink else 'q' if sand else 'a'
  core='c' if not sand else 'w'
  if not ink:
   dd=[6,10,14,15][i]*(1 if sand else 2);ht=[2,5,9,3][i]
   if not sand and i==1:ht=13
   if not sand and i==2:ht=14
   p(dark,(px-dd,py),(px-dd//2,py-3),(px-dd//3,py-ht),(px-1,py-3),(px+dd//4,py-ht-3),(px+dd//2,py-4),(px+dd,py),(px+dd//2,py+1),(px-dd//2,py+1))
   l(high,(px-dd+2,py),(px-dd//2,py-2),(px-1,py-1),(px+dd//3,py-3),(px+dd-1,py))
  for j in range(8):
   theta=(j*2.399)+i*.11; r=3+i*2+(j%3)*2
   x=px+round(r*math.cos(theta));y=py+round(r*math.sin(theta))-(0 if ink else 5+i)
   if 1<=x<w-1 and 1<=y<h-1:s(core if j%3 else high,(x,y));s(dark,(x+1,y))
  if ink and i<3:
   p(high,(px-4+i,py),(px,py-5+i),(px+4-i,py),(px,py+5-i));s(core,(px,py))
 elif name in ('eyeball-move','eyeball-poof','mood-fx-enraged','mood-fx-exhausted'):
  if name=='eyeball-move':
   y=[10,7,6,8][i];e('d',8,14,5,1);eye(7+i%2,y)
  elif name=='eyeball-poof':
   if i<2:eye(8,8,closed=i==1,rr=5-i*2)
   bubbles([(8-(i+1),7-i,1+i%2),(5-i,10-i,1),(10+i,8-i,1)])
   s('c',(8,5-i),(13,8+i))
  else:
   eye(8,8,name.endswith('exhausted') and i in [1,2],rr=4+i%2)
   s('l',(2+i,3),(11+i,4+i));s('a',(1+i,10),(14-i,9))
 elif name=='wet-slime':
  q=[(1,12),(2,8),(5,7),(6,4),(10,4),(12,6),(14,7),(15,11),(13,13),(8,14),(4,14)]
  if i:q=[(15-x,y-1 if j%2 else y) for j,(x,y) in enumerate(q)]
  p('d',*q);p('t',(3,11),(5,7),(8,5),(10,7),(13,8),(14,11),(10,13),(5,13))
  l('a',(5,9),(8,7),(10,8),(12,8));s('c',(6+i,8),(10,9),(3+i,5))
 else:
  p('i',(7,1),(9,2),(10,5),(14,4),(15,7),(11,9),(13,13),(11,15),(8,12),(5,14),(2,13),(4,9),(0,7),(2,5),(5,5))
  p('r',(7,2),(8,3),(9,6),(13,5),(14,7),(10,8),(12,13),(11,14),(8,11),(5,13),(3,12),(5,8),(1,7),(3,6),(6,6))
  p('o',(7,2),(8,4),(9,6),(13,6),(10,8),(11,12),(8,10),(5,12),(5,8),(3,6),(6,6))
  s('w',(7,4),(4,7),(7,6),(9,6),(10,11));l('i',(6,8),(7,9),(8,8))
 return a
spec=[
(18,'tentacle-burst',16,48,4,False),(19,'sand-spray',32,16,3,False),(23,'gaze-beam',16,16,4,True),(24,'rock',32,32,3,False),
(28,'ink-ring',96,96,4,False),(32,'bubbles',32,16,4,True),(33,'splash',64,32,4,False),(37,'tentacle-sweep',48,16,4,False),
(41,'grab',32,48,4,True),(42,'grab-free',32,48,4,False),(46,'ink-wave',32,16,4,True),(47,'tide-line',16,16,4,True),
(48,'tide-shimmer',16,16,3,True),(51,'fish-grab',16,48,4,False),(59,'part-break',32,32,5,False),(60,'eyeball-move',16,16,4,True),
(61,'eyeball-poof',16,16,4,False),(62,'wet-slime',16,16,2,False),(63,'sea-star',16,16,1,False),
(64,'mood-fx-enraged',16,16,4,True),(64,'mood-fx-exhausted',16,16,4,True)]
m={}
board=Image.new('RGB',(1152,1080),'#252634'); layout=ImageDraw.Draw(board)
for index,(row,k,w,h,n,loop) in enumerate(spec):
 name=('clue-' if row in (62,63) else 'tidebeast-')+k+'.png'
 frames=[render(k,w,h,i,n) for i in range(n)]; assert len({a.tobytes() for a in frames})==n,k
 a=Image.new('RGBA',(w*n,h))
 for i,f in enumerate(frames):
  assert f.size==(w,h) and set(f.getchannel('A').get_flattened_data())=={0,255},(k,i);a.paste(f,(w*i,0))
  if row in (23,46,47,48):
   assert f.crop((0,0,1,h)).tobytes()==f.crop((w-1,0,w,h)).tobytes(),(k,i)
 target=D/name;a.save(target);assert Image.open(target).tobytes()==a.tobytes()
 m[name]={'row':f'19.{row}','cell':[w,h],'size':list(a.size),'frames':n,'loop':loop,'sha256':hashlib.sha256(target.read_bytes()).hexdigest()}
 x=(index%3)*384;y=(index//3)*154
 layout.rounded_rectangle((x+4,y+5,x+374,y+147),radius=6,fill='#393849')
 layout.text((x+15,y+11),k.upper(),fill='#f3d999')
 layout.text((x+15,y+30),f'{w}×{h} | {n} CEL',fill='#a9d5c5')
 for i,f in enumerate(frames):
  z=min(2,72/w,92/h);im=f.resize((round(w*z),round(h*z)),Image.Resampling.NEAREST);board.paste(im,(x+12+i*(356//n),y+47),im)
board.save(D/'tidebeast-fx-review.png')
(D/'tidebeast-fx-layout.json').write_text(json.dumps({'notes':{'ink_ring':'The 64-degree opening remains intentionally empty at 3 o’clock; rotate to encounter direction.',
'grab':'Outer wrap only, with the 12–15px middle corridor clear for the player.',
'tiles':'Both outer pixel columns exactly equal each cel for the beam, wave, tide line and shimmer.',
'clues':'Cels of wet slime are variants; sea star clue is one static sleepy blink.'},'assets':m},indent=2)+'\n')
print(len(m),'validated strips and',sum(v['frames'] for v in m.values()),'cels')


