from pathlib import Path
from PIL import Image, ImageDraw
from hashlib import sha256
import json,math
P=Path(__file__).resolve().parent
N=Image.Resampling.NEAREST
C={'o':'#3d233b','d':'#553151','m':'#765074','v':'#9f709e','l':'#bb8bbb','b':'#935330','s':'#ba773f','a':'#d5974e','g':'#edb467','h':'#f8cb78','p':'#ffe299','w':'#fff0be'}
# Dimensions, lift (relative to nominal floating contour), lean, tilt, twist, tint, eye expression.
def K(w=1,h=1,y=0,q=0,t=0,z=0,p='plain',e='open'):return (w,h,y,q,t,z,p,e)
Q=K()
def body(frame,side):
 w,h,y,q,t,z,p,e=frame
 ox=31.5+(2 if side else 0)
 def xy(x0,y0):
  # Pivot anticipation around the body center; maintain bottom-center sprite origin.
  u=(x0-31.5)*w*(.69 if side else .86)
  v=(y0-35)*h*.86
  if side:u+=(2 if (23<y0<50) else 0)+z*(51-y0)/35
  return round(ox+u+q+t*v/20),round(35+v+y-t*u/20)
 im=Image.new('RGBA',(64,64));d=ImageDraw.Draw(im)
 def P(c,*ps):d.polygon([xy(*r) for r in ps],fill=C[c])
 def L(c,*ps):d.line([xy(*r) for r in ps],fill=C[c])
 # Tail twists under the folds, leaving a clean gap above the shadow layer. No loose particles.
 P('o',(22,47),(39,47),(42,50),(39,54),(35,56),(30,57),(27+z,60),(25+z,60),(25+z,57),(27,53))
 P('m',(24,48),(38,48),(40,50),(38,53),(35,55),(30,56),(27+z,58),(28,53))
 P('a',(35,50),(39,50),(37,53),(33,55),(28+z,58),(29,55),(32,53))
 L('l',(26,50),(29,53),(28,55));L('v',(28,54),(28,56),(27+z,58))
 # Full eye-less base volume: curved sand-gold cloak over shadow-purple scallops.
 P('o',(17,17),(22,13),(28,11),(35,11),(42,13),(48,17),(52,24),(55,29),(56,37),(54,47),(50,53),(43,55),(39,55),(34,57),(27,56),(24,56),(18,55),(14,52),(8,48),(7,42),(8,33),(10,25),(14,19))
 P('m',(18,17),(23,14),(28,12),(35,12),(42,14),(47,17),(51,24),(54,29),(55,37),(53,47),(49,52),(43,54),(39,54),(34,56),(27,55),(24,55),(18,54),(15,51),(9,47),(8,42),(9,33),(11,25),(15,19))
 P('v',(10,39),(14,36),(19,40),(21,48),(27,52),(25,54),(20,53),(15,51),(11,48),(10,44))
 P('v',(47,36),(52,35),(54,39),(52,48),(48,51),(43,54),(42,52),(47,48))
 L('a',(11,41),(13,46),(17,49),(20,50));L('l',(50,47),(47,51),(43,53))
 # Central cloak continuous from finial to scalloped lower veil. Dusk side fold deepens right-facing profile.
 P('s',(31,10),(34,10),(42,13),(46,19),(50,25),(52,32),(51,44),(48,51),(44,53),(40,52),(37,51),(33,54),(28,55),(23,53),(19,51),(15,52),(12,49),(11,43),(10,37),(12,29),(15,22),(20,17),(24,13))
 P('g',(32,11),(36,12),(41,15),(46,21),(48,26),(50,34),(49,43),(48,47),(45,50),(42,51),(39,50),(36,50),(33,52),(28,53),(24,52),(20,49),(17,50),(14,48),(13,43),(12,37),(14,30),(17,24),(22,19),(27,15))
 P('a',(34,13),(38,16),(43,21),(46,29),(49,37),(49,44),(46,50),(43,50),(41,48),(44,44),(44,37),(43,32),(39,26),(37,21))
 # Two wing-fold tiers, each with lavender underside and rolled tip.
 if not side:
  P('o',(29,12),(24,16),(17,19),(11,22),(8,22),(6,20),(7,17),(5,17),(4,19),(4,25),(7,28),(11,29),(16,28),(21,24),(27,17))
  P('v',(28,13),(24,17),(17,20),(11,23),(8,23),(6,21),(5,20),(5,25),(8,27),(11,28),(16,27),(20,23),(26,17))
  P('h',(28,13),(23,17),(17,20),(12,22),(8,23),(6,21),(6,19),(5,19),(5,23),(8,25),(12,26),(17,25),(21,22),(26,17))
  L('p',(6,22),(8,24),(12,25),(17,24),(22,21),(26,16))
  P('o',(17,29),(13,32),(8,34),(5,34),(3,32),(4,29),(2,29),(0,33),(0,38),(3,41),(7,41),(11,39),(15,35))
  P('v',(16,30),(12,33),(7,35),(5,35),(3,33),(2,32),(1,34),(1,38),(4,40),(7,40),(11,38),(14,34))
  P('h',(15,30),(10,34),(6,35),(4,35),(3,33),(3,30),(2,31),(1,35),(4,38),(7,38),(11,36),(14,33))
  L('p',(3,34),(4,36),(7,37),(11,35))
 P('o',(34,12),(39,14),(44,18),(49,22),(54,23),(57,22),(58,20),(57,18),(59,18),(61,21),(61,25),(58,28),(54,29),(48,28),(44,26),(39,21),(36,16))
 P('m',(35,13),(39,15),(44,19),(49,23),(54,24),(57,23),(59,21),(60,21),(60,25),(57,27),(54,28),(49,27),(44,25),(40,21),(37,16))
 P('v',(44,22),(50,25),(55,26),(59,24),(59,26),(56,27),(53,28),(49,27),(45,25))
 P('h',(35,13),(39,15),(44,19),(49,22),(54,23),(57,22),(58,20),(59,20),(60,22),(59,24),(56,26),(52,26),(47,25),(44,23),(40,20),(37,16))
 L('p',(39,16),(44,20),(49,23),(54,24),(57,23),(58,22))
 P('o',(47,28),(51,31),(56,34),(59,34),(61,32),(60,30),(62,30),(63,33),(63,38),(60,41),(56,42),(51,40),(48,36))
 P('v',(48,29),(52,32),(56,35),(59,35),(61,33),(62,32),(62,38),(59,40),(56,41),(52,39),(49,36))
 P('h',(48,29),(52,32),(56,34),(59,35),(61,33),(61,31),(62,32),(62,36),(60,38),(57,39),(53,37),(50,34))
 L('p',(55,35),(58,36),(60,35),(61,34))
 # Forehead and veil folds frame the five eyes without putting an eye on the body layer.
 P('a',(16,28),(20,23),(29,18),(34,18),(43,23),(48,28),(51,36),(46,34),(43,31),(40,33),(34,35),(29,35),(23,33),(19,33),(13,38))
 P('p',(15,32),(19,27),(24,24),(29,22),(34,22),(39,24),(46,28),(49,32),(46,31),(41,28),(36,26),(32,26),(27,27),(21,30),(17,34))
 P('a',(15,38),(19,35),(22,35),(29,40),(34,40),(40,36),(44,35),(48,37),(50,41),(47,39),(43,38),(39,40),(35,43),(32,45),(29,44),(24,40),(20,39),(16,41))
 L('p',(15,39),(20,36),(23,37),(29,41),(32,42),(35,41),(42,37),(45,36),(48,38))
 P('a',(16,45),(21,42),(24,42),(29,45),(33,45),(39,42),(43,42),(47,45),(48,48),(46,49),(43,46),(39,46),(34,49),(31,50),(27,49),(23,46),(20,46),(17,48))
 L('p',(17,46),(21,43),(24,43),(29,46),(32,47),(36,45),(41,43),(44,44),(47,47))
 P('m',(20,51),(23,51),(28,53),(33,52),(38,49),(42,51),(45,51),(44,53),(40,53),(37,52),(33,55),(28,56),(24,54))
 P('h',(19,47),(22,47),(25,49),(29,50),(33,50),(38,47),(41,47),(44,49),(46,49),(44,51),(41,52),(38,50),(33,53),(29,54),(25,53),(22,52))
 L('p',(21,49),(25,51),(28,52),(32,52),(36,50))
 # Canopy drapery and small stacked collar/diamond finial.
 P('s',(24,13),(29,10),(35,10),(41,14),(49,18),(48,21),(45,22),(41,21),(37,17),(35,15),(33,19),(29,20),(26,17),(23,18),(20,20),(15,20),(13,18),(14,16),(18,16))
 P('h',(24,13),(29,11),(35,11),(41,15),(48,18),(47,20),(44,20),(40,19),(36,15),(35,13),(33,18),(29,19),(27,17),(29,13),(24,16),(20,18),(15,19),(14,17),(18,17))
 L('p',(29,12),(27,14),(23,16),(19,17));L('p',(36,13),(40,16),(44,18),(47,19))
 P('o',(29,8),(28,9),(28,11),(30,13),(34,13),(36,11),(36,9),(34,8),(36,6),(37,4),(34,1),(32,0),(30,1),(27,4),(27,6))
 P('g',(30,9),(34,9),(35,10),(35,11),(33,12),(30,12),(29,11),(29,10))
 L('p',(30,10),(33,10),(34,11))
 P('h',(32,1),(34,2),(36,4),(36,5),(34,7),(32,8),(30,7),(28,5),(28,4),(30,2))
 P('a',(32,5),(34,4),(35,4),(35,5),(33,7),(32,7));L('p',(29,4),(31,2),(32,2));L('w',(30,3),(31,2))
 # Mood and phase changes recolor only existing body pixels; it remains fully opaque + transparent.
 remaps={
 'enraged':{'#f8cb78':'#f4ba70','#ffe299':'#ffd084','#edb467':'#e49c61','#d5974e':'#cb8251','#9f709e':'#a66692'},
 'exhausted':{'#f8cb78':'#dab578','#ffe299':'#e7c88d','#edb467':'#cfa470','#d5974e':'#bc8d61','#9f709e':'#8f7390'},
 'dusk':{'#f8cb78':'#bd929e','#ffe299':'#d7b2ba','#edb467':'#a57b8d','#d5974e':'#8a657a','#ba773f':'#755868'},
 'flare':{'#f8cb78':'#ffe496','#ffe299':'#fff3ca','#edb467':'#fbc976'},
 'stare':{'#f8cb78':'#f8cd87','#ffe299':'#fff0bc','#9f709e':'#b085ca','#765074':'#8f619a'}}
 if p in remaps:
  from PIL import ImageColor
  m={ImageColor.getrgb(a):ImageColor.getrgb(b) for a,b in remaps[p].items()}
  im.putdata([m.get(px[:3],px[:3])+(px[3],) for px in im.get_flattened_data()])
 eyes=[(31,29,1.),(19,38,.82),(43,38,.82),(23,47,.60),(39,47,.60)]
 if side:eyes=[(43,29,.94),(35,38,.80),(45,38,.82),(38,47,.60),(45,47,.60)]
 ids=('central','middle_left','middle_right','bottom_left','bottom_right')
 sockets={}
 for i,(x0,y0,k) in enumerate(eyes):
  x1,y1=xy(x0,y0)
  hidden=side and i in (1,3) or e=='orbit'
  state={'open':'open','sleep':'blink','blink':'blink','heart':'heart','stare':'stare','enraged':'enraged','exhausted':'exhausted','orbit':'detached','closed':'closed'}.get(e,'open')
  if isinstance(e,int): state='open' if i<e else 'blink'
  factor=(.93 if side else 1)
  sockets[ids[i]]={'center':[x1,y1],'scale':round(k*factor,3),'visible':not hidden,'state':state}
 pose=3 if abs(t)>=2 else 1 if y>=1 else 2 if y<=-2 else 0
 return im,{'head':[*xy(32,20),pose],'eyes':sockets,'bodyBounds':im.getbbox(),'mood':p}
