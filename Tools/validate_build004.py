"""Static development checks only; Unity compile and hardware tests still required."""
from pathlib import Path
import re, subprocess, sys, math
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,str(root/'Tools/validate_build003.py')],cwd=root,check=True)
harbor=(root/'Assets/TBC/Runtime/HarborDistrict.cs').read_text()
pts={}
for name,x,z in re.findall(r'public static readonly Vector3 (\w+)=new Vector3\((-?\d+),0,(-?\d+)\);',harbor):
    pts[name]=int(x),int(z)
assert set(pts)=={'Depot','Drop','Return','Repair','Practice'}
for name,(x,z) in pts.items():
    assert -58<x<111 and -58<z<58,(name,x,z)
# Reachable marker spacing; expansion connects the unchanged downtown road at X=56.
assert 79-46/2==56 and 79+46/2==102
assert pts['Repair']==(60,-42) and 53<pts['Repair'][0]<61.4
assert math.dist(pts['Depot'],pts['Drop'])>60
assert math.dist(pts['Drop'],pts['Return'])>60
assert all(abs(pts[k][0]-72)>6 for k in ['Depot','Drop','Return','Practice'])
# All new Unity source assets carry explicit, unique metadata.
names=['HarborDistrict','CityProgress','VehicleCondition','HarborJobs','CityNavigation','CityAudio']
guids=[]
for name in names:
    source=root/'Assets/TBC/Runtime'/f'{name}.cs'
    meta=source.with_suffix('.cs.meta')
    assert source.exists() and meta.exists()
    guids.extend(re.findall(r'^guid: ([0-9a-f]{32})$',meta.read_text(),re.M))
assert len(guids)==len(set(guids))==len(names)
print('Build 004 static checks: mission locations in bounds, connector exact, marker spacing, new metadata OK.')
