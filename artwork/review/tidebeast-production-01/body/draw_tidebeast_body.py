"""Tidebeast body source: hand-pixel dome, expression clusters, integer silhouettes and moving sockets."""
from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import json,hashlib,argparse
D=Path(__file__).resolve().parent
P=dict(i='#291c2d',d='#38233a',s='#4c2b4d',f='#60375d',b='#744871',h='#92557e',l='#a76787',a='#ab8694',
       teal='#478273',mid='#679a84',mint='#88b499',sea='#9ed1bf',foam='#b5e1d1',
       brass='#b78353',gold='#d5a950',cream='#f9e4a1',light='#fff1c7',iris='#337e79',deep='#114d55',ink='#152d40')
W,H=96,64
BASE={
 'front':dict(big_eye=(48,37),sea_star=(65,24),tentacle_upper_left=(23,36),tentacle_upper_right=(73,36),tentacle_lower_left=(17,50),tentacle_lower_right=(79,50)),
 'right':dict(big_eye=(68,39),sea_star=(60,24),tentacle_upper_left=(26,38),tentacle_upper_right=(52,34),tentacle_lower_left=(13,51),tentacle_lower_right=(49,49))}
def native(direction):
 out=Image.new('RGBA',(W,H))
 mask=Image.new('L',(W,H))
 d=ImageDraw.Draw(out); m=ImageDraw.Draw(mask)
 def p(c,v):d.polygon(v,fill=P[c])
 def l(c,v,w=1):d.line(v,fill=P[c],width=w)
 def t(c,v):d.point(v,fill=P[c])
 front=direction=='front'
 if front:
  rim=[(5,60),(8,55),(11,53),(12,47),(17,42),(18,37),(22,34),(24,29),(28,25),(34,22),(41,20),(47,19),(55,19),(62,20),(69,23),(73,26),(77,31),(80,36),(82,41),(85,45),(86,50),(90,53),(92,58),(91,61),(87,62),(78,62),(72,63),(56,63),(51,62),(44,63),(31,63),(24,62),(11,62)]
  mass=[(7,59),(11,54),(13,52),(14,47),(19,43),(20,38),(24,35),(27,30),(31,26),(35,24),(43,22),(48,21),(55,21),(61,22),(67,25),(72,28),(76,33),(79,39),(82,44),(84,47),(85,52),(89,55),(90,58),(87,60),(76,60),(71,61),(56,61),(51,60),(44,61),(31,61),(24,60),(13,60)]
  light=[(16,47),(22,39),(26,33),(30,28),(36,25),(42,23),(55,22),(62,23),(71,27),(76,34),(77,42),(74,47),(68,49),(60,51),(48,53),(36,52),(25,50),(18,49)]
  mottles=[(36,24,6,3,'sea'),(32,27,3,2,'mint'),(40,26,3,2,'mid'),(31,47,4,3,'mid'),(42,54,6,4,'mid'),(51,57,4,2,'teal'),(59,51,3,2,'mint'),(68,54,4,3,'mid'),(23,55,3,2,'teal'),(77,56,4,3,'mid'),(14,57,1,1,'teal'),(67,28,2,1,'mint')]
  eyes=[(34,31,4),(28,42,5),(67,34,4),(72,44,5),(36,43,3),(61,28,3),(56,48,3)]
  feet=[(12,58,5),(26,60,7),(43,60,8),(61,60,7),(79,60,6),(87,57,4)]
 else:
  rim=[(5,61),(7,56),(12,52),(14,48),(17,44),(21,40),(23,36),(27,32),(31,29),(36,25),(42,23),(46,21),(52,20),(58,20),(65,22),(71,25),(75,29),(78,34),(80,40),(83,44),(84,50),(88,54),(90,59),(88,62),(79,62),(72,63),(58,63),(52,62),(44,63),(28,63),(23,62),(14,62),(10,63)]
  mass=[(7,60),(9,57),(14,53),(16,49),(19,45),(23,41),(25,37),(29,33),(33,30),(37,27),(43,25),(48,23),(53,22),(59,22),(64,24),(70,27),(73,30),(76,35),(78,41),(81,45),(82,51),(86,55),(88,59),(86,60),(78,60),(70,61),(58,61),(53,60),(43,61),(28,61),(22,60),(14,60),(10,61)]
  light=[(16,50),(24,42),(29,34),(37,29),(45,25),(54,23),(60,23),(68,26),(73,32),(74,41),(71,47),(66,49),(58,52),(47,54),(35,55),(24,54),(18,53)]
  mottles=[(46,26,6,3,'sea'),(41,30,3,2,'mint'),(50,29,3,2,'mint'),(31,40,5,3,'mid'),(26,49,4,3,'teal'),(35,53,6,4,'mid'),(19,56,4,2,'mid'),(56,53,5,3,'teal'),(68,55,3,2,'mid'),(76,58,4,2,'teal'),(84,55,1,1,'mid')]
  eyes=[(57,32,4),(56,42,4),(78,46,4),(68,48,4),(50,34,3),(54,48,3),(80,53,3)]
  feet=[(11,59,5),(22,61,6),(37,61,8),(55,61,8),(72,60,6),(83,58,4)]
 p('i',rim);m.polygon(rim,fill=255)
 p('s',mass);p('f',light)
 p('b',[(x,y-1 if y>49 else y) for x,y in light[1:-2]])
 if front:
  l('h',[(28,31),(32,27),(39,24),(46,23),(55,23),(63,25)])
  l('f',[(19,46),(24,42),(25,37),(29,34)]);l('s',[(22,49),(30,53),(40,54),(48,56),(58,54),(66,49)],2)
  l('s',[(57,57),(67,54),(74,51),(78,47)],2);l('h',[(29,48),(36,50),(43,50)])
 else:
  l('h',[(24,40),(30,35),(37,29),(43,27),(50,25),(57,24),(64,26)])
  l('f',[(11,56),(16,54),(21,51),(26,46)]);l('s',[(25,53),(32,56),(44,57),(54,56),(66,52),(76,48)],2)
  l('h',[(34,51),(43,53),(50,52)]);l('s',[(55,59),(67,56),(73,54),(78,52)],2)
 for cx,cy,r in feet:
  p('d',[(cx-r,cy+1),(cx-r+1,cy-2),(cx-2,cy-4),(cx+1,cy-4),(cx+r-1,cy-2),(cx+r,cy+1),(cx+2,cy+2),(cx-3,cy+2)])
  p('f',[(cx-r+1,cy),(cx-r+2,cy-2),(cx-1,cy-3),(cx+1,cy-3),(cx+r-2,cy-1),(cx+r-2,cy),(cx+1,cy+1),(cx-4,cy+1)])
  l('b',[(cx-r+2,cy),(cx-2,cy-2),(cx,cy-2)]);t('h',[(cx-2,cy-2)])
 for cx,cy,rx,ry,k in mottles:
  p(k,[(cx-rx,cy),(cx-rx+1,cy-ry+1),(cx-1,cy-ry),(cx+rx-2,cy-ry+1),(cx+rx,cy-1),(cx+rx-1,cy+ry-1),(cx,cy+ry),(cx-rx+1,cy+ry-1)])
  if rx>=4:l('sea' if k=='sea' else 'mid',[(cx-rx+2,cy-1),(cx-1,cy-ry+1),(cx+1,cy-ry+1)])
  if k=='sea':l('foam',[(cx-rx+3,cy-1),(cx,cy-1),(cx+2,cy-2)])
 for ii in range(35):
  x=18+((37*ii+11)%61);y=23+((19*ii+7)%37)
  if mask.getpixel((x,y)) and out.getpixel((x,y))[:3] in [tuple(bytes.fromhex(P[c][1:])) for c in ['f','b','s']]:
   t(['f','h','a','mid'][ii%4],[(x,y)])
 # Curving eyelid flesh around the reserved part. No iris, lens or outline pixels from the attachment.
 ex,ey=BASE[direction]['big_eye']; rx=14 if front else 13
 d.arc((ex-rx-2,ey-14,ex+rx+2,ey+15),186,355,fill=P['h'],width=2)
 d.arc((ex-rx-1,ey-14,ex+rx+2,ey+15),4,178,fill=P['s'],width=3)
 d.arc((ex-rx-1,ey-11,ex+rx+1,ey+17),23,157,fill=P['f'],width=1)
 out.putalpha(mask)
 return out,eyes
