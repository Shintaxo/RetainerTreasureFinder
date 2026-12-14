#!/usr/bin/env python3
"""Package exact committed public source. No upload or installation."""
import hashlib,json,subprocess,zipfile
from pathlib import Path
root=Path(__file__).resolve().parents[1];out=root/'RetainerTreasureFinder/bin/Release';dist=root/'dist';dist.mkdir(exist_ok=True)
subprocess.run(['git','diff','--exit-code','HEAD'],cwd=root,check=True)
manifest=json.loads((out/'RetainerTreasureFinder.json').read_text());version=manifest['AssemblyVersion'].removesuffix('.0')
plugin=dist/f'RetainerTreasureFinder-{version}.zip';source=dist/f'RetainerTreasureFinder-{version}-source.zip'
with zipfile.ZipFile(plugin,'w',zipfile.ZIP_DEFLATED) as z:
 for name in ['RetainerTreasureFinder.dll','RetainerTreasureFinder.json','RetainerTreasureFinder.deps.json']:z.write(out/name,name)
 for p in [root/'README.md',root/'LICENSE']+list((root/'docs').glob('*.md')):
  if p.name not in ['HANDOFF.md','CAPTURE-RECEIPT.md']:z.write(p,p.name)
subprocess.run(['git','archive','--format=zip','--output='+str(source),'HEAD'],cwd=root,check=True)
for path in [plugin,source]:
 with zipfile.ZipFile(path) as z:
  assert z.testzip() is None
  for name in z.namelist():
   assert not name.startswith('/') and '..' not in Path(name).parts
   assert name.split('/')[-1] not in ['AGENTS.md','REQUEST.txt','HANDOFF.md','CAPTURE-RECEIPT.md']
   data=z.read(name)
   for needle in [b'/home/'+b'nico',b'agent:'+b'main:',b'gh'+b'o_',b'gh'+b'p_']:
    assert needle not in data,(name,'private data marker')
   assert (b'/home/'+b'nico').decode().encode('utf-16-le') not in data
subprocess.run(['python3',str(root/'tools/audit-pe.py'),str(plugin)],check=True)
checks=''.join(hashlib.sha256(p.read_bytes()).hexdigest()+'  '+p.name+'\n' for p in [plugin,source])
(dist/'SHA256SUMS-public.txt').write_text(checks)
print('Source commit:',subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip());print(checks)
