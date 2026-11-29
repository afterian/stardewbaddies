from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
from collections import Counter, deque
from statistics import median
import argparse, json, hashlib
from zipfile import ZipFile,ZIP_DEFLATED
P=Path(__file__).resolve().parent
R=P.parents[2]
OLD=P.parent/'embertwins-production-01'
SRC=json.loads((OLD/'embertwins-verified-art-manifest.json').read_text())['assets']
old_timing=json.loads((OLD/'native-timing-manifest.json').read_text())['assets']
cfgsrc=R/'src/StardewBaddies/assets/art/embertwins.json'
cfg=json.loads('\n'.join(x for x in cfgsrc.read_text(encoding='utf-8-sig').splitlines() if not x.lstrip().startswith('//')))
master=P/'masters';master.mkdir(exist_ok=True)
stage=P/'runtime-preview';out=stage/'artwork/exports'
A='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'
C={v:i for i,v in enumerate(A)}
pal=[(0,0,0,0)]+[(*bytes.fromhex(z),255) for z in (P/'palette.txt').read_text('ascii').split()]
size=(56,48);origin=(28,45)
def clean(q):
    px=q.load();w,h=q.size
    pts={(x,y) for y in range(h) for x in range(w) if px[x,y][3]}
    while pts:
        z=pts.pop();seen=[z];todo=deque([z])
        while todo:
            x,y=todo.popleft()
            for v in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                if v in pts:pts.remove(v);todo.append(v);seen.append(v)
        if len(seen)<=3:
            for x,y in seen:px[x,y]=(0,0,0,0)
    return q
def source(k,rows,cols,unit=112):
    fs=sorted((P/'intake').glob(k+'-*.rle'))
    if not fs:return None
    code=''.join(x.read_text('ascii') for x in fs)
    seq=bytearray()
    for i in range(0,len(code),2):seq.extend([C[code[i]]]*(1+C[code[i+1]]))
    W,H=cols*unit,rows*unit
    assert len(seq)==W*H,(k,len(seq),W*H)
    I=Image.new('RGBA',(W,H));I.putdata([pal[q] for q in seq])
    I.save(master/(k+'.png'))
    wh=json.loads((P/'intake'/(k+'-size.json')).read_text())
    f=(wh[0]/wh[1])/(W/H)
    a=I.getchannel('A').load()
    rc=[sum(a[x,y]>0 for x in range(W)) for y in range(H)]
    # Center boundary search beyond nominal grid but never crosses actor center.
    RY=[0]+[min(range(b-24,b+25),key=lambda z:(rc[z],abs(z-b))) for b in range(unit,H,unit)]+[H]
    parts=[]
    for j in range(rows):
        c=[sum(a[x,y]>0 for y in range(RY[j],RY[j+1])) for x in range(W)]
        RX=[0]+[min(range(b-25,b+26),key=lambda z:(c[z],abs(z-b))) for b in range(unit,W,unit)]+[W]
        for i in range(cols):
            q=clean(I.crop((RX[i],RY[j],RX[i+1],RY[j+1])))
            if not q.getbbox():raise ValueError((k,j,i,'empty source cell'))
            q=q.crop(q.getbbox())
            q=q.resize((max(1,round(q.width*f)),q.height),Image.Resampling.NEAREST)
            parts.append(q)
    return parts
def pixels(q,step, lift=0):
    out=Image.new('RGBA',size);d=out.load();r=q.load()
    for y in range(size[1]):
        for x in range(size[0]):
            sy=q.height-.5+(y-44.6+lift)*step
            sx=(q.width-1)/2+(x-27.5)*step
            hit=[]
            for fx,fy in [(0,0),(-.29,-.29),(.29,-.29),(-.29,.29),(.29,.29)]:
                xx,yy=round(sx+step*fx),round(sy+step*fy)
                if 0<=xx<q.width and 0<=yy<q.height:
                    v=r[xx,yy]
                    if v[3]:hit.append(v)
            if len(hit)>=3:d[x,y]=Counter(hit).most_common(1)[0][0]
    assert out.getbbox(),q.size
    return out
