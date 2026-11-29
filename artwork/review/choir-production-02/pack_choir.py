from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from collections import Counter,deque
from statistics import median
import json,sys,zipfile,hashlib
P=Path(__file__).resolve().parent;ROOT=P.parents[2]
source=json.loads((P.parent/'frozen-choir-production-01/choir-animation-manifest.json').read_text(encoding='utf-8-sig'))
cfg_path=ROOT/'src/StardewBaddies/assets/art/choir.json'
cfg=json.loads('\n'.join(l for l in cfg_path.read_text(encoding='utf-8-sig').splitlines() if not l.startswith('//')))
dims=json.loads((P/'intake/dims.json').read_text()) if (P/'intake/dims.json').exists() else {}
pal=[(0,0,0,0)]+[(*bytes.fromhex(x),255) for x in (P/'intake/palette.txt').read_text().split()]
C={x:i for i,x in enumerate('ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/')}
M=P/'masters';M.mkdir(exist_ok=True)
D=P/'candidate/artwork/exports';D.mkdir(parents=True,exist_ok=True)
NATIVE=P/'native-keys';NATIVE.mkdir(exist_ok=True)
pitch_names=('low','mid','high')
sizes={'low':34,'mid':28,'high':23}
def clean(im,th=4):
    w,h=im.size;px=im.load()
    pts={(x,y) for y in range(h) for x in range(w) if px[x,y][3]}
    while pts:
        z=pts.pop();g=[z];Q=deque([z])
        while Q:
            x,y=Q.popleft()
            for q in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
                if q in pts:pts.remove(q);Q.append(q);g.append(q)
        if len(g)<th:
            for x,y in g:px[x,y]=(0,0,0,0)
    return im
def read_board(key):
    srcw,srch,cols,rows,unit=dims[key]
    W,H=cols*unit,rows*unit
    t=''.join(f.read_text('ascii') for f in sorted((P/'intake').glob(key+'-*.rle')))
    ids=bytearray()
    for i in range(0,len(t),2):ids.extend([C[t[i]]]*(C[t[i+1]]+1))
    assert len(ids)==W*H,(key,len(ids),W,H)
    I=Image.new('RGBA',(W,H));I.putdata([pal[x] for x in ids]);I.save(M/(key+'.png'))
    a=I.getchannel('A').load()
    s=[[sum(a[x,y]>0 for y in range(H)) for x in range(W)],[sum(a[x,y]>0 for x in range(W)) for y in range(H)]]
    # Keep the near-center boundary stable when multiple gutters are empty.
    X,Y=([0]+[min(range(i-18,i+19),key=lambda q:(c[q],abs(q-i))) for i in range(unit,n,unit)]+[n] for c,n in zip(s,(W,H)))
    cf=(srcw/W)/(srch/H)
    result=[]
    for y in range(rows):
        for x in range(cols):
            im=clean(I.crop((X[x],Y[y],X[x+1],Y[y+1])),4)
            if not im.getbbox():raise RuntimeError(f'{key} empty slot {y*cols+x}')
            im=im.crop(im.getbbox())
            im=im.resize((max(1,round(im.width*cf)),im.height),Image.Resampling.NEAREST)
            result.append(im)
    return result
def sample(im,k,yoff=0):
    # Same pixel scale within a species/action group; threshold votes yield hard alpha.
    out=Image.new('RGBA',(48,48));px=im.load()
    for y in range(48):
        for x in range(48):
            X=(im.width-1)/2+(x-23.5)*k;Y=im.height-.55+(y-40.35-yoff)*k
            votes=[]
            for u,v in [(0,0),(-.31,-.31),(.31,-.31),(-.31,.31),(.31,.31)]:
                q=(round(X+u*k),round(Y+v*k))
                if 0<=q[0]<im.width and 0<=q[1]<im.height and px[q][3]:votes.append(px[q])
            if len(votes)>=3:out.putpixel((x,y),Counter(votes).most_common(1)[0][0])
    return clean(out,2)
