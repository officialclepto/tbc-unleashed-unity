"""Static checks, workflow/shell syntax and synthetic handoff tests; NOT a native build."""
from pathlib import Path
import hashlib, json, re, subprocess, sys, tempfile, zipfile
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,str(root/'Tools/validate_build007.py')],cwd=root,check=True)
editor=(root/'Assets/TBC/Editor/Build001Tools.cs').read_text()
handoff=(root/'Assets/TBC/Editor/MobileHandoff.cs').read_text()
assert 'Build(BuildTarget.Android,MobileHandoff.AndroidPath)' in editor
assert 'Build(BuildTarget.iOS,MobileHandoff.IOSPath))MobileHandoff.MarkExport()' in editor
assert 'new[]{SurveyScenePath,ScenePath,EdisonScenePath}' in editor
assert 'Builds/Build042/Build042.apk' in handoff and 'Builds/Build042/iOS' in handoff
assert 'System.IO.Compression.CompressionLevel.Fastest' in handoff
assert 'ZipArchiveMode.Create' in handoff and 'SHA256.Create()' in handoff and 'installedSlots=Installed()' in handoff
# 041 defaults to Balanced on both platforms but keeps Performance selectable and saved.
visuals=(root/'Assets/TBC/Runtime/CityVisuals.cs').read_text()
assert 'PlayerPrefs.GetInt("TBC.UnityPreview.Graphics",1)' in visuals
assert 'quality==0?30:60' in visuals and 'quality==0?.75f:quality==1?.90f:1f' in visuals
assert 'quality=(quality+1)%3' in visuals
meta=(root/'Assets/TBC/Editor/MobileHandoff.cs.meta').read_text()
guid=re.search(r'^guid: ([0-9a-f]{32})$',meta,re.M).group(1)
assert sum(guid in p.read_text(errors='ignore') for p in (root/'Assets').rglob('*.meta'))==1
wf=(root/'.github/workflows/build008-ios.yml').read_text()
assert 'runs-on: macos-26' in wf and 'draft == true' in wf and '-F draft=true' in wf
assert 'pull_request' not in wf and 'persist-credentials: false' in wf
assert 'UNITY_PASSWORD' not in wf and 'APPLE_ID' not in wf
assert 'refs/heads/build-001/foundation' in wf
subprocess.run(['bash','-n',str(root/'Tools/ci/package_ios.sh')],check=True)
# Execute the real archive validator against valid and invalid fixture exports.
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff import validate_extract
with tempfile.TemporaryDirectory() as folder:
    p=Path(folder)
    marker=dict(build='008',platform='iOS',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',unityVersion='6000.7.0f1',installedSlots=['Characters/Clepto','Vehicles/Coupe'])
    def fixture(name,marker,extra=None):
        path=p/name
        with zipfile.ZipFile(path,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture only')
            z.writestr('tbc-handoff.json',json.dumps(marker))
            if extra:z.writestr(extra,'fixture only')
        return path
    # The production disk-space threshold is checked; a test workspace may be smaller.
    import unittest.mock as mock
    with mock.patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
        validate_extract(fixture('valid.zip',marker),p/'valid')
        assert (p/'valid/tbc-handoff.json').exists()
        for name,m,extra in [('wrong.zip',dict(marker,build='007'),None),('traversal.zip',marker,'../oops'),('secret.zip',marker,'signing.p12')]:
            try: validate_extract(fixture(name,m,extra),p/name.replace('.zip','_out'))
            except ValueError: pass
            else: raise AssertionError(f'Accepted invalid handoff: {name}')
print('Build 008 static QA: local build paths, asset preflight, workflow guards, Bash syntax, valid/invalid export fixtures OK. Native compilation and signing not tested.')

