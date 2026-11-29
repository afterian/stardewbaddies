from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
from collections import Counter,deque
from statistics import median
import json,hashlib,zipfile
P=Path(__file__).resolve().parent; ROOT=P.parents[2]
A=ROOT/'artwork'; PREV=P.parent/'cindershell-production-01'
OLD=json.loads((PREV/'native-timing-manifest.json').read_text(encoding='utf-8-sig'))['assets']
config0=(ROOT/'src/StardewBaddies/assets/art/cindershell.json').read_text(encoding='utf-8-sig')
CONFIG=json.loads('\n'.join(l for l in config0.splitlines() if not l.lstrip().startswith('//')))
S=P/'runtime-preview/artwork/exports';S.mkdir(exist_ok=True,parents=True)
N=P/'native';N.mkdir(exist_ok=True)
M=P/'masters';M.mkdir(exist_ok=True)
U=112; W=4*U
PALETTE=[(0,0,0,0)]+[(*bytes.fromhex(k),255) for k in (P/'palette.txt').read_text('ascii').split()]
C={v:k for k,v in enumerate('ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/')}
ROWS=dict(core=4,volley=4,spin=4,eruption=4,states=4,defeat=4,effects=4,rewards=3)
SIZES=json.loads((P/'image-sizes.json').read_text())
def components(im):
    w,h=im.size; a=im.load(); rest={(x,y) for y in range(h) for x in range(w) if a[x,y][3]}
    while rest:
        q=[rest.pop()]; n=0
        while n<len(q):
            x,y=q[n]; n+=1
            for dx,dy in ((0,1),(0,-1),(1,0),(-1,0),(-1,-1),(1,1),(-1,1),(1,-1)):
                p=(x+dx,y+dy)
                if p in rest:rest.remove(p);q.append(p)
        yield q
def source(k):
    f=''.join(q.read_text('ascii') for q in sorted((P/'intake').glob(k+'-*.rle')))
    a=bytearray()
    for i in range(0,len(f),2):a.extend([C[f[i]]]*(C[f[i+1]]+1))
    H=U*ROWS[k];assert len(a)==W*H,(k,len(a),W*H)
    im=Image.new('RGBA',(W,H));im.putdata([PALETTE[x] for x in a]);im.save(M/(k+'.png'))
    z=im.getchannel('A').load()
    col=[sum(z[x,y]>0 for y in range(H)) for x in range(W)];row=[sum(z[x,y]>0 for x in range(W)) for y in range(H)]
    gutter=lambda s,n:[0]+[min(range(t-15,t+16),key=lambda i:(s[i],abs(i-t))) for t in range(U,n,U)]+[n]
    X=gutter(col,W);Y=gutter(row,H)
    x,y=SIZES[k]; ratio=(x/y)/(W/H)
    ret=[]
    for row_i in range(ROWS[k]):
      for col_i in range(4):
        f=im.crop((X[col_i],Y[row_i],X[col_i+1],Y[row_i+1]))
        for group in components(f):
            if len(group)<(5 if k not in ('effects','rewards') else 2):
                for p in group:f.putpixel(p,(0,0,0,0))
        b=f.getbbox(); assert b,(k,row_i,col_i)
        q=f.crop(b)
        q=q.resize((max(1,round(q.width*ratio)),q.height),Image.Resampling.NEAREST)
        ret.append(q)
    return ret
B=(64,56); anchor=(32,53)
def cel(q,step):
    out=Image.new('RGBA',B); a=q.load(); b=out.load();w,h=q.size
    for y in range(B[1]):
      for x in range(B[0]):
        u=(w-1)/2+(x-31.5)*step;v=(h-.5)+(y-52.7)*step
        hits=[]
        for dx,dy in [(0,0),(-.3,-.3),(-.3,.3),(.3,-.3),(.3,.3)]:
            xx,yy=round(u+dx*step),round(v+dy*step)
            if 0<=xx<w and 0<=yy<h and a[xx,yy][3]:hits.append(a[xx,yy])
        if len(hits)>=3:b[x,y]=Counter(hits).most_common(1)[0][0]
    assert out.getbbox()
    return out