def expression(im,small,mode,tick):
 d=ImageDraw.Draw(im)
 gaze={'angry':1,'sleep':0,'tired':0,'flash':1,'confused':0,'lookback':-1}.get(mode,0)
 for j,(cx,cy,r) in enumerate(small):
  if j>=4 and mode not in ('angry','flash','confused'):continue
  rr=r-1 if j>=4 else r
  blink=(mode=='sleep' or (mode=='tired' and (tick+j)%3==0) or (mode=='neutral' and tick%11==7 and j in (0,2)))
  if blink:
   d.line([(cx-rr+1,cy),(cx-1,cy+1),(cx+1,cy+1),(cx+rr-1,cy)],fill=P['i'],width=2)
   d.line([(cx-rr+1,cy+1),(cx,cy+2),(cx+rr-1,cy+1)],fill=P['h'])
   continue
  d.ellipse((cx-rr,cy-rr,cx+rr,cy+rr),fill=P['d'])
  d.ellipse((cx-rr+1,cy-rr+1,cx+rr-1,cy+rr-1),fill=P['brass'])
  d.ellipse((cx-rr+1,cy-rr+1,cx+rr-1,cy+rr-2),fill=P['cream' if mode!='flash' else 'sea'])
  if rr>=4:d.line([(cx-rr+2,cy-rr+2),(cx-rr+3,cy-rr+2)],fill=P['light'])
  off=(1 if j%2==0 else -1) if mode=='confused' else gaze
  xv=cx+off;yv=cy+(1 if mode=='tired' else 0)
  d.ellipse((xv-1,yv-1,xv+1,yv+1),fill=P['iris'])
  d.point((xv,yv),fill=P['ink'])
  if rr>=4:d.point((xv-1,yv-1),fill=P['light'])
  if mode=='angry' and rr>3:d.line([(cx-rr+1,cy-rr+1),(cx+rr-1,cy-rr+3)],fill=P['s'],width=1)
 return im
