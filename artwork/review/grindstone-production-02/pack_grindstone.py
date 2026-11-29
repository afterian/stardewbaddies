from __future__ import annotations
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from collections import Counter,deque
from statistics import median
from zipfile import ZipFile,ZIP_DEFLATED
import argparse,hashlib,json,math
P=Path(__file__).resolve().parent
ROOT=P.parents[2]
old=P.parent/'grindstone-production-01'
masterdir=P/'masters';masterdir.mkdir(exist_ok=True)
pre=P/'runtime-preview'
export=pre/'artwork/exports';export.mkdir(parents=True,exist_ok=True)
alpha='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'
palette=[(0,0,0,0)]+[(*bytes.fromhex(x),255) for x in (P/'palette.txt').read_text('ascii').split()]
dimensions=json.loads((P/'source-dimensions.json').read_text('ascii'))
def clean(im,threshold):
    if not im.getbbox():raise ValueError('empty generated drawing')
    im=im.crop(im.getbbox());p=im.load()
    w,h=im.size
    plane={(x,y) for y in range(h) for x in range(w) if p[x,y][3]}
    groups=[]
    while plane:
        g=plane.pop();seen=[g];todo=deque([g])
        while todo:
            x,y=todo.popleft()
            for pt in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
                if pt in plane:plane.remove(pt);todo.append(pt);seen.append(pt)
        groups.append(seen)
    largest=max(map(len,groups))
    for grp in groups:
        if len(grp)<min(threshold,max(2,largest//9)):
            for x,y in grp:p[x,y]=(0,0,0,0)
    return im.crop(im.getbbox())
def load(k,rows=4,cols=4):
    pw,ph=112*cols,112*rows
    raw=''.join(f.read_text('ascii') for f in sorted((P/'intake').glob(k+'-*.rle')))
    a=bytearray()
    for i in range(0,len(raw),2):a.extend([alpha.index(raw[i])]*(1+alpha.index(raw[i+1])))
    assert len(a)==pw*ph,(k,len(a),pw,ph)
    im=Image.new('RGBA',(pw,ph));im.putdata([palette[i] for i in a]);im.save(masterdir/(k+'.png'))
    plane=im.getchannel('A').load()
    xproj=[sum(plane[x,y] for y in range(ph)) for x in range(pw)]
    yproj=[sum(plane[x,y] for x in range(pw)) for y in range(ph)]
    X=[0]+[min(range(i-17,i+18),key=lambda z:(xproj[z],abs(i-z))) for i in range(112,pw,112)]+[pw]
    Y=[0]+[min(range(i-17,i+18),key=lambda z:(yproj[z],abs(i-z))) for i in range(112,ph,112)]+[ph]
    raw_w,raw_h=dimensions[k]
    correction=(raw_w/raw_h)/(pw/ph)
    result=[]
    for y in range(rows):
        for x in range(cols):
            u=im.crop((X[x],Y[y],X[x+1],Y[y+1]))
            try: q=clean(u,4 if k=='extras' else 8)
            except ValueError as ex:raise ValueError((k,x,y)) from ex
            if abs(correction-1)>.02:q=q.resize((max(1,round(q.width*correction)),q.height),Image.Resampling.NEAREST)
            result.append(q)
    print(k,[(q.width,q.height) for q in result])
    return result
BW,BH,AX,AY=72,64,36,60
def resample(im,size,step,ax,ay,bottom=True):
    W,H=size;p=im.load();w,h=im.size;out=Image.new('RGBA',size);dest=out.load()
    # Median vote at the authored sprite scale; never fit body cels individually.
    sy=h-.5 if bottom else (h-1)/2
    for y in range(H):
        for x in range(W):
            mx=(w-1)/2+(x-ax+.5)*step
            my=sy+(y-ay+.5)*step
            hits=[]
            for u,v in [(0,0),(-.32,-.32),(.32,-.32),(-.32,.32),(.32,.32)]:
                a,b=round(mx+u*step),round(my+v*step)
                if 0<=a<w and 0<=b<h and p[a,b][3]>0:hits.append(p[a,b])
            if len(hits)>=3:dest[x,y]=Counter(hits).most_common(1)[0][0]
    if not out.getbbox():raise ValueError(('empty output',im.size,size,step))
    return out
def bodypack(src,normal,target=45):
    base=median(src[i].height for i in normal)/target
    step=max(base,max(u.width for u in src)/68,max(u.height for u in src)/57)
    out=[resample(u,(BW,BH),step,AX,AY) for u in src]
    assert all(1<=q.getbbox()[0] and q.getbbox()[2]<BW-1 and q.getbbox()[1]>=1 for q in out)
    return out,step
def fxpack(src,size,extent,anchor,share=True,bottom=False):
    W,H=size;ew,eh=extent
    steps=[max(q.width/ew,q.height/eh) for q in src]
    if share:steps=[max(steps)]*len(src)
    return [resample(q,size,max(s,.85),*anchor,bottom) for q,s in zip(src,steps)]
def font(n,b=False):
    return ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',n)
def label(d,xy,msg,n=17,b=False):
    d.text(xy,msg,font=font(n,b),fill='#ffebcf' if b else '#d6c8ba')
def put(dst,im,x,y,z):
    im=im.resize((im.width*z,im.height*z),Image.Resampling.NEAREST);dst.paste(im,(x,y),im)
def board(files):
    keys=list(files);cols=3;cw=360;rh=140
    im=Image.new('RGB',(1110,105+math.ceil(len(keys)/cols)*rh),'#242530');d=ImageDraw.Draw(im)
    label(d,(20,13),'Floor 70 | Old Grindstone',37,True)
    label(d,(21,62),'Redraw registration, one native pixel per art pixel',18)
    for i,key in enumerate(keys):
        x=21+(i%cols)*cw;y=96+(i//cols)*rh
        d.rounded_rectangle((x,y,x+340,y+128),radius=8,fill='#39323b')
        label(d,(x+12,y+6),key.replace('grindstone-','').removesuffix('.png'),16,True)
        seq=files[key]
        for j,img in enumerate(seq):put(im,img,x+13+(j%4)*78,y+26+(j//4)*53,1)
    im.save(P/'Old-Grindstone-Frame-Review.png')
def animate(clips,timing,title,name,old_frames=None):
    fg=[];durs=[]
    for k,seq in clips.items():
        for i,img in enumerate(seq):
            b=Image.new('RGB',(780,408),'#24242f');d=ImageDraw.Draw(b)
            label(d,(24,14),title,34,True);label(d,(24,61),k.replace('-',' ').title(),20)
            d.rounded_rectangle((23,95,755,380),radius=12,fill='#39333e')
            for j in range(10):d.line((64+j*64,324,64+j*64,354),fill='#594a5b')
            d.line((64,354,706,354),fill='#726171',width=2)
            if old_frames:
                a=old_frames.get(k,[]);u=a[i] if i<len(a) else None
                if u:put(b,u,197-u.width*2,354-u.height*4,4)
                label(d,(60,115),'Current art',16,True);label(d,(410,115),'New drawn pose',16,True)
                put(b,img,573-img.width*2,354-AY*4,4)
            else:put(b,img,390-img.width*2,354-AY*4,4)
            fg.append(b);durs.append(timing[k][i]+(230 if i==len(seq)-1 else 0))
    f=P/name;fg[0].save(f,save_all=True,append_images=fg[1:],duration=durs,loop=0,optimize=True)
    with Image.open(f) as gif:assert gif.n_frames==len(fg),(gif.n_frames,len(fg))
    fg[0].save(P/(name.removesuffix('.gif')+'.png'))
def build():
    manifest=json.loads((old/'grindstone-layout.json').read_text('utf-8-sig'))
    jsonpath=ROOT/'src/StardewBaddies/assets/art/grindstone.json'
    config=json.loads('\n'.join(l for l in jsonpath.read_text('utf-8-sig').splitlines() if not l.lstrip().startswith('//')))
    parser=argparse.ArgumentParser();parser.add_argument('--preview',action='store_true')
    opt=parser.parse_args()
    names=['locomotion','slam'] if opt.preview else ['locomotion','wake','death','slam','roll','toss','extras']
    raw={k:load(k,6 if k=='extras' else 4) for k in names}
    samples={'locomotion':(list(range(4)),45),'wake':([4,5,6,7],44),'death':([0,1,2,4,5],45),'slam':([0,1,5,6,8,9,13,14],47),'roll':([0,1,8,9],43),'toss':([1,2,5,6,9,10,13,14],46)}
    counts={'locomotion':16,'wake':14,'death':10,'slam':16,'roll':16,'toss':16}
    sets={}
    for k,src in raw.items():
        if k=='extras':continue
        sets[k],st=bodypack(src[:counts[k]],*samples[k])
        print('normal scale',k,round(st,2))
    idle=sets['locomotion'][0];x,y,X,Y=idle.getbbox()
    print('front visible width / height',X-x,Y-y)
    timing=lambda k:config['Strips'][k]['FrameMs']
    if opt.preview:
        pc={'idle':sets['locomotion'][:4],'slam-windup':sets['slam'][:3],'slam-hold':sets['slam'][3:5],'slam-strike':sets['slam'][5:8]}
        prev={}
        for k,im in pc.items():
            f=ROOT/'artwork/exports'/('grindstone-'+k+'.png')
            with Image.open(f) as old_im:prev[k]=[old_im.crop((48*j,0,48*j+48,48)).convert('RGBA') for j in range(len(im))]
        animate(pc,{k:timing(k) for k in pc},'Old Grindstone | First motion study','Old-Grindstone-Slam-Study.gif',prev)
        return
    files={}
    def body(k,board,n,count):
        files['grindstone-'+k+'.png']=sets[board][n:n+count]
    for i,k in enumerate(['idle','idle-side','move','move-side']):body(k,'locomotion',i*4,4)
    for k,i,n in [('sleep',0,2),('wake',2,4),('hurt',6,2),('recovery',8,3),('stagger',11,3)]:body(k,'wake',i,n)
    for k,i,n in [('phase-roar',0,4),('death',4,6)]:body(k,'death',i,n)
    for group,stem in [('slam','slam'),('roll','roll'),('toss','pebble-toss')]:
        for off,side in [(0,''),(8,'-side')]:
            for phase,i,n in [('windup',0,3),('hold',3,2),('strike',5,3)]:
                body(stem+'-'+phase+side,group,off+i,n)
    ex=raw['extras']
    for k,seq,size,extent,pivot,bot in [
        ('rock-ring',ex[:4],(96,96),(91,72),(48,52),False),
        ('roll-dust',ex[4:8],(32,16),(29,10),(16,13),True),
        ('pebble',ex[8:12],(16,16),(14,13),(8,8),False),
        ('pebble-land',ex[12:15],(16,16),(14,10),(8,12),True)]:
        files['grindstone-'+k+'.png']=fxpack(seq,size,extent,pivot,True,bot)
    for k,i,s,e in [
        ('trophy-grindstone',15,(16,16),(14,14)),('weapon-millstone-maul',16,(16,16),(14,14)),
        ('boots-gravel-treads',17,(16,16),(14,14)),('wall-trophy-grindstone',22,(48,32),(46,30))]:
        files[k+'.png']=fxpack(ex[i:i+1],s,e,(s[0]//2,s[1]//2),False)
    # Stardew hat art stacks down/right/left/up vertically.
    files['hat-mossy-brow-cap.png']=fxpack(ex[18:22],(20,20),(18,17),(10,10))
    assert set(files)==set(manifest),(set(files)-set(manifest),set(manifest)-set(files))
    meta={}
    for k,imgs in files.items():
        w,h=imgs[0].size;mm=manifest[k]
        assert len(imgs)==(4 if k.startswith('hat-') else mm['frames']),k
        hat=k.startswith('hat-')
        assert all(q.size==(w,h) and q.getbbox() and set(q.getchannel('A').get_flattened_data())=={0,255} for q in imgs),k
        assert len({q.tobytes() for q in imgs})==len(imgs),k
        strip=Image.new('RGBA',(w,h*len(imgs)) if hat else (w*len(imgs),h))
        for i,im in enumerate(imgs):strip.paste(im,(0,i*h) if hat else (i*w,0))
        f=export/k;strip.save(f)
        with Image.open(f) as im:assert im.tobytes()==strip.tobytes(),k
        info={'cell':[w,h],'frames':len(imgs),'frame_ms':([] if hat else mm['frame_ms']),'loop':mm['loop'],'origin':[AX,AY] if (w,h)==(BW,BH) else mm.get('origin'),'sha256':hashlib.sha256(f.read_bytes()).hexdigest()}
        if hat:info['layout']='vertical down/right/left/up'
        meta[k]=info
    for clip,v in config['Strips'].items():
        q=meta[v['File']+'.png']
        assert len(v['FrameMs'])==q['frames'],clip
        if q['cell']==[BW,BH]:v.update(FrameWidth=BW,FrameHeight=BH,AnchorX=AX,AnchorY=AY)
        assert [v['FrameWidth'],v['FrameHeight']]==q['cell'],clip
    cfg=pre/'src/StardewBaddies/assets/art/grindstone.json';cfg.parent.mkdir(parents=True,exist_ok=True)
    cfg.write_text('// Old Grindstone redraw staging. See art handoff.\n'+json.dumps(config,indent=2)+'\n',encoding='utf8')
    mf=P/'production-manifest.json';mf.write_text(json.dumps({'body_cell':[BW,BH],'body_origin':[AX,AY],'idle_opaque':[X-x,Y-y],'reference_farmer_drawn_height':27,'runtime_entries':len(config['Strips']),'files':meta},indent=2),encoding='utf8')
    board(files)
    key=['idle','move-side','wake','slam-windup-side','slam-hold-side','slam-strike-side','roll-windup','roll-hold','roll-strike','pebble-toss-windup-side','pebble-toss-hold-side','pebble-toss-strike-side','stagger','death']
    animate({k:files['grindstone-'+k+'.png'] for k in key},{k:timing(k) for k in key},'Floor 70 | Old Grindstone','Old-Grindstone-Redraw.gif')
    bundle=P/'Old-Grindstone-Floor70-Art-Candidate.zip'
    with ZipFile(bundle,'w',ZIP_DEFLATED) as z:
        for f in pre.rglob('*'):
            if f.is_file():z.write(f,f.relative_to(pre).as_posix())
        for f in [mf,P/'README.md',P/'Old-Grindstone-Frame-Review.png']:z.write(f,f.name)
    with ZipFile(bundle) as z:
        assert z.testzip() is None
        for n,t in meta.items():assert hashlib.sha256(z.read('artwork/exports/'+n)).hexdigest()==t['sha256']
    print(len(meta),'textures',sum(v['frames'] for v in meta.values()),'cels',len(config['Strips']),'runtime entries')
if __name__=='__main__':build()

