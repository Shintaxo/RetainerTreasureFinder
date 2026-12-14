#!/usr/bin/env python3
import struct,sys,zipfile
with zipfile.ZipFile(sys.argv[1]) as z:d=z.read('RetainerTreasureFinder.dll')
pe=struct.unpack_from('<I',d,0x3c)[0];count=struct.unpack_from('<H',d,pe+6)[0]
opt=pe+24;size=struct.unpack_from('<H',d,pe+20)[0];magic=struct.unpack_from('<H',d,opt)[0]
assert magic in (0x10b,0x20b)
directory=opt+(112 if magic==0x20b else 96)
rva,length=struct.unpack_from('<II',d,directory+6*8);types=[]
if length:
 for i in range(count):
  vs,va,rs,rp=struct.unpack_from('<IIII',d,opt+size+i*40+8)
  if va<=rva<va+max(vs,rs):
   offset=rp+rva-va;types=[struct.unpack_from('<I',d,offset+j+12)[0] for j in range(0,length,28)];break
 assert types,'debug directory not resolved'
assert all(t==16 for t in types),types
print('PASS: release ZIP DLL debug directory only reproducible marker (or absent):',types)
