from pathlib import Path
from collections import Counter,deque
from statistics import median
from hashlib import sha256
from zipfile import ZipFile, ZIP_DEFLATED
from PIL import Image,ImageDraw,ImageFont
import json,sys
P=Path(__file__).resolve().parent
ROOT=P.parents[2]
STAGE=P/'runtime-preview'
EX=STAGE/'artwork/exports'
OUT=STAGE/'src/StardewBaddies/assets/art'
IN=P/'intake'
MASTER=P/'masters'
for f in (EX,OUT,MASTER):f.mkdir(parents=True,exist_ok=True)
OLD=ROOT/'artwork/review/warden-production-01'
HW=(80,72);ANCHOR=(40,65)
alphabet='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'
CH={c:i for i,c in enumerate(alphabet)}
def jread(f):return json.loads('\n'.join(z for z in f.read_text(encoding='utf-8-sig').splitlines() if not z.lstrip().startswith('//')))
def clean(im):
    box=im.getbbox()
    assert box,'Empty cel on generation board'
    im=im.crop(box);px=im.load()
    opaque={(x,y) for y in range(im.height) for x in range(im.width) if px[x,y][3]}
    while opaque:
        point=opaque.pop();cluster=[point];q=deque([point])
        while q:
            x,y=q.popleft()
            for t in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
                if t in opaque:opaque.remove(t);cluster.append(t);q.append(t)
        if len(cluster)<=3:
            for t in cluster:px[t]=(0,0,0,0)
    return im.crop(im.getbbox())
def load(key):
    n=448
    rgba=[(0,0,0,0)]+[(*bytes.fromhex(h),255) for h in (IN/'palette.txt').read_text().split()]
    data=''.join(f.read_text('ascii') for f in sorted(IN.glob(key+'-*.rle')))
    a=bytearray()
    for i in range(0,len(data),2):a.extend([CH[data[i]]]*(CH[data[i+1]]+1))
    assert len(a)==n*n,(key,len(a))
    im=Image.new('RGBA',(n,n));im.putdata([rgba[x] for x in a])
    im.save(MASTER/(key+'.png'))
    alpha=im.getchannel('A').load()
    xs=[sum(alpha[x,y]>0 for y in range(n)) for x in range(n)]
    ys=[sum(alpha[x,y]>0 for x in range(n)) for y in range(n)]
    seg=lambda pp:[0]+[min(range(z-23,z+24),key=lambda j:(pp[j],abs(z-j))) for z in (112,224,336)]+[n]
    xx,yy=seg(xs),seg(ys)
    coord=P/'board_dims.json'
    w,h=jread(coord)[key]
    ar=w/h
    c=[]
    for y in range(4):
        for x in range(4):
            try:u=clean(im.crop((xx[x],yy[y],xx[x+1],yy[y+1])))
            except AssertionError:raise ValueError((key,x,y,xx,yy))
            if abs(ar-1)>.01:u=u.resize((round(u.width*ar),u.height),Image.Resampling.NEAREST)
            c.append(u)
    print(key,(w,h),xx,yy, [u.size for u in c])
    return c
def native(q,k,gap):
    w,h=q.size;sx,sy=HW;px=q.load();d=Image.new('RGBA',HW);out=d.load()
    for y in range(sy):
        for x in range(sx):
            bx=(w-1)/2+(x-(sx-1)/2)*k
            by=h-.4+(y-(ANCHOR[1]-gap)-.1)*k
            sample=[]
            for t,s in [(0,0),(-.31,-.31),(.31,-.31),(-.31,.31),(.31,.31)]:
                u,v=round(bx+t*k),round(by+s*k)
                if 0<=u<w and 0<=v<h and px[u,v][3]:sample.append(px[u,v])
            if len(sample)>=3:out[x,y]=Counter(sample).most_common(1)[0][0]
    a=d.getbbox()
    assert a and 0<a[0]<a[2]<sx and 0<a[1]<a[3]<sy,a
    return d
