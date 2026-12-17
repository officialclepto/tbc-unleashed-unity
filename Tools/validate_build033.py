"""Breakline data, geometry and handoff checks. Unity and phone tests are separate."""
from pathlib import Path
from collections import defaultdict
from unittest.mock import patch
import math,json,sys,tempfile,subprocess,zipfile,re
from build_outer_roads import generate

root=Path(__file__).resolve().parents[1]
def read(name):return (root/name).read_text(encoding="utf8")
subprocess.run([sys.executable,"Tools/validate_build030.py"],cwd=root,check=True)
core=json.loads(read('Assets/TBC/Resources/Geography/PortHuronRoads.json'))
outer=json.loads(read('Assets/TBC/Resources/Geography/OuterRoads.json'))
nodes=[(n['x'],n['z']) for n in core['nodes']+outer['nodes']]
edges=core['edges']+outer['edges']
def coast(z):
    knots=[(-2650,-485),(-1750,-485),(-1280,-110),(-850,104),(-440,184),(0,174),(100,122),(200,18),(300,-38),(580,-38),(700,52),(920,52),(1000,100),(2600,100)]
    for (a,x),(b,y) in zip(knots,knots[1:]):
        if a<=z<=b:return x+(y-x)*(z-a)/(b-a)
def samples(e):
    (x,z),(u,v)=nodes[e['a']],nodes[e['b']]
    for i in range(21):yield x+(u-x)*i/20,z+(v-z)*i/20
margins=[(min(coast(z)-x-e['width']/2 for x,z in samples(e)),e['name'],nodes[e['a']]) for e in edges]
assert generate(core)==outer
assert len(edges)==2932 and len(nodes)==2302
assert min(margins)[0]>10,sorted(margins)[:2]
adj=defaultdict(list)
for edge in edges:
    a,b=edge["a"],edge["b"]
    assert 0<=a<len(nodes) and 0<=b<len(nodes) and a!=b and b not in adj[a]
    adj[a].append(b);adj[b].append(a)
assert all(-2700<x<590 and -2650<z<2600 for x,z in nodes)
def flood(center,limit):
    q=[center];used=set(q)
    for a in q:
        for b in adj[a]:
            if b not in used and math.dist(nodes[b],nodes[center])<=limit:
                q.append(b);used.add(b)
    return q