def icon(q,wh,limit=None,placement='center'):
    w,h=wh; a,b=limit or (w-2,h-2); x,y=q.size
    st=max(x/a,y/b)
    q=q.resize((max(1,round(x/st)),max(1,round(y/st))),Image.Resampling.NEAREST)
    out=Image.new('RGBA',wh)
    v=(h-q.height)//2 if placement!='floor' else h-q.height-2
    out.paste(q,((w-q.width)//2,v))
    assert out.getbbox()
    return out
def strip(images):
    w,h=images[0].size
    out=Image.new('RGBA',(w*len(images),h))
    for i,img in enumerate(images):out.paste(img,(i*w,0))
    return out
def f(sz,b=False):return ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',sz)
def label(d,x,y,s,sz=15,b=False):d.text((x,y),s,font=f(sz,b),fill='#fde6c1' if b else '#e4cfc2')
def bigput(canvas,img,xy,s): 
    q=img.resize((img.width*s,img.height*s),Image.Resampling.NEAREST)
    canvas.paste(q,xy,q)
raw={}
bodies={}
for k in ROWS:
    if k not in SIZES or not list((P/'intake').glob(k+'-*.rle')):continue
    raw[k]=source(k)
    if k in ('effects','rewards'):continue
    q=raw[k][:10 if k=='defeat' else 16]
    scale_by={'core':48,'volley':48,'spin':48,'eruption':48,'states':47,'defeat':50}[k]
    if k=='defeat': focus=q[:6]
    elif k=='states':focus=q[2:8]+q[12:15]
    elif k=='spin':focus=[q[i] for i in [0,1,2,7,8,9,10,15]]
    else:focus=q
    step=max(median(x.width for x in focus)/scale_by,max(x.width for x in q)/59,max(x.height for x in q)/50)
    bodies[k]=[cel(img,step) for img in q]
    for i,im in enumerate(bodies[k]):im.save(N/f'{k}-{i:02}.png')
    print(k,round(step,2),[i.getbbox() for i in bodies[k]][:4])
def contact(sets):
    if not sets:return
    sheet=Image.new('RGB',(900,102+len(sets)*130),'#252027')
    d=ImageDraw.Draw(sheet);label(d,20,13,'Floor 80 | Cindershell new animation',35,True)
    label(d,22,63,'Native pixels | newly generated full-body poses | not live gameplay',17)
    for idx,(nm,ims) in enumerate(sets):
        y=92+idx*130;d.rounded_rectangle((18,y,882,y+118),radius=8,fill='#392c34');label(d,30,y+8,nm,16,True)
        for j,im in enumerate(ims[:12]):bigput(sheet,im,(24+j*70,y+43),1)
    sheet.save(P/'Cindershell-Frame-Check.png')
if set(raw)!=set(ROWS):
    contact(list(bodies.items()))
    if 'core' in bodies:
        frames=[]
        for img in bodies.get('volley',bodies['core'])[::1]:
            q=Image.new('RGB',(550,320),'#252027');d=ImageDraw.Draw(q);label(d,20,10,'Cindershell | First motion',30,True)
            d.line((56,276,490,276),fill='#735257');bigput(q,img,(147,64),4);frames.append(q)
        frames[0].save(P/'Cindershell-First-Motion.gif',save_all=True,append_images=frames[1:],duration=140,loop=0)
    raise SystemExit()
F={}
def assign(k,i,n,s):F['cindershell-'+s]=bodies[k][i:i+n]
for j,name in enumerate(['idle','idle-side','move','move-side']):assign('core',j*4,4,name)
for j,n,s in [(0,2,'sleep'),(2,4,'wake'),(6,2,'hurt'),(8,4,'stagger'),(12,3,'recovery')]:assign('states',j,n,s)
assign('defeat',0,4,'phase-roar');assign('defeat',4,6,'death')
for k,a in [('volley','fireball-volley'),('spin','shell-spin'),('eruption','eruption')]:
 for face,suf in [(0,''),(8,'-side')]:
  for j,n,beat in [(0,3,'windup'),(3,2,'hold'),(5,3,'strike')]:
    assign(k,face+j,n,a+'-'+beat+suf)
e=raw['effects'];r=raw['rewards']; q=raw['defeat']
fx={
'cindershell-fireball':([i.rotate(45,Image.Resampling.NEAREST,expand=True).crop(i.rotate(45,Image.Resampling.NEAREST,expand=True).getbbox()) for i in q[10:14]],(14,14),'center'),
'cindershell-fire-splash':(q[14:16]+e[:2],(27,20),'floor'),
'cindershell-heat-ring':(e[2:6],None,'center'),
'cindershell-lava-crack':(e[6:9],(14,12),'center'),
'ember-sprite-move':(e[9:13],(13,14),'floor'),
'ember-sprite-poof':(e[13:16]+r[:1],(13,13),'floor')
}
for nm,(seq,fit,place) in fx.items():
    c=OLD[nm];wh=(c['frame_width'],c['frame_height'])
    if nm=='cindershell-heat-ring':F[nm]=[icon(i,wh,(a,round(a*.44)),place) for i,a in zip(seq,[30,43,53,60])]
    else:F[nm]=[icon(i,wh,fit,place) for i in seq]
for idx,name in [(1,'trophy-cindershell'),(2,'weapon-cinderguard-sword'),(3,'boots-cinderstep-boots'),(8,'wall-trophy-cindershell')]:
    c=OLD[name];F[name]=[icon(r[idx],(c['frame_width'],c['frame_height']))]
hat=Image.new('RGBA',(20,80))
for i in range(4):hat.paste(icon(r[4+i],(20,20),limit=(17,15)),(0,i*20))
F['hat-little-volcano-hat']=[hat]
assert set(F)==set(OLD),set(F)^set(OLD)
meta={}
for name,seq in F.items():
    old=OLD[name];w,h=seq[0].size
    assert len(seq)==(4 if name=='cindershell-stagger' else old['frames']),(name,len(seq),old['frames'])
    assert all(im.size==(w,h) and im.getbbox() for im in seq),name
    assert len(set(im.tobytes() for im in seq))==len(seq),name
    if (w,h)==B:
        assert all(0<im.getbbox()[0] and im.getbbox()[2]<w and 0<im.getbbox()[1] and im.getbbox()[3]<h for im in seq),name
    p=S/old['file'];image=strip(seq); image.save(p)
    with Image.open(p) as im:assert im.tobytes()==image.tobytes()
    meta[name]=dict(old,file=p.name,frame_width=w,frame_height=h,frames=len(seq),frame_ms=CONFIG['Strips']['stagger']['FrameMs'] if name=='cindershell-stagger' else old['frame_ms'],sha256=hashlib.sha256(p.read_bytes()).hexdigest())
    if (w,h)==B:meta[name]['anchor_px']=list(anchor)
for k,v in CONFIG['Strips'].items():
    nxt=meta[v['File']]
    assert v.get('Start',0)+len(v['FrameMs'])<=nxt['frames']
    if (nxt['frame_width'],nxt['frame_height'])==B:v.update(FrameWidth=B[0],FrameHeight=B[1],AnchorX=anchor[0],AnchorY=anchor[1])
    else:assert (v['FrameWidth'],v['FrameHeight'])==(nxt['frame_width'],nxt['frame_height'])
config=P/'runtime-preview/src/StardewBaddies/assets/art/cindershell.json';config.parent.mkdir(exist_ok=True,parents=True)
config.write_text('// Floor 80 line art revision candidate; generated by pack_cindershell.py.\n'+json.dumps(CONFIG,indent=2)+'\n',encoding='utf8')
(P/'production-manifest.json').write_text(json.dumps({'boss':'Cindershell','floor':80,'body_cell':B,'body_anchor':anchor,'assets':meta},indent=2),encoding='utf8')
contact(list(F.items()))
turns=[('Heavy walk',['move','move-side']),('Fireball volley',['fireball-volley-windup-side','fireball-volley-hold-side','fireball-volley-strike-side']),('Shell spin',['shell-spin-windup','shell-spin-hold','shell-spin-strike']),('Eruption',['eruption-windup','eruption-hold','eruption-strike']),('Roar and defeat',['phase-roar','death'])]
frames=[]; durations=[]
for title,moves in turns:
 for move in moves:
  for i,img in enumerate(F['cindershell-'+move]):
    q=Image.new('RGB',(550,345),'#251e24');d=ImageDraw.Draw(q)
    label(d,18,12,'Floor 80 | Cindershell',31,True);label(d,20,55,title,19,True)
    d.line((43,290,505,290),fill='#765359')
    for x in range(43,505,64):d.line((x,282,x,293),fill='#765359')
    bigput(q,img,(147,78),4)
    label(d,20,311,'4x game pixels | staged candidate, not installed',15)
    frames.append(q);durations.append(CONFIG['Strips'][move]['FrameMs'][i]+(80 if i==len(F['cindershell-'+move])-1 else 0))
g=P/'Cindershell-Floor80-Redraw.gif';frames[0].save(g,save_all=True,append_images=frames[1:],duration=durations,loop=0,optimize=True)
with Image.open(g) as im:assert im.n_frames==len(frames)
floor=Image.new('RGB',(900,380),'#272127'); d=ImageDraw.Draw(floor);label(d,20,18,'Cindershell | Same-scale read',34,True)
d.line((40,300,860,300),fill='#765359')
for x in range(40,860,64):d.line((x,292,x,310),fill='#765359')
d.rounded_rectangle((118,191,160,299),radius=2,fill='#82727a')
label(d,79,318,'Farmer height: 27 px');label(d,298,318,'Cindershell idle');label(d,600,318,'Raised eruption')
bigput(floor,F['cindershell-idle'][0],(230,88),4)
bigput(floor,F['cindershell-eruption-strike'][0],(564,88),4)
floor.save(P/'Cindershell-Scale-Check.png')
z=P/'Cindershell-Floor80-Build-Candidate.zip'
with zipfile.ZipFile(z,'w',zipfile.ZIP_DEFLATED) as zip:
    for f0 in [config]+list(S.glob('*.png')):zip.write(f0,f0.relative_to(P/'runtime-preview').as_posix())
    for f0 in [P/'production-manifest.json',P/'Cindershell-Scale-Check.png',g]:zip.write(f0,f0.name)
with zipfile.ZipFile(z) as zip:assert zip.testzip() is None
print('Idle visible bounds:',F['cindershell-idle'][0].getbbox())
print('VALIDATED',len(meta),sum(x['frames'] for x in meta.values()),len(CONFIG['Strips']))

