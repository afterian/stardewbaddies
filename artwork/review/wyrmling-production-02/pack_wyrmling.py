from pathlib import Path
from collections import Counter, deque
from statistics import median
from PIL import Image,ImageDraw,ImageFont
import sys, json, hashlib, math
from zipfile import ZipFile,ZIP_DEFLATED
P=Path(__file__).resolve().parent; R=P.parents[2]
EXPORT=P/'runtime-preview/artwork/exports'; EXPORT.mkdir(parents=True,exist_ok=True)
MASTER=P/'masters'; MASTER.mkdir(exist_ok=True)
cfgsrc=R/'src/StardewBaddies/assets/art/wyrmling.json'
cfg=json.loads('\n'.join(l for l in cfgsrc.read_text(encoding='utf-8-sig').splitlines() if not l.startswith('//')))
previous=P.parent/'wyrmling-production-01'
old=json.loads((previous/'wyrmling-verified-art-manifest.json').read_text())['assets']
old_timing=json.loads((previous/'wyrmling-animation-manifest.json').read_text())
runtimeby={v['File']+'.png':v for v in cfg['Strips'].values()}
pal=[(0,0,0,0)]+[(*bytes.fromhex(x),255) for x in (P/'palette.txt').read_text().split()]
codes={v:i for i,v in enumerate('ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/')}
NEAR=Image.Resampling.NEAREST
W,H,A,B=76,64,38,59
sources={}
def bbs(im):return im.getbbox()
def bound(im):
  a=bbs(im)
  return (a[2]-a[0],a[3]-a[1]) if a else (0,0)
def clean(im,cutoff):
  im=im.crop(bbs(im)); w,h=im.size; p=im.load()
  points={(x,y) for y in range(h) for x in range(w) if p[x,y][3]}
  while points:
    p0=points.pop(); seen=[p0]; q=deque([p0])
    while q:
      x,y=q.popleft()
      for xy in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
        if xy in points: points.remove(xy);seen.append(xy);q.append(xy)
    if len(seen)<=cutoff:
      for x,y in seen:p[x,y]=(0,0,0,0)
  return im.crop(im.getbbox())