def icon(q, dim, fit, ground=None):
    scale=max(q.width/fit[0],q.height/fit[1])
    box=(max(1,round(q.width/scale)),max(1,round(q.height/scale)))
    u=q.resize(box,Image.Resampling.NEAREST)
    rgb=Image.new('RGBA',dim)
    rgb.paste(u,((dim[0]-box[0])//2,(dim[1]-box[1])//2 if ground is None else ground-box[1]))
    return rgb
modes=['locomotion','states','defeat','dash','cross','swap']
norm={'locomotion':range(8),'states':[6,7,9,10,11,12,13],'defeat':[0,1,3,4],'dash':[0,1,8,9],'cross':[0,1,3,8,9,11],'swap':[0,1,3,8,9,11]}
body={}
for mode in modes:
    c=source(mode,4,8)
    if c is None:continue
    assert len(c)==32
    body[mode]={}
    for j,t in enumerate(('fen','pip')):
        sel=c[j::2]
        aim=35 if t=='fen' else 23
        step=max(median(sel[n].height for n in norm[mode])/aim,max(q.width for q in sel)/51,max(q.height for q in sel)/43)
        lift = ([0,0,2,0,0,0,2,0,0,3,2,0,0,3,2,0] if t=='pip' and mode=='locomotion' else [0,0,0,0,0,1,4,0,0,0,0,0,0,1,4,0] if mode=='dash' else [0,0,0,3,4,0]+[0]*10 if mode=='states' else [0]*8+[0,6]+[0]*6 if mode=='defeat' else [0]*16)
        step=max(step,max(q.height/(42-up) for q,up in zip(sel,lift)))
        body[mode][t]=[pixels(q,step,up) for q,up in zip(sel,lift)]
        print(mode,t,round(step,2),[q.getbbox() for q in body[mode][t]][:4])
# Local repair: the source wake cel has a cream matte triangle between Fen's legs.
# Cream eyes and top flame elsewhere are not touched.
wake_artifact=body.get('states',{}).get('fen')
if wake_artifact:
    q=wake_artifact[3]
    for y in range(30,45):
        for x in range(22,40):
            r,g,b,a=q.getpixel((x,y))
            if a and r>210 and g>185 and b>166:q.putpixel((x,y),(0,0,0,0))
def font(sz,b=False):return ImageFont.truetype('C:/Windows/Fonts/segoeui'+('b' if b else '')+'.ttf',sz)
def txt(d,x,y,s,sz=16,b=False):d.text((x,y),s,font=font(sz,b),fill='#fbe5be' if b else '#e0cdc1')
def paste(board,q,xy,z):
    q=q.resize((q.width*z,q.height*z),Image.Resampling.NEAREST);board.paste(q,xy,q)
def movie(seqs,name):
    pics=[];times=[]
    for label,rows,ms in seqs:
        for i,(f,p) in enumerate(zip(rows['fen'],rows['pip'])):
            page=Image.new('RGB',(760,353),'#272530');d=ImageDraw.Draw(page)
            txt(d,23,13,'Floor 90 | The Ember Twins',37,True);txt(d,25,65,label,20,True)
            d.rounded_rectangle((26,100,734,326),radius=14,fill='#3c3340')
            d.line((45,291,716,291),fill='#735663')
            for x in range(60,711,64):d.line((x,285,x,299),fill='#735663')
            paste(page,f,(94,111),4);paste(page,p,(451,111),4)
            txt(d,180,298,'FEN',15,True);txt(d,548,298,'PIP',15,True)
            pics.append(page);times.append(ms[i])
    g=P/name;pics[0].save(g,save_all=True,append_images=pics[1:],duration=times,loop=0,optimize=True)
    with Image.open(g) as im:assert im.n_frames>=2
    pics[0].save(P/(g.stem+'-First.png'))
if 'locomotion' in body:
    leads=[('Idle | 4x, shared ground line',{t:s[:4] for t,s in body['locomotion'].items()},[350]*4)]
    if 'dash' in body:leads.append(('Mirror dash keys | staged at gameplay scale',{t:s[8:] for t,s in body['dash'].items()},[100,100,200,100,100,75,75,140]))
    movie(leads,'Ember-Twins-Scale-and-Motion-Review.gif')
args=argparse.ArgumentParser();args.add_argument('--preview',action='store_true');q=args.parse_args()
if q.preview:raise SystemExit()
assert set(body)==set(modes),set(body)
mapping={}
def add(mode,clip,b,e,side=False):
    for t,s in body[mode].items():mapping[f'embertwins-{clip}-{t}'+('-side' if side else '')+'.png']=s[b:e]
for c,i in [('idle',0),('move',8)]:
    add('locomotion',c,i,i+4);add('locomotion',c,i+4,i+8,True)
for c,b,e in [('sleep',0,2),('wake',2,6),('hurt',6,8),('recovery',8,11),('stagger',11,14)]:add('states',c,b,e)
add('defeat','phase-roar',0,4);add('defeat','death',4,10)
for k,v in [('dash','mirror-dash'),('cross','fire-cross'),('swap','swap')]:
    for i in (0,8):
        add(k,v+'-windup',i,i+3,bool(i));add(k,v+'-hold',i+3,i+5,bool(i));add(k,v+'-strike',i+5,i+8,bool(i))
effects=source('fx',4,4)
loot=source('loot',2,4)
assert effects and loot
for name,start,dim,limit,ground in [('dash-trail',0,(32,16),(29,11),14),('fire-tile',4,(16,16),(14,14),15),('swap-puff',8,(32,32),(27,25),29),('tether',12,(16,16),(16,10),None)]:
    sprites=[icon(r,dim,limit,ground) for r in effects[start:start+4]]
    if name=='tether':
        # Uniform side connectors make the renderer's horizontal tiling join.
        for t,s in enumerate(sprites):
            d=ImageDraw.Draw(s);d.line((0,8,2,8),fill='#a33a2c',width=3);d.line((13,8,15,8),fill='#a33a2c',width=3)
            d.line((0,8,3,8),fill='#ffd167');d.line((12,8,15,8),fill='#ffd167')
    mapping['ember-twins-'+name+'.png']=sprites
boots=source('boots',1,1)
assert boots
for i,n in enumerate(('trophy-embertwins','weapon-twinflame-daggers','boots-twinstep-boots','wall-trophy-embertwins')):
    w,h=SRC[n+'.png']['cell'];mapping[n+'.png']=[icon([loot[1],loot[2],boots[0],loot[3]][i],(w,h),(w-2,h-2))]
hat=Image.new('RGBA',(20,80))
for i,l in enumerate(loot[4:8]):hat.paste(icon(l,(20,20),(17,16)),(0,20*i))
mapping['hat-imp-horns.png']=[hat]
assert set(mapping)==set(SRC),(set(mapping)-set(SRC),set(SRC)-set(mapping))
manifest={};out.mkdir(parents=True,exist_ok=True)
for name,seq in mapping.items():
    w,h=seq[0].size
    if name=='hat-imp-horns.png':
        assert (w,h)==(20,80) and SRC[name]['frames']==4 and all(seq[0].crop((0,i*20,20,(i+1)*20)).getbbox() for i in range(4)),name
    else:assert len(seq)==SRC[name]['frames'],(name,len(seq))
    assert len({q.tobytes() for q in seq})==len(seq),(name,'duplicate native cels')
    for s in seq:
        assert s.size==(w,h) and s.getbbox() and set(s.getchannel('A').get_flattened_data())=={0,255},name
        if (w,h)==size:assert s.getbbox()[0]>0 and s.getbbox()[2]<w and s.getbbox()[1]>0 and s.getbbox()[3]<h,(name,s.getbbox())
    merged=Image.new('RGBA',(w*len(seq),h))
    for i,s in enumerate(seq):merged.paste(s,(w*i,0))
    f=out/name;merged.save(f)
    mt=old_timing[name.removesuffix('.png')]
    manifest[name]={'cell':[w,h],'frames':len(seq),'frame_ms':mt['frame_ms'],'loop':mt['loop'],'origin':list(origin) if (w,h)==size else mt.get('anchor_px'),'sha256':hashlib.sha256(f.read_bytes()).hexdigest()}
    if name=='hat-imp-horns.png':manifest[name]['facings']=['down','right','left','up']
for tag,v in cfg['Strips'].items():
    k=v['File']+'.png';m=manifest[k]
    assert v.get('Start',0)+len(v['FrameMs'])<=m['frames'],tag
    if m['cell']==list(size):v.update(FrameWidth=size[0],FrameHeight=size[1],AnchorX=origin[0],AnchorY=origin[1])
    assert [v['FrameWidth'],v['FrameHeight']]==m['cell'],tag
    with Image.open(out/k) as im:assert im.size==(m['cell'][0]*m['frames'],m['cell'][1]),tag
dest=stage/'src/StardewBaddies/assets/art';dest.mkdir(parents=True,exist_ok=True)
(dest/'embertwins.json').write_text('// Candidate Floor 90 visuals, no gameplay changes.\n'+json.dumps(cfg,indent=2)+'\n')
(P/'production-manifest.json').write_text(json.dumps(manifest,indent=2))
dirs=[('Fen stalks, Pip skips','locomotion',12,16),('Mirror dash','dash',8,16),('Fire cross','cross',0,8),('Swap','swap',0,8),('Defeat','defeat',4,10)]
movie([(name,{t:s[b:e] for t,s in body[k].items()},[135]*(e-b)) for name,k,b,e in dirs],'Ember-Twins-Full-Redraw.gif')
cards=Image.new('RGB',(1040,110+45*len(mapping)),'#292630');d=ImageDraw.Draw(cards)
txt(d,25,17,'The Ember Twins | Native frame check',39,True)
txt(d,25,68,'Floor 90  /  same scale within each clip  /  stage-only assets')
for i,(n,seq) in enumerate(mapping.items()):
    y=108+45*i
    d.rectangle((17,y,1023,y+43),fill='#3c3442' if i%2 else '#332d39')
    txt(d,23,y+10,n.removesuffix('.png'),15,True)
    for j,s in enumerate(seq):
        if s.height>43:s=s.crop(s.getbbox());s.thumbnail((47,40),Image.Resampling.NEAREST)
        paste(cards,s,(430+j*73,y),1)
cards.save(P/'Ember-Twins-Full-Frame-Check.png')
zipname=P/'Ember-Twins-Floor90-Redraw-Candidate.zip'
with ZipFile(zipname,'w',ZIP_DEFLATED) as z:
    for f in stage.rglob('*'):
        if f.is_file():z.write(f,f.relative_to(stage).as_posix())
    for f in [P/'production-manifest.json',P/'Ember-Twins-Full-Frame-Check.png',P/'HANDOFF.md']:z.write(f,f.name)
with ZipFile(zipname) as z:
    assert z.testzip() is None
    assert all(hashlib.sha256(z.read('artwork/exports/'+n)).hexdigest()==manifest[n]['sha256'] for n in manifest)
print(len(manifest),'textures;',sum(m['frames'] for m in manifest.values()),'stripe cels;',len(cfg['Strips']),'runtime entries')