N=Image.Resampling.NEAREST
masters={k:native(k) for k in BASE}
for im,eyes in masters.values(): assert im.getbbox()[3]==64
def cel(face,tick,k):
 sx,top,dx,mode,pose=k
 im=expression(masters[face][0].copy(),masters[face][1],mode,tick)
 # Horizontal jelly squeeze and vertical water-relative elevation, rooted at the same foot anchor.
 ymin=im.getbbox()[1]
 tw=round(W*sx); th=max(1,H-ymin-top)
 tilt=(1 if mode in ('tired','confused') else 0)
 out=Image.new('RGBA',(W,H))
 cropped=im.crop((0,ymin,W,H)).resize((tw,th),N)
 left=(W-tw)//2+dx
 ystart=H-th
 out.paste(cropped,(left,ystart))
 # Center-position outputs for layer authors, with each socket following the exact resize map.
 sockets={name:[max(0,min(W-1,left+round(x*tw/W))),max(0,min(H-1,ystart+round((y-ymin)*th/(H-ymin)))),pose]
          for name,(x,y) in BASE[face].items()}
 if mode=='submerged':
  # Bubbles/splash are separate sprites. The body strip remains transparent while fully submerged.
  out=Image.new('RGBA',(W,H))
 return out,{'head':sockets['big_eye'],'sockets':sockets,'parts_visible':mode!='submerged',
             'eye_state':{'sleep':'closed','tired':'droopy','flash':'glow','confused':'crossed'}.get(mode,'open')}
