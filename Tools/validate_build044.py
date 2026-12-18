"""Source integration checks, plus native handoff version and asset-count regression."""
from pathlib import Path
from unittest.mock import patch
import json, tempfile, zipfile, sys, math
root=Path(__file__).resolve().parents[1]
def read(f):return (root/f).read_text()
r='Assets/TBC/Runtime/'
e='Assets/TBC/Editor/'
land=read(r+'LandmarkDetail044.cs')
assert all(k in land for k in ['ValidBounds','net.InBounds(p)','net.InWater(p)','net.Clearance(p)<.5f','col.size','Harbor043/Approved/City044/'])
locations=read(r+'SurveyLocations.cs')
for name in ('Bank','Sperry','McMorran'):
    assert 'LandmarkDetail044.TryPlace("'+name+'"' in locations
    assert 'Install '+name in read(e+'LandmarkDetail044Importer.cs')
    assert 'Disable '+name in read(e+'LandmarkDetail044Importer.cs')
assert 'LoadMesh(source+"/Near.bytes",130000,name)' in read(e+'LandmarkDetail044Importer.cs')
assert 'LoadMesh(source+"/Distance.bytes",22000,name)' in read(e+'LandmarkDetail044Importer.cs')
assert 'AssetDatabase.MoveAsset(destination' in read(e+'LandmarkDetail044Importer.cs')
assert 'HarborLandmark043.Place(' not in locations
assert 'WalkState044(!Competitive&&mode==Mode.Foot&&inside<0&&motor.isGrounded&&!gear.Armed' in read(r+'SurveyCityPreview.cs')
assert 'walkFrame044==Time.frameCount' in read(r+'PreviewAvatar.cs')
assert 'locomotion044?.Stop()' in read(r+'PreviewAvatar.cs')
assert all(k in read(r+'LocomotionSet044.cs') for k in ['enabledForPlayer','c.humanMotion','a.avatar.isValid','SetApplyFootIK(true)','animator.applyRootMotion=false','graph.Destroy()','graph.Evaluate(0)'])
assert 'Disable — restore original movement' in read(e+'LocomotionLab044.cs')
assert 'ExpandArena044(net,list)' in locations and 'new[]{32f,30f,28f,26f,24f,22f,20f}' in locations
assert 'p.ArenaWidth044*.5f' in locations and 'net.Clearance(q)>=.8f' in locations
assert 'if(!clear||!Dry(entry))continue' in locations
lab=read(e+'LocomotionLab044.cs')
assert all(k in lab for k in ['Find native Clepto idle / walk / run','Copy Clepto rig report','__preview__','LegTracks','AssetDatabase.GetDependencies(PlayerPath,true)','m_LocalRotation.','bones.Contains(t)','GenerateUniqueAssetPath','clip.EnsureQuaternionContinuity()'])
assert 'nativeActor!=source' in read(r+'LocomotionSet044.cs') and 'nativeController!=a.runtimeAnimatorController' in read(r+'LocomotionSet044.cs')
assert 'if(set.nativeRig)p.SetApplyFootIK(false)' in read(r+'LocomotionSet044.cs')
# Reproduce the road-only footprint test at the 28m downtown candidate with dense samples.
# Other lots and water are additionally checked by the runtime before activation.
geo='Assets/TBC/Resources/Geography/'
core=json.loads(read(geo+'PortHuronRoads.json'));outer=json.loads(read(geo+'OuterRoads.json'))
nodes=[(n['x'],n['z']) for n in core['nodes']+outer['nodes']]
edges=[(nodes[e['a']],nodes[e['b']],e['width']/2) for e in core['edges']+outer['edges']]
def distance(p,e):
    a,b,w=e;dx=b[0]-a[0];dz=b[1]-a[1]
    t=max(0,min(1,((p[0]-a[0])*dx+(p[1]-a[1])*dz)/(dx*dx+dz*dz)))
    return math.dist(p,(a[0]+dx*t,a[1]+dz*t))-w
q=(20.867,-64.028);hx=14+1.2;hz=28*.739/2+1.2
near=[e for e in edges if min(e[0][0],e[1][0])<q[0]+60 and max(e[0][0],e[1][0])>q[0]-60 and min(e[0][1],e[1][1])<q[1]+60 and max(e[0][1],e[1][1])>q[1]-60]
def clearance(p):return min(distance(p,e) for e in near)
nx=math.ceil(2*hx/2.5);nz=math.ceil(2*hz/2.5)
points=[(q[0]-hz+2*hz*j/nz,q[1]+hx-2*hx*i/nx) for i in range(nx+1) for j in range(nz+1)]
assert min(map(clearance,points+[(q[0]-hz-1.5,q[1])]))>=.8
print('044 McMorran: 28m candidate sampled clear of roads; runtime also checks other lots and water.')

world=read(r+'SurveyCityWorld.cs')
assert 'mats[20]=new Material(mats[20])' in world and 'night?3.4f:.08f' in world and 'if(night&&quality)' in world
handoff=read(e+'MobileHandoff.cs')
assert 'BuildId="045",Revision="045.0"' in handoff
assert 'ExtraSlots044' in handoff and 'AllSlots()' in handoff
assert 'bundleVersion="0.45.0"' in read(e+'Build001Tools.cs') and 'buildNumber="450"' in read(e+'Build001Tools.cs')
assert 'unity-build044-handoff' in read('.github/workflows/build044-ios.yml')
assert '== "0.44.0"' in read('Tools/ci/package_ios_044.sh')
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_044 import validate_extract
with tempfile.TemporaryDirectory() as temp:
    p=Path(temp)
    for index,(rev,n,ok) in enumerate([('043.0',54,False),('044.0',55,False),('044.0',54,True)]):
        src=p/(str(index)+'.zip')
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build='044',revision=rev,platform='iOS',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',unityVersion='6000.7.0f1',installedSlots=[str(i) for i in range(n)])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(src,p/str(index))
            except ValueError:assert not ok
            else:assert ok
print('044 isolated landscape, locomotion and handoff checks passed. Unity and device QA still required.')
