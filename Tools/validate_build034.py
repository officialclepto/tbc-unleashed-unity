"""Riverfront regression: source wiring, actual road graph sampling and handoff separation."""
from pathlib import Path
import json, math, re, sys, tempfile, zipfile, subprocess
from unittest.mock import patch
root=Path(__file__).resolve().parents[1]
runtime=root/'Assets/TBC/Runtime'
def read(name):return (root/name).read_text()
data=json.loads(read('Assets/TBC/Resources/Geography/PortHuronRoads.json'))
nodes=[(n['x'],n['z']) for n in data['nodes']]
links=[[] for _ in nodes]
for e in data['edges']:
    links[e['a']].append(e['b']);links[e['b']].append(e['a'])
center=min(range(len(nodes)),key=lambda i:math.dist(nodes[i],(2,-43)))
pool=[center];seen={center}
rules=(runtime/'LastSignalRules.cs').read_text()
count=int(re.search(r'Entrants=(\d+)',rules)[1])
for i in pool:
    for j in links[i]:
        if j not in seen and math.dist(nodes[j],nodes[center])<=145:seen.add(j);pool.append(j)
starts=[]
for _ in range(count):
    def score(i):return min([math.dist(nodes[i],nodes[center])*.68]+[math.dist(nodes[i],other) for other in starts])
    best=max(pool,key=score)
    assert score(best)>8
    starts.append(nodes[best])
print(f'{count} distinct theoretical deployment starts in {len(pool)} connected downtown junctions; runtime clearance checks still required.')
city=(runtime/'SurveyCityPreview.cs').read_text()
drop=(runtime/'SignalDeployment.cs').read_text()
assert 'TickSignalDeployment(dt)' in city and 'SignalHasKit(slot)' in city and 'CollectSignalSupplies()' in (runtime/'LastSignal.cs').read_text()
assert all(t in drop for t in ('DropPhase.Aircraft','DropPhase.Glide','StartDeployment','SignalDamage','TrySupplyHut','botDropTimes'))
assert 'false,SurveyDistrictArt.Jail' in city and 'true,SurveyDistrictArt.Hospital' in city
assert 'BeginBaseball()' in city and 'Pine Grove Park Dr' in (runtime/'SurveyLocations.cs').read_text()
assert 'ComputeFogFactor(TransformWorldToHClip(i.world).z)' in read('Assets/TBC/Resources/SurveyWeatherSurface.shader')
assert 'macos-26-intel' in read('.github/workflows/build034-ios.yml')
assert 'unity-build034-handoff' in read('.github/workflows/build034-ios.yml')
assert 'unity-build0331-handoff' in read('.github/workflows/build033-ios.yml')
assert '0.44.0' in read('Assets/TBC/Editor/Build001Tools.cs')
subprocess.run(['bash','-n',str(root/'Tools/ci/package_ios_034.sh')],check=True)
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_034 import validate_extract
with tempfile.TemporaryDirectory() as tmp:
    base=Path(tmp)
    for build,rev in [('033','033.1'),('034','033.1'),('034','034')]:
        path=base/(build+rev+'.zip')
        with zipfile.ZipFile(path,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build=build,revision=rev,platform='iOS',unityVersion='6000.7.0f1',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',installedSlots=[])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(path,base/(build+rev))
            except ValueError:assert (build,rev)!=('034','034')
            else:assert (build,rev)==('034','034')
print('Build 034 source and handoff fixtures passed. Not a Unity compilation or iPhone test.')
