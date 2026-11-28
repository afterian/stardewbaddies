from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from collections import deque,Counter
from statistics import median
import json,hashlib
P=Path(__file__).resolve().parent
A=P.parent.parent/'exports'
V=P.parent/'rootmother-scale-v03/native-56x48'
colors=[(0,0,0,0)]+[(*bytes.fromhex(c),255) for c in '1c1820 271b21 36201f 4a2622 623024 7e3929 99472c b65c34 ca7040 de8850 e99d5c 9a5c23 b97629 d08b30 e3a242 f2b64f fed86a ffe58c fff2b5 464521 555628 6d762e 818933 9b9b39 b2a84b 647529 86972a a1b838 c0d245 e1ea65 f0f8bd fff3db 512e2c 6d372d ac4d35 6e512a b6ce64 dff34c 392642 d995a2'.split()]
chars='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'
codes={x:i for i,x in enumerate(chars)}
modes=['motion','burrow','acid','states','defeat']
masters=P/'masters';masters.mkdir(exist_ok=True)
native=P/'native';native.mkdir(exist_ok=True)
packed=P/'runtime-preview/artwork/exports';packed.mkdir(parents=True,exist_ok=True)
N=512
def read(key):
    r=''.join(f.read_text('ascii') for f in sorted((P/'intake').glob(key+'-*.rle')))
    a=bytearray()
    for i in range(0,len(r),2): a.extend([codes[r[i]]]*(1+codes[r[i+1]]))
    assert len(a)==N*N,(key,len(a))
    img=Image.new('RGBA',(N,N));img.putdata([colors[v] for v in a]);img.save(masters/(key+'.png'));return img
def split(im):
    # Locate invisible gutters near the four expected cell boundaries.
    a=im.getchannel('A'); px=a.load()
    tots=[[sum(px[x,y]>0 for y in range(512)) for x in range(512)],[sum(px[x,y]>0 for x in range(512)) for y in range(512)]]
    bounds=[[0]+[min(range(k-18,k+19),key=lambda n:(s[n],abs(n-k))) for k in [128,256,384]]+[512] for s in tots]
    xx,yy=bounds
    return [im.crop((xx[x],yy[y],xx[x+1],yy[y+1])) for y in range(4) for x in range(4)]
def clean(q):
    # Remove tiny key-color fringe islands; retain intentionally drawn dirt clods.
    w,h=q.size;a=q.load();opaque={(x,y) for y in range(h) for x in range(w) if a[x,y][3]}
    while opaque:
        z=opaque.pop();cluster=[z];q2=deque([z])
        while q2:
            x,y=q2.popleft()
            for v in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
                if v in opaque:opaque.remove(v);q2.append(v);cluster.append(v)
        if len(cluster)<7:
            for x,y in cluster:a[x,y]=(0,0,0,0)
    return q
def width(v):x,y,X,Y=v.getbbox();return X-x
def register(im,k):
    px=im.load()
    x,y,X,Y=im.getbbox(); cx=(x+X-1)/2
    # Box vote with crisp alpha. A single scale within each source batch,
    # not independent fit-to-box. Reference height comes from the common feet.
    out=Image.new('RGBA',(56,48))
    for yy in range(48):
        for xx in range(56):
            Cx=cx+(xx-27.5)*k;Cy=Y-.5+(yy-45.6)*k
            hits=[]
            for fy in (-.32,0,.32):
                for fx in (-.32,0,.32):
                    a,b=round(Cx+fx*k),round(Cy+fy*k)
                    if 0<=a<im.width and 0<=b<im.height:
                        q=px[a,b]
                        if q[3]:hits.append(q)
            if len(hits)>=5:out.putpixel((xx,yy),Counter(hits).most_common(1)[0][0])
    return out
bases={'motion':[0,1,2,3,4,5,6,7],'burrow':[0,1,5,8,9,13,14],'acid':[0,1,2,3,4,8,9,10,11,12],'states':[2,3,4,5,8,9,10,11],'defeat':[0,1,2,3,4,5,6,7,8,9]}
allkeys={}
for key in modes:
    parts=[clean(x) for x in split(read(key))]
    assert all(x.getbbox() for x in parts),(key,'missing cell')
    sel=[width(parts[i]) for i in bases[key]]
    goal={'motion':39,'burrow':42,'acid':40,'states':40,'defeat':40}[key]
    step=max(median(sel)/goal,max(map(width,parts[:12] if key=='defeat' else parts))/52,max(v.getbbox()[3]-v.getbbox()[1] for v in parts[:12] if key=='defeat' or v.getbbox())/44)
    allkeys[key]=[register(q,step) for q in parts]
    print(key,round(step,2),[width(q) for q in allkeys[key]])
    for i,q in enumerate(allkeys[key]):q.save(native/f'{key}-{i:02}.png')
