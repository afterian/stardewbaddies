from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
from PIL import Image
import json,hashlib
p=Path(__file__).resolve().parent; root=p.parents[2]; stage=p/'runtime-preview'
m=json.loads((p/'production-manifest.json').read_text())
a=stage/'src/StardewBaddies/assets/art/rustvow.json'
cfg=json.loads('\n'.join(a.read_text().splitlines()[1:]))
assert set((stage/'artwork/exports').glob('*.png'))=={stage/'artwork/exports'/n for n in m}
for name,v in cfg['Strips'].items():
    n=v['File']+'.png'; r=m[n]; f=stage/'artwork/exports'/n
    assert [v['FrameWidth'],v['FrameHeight']]==r['cell']
    assert v.get('Start',0)+len(v['FrameMs'])<=r['frames']
    if 'combo-strike-' in name: assert len(v['FrameMs'])==3
    with Image.open(f) as im: assert im.size==(r['cell'][0]*r['frames'],r['cell'][1]) and im.mode=='RGBA'
    assert hashlib.sha256(f.read_bytes()).hexdigest()==r['sha256']
zipname=p/'Sir-Rustvow-Floor30-Redraw-Candidate.zip'
with ZipFile(zipname,'w',ZIP_DEFLATED) as z:
    for f in stage.rglob('*'):
        if f.is_file():z.write(f,f.relative_to(stage).as_posix())
    for f in [p/'production-manifest.json',p/'Rustvow-Full-Frame-Check.png',root/'docs/rustvow-redraw-handoff.md']:
        z.write(f,f.name)
with ZipFile(zipname) as z:
    assert z.testzip() is None
    assert all(hashlib.sha256(z.read('artwork/exports/'+n)).hexdigest()==m[n]['sha256'] for n in m)
print(f'{len(m)} textures, {sum(x["frames"] for x in m.values())} strip cels, {len(cfg["Strips"])} runtime entries checked.')
