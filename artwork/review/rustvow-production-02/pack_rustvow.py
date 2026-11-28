from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from collections import Counter,deque
from statistics import median
import json,hashlib
from zipfile import ZipFile,ZIP_DEFLATED
P=Path(__file__).resolve().parent
ROOT=P.parents[2]
prev=P.parent/'rustvow-production-01'
source=json.loads((prev/'rustvow-layout.json').read_text(encoding='utf-8-sig'))
game=ROOT/'src/StardewBaddies/assets/art/rustvow.json'
cfg=json.loads('\n'.join(l for l in game.read_text(encoding='utf-8-sig').splitlines() if not l.startswith('//')))
M=P/'masters';M.mkdir(exist_ok=True)
stage=P/'runtime-preview'
out=stage/'artwork/exports';out.mkdir(parents=True,exist_ok=True)
an=P/'source';an.mkdir(exist_ok=True)
pal=[(0,0,0,0)]+[(*bytes.fromhex(z),255) for z in (an/'palette.txt').read_text('ascii').split()]
alphabet='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'
C={c:i for i,c in enumerate(alphabet)}
def clean(q):
    q=q.crop(q.getbbox());px=q.load();w,h=q.size
    a={(x,y) for y in range(h) for x in range(w) if px[x,y][3]}
    while a:
        g=a.pop();seen=[g];todo=deque([g])
        while todo:
            x,y=todo.popleft()
            for n in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
                if n in a:a.remove(n);todo.append(n);seen.append(n)
        if len(seen)<=4:
            for x,y in seen:px[x,y]=(0,0,0,0)
    return q.crop(q.getbbox())
def master(k,nr):
    pieces=sorted((P/'intake').glob(k+'-*.rle'))
    r=''.join(f.read_text('ascii') for f in pieces)
    a=bytearray()
    for i in range(0,len(r),2):a.extend([C[r[i]]]*(1+C[r[i+1]]))
    W,H=448,112*nr
    assert len(a)==W*H,(k,len(a),W,H)
    im=Image.new('RGBA',(W,H));im.putdata([pal[v] for v in a]);im.save(M/(k+'.png'))
    q=im.getchannel('A').load()
    cols=[sum(q[x,y]>0 for y in range(H)) for x in range(W)]
    rows=[sum(q[x,y]>0 for x in range(W)) for y in range(H)]
    X=[0]+[min(range(j-14,j+15),key=lambda i:(cols[i],abs(j-i))) for j in range(112,W,112)]+[W]
    Y=[0]+[min(range(j-14,j+15),key=lambda i:(rows[i],abs(j-i))) for j in range(112,H,112)]+[H]
    cells=[]
    for y in range(nr):
        for x in range(4):
            crop=im.crop((X[x],Y[y],X[x+1],Y[y+1]))
            if not crop.getbbox():raise ValueError((k,y,x,'empty source cel'))
            q=clean(crop)
            if nr==4:q=q.resize((round(q.width*1.5),q.height),Image.Resampling.NEAREST)
            cells.append(q)
    return cells
ranges={}
def body(q,step):
    w,h=q.size;px=q.load();dst=Image.new('RGBA',(64,56));a=dst.load()
    for y in range(56):
        for x in range(64):
            mx=(w-1)/2+(x-31.5)*step;my=h-.5+(y-52.7)*step
            hit=[]
            for dx,dy in [(0,0),(-.31,-.31),(.31,-.31),(-.31,.31),(.31,.31)]:
                u,v=round(mx+dx*step),round(my+dy*step)
                if 0<=u<w and 0<=v<h and px[u,v][3]:hit.append(px[u,v])
            if len(hit)>=3:a[x,y]=Counter(hit).most_common(1)[0][0]
    assert dst.getbbox(),q.size
    return dst
