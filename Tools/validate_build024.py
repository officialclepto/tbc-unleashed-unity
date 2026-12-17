"""Static checks and actual ZIP validator fixtures; not a C# compilation."""
from pathlib import Path
import subprocess,sys,tempfile,zipfile,json,re
from unittest.mock import patch
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,str(root/'Tools/validate_build021.py')],check=True,cwd=root)
def read(p):return (root/p).read_text()
runtime='Assets/TBC/Runtime/'
import math
buttons=[(52,226,58),(55,142,76),(55,52,80),(128,226,54),(151,52,72),(151,142,64)]
for i,(x,y,d) in enumerate(buttons):
    for x2,y2,d2 in buttons[i+1:]: assert math.dist((x,y),(x2,y2)) >= (d+d2)/2
assert 'found[2]||found[4]' in read(runtime+'PreviewControls.cs')
assert 'evadeDirection' in read(runtime+'SurveyCityPreview.cs')
assert 'LastZone' in read(runtime+'VehicleCondition.cs')
assert 'condition.Zones' in read(runtime+'VehicleDamageVisual.cs')
assert 'BuildStreetFurniture' in read(runtime+'SurveyCityWorld.cs')
assert 'net.Nodes[e.a].Position' in read(runtime+'SurveyCityWorld.cs')
assert 'pipeline.renderScale=previousScale' in read(runtime+'CityVisuals.cs')
assert 'Build 024 - Mobile Horizon' in read('Assets/Scenes/Build024PortHuron.unity')
assert 'Builds/Build034/Build034.apk' in read('Assets/TBC/Editor/MobileHandoff.cs')
assert 'Build024PortHuron.unity' in read('Assets/TBC/Editor/Build001Tools.cs')
guid=read('Assets/Scenes/Build024PortHuron.unity.meta').split('guid: ')[1].strip()
assert sum(guid in p.read_text(errors='ignore') for p in (root/'Assets').rglob('*.meta'))==1
wf=read('.github/workflows/build024-ios.yml')
assert all(x in wf for x in ['ubuntu-latest','needs: preflight','runs-on: macos-26','unity-build024-handoff','Handoff checksum mismatch','-F draft=true','Build024-iOS-unsigned.ipa'])
assert 'pull_request' not in wf and 'upload-artifact' not in wf
subprocess.run(['bash','-n',str(root/'Tools/ci/package_ios_024.sh')],check=True)
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_024 import validate_extract
with tempfile.TemporaryDirectory() as tmp:
    p=Path(tmp);marker=dict(build='024',platform='iOS',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',unityVersion='6000.7.0f1',installedSlots=['Characters/Clepto'])
    def fixture(name,m,extra=None):
        path=p/(name+'.zip')
        with zipfile.ZipFile(path,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fake test only')
            z.writestr('tbc-handoff.json',json.dumps(m))
            if extra:z.writestr(extra,'fake test only')
        return path
    with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
        validate_extract(fixture('good',marker),p/'good')
        for name,m,extra in [('old',dict(marker,build='008'),None),('unsafe',marker,'../bad'),('key',marker,'credentials.p12')]:
            try:validate_extract(fixture(name,m,extra),p/name)
            except ValueError:pass
            else:raise AssertionError(name)
print('Build 024 static QA: previous graph/asset checks, code wiring, scene identity, two-stage iOS checks, and ZIP fixtures passed. Unity compile/device test NOT run.')

