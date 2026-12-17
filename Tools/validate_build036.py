"""Build 036 source checks, not Unity shader compile or hardware validation."""
from pathlib import Path
import re,sys,json,zipfile,subprocess,hashlib,tempfile
from unittest.mock import patch
root=Path(__file__).resolve().parents[1]
def read(path):return (root/path).read_text()
r='Assets/TBC/Runtime/'
e='Assets/TBC/Editor/'
s=read('Assets/TBC/Resources/SurveySky.shader')
assert all(x in s for x in ['sampler3D _CloudDensity','VolumeCloud','trans*=1-op','tex3Dlod','_ClearSky','_OvercastSky','j<20'])
assert 'n=32' in read(r+'CloudVolume036.cs')
assert 'quality==2?18:quality==1?10:0' in read(r+'CityVisuals.cs')
w=read(r+'SurveyCityWorld.cs')
assert all(x in w for x in ['realTreeCount<320','Tree036','realTrees','CapsuleCollider','facadeLights','houseLights.Count','forestFloor','b[22].Disc'])
assert 'ShadowCaster' in read('Assets/TBC/Resources/Atmosphere036/Canopy.shader')
a=read(e+'WeaponOrientation036.cs')
assert len(re.findall(r'"[01]{160}"',a))==6
assert all(x in a for x in ['Quaternion.Inverse(Quaternion.LookRotation','GripAlong','BarrelHeights','Distance(reference,i)'])
assert 'Calibrated036' in read(r+'CombatModels.cs') and 'WeaponOrientation036.Align' in read(e+'Combat035Importer.cs')
assert 'TBC.Combat.ClipPreview036",0)==0' in read(r+'CombatMotionSet.cs')
assert 'Builds/Build041/iOS' in read(e+'MobileHandoff.cs')
assert 'push:' not in read('.github/workflows/build036-ios.yml')
assert 'workflow_dispatch:' in read('.github/workflows/build036-ios.yml')
subprocess.run(['bash','-n',str(root/'Tools/ci/package_ios_036.sh')],check=True)
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_036 import validate_extract
with tempfile.TemporaryDirectory() as tmp:
    base=Path(tmp)
    for build in ('035','036'):
        p=base/(build+'.zip')
        with zipfile.ZipFile(p,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build=build,revision=build,platform='iOS',unityVersion='6000.7.0f1',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',installedSlots=[])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(p,base/('out'+build))
            except ValueError:assert build!='036'
            else:assert build=='036'
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        assert z.testzip() is None
        manifest=json.loads(z.read('SHA256.json'))
        assert len(manifest)==10
        for name,h in manifest.items():assert hashlib.sha256(z.read(name)).hexdigest()==h
        assert all(name in manifest for name in ('TreeLOD0.fbx','TreeLOD1.fbx','Textures/ClearSky.exr','Textures/OvercastSky.exr','Textures/Canopy.png'))
        print('Environment pack validated: all hashes and paths.')
print('Build 036 source wiring, art pack (if supplied) and handoff isolation passed. Unity shader/import/device QA pending.')