mapping={
'idle':('motion',range(0,4)), 'idle-side':('motion',range(4,8)),'move':('motion',range(8,12)),'move-side':('motion',range(12,16)),
'burrow-windup':('burrow',range(0,3)),'burrow-hold':('burrow',range(3,5)),'burrow-strike':('burrow',range(5,8)),
'burrow-windup-side':('burrow',range(8,11)),'burrow-hold-side':('burrow',range(11,13)),'burrow-strike-side':('burrow',range(13,16)),
'acid-line-windup':('acid',range(0,3)),'acid-line-hold':('acid',range(3,5)),'acid-line-strike':('acid',range(5,8)),
'acid-line-windup-side':('acid',range(8,11)),'acid-line-hold-side':('acid',range(11,13)),'acid-line-strike-side':('acid',range(13,16)),
'sleep':('states',range(0,2)),'wake':('states',range(2,6)),'hurt':('states',range(6,8)),'phase-roar':('states',range(8,12)),
'stagger':('defeat',range(0,3)),'recovery':('defeat',range(3,6)),'death':('defeat',range(6,12)),
'burrow-mound':('defeat',range(12,15))}
# Keep the accepted key shapes in the finished clips for the moments Ken saw.
appr={'idle':{0:'idle-front'},'idle-side':{0:'idle-side'},'move-side':{0:'scuttle-reach'},'burrow-windup-side':{1:'dig-brace',2:'dig-into-floor'},'burrow-strike-side':{0:'erupt-rise',1:'erupt-apex',2:'erupt-landing'},'acid-line-windup-side':{2:'acid-charge'},'acid-line-strike-side':{1:'acid-release'}}
artjson=P.parents[2]/'src/StardewBaddies/assets/art/rootmother.json'
source=json.loads('\n'.join(x for x in artjson.read_text(encoding='utf-8-sig').splitlines() if not x.lstrip().startswith('//')))
frames={}
meta={}
for clip,(key,i) in mapping.items():
    q=[allkeys[key][n] for n in i];defn=source['Strips'][clip]
    for pos,n in appr.get(clip,{}).items():
        with Image.open(V/(n+'.png')) as t:q[pos]=t.copy()
    w,h=56,48
    if clip=='burrow-mound':
        h=24
        q=[c.crop((0,24,56,48)) for c in q]
        assert all(c.getbbox()[1]>0 for c in q),'mound is taller than its expected crop'
    assert len(q)==len(defn['FrameMs']),(clip,'frame count')
    assert len({c.tobytes() for c in q})==len(q),(clip,'duplicate drawings')
    assert all(c.width==w and c.height==h and c.getbbox() and c.getbbox()[0]>0 and c.getbbox()[2]<w for c in q),clip
    strip=Image.new('RGBA',(w*len(q),h))
    for idx,c in enumerate(q):strip.paste(c,(idx*w,0))
    name='rootmother-'+clip+'.png';strip.save(packed/name)
    with Image.open(packed/name) as re:assert re.tobytes()==strip.tobytes()
    defn.update(FrameWidth=w,FrameHeight=h,AnchorX=28,AnchorY=46 if clip!='burrow-mound' else 20)
    meta[name]={'cell':[w,h],'origin':[defn['AnchorX'],defn['AnchorY']],'frames':len(q),'frame_ms':defn['FrameMs'],'loop':defn['Loop'],'sha256':hashlib.sha256((packed/name).read_bytes()).hexdigest()}
    frames[clip]=q
dest=P/'runtime-preview/src/StardewBaddies/assets/art';dest.mkdir(parents=True,exist_ok=True)
(dest/'rootmother.json').write_text('// Rootmother V04 local build candidate. See art process handoff.\n'+json.dumps(source,indent=2)+'\n',encoding='utf8')
(P/'production-manifest.json').write_text(json.dumps(meta,indent=2),encoding='utf8')
def font(sz,b=False):return ImageFont.truetype('C:/Windows/Fonts/'+('segoeuib.ttf' if b else 'segoeui.ttf'),sz)
def drawtxt(d,xy,t,s=17,b=False):d.text(xy,t,font=font(s,b),fill='#f9e8ce' if b else '#dfcec2')
def put(dst,s,xy,z):
    s=s.resize((s.width*z,s.height*z),Image.Resampling.NEAREST);dst.paste(s,xy,s)
contact=Image.new('RGB',(1110,((len(frames)+2)//3)*146+75),'#252530');d=ImageDraw.Draw(contact)
drawtxt(d,(19,12),'Rootmother | Full animation frame check',36,True)
for j,(name,views) in enumerate(frames.items()):
    x=19+(j%3)*365;y=67+(j//3)*146
    d.rounded_rectangle((x,y,x+344,y+132),radius=8,fill='#3a3341')
    drawtxt(d,(x+8,y+4),name,17,True)
    sx=2 if len(views)<=3 else 1
    for k,c in enumerate(views):put(contact,c,(x+6+k*56*sx,y+30),sx)
contact.save(P/'Rootmother-Full-Frame-Check.png')
card=Image.new('RGB',(710,397),'#272632');d=ImageDraw.Draw(card)
drawtxt(d,(24,14),'Floor 20 | Rootmother',36,True)
drawtxt(d,(26,62),'Full animation pass at the approved boss scale  |  4× pixels',17)
d.rounded_rectangle((24,95,685,365),radius=12,fill='#3a3341')
d.line((65,320,645,320),fill='#64515e')
beats=[('Wake up',['sleep','wake']),('Scuttle',['move-side','move-side','move']),('Burrow',['burrow-windup-side','burrow-hold-side','burrow-strike-side']),('Acid spit',['acid-line-windup-side','acid-line-hold-side','acid-line-strike-side']),('Roar',['phase-roar']),('Stagger and recover',['stagger','recovery']),('Defeat',['death'])]
imgs=[];ms=[]
for nm,seq in beats:
    for clip in seq:
        for ix,c in enumerate(frames[clip]):
            page=card.copy();d=ImageDraw.Draw(page)
            put(page,c,(243,136),4)
            drawtxt(d,(47,108),nm,20,True)
            imgs.append(page);ms.append(source['Strips'][clip]['FrameMs'][ix]+(90 if ix==len(frames[clip])-1 else 0))
g=P/'Rootmother-V04-Animation-Review.gif'
imgs[0].save(g,save_all=True,append_images=imgs[1:],duration=ms,loop=0,optimize=True)
with Image.open(g) as r: assert r.n_frames==len(imgs)
print('Validated',len(meta),'strips;',sum(v['frames'] for v in meta.values()),'distinct cells by strip; review GIF',len(imgs),'frames')