groups={}
for pitch in pitch_names:
    for b in ['', 'b','c','d']:
        key=pitch+b
        if key not in dims:continue
        preferred=('h'+b) if pitch=='high' and b and ('h'+b) in dims else key
        qs=read_board(preferred)
        scale=max(median(x.height for x in (qs[:4] if not b else qs if b!='c' else qs[:6]+qs[12:]))/sizes[pitch],max(x.width for x in qs)/43,max(x.height for x in qs)/39)
        # Float remains 5 native pixels above its independent ground pivot.
        hover={
            '': [0,-1,-1,0,0,0,-1,-1,-1,-1,0,1,0,-1,0,1],
            'b':[0,-1,-1,0,0,-1,-2,-1,0,-1,-2,-1,2,2,2,1,0,-1,0,0,1,1,0,-1],
            'c':[-1,0,0,-1,-1,0,0,1,2,1,-2,-9,0,0,-1,1,0,0,-1,-1,-1,-1,-1,0],
            'd':[0,0,-1,-1,-1,-1,-1,0,-1,-2,-3,-2,-2,-1,2,1,-1,-2,-3,-2,-2,-1,2,1],
        }[b]
        q=[sample(x,scale,max(hover[i],2-41+int(x.height/scale))) for i,x in enumerate(qs)]
        if not all(x.getbbox() for x in q):raise ValueError((key,'empty native'))
        for i,img in enumerate(q):img.save(NATIVE/f'{key}-{i:02}.png')
        groups[key]=q
        print(key,round(scale,2),[im.getbbox() for im in q[:2]])
def font(n,b=False):return ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',n)
def label(d,x,y,t,n=16,b=False):d.text((x,y),t,font=font(n,b),fill='#f3e5cb' if b else '#c7d3e7')
def paste(out,i,x,y,z):
    im=i.resize((i.width*z,i.height*z),Image.Resampling.NEAREST);out.paste(im,(x,y),im)
def preview():
    if not all(x in groups for x in pitch_names):return
    title='Floor 60 | The Frozen Choir'; beats=[]
    for t,js in [('The three voices',range(4)),('Solo breath and held note',range(4,8)),('Belt and settle',range(8,12)),('Full-throated finish',range(12,16))]:
        beats.extend((t,i) for i in js)
    a=[]
    for n,i in beats:
        page=Image.new('RGB',(850,396),'#1f2636');d=ImageDraw.Draw(page)
        label(d,26,14,title,36,True)
        label(d,27,69,'New full-body frames from the approved concept | same 4x zoom')
        for x,pitch in zip((38,313,588),pitch_names):
            d.rounded_rectangle((x,110,x+222,363),12,fill='#283449')
            for j in range(3):d.line((x+24+j*64,329,x+24+j*64,344),fill='#43516b')
            d.line((x+24,330,x+198,330),fill='#617491')
            paste(page,groups[pitch][i],x+15,147,4)
            label(d,x+13,121,{'low':'LOW | Bass','mid':'MID | Tenor','high':'HIGH | Soprano'}[pitch],18,True)
        label(d,29,371,n,16,True);a.append(page)
    gif=P/'Frozen-Choir-Signature-Redraw.gif'
    a[0].save(gif,save_all=True,append_images=a[1:],duration=[145]*len(a),loop=0,optimize=True)
    a[9].save(P/'Frozen-Choir-First-Review.png')
preview()
if '--milestone' in sys.argv:raise SystemExit(0)

if 'fix' in dims:
    fixes=read_board('fix')
    groups['fix']=[]
    for p,subset in [('low',fixes[:4]),('mid',fixes[4:])]:
        k=max(median(q.height for q in subset)/sizes[p],max(q.width for q in subset)/43)
        groups['fix'].extend(sample(q,k) for q in subset)

