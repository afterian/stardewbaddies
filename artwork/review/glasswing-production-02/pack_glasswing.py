from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from collections import Counter,deque
from statistics import median
from zipfile import ZipFile,ZIP_DEFLATED
from math import sin,cos,pi
import json,hashlib,random
P=Path(__file__).resolve().parent
R=P.parents[2]
M=P/'masters';M.mkdir(exist_ok=True)
S=P/'runtime-preview'
O=S/'artwork/exports';O.mkdir(exist_ok=True,parents=True)
cfg_path=R/'src/StardewBaddies/assets/art/glasswing.json'
def cfgread(p):return json.loads('\n'.join(x for x in p.read_text('utf-8-sig').splitlines() if not x.lstrip().startswith('//')))
cfg=cfgread(cfg_path)
old=json.loads((P.parent/'glasswing-production-01/glasswing-verified-art-manifest.json').read_text('utf-8-sig'))['assets']
sizes=json.loads((P/'source-sizes.json').read_text('utf8'))
pal=[(0,0,0,0)]+[(*bytes.fromhex(h),255) for h in (P/'palette.txt').read_text('ascii').split()]
chars={c:i for i,c in enumerate('ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/')}
def load(k,nr=4):
    parts=sorted((P/'intake').glob(k+'-*.rle'));assert parts,k
    s=''.join(x.read_text('ascii') for x in parts); buf=bytearray()
    for j in range(0,len(s),2):buf.extend([chars[s[j]]]*(chars[s[j+1]]+1))
    H=112*nr; assert len(buf)==448*H,(k,len(buf))
    im=Image.new('RGBA',(448,H));im.putdata([pal[c] for c in buf]);im.save(M/(k+'.png'))
    A=im.getchannel('A').load()
    xcol=[sum(A[x,y]>0 for y in range(H)) for x in range(448)]
    yrow=[sum(A[x,y]>0 for x in range(448)) for y in range(H)]
    def bounds(v):return [0]+[min(range(i-18,i+19),key=lambda j:(v[j],abs(i-j))) for i in range(112,len(v),112)]+[len(v)]
    X,Y=bounds(xcol),bounds(yrow)
    w,h=sizes.get(k,(1774,887)); aspect=(w/h)*(nr/4)
    return [crop(im.crop((X[x],Y[y],X[x+1],Y[y+1])),aspect,k,z) for z,(y,x) in enumerate((y,x) for y in range(nr) for x in range(4))]
def crop(im,aspect,k,z):
    # Keep deliberately dispersed FX pixels. Remove tiny isolated chroma fringes on full bodies.
    box=im.getbbox()
    assert box,(k,z,'source cel empty')
    q=im.crop(box); p=q.load();w,h=q.size
    if k not in ('extras','moth'):
        seen={(x,y) for y in range(h) for x in range(w) if p[x,y][3]}
        while seen:
            pt=seen.pop(); cluster=[pt];d=deque([pt])
            while d:
                x,y=d.popleft()
                for a in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
                    if a in seen:seen.remove(a);cluster.append(a);d.append(a)
            if len(cluster)<=4:
                for a in cluster:p[a]=(0,0,0,0)
        if q.getbbox():q=q.crop(q.getbbox())
    return q.resize((max(1,round(q.width*aspect)),q.height),Image.Resampling.NEAREST)
def register(im,step,dy,dx=0):
    dst=Image.new('RGBA',(72,64));A=dst.load();p=im.load();w,h=im.size
    for y in range(64):
        for x in range(72):
            mx=(w-1)/2+(x-35.5-dx)*step;my=h-.5+(y-(58-dy-.33))*step
            cols=[]
            for a,b in [(0,0),(-.33,-.33),(.33,.33),(-.33,.33),(.33,-.33)]:
                u,v=round(mx+step*a),round(my+step*b)
                if 0<=u<w and 0<=v<h and p[u,v][3]:cols.append(p[u,v])
            if len(cols)>=3:A[x,y]=Counter(cols).most_common(1)[0][0]
    assert dst.getbbox(),im.size
    assert all(a>0 for a in dst.getbbox()[:2]) and dst.getbbox()[2]<72 and dst.getbbox()[3]<64,dst.getbbox()
    return dst
