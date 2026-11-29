from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import json,hashlib,zipfile,sys,re
P=Path(__file__).parent; R=P.parents[2]; ST=P/'runtime-preview'; O=ST/'artwork/exports'; O.mkdir(parents=True,exist_ok=True)
def load(p):return json.loads('\n'.join(x for x in p.read_text(encoding='utf-8-sig').splitlines() if not x.lstrip().startswith('//')))
orig=load(P.parent/'deepheart-production-01/deepheart-verified-art-manifest.json')['assets']
cfg=load(R/'src/StardewBaddies/assets/art/deepheart.json')
chars='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'
pal=[(0,0,0,0)]+[(*bytes.fromhex(x),255) for x in (P/'palette.txt').read_text().split()]
def board(k):
 n,m,aspect=json.loads((P/(k+'.json')).read_text()); U=112
 a=bytearray()
 t=''.join(x.read_text() for x in sorted(P.glob(k+'-*.rle')))
 for i in range(0,len(t),2):a.extend([chars.index(t[i])]*(chars.index(t[i+1])+1))
 assert len(a)==n*m*U*U
 im=Image.new('RGBA',(m*U,n*U));im.putdata([pal[x] for x in a]);im.save(P/(k+'-master.png'))
 mask=im.getchannel('A')
 def cuts(n,s):return [0]+[min(range(i*U-12,i*U+13),key=lambda j:(s(j),abs(j-i*U))) for i in range(1,n)]+[n*U]
 xs=cuts(m,lambda j:sum(mask.crop((j,0,j+1,n*U)).get_flattened_data()));ys=cuts(n,lambda j:sum(mask.crop((0,j,m*U,j+1)).get_flattened_data()))
 out=[]
 for y in range(n):
  for x in range(m):
   q=im.crop((xs[x],ys[y],xs[x+1],ys[y+1]));b=q.getbbox()
   if not b:out.append(None);continue
   q=q.crop(b);q=q.resize((max(1,round(q.width*aspect)),q.height),Image.Resampling.NEAREST);out.append(q)
 return out