D={}
def add(k,facing,ms,loop,frames):
 assert len(ms)==len(frames)
 D[k]=(facing,ms,loop,frames)
FS=('front','side');F=('front',);S=('side',)
add('graze',FS,[430,440,470,500],True,[K(1.03,.92,2,t=-1,e='sleep'),K(1.02,.93,2,q=1,e='sleep'),K(1.04,.91,3,q=1,t=1,e='sleep'),K(1.04,.92,2,q=-1,e='sleep')])
add('startled',F,[220,230,270,330,450],False,[K(1.03,.91,3,e='sleep'),K(.91,1.02,-3,t=-2,p='flare',e=1),K(.94,1.02,-2,q=1,t=2,p='flare',e=3),K(1.02,.97,1,q=-1,t=-1,e=5),Q])
idle=[Q,K(1.013,1.01,-1,q=1),K(.99,1.015,-1,z=-1),K(1.018,.99,0,q=-1,t=-1)]
walk=[K(.96,1.02,-1,q=1,t=-2,z=-1),K(.94,1.02,-2,q=2,t=-2,z=-2),K(.96,1.015,-1,q=2,t=-1,z=-1),K(.98,1.01,0,q=1,t=-1),K(1.00,.98,1,t=1,z=1),K(.99,.99,0,t=0,z=1)]
add('idle',FS,[200,180,190,190],True,idle)
add('walk',FS,[94,98,95,95,102,100],True,walk)
add('hurt',F,[120,130],False,[K(.92,.96,1,q=-3,t=6,p='flare',e='blink'),K(1.01,.98,0,q=1,t=-2)])
add('flinch',F,[280,320,400,500],False,[K(.93,1.0,-1,q=-3,t=5,e='blink'),K(.98,.96,1,q=2,t=-4),K(.99,.98,1,q=-1,t=2,e='exhausted'),Q])
add('stagger',F,[260,260,260,260],True,[K(.97,.91,3,q=-1,t=4,e='exhausted'),K(.96,.91,2,q=-1,t=-3,e='exhausted'),K(.98,.92,3,q=2,t=-4,e='blink'),K(.97,.93,2,q=1,t=3,e='exhausted')])
add('phase-roar',F,[240,250,290,350,390,480],False,[K(.92,.94,2,e=1),K(.91,1.02,-3,e=3,t=-2),K(.99,1.07,-1,p='flare',e='enraged'),K(.99,1.05,-1,q=1,t=2,p='flare',e='enraged'),K(1.04,.97,1,p='enraged',e='enraged'),K(p='enraged',e='enraged')])
add('relocate',S,[95,90,90,95,100,105],True,[K(k[0],k[1],k[2],k[3],k[4],-2, e='exhausted' if i==5 else 'open') for i,k in enumerate(walk)])
add('death',F,[140,150,150,180,220,270,350,510],False,[K(.96,1.01,0,t=-1,e='blink'),K(1.0,.97,1,q=1,t=4,e='blink'),K(.99,.94,2,q=-2,t=-5,e='exhausted'),K(.98,.90,3,q=1,t=2,e='sleep'),K(.98,.86,5,t=-2,e='sleep',p='exhausted'),K(1.03,.79,7,t=3,e='sleep',p='exhausted'),K(1.02,.77,7,t=-2,e='sleep',p='exhausted'),K(1.01,.75,8,e='sleep',p='exhausted')])
def mood(seq,m):return [(*k[:6],m,m) for k in seq]
add('enraged-idle',FS,[125,135,130,145],True,mood([Q,K(1.01,1.04,0,t=-2),K(.98,1.06,-1,q=1),K(1.02,.97,1,t=2)],'enraged'))
add('enraged-walk',FS,[72,74,72,70,76,76],True,mood(walk,'enraged'))
add('exhausted-idle',FS,[300,350,330,360],True,mood([K(1.04,.92,3,t=1),K(1.02,.94,2,q=1,t=2),K(1.03,.91,3,q=1,t=1),K(1.03,.93,2,t=-1)],'exhausted'))
add('exhausted-walk',FS,[138,138,135,142,145,145],True,mood([K(k[0],k[1]-.08,k[2]+2,k[3],k[4],k[5]) for k in walk],'exhausted'))
def attack(name, wind,hold,strike,times=None):
 a,b,c=times or ([145,155,185],[230,245],[95,110,135])
 add(name+'-windup',FS,a,False,wind)
 add(name+'-hold',FS,b,True,hold)
 add(name+'-strike',FS,c,False,strike)
