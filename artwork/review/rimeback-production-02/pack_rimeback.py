
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from statistics import median
import json, hashlib
from zipfile import ZipFile,ZIP_DEFLATED
P=Path(__file__).resolve().parent
ROOT=P.parents[2]
before=P.parent/'rimeback-production-01'
old=json.loads((before/'rimeback-manifest.json').read_text(encoding='utf-8-sig'))['strips']
active=ROOT/'src/StardewBaddies/assets/art/rimeback.json'
cfg=json.loads('\n'.join(s for s in active.read_text(encoding='utf-8-sig').splitlines() if not s.startswith('//')))
W,H,OX,OY=72,56,36,53
alpha='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'
C={c:i for i,c in enumerate(alpha)}
palette=[(0,0,0,0)]+[(*bytes.fromhex(x),255) for x in (P/'source/palette.txt').read_text().split()]
shape=json.loads((P/'source/ratios.json').read_text())
masters=P/'masters'; masters.mkdir(exist_ok=True)
stage=P/'runtime-preview'
out=stage/'artwork/exports';out.mkdir(parents=True,exist_ok=True)
def bank(n,nr=4):
    raw=''.join(x.read_text() for x in sorted((P/'intake').glob(n+'-*.rle')))
    d=bytearray()
    for i in range(0,len(raw),2):d.extend([C[raw[i]]]*(1+C[raw[i+1]]))
    S=448; T=112*nr
    assert len(d)==S*T,(n,len(d))
    im=Image.new('RGBA',(S,T)); im.putdata([palette[i] for i in d]);im.save(masters/(n+'.png'))
    a=im.getchannel('A').load();grid=[]
    for axis in (0,1):
        line=[sum((a[t,j] if axis==0 else a[j,t])>0 for j in range(T if axis==0 else S)) for t in range(S if axis==0 else T)]
        grid.append([0]+[min(range(x-13,x+14),key=lambda j:(line[j],abs(j-x))) for x in range(112,S if axis==0 else T,112)]+[S if axis==0 else T])
    x,y=grid; cells=[]
    if n=="defeat":y=[0,129,264,339,T]
    for j in range(nr):
        for k in range(4):
            q=im.crop((x[k],y[j],x[k+1],y[j+1]))
            b=q.getbbox()
            assert b,(n,j,k)
            q=q.crop(b)
            q=q.resize((max(1,round(q.width*shape[n])),q.height),Image.Resampling.NEAREST)
            cells.append(q)
    return cells