def register(q,w,h,z=None,base=None):
 assert q is not None
 z=z or max(q.width/(w-4),q.height/(h-4)); iw=max(1,round(q.width/z));ih=max(1,round(q.height/z)); assert iw<w and ih<h
 q=q.resize((iw,ih),Image.Resampling.NEAREST); o=Image.new('RGBA',(w,h)); o.paste(q,((w-iw)//2,(base-ih) if base else (h-ih)//2));return o
if '--preview' in sys.argv:
 a=board('A')
 b=Image.new('RGB',(720,395),'#241c31');d=ImageDraw.Draw(b);d.text((18,12),'Floor 120 | Deep Heart: scale and idle study',font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',30),fill='#fff2dc')
 d.line((25,347,695,347),fill='#72566d')
 d.rectangle((68,347-108,87,346),outline='#e7bc97',width=2);d.text((25,360),'Farmer height guide: 27px',fill='#fff2dc')
 for j,i in enumerate([0,4]):
  z=register(a[i],80,88,max(a[i].height/62,a[i].width/68),76);z=z.resize((320,352),Image.Resampling.NEAREST);b.paste(z,(115+j*275,43),z)
 b.save(P/'Deep-Heart-First-Review.png');sys.exit()
a={k:board(k) for k in 'ABCDEFGHI'}
M={}
def add(n,k,lo,c):M['deepheart-'+n+'.png']=(k,lo,c)
for n,i in [('idle',0),('idle-side',4),('move',8),('move-side',12)]:add(n,'A',i,4)
for n,i,c in [('sleep',0,2),('wake',2,4),('hurt',6,2),('recovery',8,3),('stagger',11,3)]:add(n,'B',i,c)
M['deepheart-phase-roar.png']=('BC',0,4);a['BC']=a['B'][14:]+a['C'][:2]
add('death','C',2,6)
for k,offset,name,side in [('C',8,'pulse',''),('D',0,'pulse','-side'),('D',8,'echo',''),('E',0,'echo','-side')]:
 for beat,i,c in [('windup',0,3),('hold',3,2),('strike',5,3)]:add(name+'-'+beat+side,k,offset+i,c)
for x,n in enumerate('mudmaw rootmother rustvow rimeback glasswing choir grindstone cindershell embertwins wyrmling warden'.split()):
 add('echo-'+n,'GHI'[x//4],(x%4)*3,3)
M.update({'deepheart-pulse-ring.png':('E',8,4),'crystal-shard-move.png':('E',12,4),'crystal-shard-poof.png':('F',0,4),'trophy-deepheart.png':('F',4,1),'weapon-heartroot-blade.png':('F',5,1),'boots-heartroot-boots.png':('F',6,1),'wall-trophy-deepheart.png':('F',7,1),'hat-crystal-circlet.png':('F',8,4)})
assert set(M)==set(orig)
m={}; cell={}
from statistics import median
step={k:max(median(q.height for q in a[k][:8])/62,max(q.width/74 for q in a[k][:8]),max(q.height/77 for q in a[k][:8])) for k in 'ABCDE' if all(a[k][:8])}
step['BC']=max(step['B'],step['C'])
for name,(k,i,c) in M.items():
 seq=a[k][i:i+c];assert len(seq)==c and all(seq),name
 old=orig[name]; w,h=old['cell']; body=old['file'].startswith('body/') or old['file'].startswith('echo/')
 if body:w,h=80,88
 if body:
  z=max(step.get(k,0),max(q.width/74 for q in seq),max(q.height/75 for q in seq))
  if k in 'GHI':z=max(z,median(q.height for q in seq)/61)
 else:z=None
 if name=='deepheart-pulse-ring.png':
  maxw=max(q.width for q in seq);z=maxw/88
  seq=[register(q,w,h,max(z,q.height/90)) for q in seq]
 else:seq=[register(q,w,h,z,76 if body else None) for q in seq]
 vert=name.startswith('hat-'); out=Image.new('RGBA',(w,h*c) if vert else (w*c,h))
 for j,q in enumerate(seq):out.paste(q,(0,h*j) if vert else (w*j,0))
 assert len({q.tobytes() for q in seq})==c,name
 out.save(O/name);cell[name]=seq
 m[name]={'cell':[w,h],'frames':c,'sha256':hashlib.sha256((O/name).read_bytes()).hexdigest(),'origin':[40,80] if body else None}
for n,s in cfg['Strips'].items():
 name=s['File']+'.png'
 if name not in m:continue
 w,h=m[name]['cell']
 assert s.get('Start',0)+len(s['FrameMs'])<=m[name]['frames']
 if m[name]['origin']:
  s.update(FrameWidth=w,FrameHeight=h,AnchorX=40,AnchorY=80)
 assert [s['FrameWidth'],s['FrameHeight']]==[w,h]
dst=ST/'src/StardewBaddies/assets/art';dst.mkdir(parents=True,exist_ok=True);(dst/'deepheart.json').write_text(json.dumps(cfg,indent=2))
(P/'production-manifest.json').write_text(json.dumps(m,indent=2))
frames=[]
for n in ['idle','idle-side','pulse-windup','pulse-strike','echo-mudmaw','echo-rootmother','echo-rustvow','echo-rimeback','echo-glasswing','echo-choir','echo-grindstone','echo-cindershell','echo-embertwins','echo-wyrmling','echo-warden','death']:
 for q in cell['deepheart-'+n+'.png']:
  b=Image.new('RGB',(518,420),'#2a2034');d=ImageDraw.Draw(b);d.text((18,10),'Floor 120 | Deep Heart',font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',28),fill='#fff2df');d.text((19,50),n.replace('-',' ').title(),fill='#dcc5df');q=q.resize((q.width*4,q.height*4),Image.Resampling.NEAREST);b.paste(q,((518-q.width)//2,61),q);frames.append(b)
gif=P/'Deep-Heart-Floor120-Redraw.gif';frames[0].save(gif,save_all=True,append_images=frames[1:],duration=155,loop=0)
contact=Image.new('RGB',(900,((len(cell)+3)//4)*135),'#241c31');d=ImageDraw.Draw(contact)
for j,(name,seq) in enumerate(cell.items()):
 x=j%4*225;y=j//4*135
 d.text((x+5,y+4),name.replace('deepheart-','').replace('.png',''),fill='#fff2df')
 for t,q in enumerate(seq): contact.paste(q.resize((q.width//2,q.height//2),Image.Resampling.NEAREST),(x+(t%5)*42,y+20+(t//5)*50),q.resize((q.width//2,q.height//2),Image.Resampling.NEAREST))
contact.save(P/'Deep-Heart-Floor120-Frame-Check.png')
with zipfile.ZipFile(P/'Deep-Heart-Floor120-Redraw-Candidate.zip','w',zipfile.ZIP_DEFLATED) as z:
 for f in ST.rglob('*'):
  if f.is_file():z.write(f,f.relative_to(ST))
 for n in ['production-manifest.json','HANDOFF.md']:z.write(P/n,n)
print(len(m),sum(x['frames'] for x in m.values()),cell['deepheart-idle.png'][0].getbbox())

