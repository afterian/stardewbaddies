from pathlib import Path
from PIL import Image,ImageDraw
import json,math,hashlib
D=Path(__file__).parent
B=D.parent/'body'
N=Image.Resampling.NEAREST
P={'ink':'#291c2d','shadow':'#482946','purple':'#744871','light':'#aa6b8c','moss':'#476b56','green':'#6c9c7f','mint':'#a8c395','cream':'#dbe0a5','gold':'#d7a755','ivory':'#f8e2a2','white':'#fff3cf','iris':'#1a7776','deep':'#124d55','dark':'#152d40','red':'#944438','orange':'#ef7950','peach':'#ffad68','glint':'#ffda8a'}
def mk(w,h):return Image.new('RGBA',(w,h))
def col(k):return P[k]
def tent(i,broken=False):
 im=mk(16,48);d=ImageDraw.Draw(im)
 if broken:
  y=(42,41,40,43)[i]
  for b,k in [((3,y-4,12,y+4),'ink'),((4,y-3,11,y+3),'moss'),((5,y-3,11,y+1),'green'),((6,y-3,9,y),'mint')]:d.ellipse(b,col(k))
  d.point((6,y-2),col('cream'));return im
 shift=(0,1,0,-1)[i]
 path=[(8,43),(5,39),(5,33),(8,27),(11,22),(11,16),(9,12),(6,11),(4,13),(4,16)]
 path=[(x+(shift if y<26 else 0), y+((0,1,-1,1)[i] if y<20 else 0)) for x,y in path]
 for w,k in [(9,'ink'),(7,'shadow'),(6,'purple')]:
  d.line(path,col(k),width=w,joint='curve')
  rr=w//2; x,y=path[-1];d.ellipse((x-rr,y-rr,x+rr,y+rr),col(k))
 d.line([(x-1,y) for x,y in path[:-1]],col('green'),width=3,joint='curve')
 d.line([(x+1,y-1) for x,y in path[2:8]],col('light'),width=1)
 for x,y in path[1:7]:
  d.ellipse((x-3,y-2,x,y+1),col('mint'));d.point((x-1,y-1),col('moss'));d.point((x-2,y-2),col('cream'))
 for x,y in path[4:9]: d.point((x+2,y-1),col('mint' if y%2 else 'light'))
 return im
def eyeball(i,broken=False):
 im=mk(32,32);d=ImageDraw.Draw(im)
 y=(0,1,-1,-2)[i]
 def oval(b,k):d.ellipse((b[0],b[1]+y,b[2],b[3]+y),col(k))
 oval((0,2,31,30),'ink');oval((1,3,30,29),'shadow')
 if broken:
  oval((3,5,28,27),'gold');oval((4,5,27,24),'ivory')
  d.line([(6,16+y),(10,19+y),(16,20+y),(21,19+y),(25,15+y)],col('ink'),width=2)
  d.line([(7,19+y),(13,22+y),(21,21+y),(24,19+y)],col('gold'))
 else:
  oval((2,4,29,28),'gold');oval((3,4,28,25),'ivory');oval((6,8,12,14),'white')
  x=(17,17,19,15)[i];c=15
  oval((x-7,c-7,x+7,c+7),'dark');oval((x-6,c-6,x+6,c+6),'deep')
  oval((x-5,c-4,x+5,c+5),'iris');oval((x-3,c-4,x+3,c+3),'dark')
  oval((x-5,c-5,x-3,c-3),'white');d.point((x+4,c+3+y),col('mint'))
 return im