def icon(img,size,halo=True,fit=None):
    w,h=size;w0,h0=img.size
    limit=fit or (w-2,h-2)
    qscale=max(w0/limit[0],h0/limit[1])
    s=(max(1,round(w0/qscale)),max(1,round(h0/qscale)))
    q=img.resize(s,Image.Resampling.NEAREST)
    dst=Image.new('RGBA',size)
    dst.paste(q,((w-s[0])//2,(h-s[1])//2))
    assert dst.getbbox()
    return dst
groups={'locomotion':4,'turn-wake':4,'states':4,'cleave':4,'shield':4,'combo-front':4,'combo-side':4,'extras':5}
counts={k:(14 if k.startswith('combo') else 0 if k=='extras' else 16) for k in groups}
raw={k:master(k,n) for k,n in groups.items()}
# One scale per group. Keep smaller fall/sleep poses small; reserve full edge
# margin for weapons. Do not fit each cell to the same opaque rectangle.
normal={'locomotion':range(8),'turn-wake':range(8),'states':range(6,10),'cleave':[0,1,6,7,8,9,14,15],'shield':[0,1,6,7,8,9,14,15],'combo-front':[0,1,2,3,4,5,8,11],'combo-side':[0,1,2,3,4,5,8,11]}
scaled={}
for k,rows in raw.items():
    if not counts[k]:continue
    sample=[rows[i].height for i in normal[k]]
    chunk=rows[:counts[k]]
    step=max(median(sample)/(38 if k in ('turn-wake','locomotion') else 39), max(s.width for s in chunk)/58,max(s.height for s in chunk)/51)
    scaled[k]=[body(s,step) for s in chunk]
    print(k,round(step,2),[s.getbbox() for s in scaled[k]][:4])
mapping={}
def add(key,nm,begin,n):
    mapping[nm]=scaled[key][begin:begin+n]
for nm,i in [('idle',0),('idle-side',4),('move',8),('move-side',12)]:add('locomotion',nm,i,4)
for nm,i,n in [('idle-up',0,4),('move-up',4,4),('sleep',8,2),('wake',10,4),('hurt',14,2)]:add('turn-wake',nm,i,n)
for nm,i,n in [('recovery',0,3),('stagger',3,3),('phase-roar',6,4),('death',10,6)]:add('states',nm,i,n)
for key,stem in [('cleave','cleave'),('shield','shield-charge'),('combo-front','combo'),('combo-side','combo')]:
    for off in ([0,8] if key in ['cleave','shield'] else [0]):
        suffix='-side' if off or key=='combo-side' else ''
        for name,i,n in [('windup',0,3),('hold',3,2),('strike',5,9 if key.startswith('combo') else 3)]:
            add(key,stem+'-'+name+suffix,off+i,n)
ext=raw['extras']
fx={
 'rustvow-cleave-arc.png':([v.transpose(Image.Transpose.ROTATE_270) for v in [raw['combo-front'][14],raw['combo-front'][15],raw['combo-side'][14]]],(48,48),(40,26)),
 'rustvow-skid-sparks.png':([raw['combo-side'][15],ext[0],ext[1]],(32,16),(27,10)),
 'rust-moth-fly.png':(ext[2:6],(16,16),(13,13)),
 'rust-moth-poof.png':(ext[6:10],(16,16),(13,12)),
}
loot={
 'trophy-rustvow.png':ext[10],'weapon-oathkeeper-blade.png':ext[11],
 'boots-clanking-sabatons.png':ext[12],'wall-trophy-rustvow.png':ext[17],
}
files={'rustvow-'+n+'.png':q for n,q in mapping.items()}
for n,(seq,sz,fit) in fx.items():files[n]=[icon(x,sz,fit=fit) for x in seq]
for n,im in loot.items():files[n]=[icon(im,tuple(source[n]['cell']))]
hat=Image.new('RGBA',(20,80))
for i,im in enumerate(ext[13:17]):hat.paste(icon(im,(20,20),fit=(17,16)),(0,20*i))
# Restore the little moth from the approved concept in the front visor.
h=ImageDraw.Draw(hat)
h.line((8,11,9,12,11,12,12,11),fill='#f0c88e')
h.point((10,11),fill='#ffe8bd')
files['hat-too-big-helm.png']=[hat]
assert set(files)==set(source),(set(files)-set(source),set(source)-set(files))
manifest={}
for n,images in files.items():
    w,h=images[0].size
    meta=source[n]
    assert len(images)==meta['frames'],n
    assert all(im.size==(w,h) and im.getbbox() for im in images),n
    assert len(set(im.tobytes() for im in images))==len(images),n
    if (w,h)==(64,56):
        assert all(0<im.getbbox()[0]<im.getbbox()[2]<w and 0<im.getbbox()[1]<im.getbbox()[3]<h for im in images),n
    packed=Image.new('RGBA',(w*len(images),h))
    for j,q in enumerate(images):packed.paste(q,(w*j,0))
    packed.save(out/n)
    with Image.open(out/n) as q:assert q.tobytes()==packed.tobytes()
    manifest[n]={'cell':[w,h],'frames':len(images),'frame_ms':meta['frame_ms'],'loop':meta['loop'],'sha256':hashlib.sha256((out/n).read_bytes()).hexdigest()}
    if (w,h)==(64,56):manifest[n]['origin']=[32,53]
for k,clip in cfg['Strips'].items():
    n=clip['File']+'.png';m=manifest[n]
    assert 0 < len(clip['FrameMs']) and clip.get('Start',0)+len(clip['FrameMs'])<=m['frames'],k
    if m['cell']==[64,56]:clip.update(FrameWidth=64,FrameHeight=56,AnchorX=32,AnchorY=53)
    assert m['cell']==[clip['FrameWidth'],clip['FrameHeight']],k
assert len(mapping['combo-strike'])==len(mapping['combo-strike-side'])==9
cfgout=stage/'src/StardewBaddies/assets/art';cfgout.mkdir(parents=True,exist_ok=True)
(cfgout/'rustvow.json').write_text('// Floor 30 artwork replacement candidate, prepared from production-02 manifest.\n'+json.dumps(cfg,indent=2)+'\n',encoding='utf-8')
(P/'production-manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
def f(sz,b=False):return ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',sz)
def label(d,x,y,s,sz=14,b=False):d.text((x,y),s,font=f(sz,b),fill='#ffebce' if b else '#e3d6cd')
def paste(page,im,xy,s):
    q=im.resize((im.width*s,im.height*s),Image.Resampling.NEAREST);page.paste(q,xy,q)
N=len(mapping);cx=Image.new('RGB',(1210,86+((N+2)//3)*137+190),'#242530');d=ImageDraw.Draw(cx)
label(d,20,14,'Sir Rustvow | Full redraw',36,True);label(d,23,59,'Every animation at native resolution, on the same grid',17)
for j,(n,st) in enumerate(mapping.items()):
    x=21+j%3*395;y=89+j//3*137
    d.rounded_rectangle((x,y,x+377,y+125),radius=9,fill='#3a3442');label(d,x+12,y+7,n,17,True)
    for i,c in enumerate(st):paste(cx,c,(x+(i%5)*70,y+25+(i//5)*43),1)
y=89+((N+2)//3)*137
label(d,22,y,'New effects, moth and rewards',22,True)
for i,(n,ss) in enumerate((n,v) for n,v in files.items() if not n.removeprefix('rustvow-').removesuffix('.png') in mapping):
    x=22+(i%5)*235;q=y+32+(i//5)*68
    label(d,x,q,n.removesuffix('.png'),13)
    if n=='hat-too-big-helm.png':
        for j in range(4):paste(cx,ss[0].crop((0,j*20,20,(j+1)*20)),(x+j*31,q+20),1)
    else:
        for j,u in enumerate(ss):paste(cx,u,(x+j*(u.width+4),q+15),1)
cx.save(P/'Rustvow-Full-Frame-Check.png')
frames=[];t=[]
beats=[('Clanking march',['move-side','move','move-up']),('Cleave',['cleave-windup-side','cleave-hold-side','cleave-strike-side']),('Three-hit combo',['combo-windup','combo-hold','combo-strike']),('Shield shove',['shield-charge-windup-side','shield-charge-hold-side','shield-charge-strike-side']),('Fall apart',['death'])]
for title,clips in beats:
    for key in clips:
        for j,c in enumerate(mapping[key]):
            q=Image.new('RGB',(740,365),'#272632');d=ImageDraw.Draw(q)
            label(d,24,12,'Floor 30 | Sir Rustvow',36,True);label(d,24,61,'New animation pass  /  existing gameplay timing  /  4x pixels',16)
            d.rounded_rectangle((24,91,716,342),radius=14,fill='#3a3442')
            for x in range(52,700,64):d.line((x,292,x,317),fill='#524557')
            d.line((52,317,692,317),fill='#735d6a')
            paste(q,c,(242,106),4)
            label(d,48,112,title,20,True)
            frames.append(q)
            t.append(manifest['rustvow-'+key+'.png']['frame_ms'][j]+(50 if j==len(mapping[key])-1 else 0))
g=P/'Sir-Rustvow-Redraw.gif';frames[0].save(g,save_all=True,append_images=frames[1:],duration=t,loop=0,optimize=True)
with Image.open(g) as i: assert i.n_frames==len(frames)
b=mapping['idle'][0].getbbox()
print('Stand visible bounds',b[2]-b[0],b[3]-b[1])
print('Verified',len(manifest),'textures,',sum(x['frames'] for x in manifest.values()),'strip frames')