def decode(name):
  data=''.join(q.read_text() for q in sorted((P/'intake').glob(name+'-*.rle')))
  a=bytearray()
  for i in range(0,len(data),2):a.extend([codes[data[i]]]*(1+codes[data[i+1]]))
  meta=json.loads((P/'intake'/f'{name}.json').read_text()); aspect=meta['source_w']/meta['source_h']
  S=meta['unit']*4; assert len(a)==S*S,(name,len(a))
  im=Image.new('RGBA',(S,S));im.putdata([pal[x] for x in a]);im.save(MASTER/f'{name}-coarse-master.png')
  al=im.getchannel('A')
  px=al.load(); histx=[sum(px[x,y]>0 for y in range(S)) for x in range(S)]
  histy=[sum(px[x,y]>0 for x in range(S)) for y in range(S)]
  def cuts(hist):
    u=S//4
    return [0]+[min(range(i*u-u//6,i*u+u//6+1),key=lambda j:(hist[j],abs(j-i*u))) for i in range(1,4)]+[S]
  X,Y=map(cuts,[histx,histy])
  if 'cuts' in meta: X,Y=meta['cuts']
  print(name,'grid',X,Y,'aspect',aspect)
  out=[]
  for y in range(4):
    for x in range(4):
      q=im.crop((X[x],Y[y],X[x+1],Y[y+1]))
      if q.getbbox():q=clean(q,4)
      if q.getbbox():q=q.resize((max(1,round(q.width*aspect)),q.height),NEAR)
      out.append(q)
  sources[name]=out
  return out
def centered(im,step,lift=0):
  assert im.getbbox()
  w,h=im.size;p=im.load();q=Image.new('RGBA',(W,H));r=q.load()
  for y in range(H):
    for x in range(W):
      mx=(w-1)/2+(x-A+.5)*step;my=h-.5+(y-(B-1.2)+lift)*step
      hit=[]
      for dx,dy in [(0,0),(-.29,-.29),(.29,-.29),(-.29,.29),(.29,.29)]:
        u,v=round(mx+dx*step),round(my+dy*step)
        if 0<=u<w and 0<=v<h and p[u,v][3]:hit.append(p[u,v])
      if len(hit)>=3:r[x,y]=Counter(hit).most_common(1)[0][0]
  assert q.getbbox(), im.size
  return q
def bodies(name,ref,target,count=16,lifts=None):
  poses=sources[name]; take=poses[:count]; assert all(x.getbbox() for x in take),[i for i,x in enumerate(take) if not x.getbbox()]
  step=max(median([poses[i].height for i in ref])/target,max(x.width for x in take)/(W-6),max(x.height for x in take)/(B-4))
  q=[centered(p,step,(lifts or {}).get(i,0)) for i,p in enumerate(take)]
  print(name,'step',round(step,3),'bounds',[bound(x) for x in q])
  return q
def glyph(im,size,fit=None,anchor='center',dim=None):
  w,h=size; mw,mh=fit or (w-2,h-2)
  f=min(mw/im.width,mh/im.height)
  x=im.resize(tuple(max(1,round(s*f)) for s in im.size),NEAR)
  if dim: x.putalpha(x.getchannel('A').point(lambda v:round(v*dim)))
  dst=Image.new('RGBA',size)
  if anchor=='mouth':
    # Lock the few left-most ignition pixels to the cast mouth origin.
    ax=x.width*.13; al=x.getchannel('A').crop((0,0,max(1,round(ax)),x.height)); bb=al.getbbox()
    oy=(bb[1]+bb[3])//2 if bb else x.height//2
    dst.paste(x,(0,h//2-oy))
  elif anchor=='ground':dst.paste(x,((w-x.width)//2,max(0,min(h-x.height,34-x.height))))
  else:dst.paste(x,((w-x.width)//2,(h-x.height)//2))
  assert dst.getbbox()
  return dst
def label(d,x,y,s,sz=18,b=False):
  f=ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',sz)
  d.text((x,y),s,font=f,fill='#fff1cf' if b else '#dbcfc5')
def paste(q,im,x,y,z=4):
  o=im.resize((im.width*z,im.height*z),NEAR);q.paste(o,(x,y),o)
def page():
  q=Image.new('RGB',(790,432),'#292633');d=ImageDraw.Draw(q)
  label(d,22,13,'Floor 100 | Magma Wyrmling',37,True)
  label(d,22,64,'Fresh animation | native sprite cels at 4x',17)
  for x in (22,408):
    d.rounded_rectangle((x,100,x+360,409),radius=12,fill='#3b3340')
    for g in range(x+18,x+350,64):d.line((g,350,g,365),fill='#625666')
    d.line((x+18,365,x+344,365),fill='#695a67')
  return q,d
def scales(m):
  q,d=page()
  paste(q,m[0],48,365-B*4)
  paste(q,m[4],436,365-B*4)
  for x,text in [(42,'Front | %s x %s opaque px'%bound(m[0])),(427,'Right | %s x %s opaque px'%bound(m[4]))]:
    label(d,x,375,text,17,True)
  d.line((354,365,354,365-108),fill='#eea76b',width=2)
  d.line((339,257,363,257),fill='#eea76b',width=2)
  ref=P.parent/'rootmother-scale-v03/Rootmother-Farmer-Scale-Review.png'
  if ref.is_file():
    with Image.open(ref) as rr:
      farmer=rr.convert('RGBA').crop((115,175,157,283))
      bg=rr.convert('RGBA').getpixel((110,180))
      farmer.putdata([(0,0,0,0) if v==bg else v for v in farmer.get_flattened_data()])
      q.paste(farmer,(328,257),farmer)
  label(d,44,120,'Installed farmer reference = 27 px high',15)
  q.save(P/'Wyrmling-Farmer-Scale.png')
def motion(front,side,name,caption=None):
  ims=[];dur=[]
  for n in range(max(len(front),len(side))):
    q,d=page()
    for x,rows in [(48,front),(436,side)]:paste(q,rows[n%len(rows)],x,365-B*4)
    label(d,43,374,'Front',17,True);label(d,430,374,'Right profile',17,True)
    if caption:label(d,108,373,caption(n),15);label(d,553,373,caption(n),15)
    ims.append(q);dur.append(210 if n in [0,len(front)-1] else 135)
  p=P/f'{name}.gif';ims[0].save(p,append_images=ims[1:],save_all=True,loop=0,duration=dur,optimize=True)
  with Image.open(p) as im:assert im.n_frames==len(ims)
  ims[-2].save(P/f'{name}-First.png')
def subset():
  m=decode('motion'); m=bodies('motion',[0,1,2,3,4,5,6,7],41)
  scales(m)
  a=decode('breath'); a=bodies('breath',[0,1,2,3,4,8,9,10,11,12],42)
  motion(a[:8],a[8:],'Wyrmling-Breath-Study',lambda n:['brace','belly heats','rear','full cheeks','hold','hinge','exhale','settle'][n])
  return m,a
if '--preview' in sys.argv: subset();raise SystemExit
m,a=subset()
for k in ['stateA','stateB','tails','flight','fx']:decode(k)
s=bodies('stateA',[3,4,5,12,13,14,15],41)
z=bodies('stateB',[0,1,2,3],42,8)
t=bodies('tails',[0,1,4,5,8,9,12,13],41)
g=bodies('flight',[0,3,4,6,9,10],41,12,{1:3,2:7,7:3,8:7})
rawB=sources['stateB'];rf=sources['fx'];rg=sources['flight']
files={}
def add(short,q):files['wyrmling-'+short+'.png']=q
for n,i in [('idle',0),('idle-side',4),('move',8),('move-side',12)]:add(n,m[i:i+4])
for n,i,j in [('sleep',0,2),('wake',2,6),('hurt',6,8),('recovery',8,11),('stagger',11,14)]:add(n,s[i:j])
add('phase-roar',s[14:16]+z[:2]);add('death',z[2:8])
for name,group in [('breath-cone',a),('tail-sweep',t)]:
  for x,sfx in [(0,''),(8,'-side')]:
    for what,first,last in [('windup',0,3),('hold',3,5),('strike',5,8)]:
      add(f'{name}-{what}{sfx}',group[x+first:x+last])
for x,sfx in [(0,''),(6,'-side')]:
  add('fly-land-windup'+sfx,g[x:x+3]); add('fly-land-strike'+sfx,g[x+3:x+6])
  add('fly-land-hold'+sfx,[Image.new('RGBA',(W,H)) for _ in range(2)])
add('breath-cone',[glyph(q,(64,48),fit=(w,h),anchor='mouth') for q,(w,h) in zip(rg[14:16]+rf[:2],[(35,26),(51,39),(63,46),(53,32)])])
add('tail-arc',[glyph(q,(64,32),fit=(w,h)) for q,(w,h) in zip(rf[2:5],[(51,21),(59,26),(57,20)])])
add('land-burst',[glyph(q,(64,64),fit=(w,h),anchor='ground') for q,(w,h) in zip(rf[5:9],[(32,20),(51,27),(60,28),(55,18)])])
add('landing-shadow',[glyph(q,(48,24),fit=(w,17),dim=.59) for q,w in zip(rg[12:14],[43,37])])
for name,idx in [('trophy-wyrmling.png',8),('weapon-wyrmfang-glaive.png',9),('boots-drakescale-boots.png',10),('wall-trophy-wyrmling.png',15)]:
  files[name]=[glyph(rawB[idx],tuple(old[name]['cell']))]
files['hat-wyrmling-horns.png']=[glyph(q,(20,20),fit=(18,15)) for q in rawB[11:15]]
assert set(files)==set(old),(set(old)-set(files),set(files)-set(old))
manifest={}
for name,cels in files.items():
  cw,ch=cels[0].size;N=len(cels); hidden='fly-land-hold' in name
  assert old[name]['frames']==N,(name,N)
  assert (hidden and all(not i.getbbox() for i in cels)) or (not hidden and all(i.getbbox() for i in cels)),name
  if not hidden:assert len({i.tobytes() for i in cels})==N,(name,'duplicates')
  if (cw,ch)==(W,H) and not hidden:assert all(0<x.getbbox()[0]<x.getbbox()[2]<W and 0<x.getbbox()[1]<x.getbbox()[3]<H for x in cels),name
  hat=name.startswith('hat-')
  packed=Image.new('RGBA',(cw,ch*N) if hat else (cw*N,ch))
  for i,q in enumerate(cels):packed.paste(q,(0,i*ch) if hat else (i*cw,0))
  p=EXPORT/name;packed.save(p);cur=runtimeby.get(name)
  with Image.open(p) as read: assert read.tobytes()==packed.tobytes()
  v={'cell':[cw,ch],'frames':N,'layout':'vertical' if hat else 'horizontal','sha256':hashlib.sha256(p.read_bytes()).hexdigest()}
  if cur: 
    assert len(cur['FrameMs'])==N,(name,cur['FrameMs'],N)
    v.update(frame_ms=cur['FrameMs'],loop=cur['Loop'],origin=[A,B] if (cw,ch)==(W,H) else [cur['AnchorX'],cur['AnchorY']])
  manifest[name]=v
for key,val in cfg['Strips'].items():
  if files[val['File']+'.png'][0].size==(W,H):val.update(FrameWidth=W,FrameHeight=H,AnchorX=A,AnchorY=B)
assert cfg['Attacks']['fly-land']['AirStrip']=='landing-shadow'
p=P/'runtime-preview/src/StardewBaddies/assets/art';p.mkdir(parents=True,exist_ok=True)
(p/'wyrmling.json').write_text('// Floor 100 candidate: runtime timing unchanged.\n'+json.dumps(cfg,indent=2)+'\n')
(P/'production-manifest.json').write_text(json.dumps(manifest,indent=2)+'\n')
q=Image.new('RGB',(1050,90+((len(files)+2)//3)*146),'#292633'); d=ImageDraw.Draw(q)
label(d,21,12,'Magma Wyrmling | every frame',37,True)
label(d,21,61,'New body, effects, and rewards | disconnected sources kept separately',17)
for j,(name,seq) in enumerate(files.items()):
  x=18+j%3*345;y=88+j//3*146
  d.rounded_rectangle((x,y,x+330,y+138),radius=7,fill='#3b3340')
  label(d,x+7,y+6,name.replace('wyrmling-','').removesuffix('.png'),16,True)
  for i,cel in enumerate(seq):paste(q,cel,x+3+(i%4)*79,y+32+i//4*51,1)
q.save(P/'Wyrmling-Full-Frame-Check.png')
imz=[];tm=[]
for title,pref,names in [('Waddle','move',['']),('Breath','breath-cone-',['windup','hold','strike']),('Tail sweep','tail-sweep-',['windup','hold','strike']),('Takeoff and land','fly-land-',['windup','hold','strike']),('Defeat','death',[''])]:
  for sfx in names:
    name='wyrmling-'+pref+sfx
    seq=files[name+'.png']; sides=files.get(name+'-side.png',seq);count=len(seq)
    for i,(front,side) in enumerate(zip(seq,sides)):
      q,d=page()
      for x,qf in [(48,front),(436,side)]:
        if not qf.getbbox():
          paste(q,files['wyrmling-landing-shadow.png'][i],x+(W-48)*2,365-16*4)
        else:paste(q,qf,x,365-B*4)
      label(d,42,376,title+' | '+sfx,16,True);label(d,428,376,'Matching motion at right',16,True)
      imz.append(q);tm.append(manifest[name+'.png']['frame_ms'][i])
imz[0].save(P/'Magma-Wyrmling-Full-Redraw.gif',save_all=True,append_images=imz[1:],duration=tm,loop=0,optimize=True)
with Image.open(P/'Magma-Wyrmling-Full-Redraw.gif') as f:print('Review GIF',f.n_frames)
review='''# Magma Wyrmling floor 100 redraw, V02

Isolated candidate on E:, with no live art, config, hitbox or encounter changes. Concept-locked red drake, ivory horn silhouette, tiny bat wings, chubby gilt belly and arrow-tail. New ImageGen full-body sequences and separate FX/loot boards. Native body canvas 76x64, pivot (38,59), game zoom 4x. See farmer scale reference (27 px); encounter timing from actual runtime JSON and facing mappings preserved.

Fly-land body holds remain intentionally transparent; visible separate landing-shadow unchanged in timing. Cast flame is isolated, pointed right with start at x=0, mouth y=24. Tail arc and land burst remain separate runtime FX and use original origins. Hat pack uses vertical down/right/left/up. Review previews are not in-game proof.
'''
(P/'REVIEW.md').write_text(review)
pack=P/'Magma-Wyrmling-Floor100-Redraw-Candidate.zip'
with ZipFile(pack,'w',ZIP_DEFLATED) as out:
  for f in (P/'runtime-preview').rglob('*'):
    if f.is_file():out.write(f,f.relative_to(P/'runtime-preview').as_posix())
  for f in ['production-manifest.json','REVIEW.md','Wyrmling-Farmer-Scale.png','Wyrmling-Full-Frame-Check.png']:
    out.write(P/f,f)
with ZipFile(pack) as q:
  assert q.testzip() is None and all(hashlib.sha256(q.read('artwork/exports/'+n)).hexdigest()==a['sha256'] for n,a in manifest.items())
print(len(files),'textures',sum(len(q) for q in files.values()),'cels',len(cfg['Strips']),'runtime entries')