main=set(flood(914,10000))
assert all(i in main for i in range(len(core['nodes']),len(nodes)))
assert all(e['a'] in main and e['b'] in main for e in outer['edges'])
names={e['name'] for e in edges if e['a'] in main and e['name']}
assert {"10th Ave","10th St","Electric Ave","Northlight Pkwy","Frontier Hwy","South Basin Dr"}<=names
def length(group):return sum(math.dist(nodes[e['a']],nodes[e['b']]) for e in group)/1000
print(f"Breakline: {len(main)} connected nodes, {len(names)} searchable streets, {length(edges):.2f} total game km incl. {length(outer['edges']):.2f} fictional km")
# A road-crossing test prevents ambiguous four-way crossings with no graph connection.
def crosses(a,b,c,d):
    def area(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    return area(a,b,c)*area(a,b,d)<0 and area(c,d,a)*area(c,d,b)<0
for i,e in enumerate(outer['edges']):
    a,b=nodes[e['a']],nodes[e['b']]
    for f in outer['edges'][:i]:
        assert not crosses(a,b,nodes[f['a']],nodes[f['b']]),(e,f)
def closest(e,p):
    x,z=nodes[e['a']];u,v=nodes[e['b']];dx=u-x;dz=v-z
    f=max(0,min(1,((p[0]-x)*dx+(p[1]-z)*dz)/(dx*dx+dz*dz)))
    return x+dx*f,z+dz*f
def nearest(name,p):
    return min((e for e in edges if e['a'] in main and e['name']==name),key=lambda e:math.dist(p,closest(e,p)))
def clearance(p):return min(math.dist(p,closest(e,p))-e['width']/2 for e in edges)
# The station and medical centre each need an off-street landing.
for name,hint in [('10th St',(-300,-500)),('Electric Ave',(-390,-1190))]:
    e=nearest(name,hint)
    x,z=tuple((a+b)*.5 for a,b in zip(nodes[e['a']],nodes[e['b']]))
    assert any(clearance((x+r*math.sin(k*math.pi/12),z+r*math.cos(k*math.pi/12)))>=13 for r in range(13,57,3) for k in range(24))
# Both access pads intersect 10th and meet the .06 high slab. Clearance at first cross street.
for lane in [735.15,748.85]:
    pt=(-326,lane)
    assert math.dist(pt,closest(nearest("10th Ave",pt),pt))<3
    assert all(clearance((x,lane))>0 for x in range(-305,-232))
assert abs(.06+math.hypot(378,27.64)*math.sin(math.atan2(27.64,378))-27.70)<1e-4
assert .06+(306-230)*27.64/378-1.23>4
# Even excluding the inner radius, verify distinct entry positions for the twelve competitors.
q=flood(914,145);starts=[]
for i in range(12):
    def spacing(n):return min([math.dist(nodes[914],nodes[n])*.68]+[math.dist(nodes[n],p) for p in starts])
    node=max(q,key=spacing);assert spacing(node)>15
    starts.append(nodes[node])
print(f"Zone contains {len(q)} connected junctions. Twelve test starts spaced at least {min(math.dist(p,t) for p in starts for t in starts if t!=p):.1f} m apart.")
runtime='Assets/TBC/Runtime/'
for file in ['Assets/Scenes/Build033PortHuron.unity','Assets/TBC/Resources/Geography/OuterRoads.json','Assets/TBC/Resources/SurveyLeaves.shader','Assets/TBC/Resources/SignalVeil.shader']+[runtime+x+'.cs' for x in ('LastSignal','LastSignalRules','StreetGuide','FastNoiseLite')]:
    token=re.search(r'^guid: ([a-f0-9]{32})$',read(file+'.meta'),re.M)[1]
    assert sum(token in p.read_text(errors='ignore') for p in (root/'Assets').rglob('*.meta'))==1
assert 'Build 033 - Breakline' in read('Assets/Scenes/Build033PortHuron.unity')
assert 'Build033PortHuron.unity' in read('Assets/TBC/Editor/Build001Tools.cs')
assert 'Builds/Build033/Build033.apk' in read('Assets/TBC/Editor/MobileHandoff.cs')
game=read(runtime+'SurveyCityPreview.cs')
assert 'false,SurveyDistrictArt.Station' in game and 'true,SurveyDistrictArt.Hospital' in game and 'if(!signalActive&&health<=0)' in game
crowd=read(runtime+'Crowd.cs')
assert 'if(r.health<=0){r.health=100' not in crowd and 'if(r.health<=0&&r!=practice)' in crowd
assert 'if(signalActive){SignalContact(' in game and 'if(signalDone)' in game
assert 'MIT License' in read(runtime+'FastNoiseLite.cs')
assert 'needs.preflight.outputs.zip-id !=' in read('.github/workflows/build033-ios.yml')
subprocess.run(['bash','-n','Tools/ci/package_ios_033.sh'],cwd=root,check=True)
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_033 import validate_extract
with tempfile.TemporaryDirectory() as tmp:
    base=Path(tmp)
    for build,rev in (('030','030'),('033','033'),('033','033.1')):
        src=base/'fixture.zip'
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build=build,revision=rev,platform='iOS',unityVersion='6000.7.0f1',
                bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',installedSlots=[])))
            z.writestr('Il2CppOutputProject/fixture.sh','#!/bin/sh\nexit 0\n')
            z.writestr('Data/fixture.bin','non executable')
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(src,base/rev)
            except ValueError as exc:
                assert (build=='030' and 'Wrong build' in str(exc)) or (rev=='033' and 'Stale export' in str(exc))
            else:
                assert rev=='033.1'
                assert (base/rev/'Il2CppOutputProject/fixture.sh').stat().st_mode&0o100
                assert not (base/rev/'Data/fixture.bin').stat().st_mode&0o100
assert 'kind=="grass"?new Color(.58f,1f,.80f):Color.white' in read(runtime+'DowntownArt.cs')
assert 'if(grass)puddle*=.12;' in read('Assets/TBC/Resources/SurveyWeatherSurface.shader')
assert 'unity-build0331-handoff' in read('.github/workflows/build033-ios.yml')
print('Build 033 data and handoff checks passed. Actual Unity import, Play and devices pending.')