attack('eye-open',[K(1.03,.97,1,t=-2,e=1),K(.97,1.03,-1,t=2,e=2),K(1.,1.01,-1,e=3)],[K(e=4),K(1.01,1.,-1,e=5)],[K(1.01,1.04,0,p='flare',e='stare'),K(.96,1.02,-1,p='flare',e=5),Q])
attack('pull',[K(.99,.99,0,t=-2),K(.89,.96,3,t=0),K(.83,.98,3,t=3)],[K(.83,.96,2,q=1,t=4,z=2),K(.85,.96,2,q=-1,t=-4,z=-2)],[K(.82,.94,2,t=-5),K(1.06,1.01,-1,t=2,p='flare'),Q])
attack('blink-teleport',[Q,K(.98,.97,1,e=2),K(.96,.92,2,e='blink')],[K(.88,.91,2,p='dusk',e='blink'),K(.84,.88,3,p='dusk',e='blink')],[K(.91,1.03,-1,p='dusk',e='blink'),K(1.04,1.00,1,p='flare',e=4),Q])
attack('stare',[K(e=2),K(.98,1.01,0,p='stare',e=4),K(p='stare',e='stare')],[K(p='stare',e='stare'),K(1.01,1.,0,p='stare',e='stare')],[K(.99,1.01,0,p='flare',e='stare'),K(1.02,.98,0,p='stare',e='stare'),Q],([140,150,210],[750,750],[110,135,155]))
attack('reflections',[K(.98,1,0,t=-2,p='stare'),K(1.,.97,0,t=2,p='dusk'),K(1.01,1,0,t=-1,p='stare')],[K(.95,1.01,-1,q=-2,t=-2),K(.95,1.01,0,q=2,t=2)],[K(.94,1.02,-1,q=-2,t=-4,p='flare'),K(1.01,.98,0,q=2,t=3),Q])
attack('eye-orbit',[Q,K(.96,1.03,-1,e=3),K(.95,1.02,-1,e='orbit')],[K(.95,1.00,0,t=-2,e='orbit'),K(.94,1.01,-1,t=2,e='orbit')],[K(.97,1.02,-1,t=-2,p='flare',e='orbit'),K(.95,1.01,0,t=2,e='orbit'),K(e='orbit')])
attack('everything-looks',[K(1.00,.98,1,e=5),K(.98,.91,4,p='dusk',e=3),K(.99,.85,6,p='dusk',e=1)],[K(.98,.86,6,p='dusk',e=1),K(1.01,.86,6,p='dusk',e='blink')],[K(1.0,.89,5,p='flare',e='stare'),K(1.,.93,3,p='stare',e='stare'),K(1.,.91,4,p='dusk',e='blink')])
add('blink',F,[275,1450,275],False,[K(.98,.94,1,e='blink'),K(1.03,.92,3,e='sleep'),K(.99,.95,2,e='blink')])
add('heart-eyes',F,[215,230,215,230],True,[K(1.015,1.01,0,e='heart'),K(.99,1.03,-1,q=1,t=-1,e='heart'),K(1.02,1.01,0,p='flare',e='heart'),K(1.012,1.0,1,q=-1,t=1,e='heart')])
M={'name':'The Many-Eyed Guest','revision':'01','cell':[64,64],'origin':[32,63],'layout':'horizontal no padding','palette':C,'eyePivot':[8,8],'socketSchema':'head=[x,y,pose], eyes independent absolute native center/scale/visibility/state. Side is right-facing; mirror centers for left; hidden far eyes preserve health/closed state. A permanent broken eye overrides any face state. RGB shifts are opaque palette swaps; runtime may apply alpha to teleport/clone states. All eyes and FX external. No fixed timing claim except specified art-list beats; runtime stretches one-shot strips.','strips':{}}
thumb=[]
for k,(facing,ms,loop,seq) in D.items():
 for view in facing:
  name='guest-'+k+('-side' if view=='side' and len(facing)>1 else '')
  sheet=Image.new('RGBA',(64*len(seq),64)); metas=[]
  for i,frame in enumerate(seq):
   im,meta=body(frame,view=='side')
   assert set(im.getchannel('A').get_flattened_data())=={0,255}
   assert all(0<=q<64 for a in meta['eyes'].values() for q in a['center'])
   assert len(meta['eyes'])==5
   x0,y0,x1,y1=meta['bodyBounds']; assert 0<x0<x1<64 and 0<y0<y1<64,(name,i,meta['bodyBounds'])
   sheet.paste(im,(64*i,0));metas.append(meta)
   if view=='front' and i==min(1,len(seq)-1):thumb.append((name,im,meta))
  dest=P/f'{name}.png';sheet.save(dest)
  with Image.open(dest) as check: assert check.tobytes()==sheet.tobytes() and check.mode=='RGBA'
  M['strips'][name]={'file':dest.name,'facing':view,'frames':len(seq),'frame_ms':ms,'loop':loop,'duration_ms':sum(ms),'cels':metas,'sha256':sha256(dest.read_bytes()).hexdigest()}
