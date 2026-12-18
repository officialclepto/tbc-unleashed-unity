"""Source integration checks, plus native handoff version and asset-count regression."""
from pathlib import Path
from unittest.mock import patch
import json, tempfile, zipfile, sys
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
world=read(r+'SurveyCityWorld.cs')
assert 'mats[20]=new Material(mats[20])' in world and 'night?3.4f:.08f' in world and 'if(night&&quality)' in world
handoff=read(e+'MobileHandoff.cs')
assert 'BuildId="044",Revision="044.0"' in handoff
assert 'ExtraSlots044' in handoff and 'AllSlots()' in handoff
assert 'bundleVersion="0.44.0"' in read(e+'Build001Tools.cs') and 'buildNumber="440"' in read(e+'Build001Tools.cs')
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
