"""Source wiring, original parachute mesh budget, and versioned archive fixtures (not Unity QA)."""
from pathlib import Path
import json,sys,tempfile,zipfile,re
from unittest.mock import patch
root=Path(__file__).resolve().parents[1]
runtime=root/'Assets/TBC/Runtime'
editor=root/'Assets/TBC/Editor'
def read(p):return p.read_text()
helper=read(runtime/'FighterMesh042.cs')
assert all(t in helper for t in ('GetComponentsInChildren<MeshRenderer>(true)','Icosphere','indices!=240','renderer.enabled=false'))
assert 'SkinnedMeshRenderer' not in helper
assert 'FighterMesh042.HideHelpers(model)' in read(runtime/'PreviewAvatar.cs')
assert 'FighterMesh042.HideHelpers(inst)' in read(editor/'Overdrive041Importer.cs')
canopy=read(runtime/'RamAirCanopy042.cs')
assert 'MeshFilter' in canopy and 'MeshRenderer' in canopy and 'subMeshCount=3' in canopy
assert 'OnDestroy()' in canopy and 'ShadowCastingMode.Off' in canopy
cells,chord=map(int,re.search(r'cells=(\d+),chord=(\d+)',canopy).groups())
triangles=(2*cells*chord+2*chord+11*2*4)*2
assert triangles<=800,triangles
assert 'RamAirCanopy042.Build' in read(runtime/'SignalDeployment.cs') and 'RamAirCanopy042.Build' in read(runtime/'SurveyCityPreview.cs')
assert all(t in read(runtime/'SignalDeployment.cs') for t in ('dropClearance042<42','bool flare=','CollisionFlags.Below','landedAt042=dropClock'))
assert 'dropClock<landedAt042+1.5f' in read(runtime/'LastSignal.cs')
assert 'motion041.Draw(airFree0411?"Freefall":"Glide"' in read(runtime/'PreviewAvatar.cs')
assert 'Landing042(cushion)' in read(runtime/'PreviewAvatar.cs')
assert 'clip.humanMotion' in read(editor/'AssetWorkbench042.cs')
handoff=read(editor/'MobileHandoff.cs')
assert 'HasGeometry(Resources.Load<GameObject>("Characters/Clepto"))' in handoff
assert 'BuildId="045",Revision="045.1"' in handoff and 'Builds/Build045/iOS' in handoff
slots=re.search(r'Slots=\{([^}]+)\}',handoff).group(1)
slots=re.findall(r'"([^"]+)"',slots)
assert len(slots)==50 and len(set(slots))==50,len(slots)
assert 'bundleVersion="0.45.1"' in read(editor/'Build001Tools.cs')
assert 'buildNumber="451"' in read(editor/'Build001Tools.cs')
assert '== "0.42.0"' in read(root/'Tools/ci/package_ios_042.sh')
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_042 import validate_extract
with tempfile.TemporaryDirectory() as tmp:
    p=Path(tmp)
    for version in ['041.1','042.0']:
        src=p/(version+'.zip')
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build='042',revision=version,platform='iOS',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',unityVersion='6000.7.0f1',installedSlots=slots[:37])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(src,p/version)
            except ValueError as exc:assert version=='041.1' and 'Stale export' in str(exc)
            else:assert version=='042.0'
print(f'042 mesh helper, canopy design ({triangles} triangles / canopy), deployment, animation slots and handoff source checks passed')