M={k:bank(k) for k in ('motion','ice','charge','shake','states','defeat','rewards')}
NORMAL={'motion':list(range(8)),'ice':[0,1,5,6,7,8,9,13,14,15],'charge':[0,1,2,8,9,10],'shake':[0,1,2,8,9,10],'states':[2,3,4,5,8,9,10,14,15],'defeat':[0,1,2,3]}
N={}
for n,ref in NORMAL.items():
    nposes=8 if n=='defeat' else 16
    frames=M[n][:nposes]
    qscale=max(median(M[n][j].width for j in ref)/52,max(z.width for z in frames)/66,max(z.height for z in frames)/48)
    N[n]=[]
    for z in frames:
        k=z.resize((max(1,round(z.width/qscale)),max(1,round(z.height/qscale))),Image.Resampling.NEAREST)
        c=Image.new('RGBA',(W,H));c.paste(k,(OX-k.width//2,OY-k.height))
        assert c.getbbox() and c.getbbox()[0]>0 and c.getbbox()[2]<W
        N[n].append(c)
def fit(t,size,render=None,ground=False):
    sw,sh=size; w,h=render or (sw-2,sh-2)
    step=min(w/t.width,h/t.height)
    c=t.resize((max(1,round(t.width*step)),max(1,round(t.height*step))),Image.Resampling.NEAREST)
    im=Image.new('RGBA',size);im.paste(c,((sw-c.width)//2,sh-2-c.height if ground else (sh-c.height)//2))
    assert im.getbbox()
    return im
S={}
def set_(k,seq):S['rimeback-'+k]=seq
for k,lo in [('idle',0),('idle-side',4),('move',8),('move-side',12)]:set_(k,N['motion'][lo:lo+4])
for k,lo,hi in [('sleep',0,2),('wake',2,6),('hurt',6,8),('recovery',8,11),('stagger',11,14)]:set_(k,N['states'][lo:hi])
set_('phase-roar',N['states'][14:16]+N['defeat'][:2])
set_('death',N['defeat'][2:8])
for n,name in [('ice','ice-ring'),('charge','charge'),('shake','back-shake')]:
    for o,f in [(0,''),(8,'-side')]:
        for k,a,b in [('windup',0,3),('hold',3,5),('strike',5,8)]:set_(name+'-'+k+f,N[n][o+a:o+b])
F=bank('vfx',3)
set_('ice-ring',[fit(t,(80,80),(74,48)) for t in F[8:12]])
set_('frost-trail',[fit(t,(16,16),(14,10),True) for t in M['defeat'][12:15]])
R=M['rewards']
S['ice-shard']=[fit(t,(16,16)) for t in F[0:4]]
S['ice-shard-shatter']=[fit(t,(16,16)) for t in F[4:7]]
for n,t,sz in [('trophy-rimeback',R[7],(16,16)),('weapon-rimefang-dagger',R[8],(16,16)),('boots-snowpaw-boots',R[9],(16,16)),('wall-trophy-rimeback',R[10],(32,32))]:S[n]=[fit(t,sz)]
hood=Image.new('RGBA',(20,80))
for i,t in enumerate(R[11:15]):hood.paste(fit(t,(20,20),(18,17)),(0,20*i))
S['hat-rimeback-earmuff-hood']=[hood]
assert set(S)==set(old)
MF={}
for n, frames in S.items():
    w,h=frames[0].size
    m=old[n]
    assert len(frames)==m['frames'],n
    assert all(z.size==(w,h) and z.getbbox() for z in frames),n
    assert len({z.tobytes() for z in frames})==len(frames),n
    canvas=Image.new('RGBA',(w*len(frames),h))
    for i,z in enumerate(frames):canvas.paste(z,(w*i,0))
    path=out/(n+'.png');canvas.save(path)
    with Image.open(path) as test: assert test.tobytes()==canvas.tobytes()
    MF[n]={'cell':[w,h],'frames':len(frames),'frame_ms':m['frame_ms'],'loop':m['loop'],'sha256':hashlib.sha256(path.read_bytes()).hexdigest()}
    if [w,h]==[W,H]:MF[n]['origin']=[OX,OY]
for k,v in cfg['Strips'].items():
    n=v['File']; m=MF[n]
    assert v.get('Start',0)+len(v['FrameMs'])<=m['frames'],k
    if 'origin' in m: v.update(FrameWidth=W,FrameHeight=H,AnchorX=OX,AnchorY=OY)
    assert m['cell']==[v['FrameWidth'],v['FrameHeight']],k
config=stage/'src/StardewBaddies/assets/art/rimeback.json';config.parent.mkdir(parents=True,exist_ok=True)
config.write_text('// Rimeback Floor 40 review candidate; advance with production manifest.\n'+json.dumps(cfg,indent=2)+'\n',encoding='utf8')
(P/'production-manifest.json').write_text(json.dumps(MF,indent=2),encoding='utf8')
def f(n,b=False):return ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',n)
def lab(d,xy,t,n=16,b=False):d.text(xy,t,font=f(n,b),fill='#eef0f4' if b else '#b5d0df')
def show(im,img,x,y,z):
    c=img.resize((img.width*z,img.height*z),Image.Resampling.NEAREST);im.paste(c,(x,y),c)
check=Image.new('RGB',(1296,90+((len(S)+2)//3)*142),'#18242c');d=ImageDraw.Draw(check)
lab(d,(22,17),'Floor 40 | Rimeback complete frame review',34,True)
for i,(n,seq) in enumerate(S.items()):
    x=16+(i%3)*430;y=75+(i//3)*142
    d.rounded_rectangle((x,y,x+414,y+133),radius=9,fill='#253640')
    lab(d,(x+9,y+4),n,15,True)
    for j,c in enumerate(seq):
        if c.height==80 and c.width==80: c=c.resize((64,64),Image.Resampling.NEAREST)
        show(check,c,x+5+j*(c.width+4),y+25,1)
check.save(P/'Rimeback-Full-Frame-Check.png')
dur=[];dg=[]
seq=[('Lumbering trot',['move-side','move']),('Stomp and ice ring',['ice-ring-windup-side','ice-ring-hold-side','ice-ring-strike-side']),('Belly slide',['charge-windup-side','charge-hold-side','charge-strike-side']),('Back shake',['back-shake-windup-side','back-shake-hold-side','back-shake-strike-side']),('Sneeze and tumble',['death'])]
for label, sections in seq:
    for n in sections:
        k='rimeback-'+n
        for ix,c in enumerate(S[k]):
            b=Image.new('RGB',(690,370),'#17252e');d=ImageDraw.Draw(b)
            lab(d,(22,14),'Floor 40 | Rimeback',36,True)
            lab(d,(23,58),'Fresh full-body drawings / native size at 4x',17)
            d.rounded_rectangle((22,98,668,342),radius=14,fill='#293b46')
            for x in range(45,651,64):d.line((x,310,x,324),fill='#3c5360')
            d.line((44,324,644,324),fill='#4c6772')
            show(b,c,201,112,4);lab(d,(42,116),label,20,True)
            dg.append(b);dur.append(MF[k]['frame_ms'][ix])
gif=P/'Rimeback-Redraw.gif';dg[0].save(gif,save_all=True,append_images=dg[1:],duration=dur,loop=0,optimize=True)
with Image.open(gif) as t: assert t.n_frames==len(dg)
archive=P/'Rimeback-Floor40-Redraw-Candidate.zip'
with ZipFile(archive,'w',ZIP_DEFLATED) as z:
    for k in stage.rglob('*'):
        if k.is_file():z.write(k,k.relative_to(stage).as_posix())
    for k in [P/'production-manifest.json',P/'Rimeback-Full-Frame-Check.png']:
        z.write(k,k.name)
with ZipFile(archive) as z:
    assert z.testzip() is None
    assert all(hashlib.sha256(z.read('artwork/exports/'+n+'.png')).hexdigest()==MF[n]['sha256'] for n in S)
print('front visible',S['rimeback-idle'][0].getbbox(),'side visible',S['rimeback-idle-side'][0].getbbox())
print(len(MF),'assets',sum(x['frames'] for x in MF.values()),'strip cels; verified',len(cfg['Strips']),'runtime entries')