# Contract names are the original animation semantics. No pose duplicates reused.
MA={
'idle':('',[0,1,2,3]),'sing-windup-side':('',[4,5,6]),'sing-hold-side':('',[7,8]),'sing-strike-side':('',[9,10,11]),
'sing-hold':('',[12,13]),'sing-strike':[('',14),('',15),('c',15)],
'idle-side':('b',list(range(4))),'move':('b',list(range(4,8))),'move-side':('b',list(range(8,12))),
'sleep':('b',[12,13]),'wake':('b',[14,15,16,17]),'hurt':('b',[18,19]),'recovery':('b',[20,21,22]),
'stagger':[('b',23),('c',0),('c',1)],'phase-roar':('c',[2,3,4,5]),'death':('c',list(range(6,12))),
'sing-windup':('c',[12,13,14]),
'beam-link-windup':('c',[16,17,18]),'beam-link-hold':('c',[19,20]),'beam-link-strike':('c',[21,22,23]),
'beam-link-windup-side':('d',[0,1,2]),'beam-link-hold-side':('d',[3,4]),'beam-link-strike-side':('d',[5,6,7]),
'solo-swoop-windup':('d',[8,9,10]),'solo-swoop-hold':('d',[11,12]),'solo-swoop-strike':('d',[13,14,15]),
'solo-swoop-windup-side':('d',[16,17,18]),'solo-swoop-hold-side':('d',[19,20]),'solo-swoop-strike-side':('d',[21,22,23])}
def tag(m,p):
    return f'choir-{m[:-5]}-{p}-side.png' if m.endswith('-side') else f'choir-{m}-{p}.png'
def save(name,seq,meta):
    W,H=seq[0].size
    assert len(seq)==len({q.tobytes() for q in seq}),name
    s=Image.new('RGBA',(W*len(seq),H))
    for i,q in enumerate(seq):
        assert q.size==(W,H) and q.getbbox(),name
        s.paste(q,(W*i,0))
    s.save(D/name)
    assert Image.open(D/name).tobytes()==s.tobytes()
    return dict(meta,cell=[W,H],frames=len(seq),sha256=hashlib.sha256((D/name).read_bytes()).hexdigest())
# Correct the visual-facing breaks from the 6-column source board.
# These aliases point exclusively to independently drawn full-body cels.
direction_qa={
 'low':{
  'solo-swoop-windup':[('d',12),('d',13),('fix',0)],
  'solo-swoop-hold':[('d',14),('fix',1)],
  'solo-swoop-strike':[('d',15),('fix',2),('fix',3)],
  'solo-swoop-windup-side':[('d',18),('d',19),('d',20)],
  'solo-swoop-hold-side':[('d',8),('d',10)],
 },
 'mid':{
  'beam-link-strike-side':[('d',5),('fix',6),('fix',7)],
  'solo-swoop-windup':[('d',6),('d',7),('d',8)],
  'solo-swoop-hold':[('d',9),('d',10)],
  'solo-swoop-strike':[('d',11),('d',12),('d',13)],
  'solo-swoop-windup-side':[('d',15),('d',16),('d',17)],
  'solo-swoop-hold-side':[('d',18),('d',19)],
 },
}
records={};review_seqs={}
for p in pitch_names:
    for mode,spec in MA.items():
        cells=[(spec[0],n) for n in spec[1]] if isinstance(spec,tuple) else spec
        if 'fix' in dims:
            cells=direction_qa.get(p,{}).get(mode,cells)
        q=[groups[(p+b) if b!='fix' else 'fix'][n] for b,n in cells]
        f=tag(mode,p);old=source['body'][f];assert len(q)==old['frames']
        assert all(0<x.getbbox()[0]<x.getbbox()[2]<48 and 0<x.getbbox()[1]<x.getbbox()[3]<48 for x in q),(f,[x.getbbox() for x in q])
        # Original game routes ring/beam/trail through attack FX; do not invent named sockets used nowhere.
        records[f]=save(f,q,dict(times_ms=old['times_ms'],origin=[24,45],facing=old['facing'],pitch=p,loop=old['loop']))
        review_seqs[(p,mode)]=q