(P/'guest-body-manifest.json').write_text(json.dumps(M,indent=2)+'\n',encoding='utf-8')
eyes_dir=P.parent/'eyes'
def comp(im,meta):
 out=im.copy()
 for e in meta['eyes'].values():
  if not e['visible']:continue
  k=e['state']
  name={'open':'guest-eye','enraged':'guest-mood-fx-enraged','exhausted':'guest-mood-fx-exhausted','stare':'guest-eye-stare-layer','heart':'guest-eye-heart-layer','blink':'guest-eye-blink-layer','closed':'guest-eye-closed'}[k]
  img=Image.open(eyes_dir/(name+'.png')).convert('RGBA')
  i=1 if k=='blink' and img.width>=32 else 0
  img=img.crop((16*i,0,16*(i+1),16))
  n=max(1,round(16*e['scale'])); img=img.resize((n,n),N)
  x,y=e['center'];out.alpha_composite(img,(x-round(n/2),y-round(n/2)))
 return out
from PIL import ImageFont
font=lambda s:ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',s)
W=1440;cols=7;HW=194;HH=218
H=90+HH*math.ceil(len(thumb)/cols)
B=Image.new('RGB',(W,H),'#f5e8cc');draw=ImageDraw.Draw(B)
draw.text((33,22),'THE MANY-EYED GUEST / BODY AND EYE FIT',fill='#442d41',font=font(29))
for i,(name,im,meta) in enumerate(thumb):
 x=29+(i%cols)*HW;y=77+(i//cols)*HH
 draw.rounded_rectangle((x,y,x+181,y+205),radius=10,fill='#e9d7b4')
 im=comp(im,meta).resize((128,128),N);B.paste(im,(x+26,y+20),im)
 label=name.removeprefix('guest-')
 stem,sep,beat=label.rpartition('-')
 if beat in ('windup','hold','strike'):
  draw.text((x+8,y+160),stem,fill='#442d41',font=font(15));draw.text((x+8,y+182),beat,fill='#765074',font=font(13))
 else:draw.text((x+8,y+170),label,fill='#442d41',font=font(16))
B.save(P/'guest-body-review.png',optimize=True)
print(len(M['strips']),'horizontal strips,',sum(c['frames'] for c in M['strips'].values()),'64x64 body cels,',len(D),'moves.')