def review(stills,name):
 ims=[]
 for face,im in stills:
  ims.append((face,im))
 board=Image.new('RGB',(max(830,len(ims)*206+34),190),'#201d2b')
 d=ImageDraw.Draw(board)
 f=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
 d.text((17,8),'TIDEBEAST / BODY ONLY / NO EYE, STAR OR TENTACLES BAKED',font=f,fill='#e9d7be')
 for i,(face,im) in enumerate(ims):
  x=15+i*206
  d.rectangle((x,30,x+199,163),fill='#35424b',outline='#4d6265')
  p=im.resize((192,128),N);board.paste(p,(x+4,33),p)
  d.text((x+10,167),face,font=f,fill='#e9d7be')
 board.save(D/name)
def build_keys():
 stills=[]
 for k in BASE:
  frame,_=cel(k,0,(1,0,0,'neutral',0))
  frame.save(D/f'tidebeast-key-{k}.png')
  stills.append((k.upper(),frame))
 review(stills,'tidebeast-keys-review.png')
if __name__=='__main__':build_keys()


LO=(1,0,0,'neutral',0)
def K(sx=1,top=0,dx=0,mode='neutral',pose=0):return (sx,top,dx,mode,pose)
def seq(*a):return [K(*b) for b in a]
idle=seq((),(.99,-2,0,'neutral',2),(1.02,1,0,'neutral',1),(1.01,0,0,'neutral',0))
walk=seq((.98,0,-2,'neutral',0),(1.04,2,-1,'neutral',1),(1.0,-1,1,'neutral',2),(.98,0,2,'neutral',0),(1.04,2,1,'neutral',1),(1,-1,-1,'neutral',2))
def mood(a,m):return [(s,t,x,m,p) for s,t,x,_,p in a]
A={
 'graze':('both',True,seq((1.03,5,0,'sleep',1),(1.05,7,0,'sleep',1),(1.04,6,0,'sleep',1),(1.02,4,0,'sleep',1))),
 'startled':('front',False,seq((1.03,5,0,'sleep',1),(.96,-4,0,'flash',2),(.94,-7,0,'flash',3),(1.06,3,0,'angry',1),())),
 'idle':('both',True,idle),
 'walk':('both',True,walk),
 'hurt':('front',False,seq((1.06,5,1,'flash',1),(.98,-1,-1,'tired',3))),
 'flinch':('front',False,seq((1.05,4,-2,'tired',1),(.96,-4,3,'confused',3),(.98,-1,-2,'confused',2),(1.02,2,0,'tired',1))),
 'stagger':('front',True,seq((1.03,5,-2,'confused',1),(1.01,2,0,'tired',3),(.98,-1,2,'confused',2),(1.04,4,0,'tired',1))),
 'phase-roar':('front',False,seq((1.02,3,0,'tired',1),(1.04,5,0,'angry',1),(.98,-4,0,'flash',2),(.96,-8,0,'flash',3),(.98,-3,1,'angry',2),(1.03,2,0,'angry',0))),
 'relocate':('right',True,mood(walk,'lookback')),
 'death':('front',False,seq((1.02,1,0,'angry',0),(1.07,6,0,'tired',1),(.98,-2,-1,'tired',3),(1.05,8,1,'confused',1),(1.07,13,-1,'sleep',1),(1.06,17,0,'sleep',1),(1.05,18,0,'sleep',1),(1.04,19,0,'sleep',1))),
 'enraged-idle':('both',True,seq((1,-3,0,'angry',2),(.98,-5,-1,'angry',3),(1.05,1,0,'flash',1),(1.02,-2,1,'angry',2))),
 'enraged-walk':('both',True,seq((.98,-3,-2,'angry',2),(1.06,3,-1,'angry',1),(.98,-4,1,'angry',2),(.97,-3,2,'angry',2),(1.06,3,1,'flash',1),(.98,-4,-1,'angry',2))),
 'exhausted-idle':('both',True,seq((1.04,5,0,'tired',1),(1.02,4,0,'tired',3),(1.06,7,0,'tired',1),(1.05,6,0,'sleep',1))),
 'exhausted-walk':('both',True,seq((1.02,4,-2,'tired',1),(1.04,6,-1,'tired',1),(1.01,5,0,'tired',3),(1.03,5,2,'tired',1),(1.06,7,1,'sleep',1),(1.03,6,0,'tired',1))),
 'tentacle-burst-windup':('both',False,seq((),(1.03,3,0,'neutral',1),(1.06,9,0,'neutral',1))),
 'tentacle-burst-hold':('both',True,seq((1.06,9,0,'tired',1),(1.05,8,0,'tired',1))),
 'tentacle-burst-strike':('both',False,seq((.98,-4,0,'angry',2),(.96,-2,0,'flash',2),(1.02,1,0,'angry',0))),
 'gaze-beam-windup':('both',False,seq((1.02,3,0,'neutral',1),(.99,-3,0,'angry',2),(.98,-6,0,'flash',2))),
 'gaze-beam-hold':('both',True,seq((.98,-7,0,'flash',2),(.99,-8,0,'flash',3))),
 'gaze-beam-strike':('both',False,seq((.98,-7,-2,'flash',2),(.99,-7,0,'flash',2),(.98,-6,2,'flash',2))),
 'ink-ring-windup':('both',False,seq((),(.97,1,0,'neutral',1),(.94,5,0,'sleep',1))),
 'ink-ring-hold':('both',True,seq((.94,5,-1,'sleep',1),(.95,6,1,'sleep',1))),
 'ink-ring-strike':('both',False,seq((1.06,3,0,'angry',1),(1.05,-3,0,'flash',2),(1.03,0,0,'angry',0))),
 'dive-windup':('both',False,seq((1,2,0,'neutral',1),(1.03,11,0,'sleep',1),(1.04,22,0,'sleep',1))),
 'dive-hold':('both',True,seq((1,30,0,'submerged',1),(1,31,0,'submerged',1))),
 'dive-strike':('both',False,seq((1.05,14,0,'sleep',1),(.98,-6,0,'flash',2),(1.03,0,0,'neutral',0))),
 'tentacle-sweep-windup':('both',False,seq((),(1.05,5,-1,'neutral',1),(.99,5,-2,'angry',1))),
 'tentacle-sweep-hold':('both',True,seq((1.01,6,-2,'angry',1),(.99,5,-1,'angry',1))),
 'tentacle-sweep-strike':('both',False,seq((1.03,-2,2,'angry',2),(1.05,4,2,'flash',1),(1.03,6,0,'tired',1))),
 'grab-windup':('both',False,seq((),(.98,-3,-1,'neutral',2),(.96,-5,-1,'angry',2))),
 'grab-hold':('both',True,seq((.97,-4,-1,'angry',2),(.98,-5,0,'angry',2))),
 'grab-strike':('both',False,seq((.95,-6,1,'flash',3),(1.03,1,2,'angry',0),(1.04,3,0,'angry',1))),
 'ink-wave-windup':('both',False,seq((),(1.02,6,0,'neutral',1),(1.05,11,0,'sleep',1))),
 'ink-wave-hold':('both',True,seq((1.05,11,0,'sleep',1),(1.06,12,0,'sleep',1))),
 'ink-wave-strike':('both',False,seq((1.06,10,0,'angry',1),(.98,-5,0,'flash',2),(1.03,1,0,'angry',0))),
 'stranded':('front',True,seq((1.06,10,-1,'confused',1),(1.02,5,1,'tired',3),(1.04,8,2,'confused',1),(1.07,11,0,'tired',1))),
 'confused':('front',True,seq((1.03,2,-2,'confused',1),(.99,-2,-1,'confused',2),(1.01,1,2,'confused',3),(.99,-1,0,'confused',2)))}