assert set(records)==set(source['body'])
# The FX retain renderer dimensions/origins and item facing order.
FX={
'choir-note-ring.png':((48,48),range(4)),
'choir-beam.png':((16,16),range(4,8)),
'choir-note-trail.png':((16,16),range(8,11)),
'trophy-choir.png':((16,16),[11]),
'weapon-hymnal-halberd.png':((16,16),[12]),
'boots-choirstep-boots.png':((16,16),[13]),
'wall-trophy-choir.png':((48,32),[18]),
}
extra=read_board('fx')
def icon(im,size,n):
    W,H=size
    if n=='choir-beam.png':
        q=im.resize((W,max(3,min(H-2,round(im.height*W/im.width)))),Image.Resampling.NEAREST)
    else:
        s=max(im.width/(W-2),im.height/(H-2));q=im.resize((max(1,round(im.width/s)),max(1,round(im.height/s))),Image.Resampling.NEAREST)
    a=Image.new('RGBA',size);a.paste(q,((W-q.width)//2,(H-q.height)//2));return a
def effect(n,size,indices):
    imgs=[extra[i] for i in indices]
    if n=='choir-beam.png':
        # Isolate one stride of the generated curve. Beads are not repeated
        # on every gameplay tile. Set matching open edge values on each end.
        a=[]
        for u in imgs:
            trimmed=u.crop((round(u.width*.23),0,round(u.width*.70),u.height))
            q=trimmed.resize((16,8),Image.Resampling.NEAREST)
            c=Image.new('RGBA',(16,16));c.paste(q,(0,4))
            for edge in (0,15):
                for y in range(16):c.putpixel((edge,y),(0,0,0,0))
                for y,v in [(7,(210,136,65,255)),(8,(255,217,130,255)),(9,(255,233,162,255)),(10,(241,168,67,255))]:
                    c.putpixel((edge,y),v)
            a.append(c)
        return a
    if n in ('choir-note-ring.png','choir-note-trail.png'):
        w,h=size;s=max(max(q.width for q in imgs)/(w-2),max(q.height for q in imgs)/(h-2))
        result=[]
        for im in imgs:
            q=im.resize((max(1,round(im.width/s)),max(1,round(im.height/s))),Image.Resampling.NEAREST)
            c=Image.new('RGBA',size);c.paste(q,((w-q.width)//2,(h-q.height)//2));result.append(c)
        return result
    return [icon(u,size,n) for u in imgs]
for n,(size,indices) in FX.items():
    records[n]=save(n,effect(n,size,indices),{})
hat=Image.new('RGBA',(20,80))
for n,k in enumerate(range(14,18)):hat.paste(icon(extra[k],(20,20),'hat'),(0,n*20))
records['hat-candle-crown.png']=save('hat-candle-crown.png',[hat],{'facings':['down','right','left','up']})
for k,clip in cfg['Strips'].items():
    n=clip['File']+'.png';m=records[n]
    assert len(clip['FrameMs'])==m['frames'],k
    if n in source['body']:
        clip.update(FrameWidth=48,FrameHeight=48,AnchorX=24,AnchorY=45)
    assert [clip['FrameWidth'],clip['FrameHeight']]==m['cell']
dst=P/'candidate/src/StardewBaddies/assets/art';dst.mkdir(parents=True,exist_ok=True)
(dst/'choir.json').write_text('// Floor 60 isolated review candidate; stage with the corresponding replacement PNGs.\n'+json.dumps(cfg,indent=2)+'\n',encoding='utf-8')
(P/'production-manifest.json').write_text(json.dumps(records,indent=2),encoding='utf-8')
clips=['idle','move-side','sleep','wake','hurt','sing-windup','sing-hold','sing-strike','beam-link-windup-side','beam-link-hold-side','beam-link-strike-side','solo-swoop-windup-side','solo-swoop-hold-side','solo-swoop-strike-side','stagger','recovery','phase-roar','death']
pages=[];times=[]
for m in clips:
    for j in range(len(review_seqs[('low',m)])):
        page=Image.new('RGB',(850,403),'#1f2636');d=ImageDraw.Draw(page)
        label(d,26,15,'Floor 60 | The Frozen Choir',38,True)
        label(d,28,69,f'{m.replace("-", " ").title()}  |  Scene {clips.index(m)+1}/{len(clips)}  |  4x native')
        for x,p in zip((38,313,588),pitch_names):
            d.rounded_rectangle((x,113,x+222,372),12,fill='#283449');d.line((x+24,330,x+198,330),fill='#596881')
            paste(page,review_seqs[(p,m)][j],x+15,150,4);label(d,x+14,122,p.upper(),18,True)
        pages.append(page);times.append(records[tag(m,'low')]['times_ms'][j]+(160 if j==len(review_seqs[('low',m)])-1 else 0))
g=P/'Frozen-Choir-Complete-Redraw.gif';pages[0].save(g,save_all=True,append_images=pages[1:],duration=times,loop=0,optimize=True)
with Image.open(g) as i:assert i.n_frames==len(pages),(i.n_frames,len(pages))
def all_frames():
    # Every frame at 1x, plus a 4x silhouette comparison to the measured farmer.
    bg=(1280,1375);a=Image.new('RGB',bg,'#1f2636');d=ImageDraw.Draw(a)
    label(d,24,15,'FLOOR 60  |  THE FROZEN CHOIR',41,True)
    label(d,28,74,'264 separately drawn native animation cels across three bodies. Review candidate, not in-game.',17)
    a2=Image.new('RGB',(1120,350),'#1f2636');g=ImageDraw.Draw(a2)
    label(g,24,14,'THE FROZEN CHOIR  |  SAME 4x SCALE',37,True)
    g.line((38,300,1082,300),fill='#768aa9',width=2)
    for x,p in zip((275,540,805),pitch_names):
        g.rounded_rectangle((x-8,83,x+216,320),12,fill='#253248')
        g.line((x+4,300,x+205,300),fill='#768aa9')
        v=review_seqs[(p,'idle')][0];bb=v.getbbox()
        paste(a2,v,x+10,120,4)
        label(g,x+11,97,p.upper()+'  '+str(bb[3]-bb[1])+' px tall',18,True)
    # Farmer reference holds the measured 27px unhattted base height, not game art.
    g.rectangle((123,192,151,300),outline='#b9c5d3',width=3)
    label(g,38,98,'FARMER MEASURE',18,True);label(g,72,310,'27 px at 4x')
    a2.save(P/'Frozen-Choir-Scale.png')
    for k,(p,y) in enumerate(zip(pitch_names,(105,520,935))):
        d.rounded_rectangle((22,y,1258,y+400),12,fill='#253248')
        label(d,34,y+10,p.upper(),24,True)
        for i,m in enumerate(MA):
            x=38+(i%5)*244;yp=y+46+i//5*57
            label(d,x,yp,m,12)
            for j,c in enumerate(review_seqs[(p,m)]):
                paste(a,c,x+36*j,yp+10,1)
    a.save(P/'Frozen-Choir-Frame-Check.png')
all_frames()
z=P/'Frozen-Choir-Floor60-Redraw-Candidate.zip'
with zipfile.ZipFile(z,'w',zipfile.ZIP_DEFLATED) as a:
    for f in (P/'candidate').rglob('*'):
        if f.is_file():a.write(f,f.relative_to(P/'candidate').as_posix())
    for f in [P/'production-manifest.json',P/'README.md',P/'Frozen-Choir-Frame-Check.png',P/'Frozen-Choir-Scale.png']:
        a.write(f,f.name)
with zipfile.ZipFile(z) as a:
    assert a.testzip() is None
    assert all(hashlib.sha256(a.read('artwork/exports/'+n)).hexdigest()==m['sha256'] for n,m in records.items())
print(len(records),'PNGs /',sum(m['frames'] for m in records.values()),'strip cels /',len(cfg['Strips']),'runtime strips.')

