from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
from PIL import Image
import json,hashlib
p=Path(__file__).resolve().parent; root=p.parents[2]; stage=p/'runtime-preview'
j=stage/'src/StardewBaddies/assets/art/rootmother.json'
d=json.loads('\n'.join(j.read_text().splitlines()[1:]))
m=json.loads((p/'production-manifest.json').read_text())
for clip,v in d['Strips'].items():
    n=v['File']+'.png'
    f=(stage if n in m else root)/'artwork/exports'/n
    with Image.open(f) as im:
        assert im.size==(len(v['FrameMs'])*v['FrameWidth'],v['FrameHeight']),(clip,im.size)
    if n in m:
        assert hashlib.sha256(f.read_bytes()).hexdigest()==m[n]['sha256']
        assert [v['AnchorX'],v['AnchorY']]==m[n]['origin']
assert d['Attacks']['burrow']['AirStrip']=='burrow-mound' and d['Attacks']['burrow']['Hidden']
archive=p/'Rootmother-Floor20-V04-Art-Candidate.zip'
with ZipFile(archive,'w',ZIP_DEFLATED) as z:
    for f in stage.rglob('*'):
        if f.is_file():z.write(f,f.relative_to(stage).as_posix())
    for f in [p/'production-manifest.json',p/'Rootmother-Full-Frame-Check.png',root/'docs/rootmother-redraw-process.md']:
        z.write(f,f.name)
with ZipFile(archive) as z: assert z.testzip() is None
print(f'{len(m)} replacement strips; verified against all {len(d["Strips"])} clip entries; {archive.name}')
