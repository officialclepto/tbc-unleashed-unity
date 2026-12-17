"""Rebuild the road route and validate data, control geometry, and handoff isolation."""
from pathlib import Path
import heapq, json, math, re, subprocess, sys, tempfile, zipfile
from unittest.mock import patch
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,'Tools/validate_build024.py'],cwd=root,check=True)
def read(f):return (root/f).read_text()
r=json.loads(read('Assets/TBC/Resources/Geography/PortHuronRoads.json'))
nodes=[(p['x'],p['z']) for p in r['nodes']]
g=[{} for p in nodes]
for edge in r['edges']:
    a,b=edge['a'],edge['b']
    g[a][b]=g[b][a]=edge
def nearest(p):return min(range(len(nodes)),key=lambda i:math.dist(nodes[i],p))
source=read('Assets/TBC/Runtime/Afterglow.cs')
start,finish=[nearest((int(x),int(y))) for x,y in re.findall(r'NearestNode\(new Vector3\((-?\d+),0,(-?\d+)\)',source)]
queue=[(0,start,[start])];visited=set()
while queue:
    distance,u,path=heapq.heappop(queue)
    if u==finish:break
    if u in visited:continue
    visited.add(u)
    for v in g[u]:
        if v not in visited:
            heapq.heappush(queue,(distance+math.dist(nodes[u],nodes[v]),v,path+[v]))
else:raise AssertionError('No course')
assert 1000<distance<1025 and g[path[0]][path[1]]['name']=='Huron Ave'
assert g[path[-2]][path[-1]]['name']=='Thomas Edison Pkwy'
segment=0;gates=[]
for i in range(1,len(path)):
    a,b=nodes[path[i-1]],nodes[path[i]]
    d=math.dist(a,b)
    assert g[path[i-1]][path[i]]['width']>=5.5
    last=i==len(path)-1
    if not last:
        c=nodes[path[i+1]]
        bend=sum((y-x)*(z-y) for x,y,z in zip(a,b,c))<math.cos(math.radians(31))*d*math.dist(b,c)
    if d>120:
        gates.append(tuple((x+y)/2 for x,y in zip(a,b)));segment=d*.5
    else:segment+=d
    if last or segment>=74 or (bend and segment>25):
        gates.append(b);segment=0
assert len(gates)>8 and min(math.dist(a,b) for a,b in zip(gates,gates[1:]))>11
print(f'Afterglow  {len(path)} nodes, {distance:.1f} m, {len(gates)} distinct gates')
controls=read('Assets/TBC/Runtime/PreviewControls.cs')
# Current 041 layout: foot enter is independently anchored in the scene-facing area.
for driving,block in ((False,controls.split('if(SurveyTheme){')[1]),(True,controls.split('if(SurveyTheme&&driving){')[1])):
    rects=[tuple(map(int,row)) for row in re.findall(r'case (\d+):x=(\d+);y=(\d+);size=(\d+);',block.split('}')[0])]
    assert len(rects)>=7
    for i,(index,x,y,d) in enumerate(rects):
        assert 0<x-d/2 and 0<y-d/2 and y+d/2<300
        for j,xx,yy,dd in rects[i+1:]:
            assert max(abs(x-xx),abs(y-yy))>=(d+dd)/2,(index,j)
    if not driving:
        assert 'Safe.width*.37f-38*s' in block and '76*s,76*s' in block
        # The independently positioned vehicle interaction never overlaps the right action cluster.
        for w in (960,1060,1200):
            cx=.37*w;cy=178;d=76
            for j,xx,yy,dd in rects:
                assert max(abs(cx-(w-xx)),abs(cy-yy))>=(d+dd)/2,(w,j)
for name in ('Afterglow','PortInterface','VoltRange','PortArsenal','HarborReflections','ShotTrail','CleptoActions'):
    assert (root/f'Assets/TBC/Runtime/{name}.cs.meta').exists()
assert 'Build 027 - Afterglow' in read('Assets/Scenes/Build027PortHuron.unity')
wf=read('.github/workflows/build027-ios.yml')
assert 'needs.preflight.outputs.zip-id !=' in wf and 'unity-build027-handoff' in wf
subprocess.run(['bash','-n','Tools/ci/package_ios_027.sh'],cwd=root,check=True)
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_027 import validate_extract
with tempfile.TemporaryDirectory() as temp:
    base=Path(temp)
    for build in ('024','027'):
        src=base/'test.zip'
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build=build,platform='iOS',unityVersion='6000.7.0f1',
                bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',installedSlots=[])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(src,base/build)
            except ValueError:assert build=='024'
            else:assert build=='027'
print('Build 027 geometry, touch and handoff checks passed. Unity playtest pending.')