def item(im,w,h,tw=None,th=None):
    step=max(im.width/(tw or (w-2)),im.height/(th or (h-2)))
    q=im.resize((max(1,round(im.width/step)),max(1,round(im.height/step))),Image.Resampling.NEAREST)
    u=Image.new('RGBA',(w,h));u.paste(q,((w-q.width)//2,(h-q.height)//2));return u
def fxa(name):
    if name=='shadow':
        frames=[]
        for j in range(2):
            im=Image.new('RGBA',(48,24));d=ImageDraw.Draw(im)
            x=24
            wings=[(x,15),(x-7,13),(x-16,14 if j else 12),(x-22,12 if j else 8),(x-20,6),(x-14,5),(x-8,7),(x-4,10),(x-3,7),(x,6),(x+3,7),(x+4,10),(x+8,7),(x+14,5),(x+20,6),(x+22,12 if j else 8),(x+16,14 if j else 12),(x+7,13)]
            d.polygon(wings,fill='#43354d');d.ellipse((20,10,28,20),fill='#49384e')
            d.line((14,12,20,13,24,17,28,13,34,12),fill='#695069')
            frames.append(im)
        return frames
    if name=='frost-dust':
        frames=[]
        for j in range(4):
            im=Image.new('RGBA',(48,48));d=ImageDraw.Draw(im);rng=random.Random(2710+12*j)
            count=[11,26,36,20][j]
            cols=['#9e95cc','#b8d4ec','#e6e7f5','#faf1de','#7863a6']
            for i in range(count):
                x=rng.randrange(2+j*3,min(47,19+9*j))
                y=24+round((rng.random()*2-1)*(.37*x+1.4))
                if not 2<=y<=45:continue
                c=cols[rng.randrange(len(cols))]
                if (i+j)%9==0:d.line((x-1,y,x+1,y),fill=c);d.line((x,y-1,x,y+1),fill=c)
                elif i%4==0:d.line((x-1,y+1,x,y),fill=c)
                else:d.point((x,y),fill=c)
            for z in (-1,1):
                if j<3:d.line([(2+j*4,24+z),(10+j*5,24+z*(3+j)),(15+j*8,24+z*(5+j*3))],fill=cols[j])
            frames.append(im)
        return frames
    if name=='shield-glint':
        frames=[]
        for j in range(3):
            im=Image.new('RGBA',(32,32));d=ImageDraw.Draw(im)
            x,y=[(15,14),(16,15),(18,15)][j];a=[3,8,4][j];b=[1,2,1][j]
            d.polygon([(x,y-a),(x+b,y-b),(x+a,y),(x+b,y+b),(x,y+a),(x-b,y+b),(x-a,y),(x-b,y-b)],fill=['#d8d9ef','#cfb4ea','#a8cce9'][j])
            d.line([(x,y-a+1),(x,y+a-1)],fill='#fff1d8');d.line([(x-a+1,y),(x+a-1,y)],fill='#fff1d8')
            for r,t in [(5-j,-5),(7,j-3),(-5,j+3)]:d.point((x+r,y+t),fill='#faf3e8')
            frames.append(im)
        return frames
    raise KeyError(name)
def family():
    raw={k:load(k) for k in ['flight','dive','dust','shield','states','roar-death','extras']}
    # For scale calibration use broad OPEN samples (never fit individual frames to a box).
    samples={'flight':[0,2,3,8,10],'dive':[0,1,4,5,6,12,13], 'dust':[0,5,6,7,14],
        'shield':[0,5,6,7,13,14],'states':[4,5,10,11,12,13], 'roar-death':[0,1,2,3,5,6]}
    offsets={'flight':[5,6,7,5,5,6,7,5,6,8,7,5,5,7,8,6],
        'dive':[5,8,10,10,8,2,4,3,5,8,10,10,8,2,4,3],
        'dust':[4,4,5,5,5,4,4,4]*2,'shield':[5,4,4,4,4,4,5,3]*2,
        'states':[1,1,1,2,4,5,4,4,1,1,2,6,3,2,1,1],
        'roar-death':[4,6,6,5,6,6,4,2,1,1,1,1,1,1,1,1]}
    xf={'flight':{8:-2,10:2,13:1,14:2},'dive':{4:-2,5:1,12:-4,13:2,14:3},'dust':{13:2,14:2},'shield':{7:-2,15:2},'states':{11:-5,12:3,13:4},'roar-death':{5:-4,6:3,7:2}}
    norm={}
    for k,s in samples.items():
        v=raw[k]
        step=max(median(v[i].width for i in s)/57,max(x.width/(66-2*abs(xf[k].get(i,0))) for i,x in enumerate(v)),max(x.height/(51-offsets[k][i]) for i,x in enumerate(v)))
        norm[k]=[register(x,step,offsets[k][i],xf[k].get(i,0)) for i,x in enumerate(v)]
        print(k,'registration',round(step,2),'ink',[q.getbbox()[2]-q.getbbox()[0] for q in norm[k]])
    b={}
    def add(name,k,i,n):b[name]=norm[k][i:i+n]
    for n,i in [('idle',0),('idle-side',4),('move',8),('move-side',12)]:add(n,'flight',i,4)
    for name,i,n in [('sleep',0,2),('wake',2,4),('hurt',6,2),('recovery',8,3),('stagger',11,3)]:add(name,'states',i,n)
    add('phase-roar','roar-death',0,4);add('death','roar-death',4,6)
    if list((P/'intake').glob('land-*.rle')):
        land=load('land',1)
        # Flight momentum carries into a genuinely low collapsed finish.
        # The same decoded scale governs all four floor poses; the end frame
        # must not re-expand to fill the art canvas.
        step=max(median(q.width for q in land)/45,max(q.width for q in land)/65,max(q.height for q in land)/36)
        fin=[register(q,step,0) for q in land]
        b['death'][3:6]=[fin[0],fin[1],fin[3]]
    for off in [0,8]:
        suf='-side' if off else ''
        add('dive-cross-windup'+suf,'dive',off,3)
        b['dive-cross-hold'+suf]=[Image.new('RGBA',(72,64)) for _ in range(2)] # runtime shadow only.
        add('dive-cross-strike'+suf,'dive',off+4,3)
        for k,stem in [('dust','dust-cone'),('shield','wing-shield')]:
            for phase,i,n in [('windup',0,3),('hold',3,2),('strike',5,3)]:
                add(stem+'-'+phase+suf,k,off+i,n)
    files={('glasswing-'+k+'.png'):v for k,v in b.items()}
    for name in ['shadow','frost-dust','shield-glint']:files['glasswing-'+name+'.png']=fxa(name)
    v=raw['extras']
    moth=load('moth',2) if len(list((P/'intake').glob('moth-*.rle')))>=1 else v[:8]
    for name,scope in [('mothling-fly',moth[:4]),('mothling-poof',moth[4:8])]:
        step=max(max(q.width/14,q.height/14) for q in scope)
        group=[]
        for j,q in enumerate(scope):
            w,h=(max(1,round(q.width/step)),max(1,round(q.height/step)))
            im=Image.new('RGBA',(16,16));im.paste(q.resize((w,h),Image.Resampling.NEAREST),((16-w)//2,(16-h)//2))
            if not im.getbbox():
                ImageDraw.Draw(im).point([(6,7),(10,9),(8,6)],fill='#b4cfe9')
            group.append(im)
        files[name+'.png']=group
    for name,i,w,h in [('trophy-glasswing',8,16,16),('weapon-frostwing-rapier',9,16,16),('boots-glasswing-slippers',10,16,16),('wall-trophy-glasswing',11,48,32)]:
        files[name+'.png']=[item(v[i].transpose(Image.Transpose.ROTATE_180) if i==9 else v[i],w,h)]
    hat=Image.new('RGBA',(20,80))
    for j,q in enumerate(v[12:16]):hat.paste(item(q,20,20,16,17),(0,20*j))
    files['hat-moth-antennae-headband.png']=[hat]
    return files,b
files,b=family()
assert set(files)==set(old),(set(files)-set(old),set(old)-set(files))
manifest={}
for n,V in files.items():
    if n=='hat-moth-antennae-headband.png':
        q=V[0]
        assert q.size==(20,80) and all(q.crop((0,20*i,20,20*(i+1))).getbbox() for i in range(4))
        q.save(O/n)
        manifest[n]={'cell':[20,20],'frames':4,'layout':'vertical','facings':['down','right','left','up'],'sha256':hashlib.sha256((O/n).read_bytes()).hexdigest()}
        continue
    w,h=V[0].size;blank='dive-cross-hold' in n
    assert all((x.getbbox() is None)==blank for x in V),n
    if not blank:assert len(set(x.tobytes() for x in V))==len(V),(n,'duplicate')
    assert len(V)==old[n]['frames'],(n,len(V),old[n]['frames'])
    art=Image.new('RGBA',(w*len(V),h))
    for j,q in enumerate(V):assert q.size==(w,h);art.paste(q,(w*j,0))
    art.save(O/n)
    with Image.open(O/n) as q:assert q.tobytes()==art.tobytes()
    manifest[n]={'cell':[w,h],'frames':len(V),'intentional_transparent':blank,'sha256':hashlib.sha256((O/n).read_bytes()).hexdigest()}
for k,c in cfg['Strips'].items():
    n=c['File']+'.png';v=manifest[n]
    assert len(c['FrameMs'])==v['frames'],k
    if v['cell']==[72,64]:c.update(FrameWidth=72,FrameHeight=64,AnchorX=36,AnchorY=58)
    assert [c['FrameWidth'],c['FrameHeight']]==v['cell'],k
    v.update(frame_ms=c['FrameMs'],origin=[c['AnchorX'],c['AnchorY']],loop=c['Loop'])
assert cfg['Scale']==4 and cfg['Attacks']['dive-cross']['AirStrip']=='shadow' and cfg['ShieldGlint']=='shield-glint'
C=S/'src/StardewBaddies/assets/art';C.mkdir(parents=True,exist_ok=True)
(C/'glasswing.json').write_text('// Glasswing Floor 50 candidate. Mapped to full-body redraw and native origins.\n'+json.dumps(cfg,indent=2)+'\n',encoding='utf8')
(P/'production-manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
def F(n,b=False):return ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',n)
def write(d,x,y,s,n=17,b=False,c='#f9e9d6'):d.text((x,y),s,font=F(n,b),fill=c)
def paste(canvas,im,xy,scale):
    q=im.resize((im.width*scale,im.height*scale),Image.Resampling.NEAREST);canvas.paste(q,xy,q)
z=Image.new('RGB',(1192,70+((len(b)+2)//3)*147+183),'#231e2c');d=ImageDraw.Draw(z)
write(d,22,11,'Glasswing Matriarch  |  Floor 50   /   native frame check',31,True)
for j,(n,V) in enumerate(b.items()):
    x,y=22+j%3*389,70+j//3*147
    d.rounded_rectangle((x,y,x+372,y+133),9,fill='#393044');write(d,x+9,y+5,n,15,True)
    if all(q.getbbox() is None for q in V):write(d,x+10,y+43,'Airborne body suppressed; see shadow below.',15)
    else:
        for j,q in enumerate(V):paste(z,q,(x+6+j*min(79,round(345/len(V))),y+34),1)
label=70+((len(b)+2)//3)*147;write(d,23,label,'Separate effects, mothling and rewards',24,True)
i=0
for n,V in files.items():
    if n.removeprefix('glasswing-').removesuffix('.png') in b:continue
    x,y=21+(i%5)*230,label+30+(i//5)*57;i+=1
    write(d,x,y,n.removesuffix('.png'),13)
    for j,q in enumerate(V):paste(z,q,(x+4+j*(q.width+2),y+18),1)
z.save(P/'Glasswing-Floor50-Frame-Check.png')
def card(t,q,fx=None):
    z=Image.new('RGB',(728,412),'#272231');d=ImageDraw.Draw(z)
    write(d,22,12,'Floor 50  |  Glasswing Matriarch',33,True)
    write(d,24,60,'Full-body redraw at 4x  •  game timing / art-only preview',16)
    d.rounded_rectangle((24,96,704,388),14,fill='#392e48')
    for x in range(45,685,64):d.line((x,342,x,364),fill='#564661')
    d.line((45,365,685,365),fill='#7b637b')
    if fx:paste(z,fx,(268,303),4)
    paste(z,q,(220,133),4)
    write(d,39,106,t,19,True)
    return z
seq=[];ms=[]
for t,clips in [('Hover / stained glass wings',['idle','idle-side']),('Snap awake',['sleep','wake']),
    ('Wing shield / sealed, then flick open',['wing-shield-windup','wing-shield-hold','wing-shield-strike']),
    ('Dive cross / shadow, then impact',['dive-cross-windup-side','dive-cross-hold-side','dive-cross-strike-side']),
    ('Frost cone / loaded, then fanned',['dust-cone-windup-side','dust-cone-hold-side','dust-cone-strike-side']),
    ('Defeat / drifting onto the floor',['death'])]:
    for k in clips:
        for i,q in enumerate(b[k]):
            fx=files['glasswing-shadow.png'][i] if 'dive-cross-hold' in k else None
            seq.append(card(t,q,fx));ms.append(cfg['Strips'][k]['FrameMs'][i])
out=P/'Glasswing-Floor50-Redraw.gif'
seq[0].save(out,save_all=True,append_images=seq[1:],duration=ms,loop=0,optimize=True)
with Image.open(out) as g:assert g.n_frames==len(seq),(g.n_frames,len(seq))
idle=b['idle'][0].getbbox(); siz=(idle[2]-idle[0],idle[3]-idle[1]); print('Visible idle vs 27px farmer',siz)
assert siz[0]>=37 and siz[1]>=28,siz
bounds=P/'scale.json';bounds.write_text(json.dumps({'farmer_visible_height_px':27,'idle_visible_wh':siz,'game_scale':4,'body_cell':[72,64],'origin':[36,58]},indent=2),encoding='utf8')
report='Floor 50 Glasswing redraw: 39 candidate textures, with an intentionally transparent two-frame airborne hold in both facings. Matching runtime art map preserves beat timings, shield glint, the little moth, shadow and projectile anchors. Body 72×64, pivot (36,58), 4×, visible idle '+str(siz)+', installed farmer 27px tall. No active edits, installation or gameplay validation. Native FX created separately. Rebuild reads indexed board masters and the unchanged contract; no previous body pixel assets sampled. Adoption: move approved review to glasswing-production-02 before using tools/import_boss_art.py glasswing. Keep candidate dimensions and clip map together.\n'
(P/'README.md').write_text(report,encoding='utf8')
archive=P/'Glasswing-Floor50-Redraw-Candidate.zip'
with ZipFile(archive,'w',ZIP_DEFLATED) as zip:
    for f in S.rglob('*'):
        if f.is_file():zip.write(f,f.relative_to(S))
    for f in [P/'README.md',P/'production-manifest.json',bounds,P/'Glasswing-Floor50-Frame-Check.png']:zip.write(f,f.name)
with ZipFile(archive) as zip:
    assert zip.testzip() is None
    assert all(hashlib.sha256(zip.read('artwork/exports/'+n)).hexdigest()==v['sha256'] for n,v in manifest.items())
print(len(files),'textures',sum(v['frames'] for v in manifest.values()),'strip cels',len(cfg['Strips']),'runtime strips')