def star(i,state):
 im=mk(16,16);d=ImageDraw.Draw(im)
 j=(-1,0,1,0,0,-1)[i%6]
 if state=='head':j=(0,-1,-1,0)[i]
 if state=='point':tip=(14,7+(i%3)-1)
 elif state=='free':tip=(14,6)
 else:tip=(14,6)
 outer=[(7,1+j),(9,2+j),(10,5+j),tip,(15,8+j),(11,9+j),(12,13+j),(11,14+j),(8,12+j),(6,12+j),(3,14+j),(2,12+j),(4,9+j),(1,7+j),(1,5+j),(5,5+j)]
 d.polygon(outer,col('ink'))
 d.polygon([(7,2+j),(8,3+j),(9,6+j),(14,7+j),(13,8+j),(10,8+j),(11,12+j),(10,13+j),(8,11+j),(6,11+j),(3,13+j),(3,12+j),(5,8+j),(2,6+j),(5,6+j)],col('red'))
 d.polygon([(7,2+j),(8,4+j),(9,6+j),(14,7+j),(10,8+j),(10,11+j),(8,10+j),(6,10+j),(3,12+j),(5,8+j),(2,6+j),(6,6+j)],col('orange'))
 d.line([(3,6+j),(6,7+j),(7,4+j)],col('peach'))
 d.point([(5,7+j),(7,5+j),(9,7+j),(5,10+j),(10,10+j),(12,7+j)],col('glint'))
 if state!='point':
  d.point([(6,7+j),(9,7+j),(7,9+j),(8,9+j)],col('ink'))
  if state=='free':d.point((i*2+2,15),col('glint' if i%2 else 'mint'))
  if state=='head' and i in (1,2):d.point([(5,4+j),(10+i,4+j),(14,12+j)],col('white'))
  if state=='head' and i==3:d.point((4,4+j),col('glint'))
 return im
a={}
for k,gen,n in [('tidebeast-tentacle',lambda i:tent(i),4),('tidebeast-tentacle-broken',lambda i:tent(i,True),4),('tidebeast-big-eye',lambda i:eyeball(i),4),('tidebeast-big-eye-broken',lambda i:eyeball(i,True),4),('sea-star-point',lambda i:star(i,'point'),4),('sea-star-free',lambda i:star(i,'free'),6),('sea-star-head',lambda i:star(i,'head'),4)]:
 a[k]=[gen(i) for i in range(n)]
m={'assets':{},'compositing':{'origins':{'eye':[16,16],'star':[8,8],'tentacle':[8,43]},'lower_tentacles':'Rotate the upright part 90 degrees outwards around its basal socket then mirror for the other side. Preview demonstrates intentional custom art placement only.',
 'eye':'Intact cream lens with teal iris. Broken is dark smiling closed lid, never harm or gore.','star':'First point cel doubles as attached neutral.'}}
for name,ims in a.items():
 w,h=ims[0].size;s=mk(w*len(ims),h)
 assert len({z.tobytes() for z in ims})==len(ims),name
 for i,im in enumerate(ims):
  assert im.mode=='RGBA' and set(im.getchannel('A').get_flattened_data())=={0,255}
  s.paste(im,(i*w,0))
 p=D/(name+'.png');s.save(p)
 assert Image.open(p).tobytes()==s.tobytes()
 m['assets'][p.name]={'cell':[w,h],'size':list(s.size),'frames':len(ims),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}
(D/'tidebeast-part-layout.json').write_text(json.dumps(m,indent=2)+'\n')
def comp(face,broken=False):
 out=mk(164,119)
 x,y=34,28
 b=Image.open(B/f'tidebeast-key-{face}.png').convert('RGBA')
 bs=json.loads((B/'tidebeast-body-layout.json').read_text())['neutral_sockets'][face]
 def place(im,name,ox,oy):sx,sy=bs[name];out.alpha_composite(im,(x+sx-ox,y+sy-oy))
 def arm(i,low=False):
  k='tentacle_'+('lower' if low else 'upper')+'_'+('right' if i else 'left')
  im=tent(i,broken and low)
  if i:im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
  if not low or broken:
   place(im,k,8 if not i else 7,43)
  else:
   im=im.transpose(Image.Transpose.ROTATE_270 if i else Image.Transpose.ROTATE_90)
   place(im,k,4 if i else 43,7 if i else 7)
 for i in (0,1):arm(i)
 out.alpha_composite(b,(x,y))
 for i in (0,1):arm(i,True)
 place(eyeball(0,broken),'big_eye',16,16)
 if not broken:place(star(0,'point'),'sea_star',8,8)
 return out
board=Image.new('RGB',(1050,301),'#2c2b37');d=ImageDraw.Draw(board)
d.text((22,11),'TIDEBEAST / NATIVE MODULAR COMPOSITES',fill='#fee4b0')
for i,(f,br,label) in enumerate([('front',False,'FRONT / INTACT'),('right',False,'RIGHT / INTACT'),('front',True,'FRONT / TWO ARMS RETREATED, EYE CLOSED, STAR FREE')]):
 z=comp(f,br).resize((328,238),N);board.paste(z,(7+i*348,22),z);d.text((22+i*348,270),label,fill='#fee4b0')
board.save(D/'tidebeast-part-review.png')
print('Parts validated:',len(a),'strips')