def render(c,k,phase=None):
    mid={'motion':range(16),'rear':range(8),'pillar':[0,2,4,6,8,10,12,14],'gaze':[0,2,4,6,8,10,12,14],'shrink':[0,2,4,6,8,10,12,14],'states':range(2,14),'death':[0,1,2,3,8,9,10,11,12,13,14,15]}[k]
    body=c[:8] if k=='rear' else c
    z=max(median([c[i].height for i in mid])/54,max(u.width for u in body)/74,max(u.height for u in body)/57)
    result=[]
    for i,u in enumerate(body):
        if k=='death':g=6 if i<3 or i>=8 else [4,2,1,1,1][i-3]
        elif k=='states':g=2 if i<2 else 5 if i<4 else 6
        else:g=6
        if k in ('motion','rear'):g=[6,7,8,7][i%4]
        result.append(native(u,z,g))
    return result
def item(q,wh,limit=None):
    w,h=wh;lim=limit or (w-2,h-2);k=max(q.width/lim[0],q.height/lim[1])
    sz=max(1,round(q.width/k)),max(1,round(q.height/k))
    d=Image.new('RGBA',wh)
    d.paste(q.resize(sz,Image.Resampling.NEAREST),((w-sz[0])//2,(h-sz[1])//2))
    return d
def fx_pillar():
    o=[]
    for i,(x,y,by) in enumerate([(6,1,20),(6,4,31),(5,8,31),(3,21,31)]):
        im=Image.new('RGBA',(16,32));d=ImageDraw.Draw(im)
        if i<3:
            p=[(x,y+4),(10,y),(13,y+6),(12,by-4),(8,by),(4,by-5)]
            d.polygon(p,fill='#201127')
            d.polygon([(x+1,y+4),(10,y+1),(9,by-3),(7,by-2),(5,by-6)],fill='#57326b')
            d.polygon([(10,y+1),(12,y+6),(11,by-5),(9,by-2)],fill='#30173f')
            d.line([(x+1,y+4),(10,y+1),(12,y+6)],fill='#b888d0')
            d.line([(8,y+8),(7,by-6)],fill='#845aa1')
            if i==0:d.line([(3,1),(3,9)],fill='#744b91');d.line([(15,1),(15,7)],fill='#744b91')
            if i==2:d.line([(10,18),(9,20),(11,24),(9,27)],fill='#ead6fb');d.point([(2,29),(14,29),(2,24),(13,23)],fill='#a67ac0')
        else:
            d.polygon([(2,30),(5,24),(8,27),(10,22),(13,25),(15,31),(2,31)],fill='#281435')
            d.line([(3,29),(5,25),(8,28),(10,23),(12,26)],fill='#a074b7')
            d.point([(0,28),(14,23),(7,24),(14,30)],fill='#a074b7')
        o.append(im)
    return o
def fx_shadow():
    o=[]
    for i in range(2):
        im=Image.new('RGBA',(16,8));d=ImageDraw.Draw(im)
        d.polygon([(0,4),(4,1),(12,1),(15,4),(12,7),(4,7)],fill=(35,17,46,142+30*i))
        d.line([(2,4),(5,2),(10,2),(13,4),(10,6),(5,6),(2,4)],fill=(145,83,186,159+55*i))
        d.line([(6,4),(8,3),(10,4),(8,5),(6,4)],fill=(202,152,230,177+35*i))
        o.append(im)
    return o
def beam():
    o=[]
    for i in range(4):
        im=Image.new('RGBA',(16,16));d=ImageDraw.Draw(im)
        d.rectangle((0,6,15,9),fill='#7332a1')
        d.rectangle((0,7,15,8),fill='#ead0ff')
        p=2+i*2
        d.line([(p,5),(p+2,7),(p+1,8),(p+4,11)],fill='#bf82eb')
        d.line([(p,8),(p+3,8)],fill='#fff2ff')
        d.point([(p+1,4),(p+3,12)],fill='#a366ca')
        assert [im.getpixel((0,y)) for y in range(16)]==[im.getpixel((15,y)) for y in range(16)]
        o.append(im)
    return o
def edge():
    o=[]
    for i in range(4):
        im=Image.new('RGBA',(16,16));d=ImageDraw.Draw(im)
        d.rectangle((0,4,15,11),fill=(41,16,61,180))
        d.line([(0,6),(15,6)],fill='#6a348c');d.line([(0,9),(15,9)],fill='#9b55bb')
        for x,y in ((3+i*2,8),(12-i*2,6)):
            d.polygon([(x,y-3),(x+2,y-1),(x+1,y+3),(x-2,y+1)],fill='#3f2055')
            d.line([(x-1,y),(x,y-2),(x+1,y-1)],fill='#daa9ef')
        assert [im.getpixel((0,y)) for y in range(16)]==[im.getpixel((15,y)) for y in range(16)]
        o.append(im)
    return o
def font(n,b=False):return ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',n)
def paste(b,im,xy,s):
    q=im.resize((im.width*s,im.height*s),Image.Resampling.NEAREST);b.paste(q,xy,q)
def title(d,x,y,s,n=18,b=False):d.text((x,y),s,fill='#f0dbfa' if b else '#c9b5d6',font=font(n,b))
def makegif(seq,name):
    f=[];ms=[]
    for line,frames,times in seq:
        for q,t in zip(frames,times):
            b=Image.new('RGB',(600,430),'#171323');d=ImageDraw.Draw(b)
            title(d,26,17,'OBSIDIAN WARDEN  /  Floor 110',31,True)
            title(d,27,64,'Original redraw   /   game-scale 4x   /   art preview',16)
            d.rounded_rectangle((24,96,575,401),14,fill='#2d253c')
            for x in range(46,555,64):d.line((x,360,x,376),fill='#4d4160')
            d.line((45,376,554,376),fill='#877298')
            paste(b,q,(140,116),4)
            title(d,40,100,line,20,True);f.append(b);ms.append(t)
    f[0].save(P/name,save_all=True,append_images=f[1:],duration=ms,loop=0,optimize=True)
    with Image.open(P/name) as t:assert t.n_frames==len(f),(t.n_frames,len(f))
def run():
    cfg=jread(ROOT/'src/StardewBaddies/assets/art/warden.json')
    original=jread(OLD/'warden-verified-art-manifest.json')['assets']
    if '--first' in sys.argv:
        echo=render(load('pillar'),'pillar')
        makegif([('Pillar call / front',echo[:8],[150]*8),('Pillar call / right profile',echo[8:],[150]*8)],'Warden-Pillar-Call-Study.gif')
        return
    keys=['motion','pillar','gaze','shrink','states','death','rear']
    raw={k:load(k) for k in keys}
    scaled={k:render(v,k) for k,v in raw.items()}
    fs={}
    def setstrip(n,a):fs['warden-'+n+'.png']=a
    a=scaled['motion'];c=scaled['rear'];s=scaled['states'];dead=scaled['death']
    for n,frames in [('idle',a[:4]),('idle-side',a[4:8]),('move',a[8:12]),('move-side',a[12:16]),('idle-up',c[:4]),('move-up',c[4:8]),('sleep',s[:2]),('wake',s[2:6]),('hurt',s[6:8]),('recovery',s[8:11]),('stagger',s[11:14]),('phase-roar',s[14:]+dead[:2]),('death',dead[2:8])]:setstrip(n,frames)
    for k,name in [('pillar','pillar-call'),('gaze','gaze'),('shrink','arena-shrink')]:
        frames=scaled[k]
        for off,suffix in [(0,''),(8,'-side')]:
            for a,b,l in [(0,3,'windup'),(3,5,'hold'),(5,8,'strike')]:
                setstrip(name+'-'+l+suffix,frames[off+a:off+b])
    fs['warden-obsidian-pillar.png']=fx_pillar();fs['warden-pillar-shadow.png']=fx_shadow()
    fs['warden-gaze-beam.png']=beam();fs['warden-arena-edge.png']=edge()
    for n,i,wh in [('trophy-warden.png',8,(16,16)),('weapon-obsidian-watchblade.png',9,(16,16)),('boots-obsidian-greaves.png',10,(16,16)),('wall-trophy-warden.png',11,(48,32))]:fs[n]=[item(raw['rear'][i],wh)]
    hat='hat-sentinel-visor.png'
    fs[hat]=[item(raw['rear'][j],(20,20),(17,15)) for j in range(12,16)]
    assert set(fs)==set(original),(set(fs)-set(original),set(original)-set(fs))
    strips={v['File']+'.png':v for k,v in cfg['Strips'].items()}
    manifest={}
    for n,q in fs.items():
        w,h=q[0].size
        assert len(q)==original[n]['frames'],(n,len(q),original[n]['frames'])
        assert len({z.tobytes() for z in q})==len(q),(n,'duplicate cel')
        assert all(z.size==(w,h) and z.getbbox() for z in q),n
        if (w,h)!=HW:assert [w,h]==original[n]['cell'],n
        im=Image.new('RGBA',(w,h*len(q)) if n==hat else (w*len(q),h))
        for j,z in enumerate(q):im.paste(z,(0,h*j) if n==hat else (w*j,0))
        f=EX/n;im.save(f)
        with Image.open(f) as ins:assert ins.tobytes()==im.tobytes(),n
        data=dict(cell=[w,h],frames=len(q),layout='vertical' if n==hat else 'horizontal',sha256=sha256(f.read_bytes()).hexdigest())
        if n in strips:
            st=strips[n]
            assert len(q)==len(st['FrameMs']),n
            if (w,h)==HW:st.update(FrameWidth=w,FrameHeight=h,AnchorX=ANCHOR[0],AnchorY=ANCHOR[1])
            assert [w,h]==[st['FrameWidth'],st['FrameHeight']],n
            data.update(frame_ms=st['FrameMs'],loop=st['Loop'],origin=[st['AnchorX'],st['AnchorY']])
        manifest[n]=data
    (P/'production-manifest.json').write_text(json.dumps(manifest,indent=2))
    (OUT/'warden.json').write_text('// Warden art-only redraw candidate; no authored gameplay change.\n'+json.dumps(cfg,indent=2))
    c=Image.new('RGB',(1000,1030),'#21192c');d=ImageDraw.Draw(c);title(d,26,13,'WARDEN / native animation check',33,True)
    for j,(n,q) in enumerate(fs.items()):
        x,y=24+j%4*242,66+j//4*96
        title(d,x,y,n.removesuffix('.png'),12,True)
        for i,a in enumerate(q):
            if i==4:break
            if q[0].size==HW:
                bb=a.crop(a.getbbox())
                if bb.width>55 or bb.height>60:
                    bb.thumbnail((53,66),Image.Resampling.NEAREST)
                paste(c,bb,(x+i*57,y+19),1)
            else:paste(c,a,(x+i*51,y+19),1)
    c.save(P/'Warden-Frame-Review.png')
    clips=cfg['Strips']
    play=[]
    for group,title_ in [('move','Hover locomotion'),('move-side','Hover locomotion / profile'),('pillar-call','Pillar call'),('gaze','Gaze'),('arena-shrink','Arena shrink'),('phase-roar','Phase flare'),('death','Collapse')]:
        order=[group] if group in clips else [group+'-'+n for n in ('windup','hold','strike')]
        for k in order:play.append((title_,fs[clips[k]['File']+'.png'],clips[k]['FrameMs']))
    makegif(play,'Warden-Floor110-Redraw.gif')
    print('native idle opaque',fs['warden-idle.png'][0].getbbox())
    print(len(manifest),sum(len(t) for t in fs.values()),len(strips))
if __name__=='__main__':run()