def timings(k,n,loop):
 if k=='startled':return [280,220,250,340,410]
 if k=='flinch':return [320,360,360,460]
 if k=='phase-roar':return [320,240,310,380,390,360]
 if k=='death':return [190,170,200,250,350,400,540,650]
 if 'hold' in k:return [410]*n
 if 'windup' in k:return [210,170,190][:n]
 if 'strike' in k:return [105,135,200][:n]
 if k=='hurt':return [100,180]
 if k=='relocate' or k=='enraged-walk':return [87]*n
 if 'walk' in k:return [135 if k=='walk' else 180]*n
 return [190,160,195,205][:n]
def build():
 meta={'name':'tidebeast','status':'body artwork only; use separate modular assets','cell':[W,H],'origin':[48,63],
       'palette':P,'neutral_sockets':BASE,'socket_coordinates':'top-left of cell; x,y,p (pose index 0–3); reflect x in engine for left',
       'part_native_origins':{'big_eye':[16,16],'sea_star':[8,8],'tentacle_upright':[8,43]},
       'draw_order':{'behind_body':['tentacle_upper_left','tentacle_upper_right'],'over_body':['tentacle_lower_left','tentacle_lower_right','big_eye','sea_star']},
       'left_mirror':{'source':'right','flip_x':True},'clips':{}}
 clips={}
 body_files=0
 for k,(facings,loop,beats) in A.items():
  for face in (('front','right') if facings=='both' else (facings,)):
   ims=[]; data=[]
   for f,params in enumerate(beats):
    im,record=cel(face,f,params)
    assert im.mode=='RGBA' and im.size==(W,H)
    alpha=set(im.getchannel('A').get_flattened_data())
    assert (alpha=={0} and not record['parts_visible']) or (alpha=={0,255} and im.getbbox()[3]==H)
    assert set(record['sockets'])==set(BASE[face])
    ims.append(im);data.append(record)
   assert len(set(im.tobytes() for im in ims))==len(ims) or k=='dive-hold',(k,face)
   side_suffix='-side' if face=='right' and facings=='both' else ''
   name=f'tidebeast-{k}{side_suffix}.png'
   # Sole side-only movement still uses the table's exact (unsuffixed) filename.
   atlas=Image.new('RGBA',(W*len(ims),H))
   for f,im in enumerate(ims):atlas.paste(im,(W*f,0))
   atlas.save(D/name);loaded=Image.open(D/name)
   assert loaded.size==atlas.size and loaded.tobytes()==atlas.tobytes()
   dur=timings(k,len(ims),loop);assert len(dur)==len(ims)
   meta['clips'][name]={'animation':k,'facing':'down' if face=='front' else 'right','frames':len(ims),
       'loop':loop,'frame_ms':dur,'size':list(atlas.size),'cels':data,'sha256':hashlib.sha256((D/name).read_bytes()).hexdigest()}
   clips[k,face]=ims,dur
 meta['body_strip_count']=len(meta['clips'])
 meta['body_cel_count']=sum(a['frames'] for a in meta['clips'].values())
 (D/'tidebeast-body-layout.json').write_text(json.dumps(meta,indent=2)+'\n')
 review([(k.replace('-',' ').upper(),clips[k,'front'][0][j]) for k,j in [('idle',0),('phase-roar',3),('stranded',3),('enraged-idle',1)]],
        'tidebeast-body-review.png')
 print('Validated',meta['body_strip_count'],'PNG body strips;',meta['body_cel_count'],'body cels.')
build()

