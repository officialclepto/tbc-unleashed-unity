"""Build 043 static source integration and handoff regression. Unity/device QA remains manual."""
from pathlib import Path
from unittest.mock import patch
import json, zipfile, sys, tempfile, re
root=Path(__file__).resolve().parents[1]
def read(name):return (root/name).read_text()
r='Assets/TBC/Runtime/'
e='Assets/TBC/Editor/'
s=read(r+'HarborServices043.cs')
assert all(k in s for k in ['UpdateContext043','Near043(2,2.6f)','d<3.6f','h<4.8f','GasNear043','Pump043','2.25f','refuel043=4','TowFine043=175','empty043<14','hide043>=18','progress.Spend(quote043)','ReleaseImpound043','HomeBank043'])
assert 'UpdateContext043();' in read(r+'SurveyCityPreview.cs')
assert 'NearVehicle&&!NearDoor' in read(r+'PreviewControls.cs')
assert 'if(!ReleaseImpound043())return;' in read(r+'SurveyCityPreview.cs')
assert 'GarageDoor043' in read(r+'SurveyPoplarHouse.cs')
assert 'Harbor043/Interiors/LivingRoom' in read(r+'CityActivities040.cs')
# Recovery: new visual replacements and gait changes stay out of gameplay until device QA.
for f in ('SurveyPoplarHouse.cs','SurveyLocations.cs','SurveyWaterfront.cs'):
    assert 'HarborLandmark043.Place(' not in read(r+f),f
assert 'BatchScenery(bridge)' in read(r+'SurveyWaterfront.cs')
assert 'BridgeDetail048.Place(ownerArch,bridge,-6.85f)' in read(r+'SurveyWaterfront.cs')
assert 'for(int z=180;z<825;z+=5)' in read(r+'SurveyWaterfront.cs')
assert 'AnimationMixerPlayable' not in read(r+'ActorMotion041.cs')
assert 'walk043' not in read(r+'PreviewAvatar.cs')
assert 'Quarantine 043 generated landmarks' in read(e+'Harbor043Importer.cs')
assert 'PrefabUtility.SaveAsPrefabAsset(instance,prefabPath)' not in read(e+'Harbor043Importer.cs')
assert 'Harbor043/Brand/Logo' in read(r+'SurveyFrontEnd.cs')
assert 'PlayerSettings.SetPlatformIcons' in read(e+'Harbor043Importer.cs')
assert 'Harbor043Importer.ApplyIcon' in read(e+'Build001Tools.cs')
assert '0.45.1' in read(e+'Build001Tools.cs')
assert 'Builds/Build045/iOS' in read(e+'MobileHandoff.cs')
assert '/LocalLandmarks043/' in read('Assets/TBC/.gitignore') and '/Harbor043/' in read('Assets/TBC/Resources/.gitignore')
# Isolated visual polish: no use of the previous landmark conversion route.
foliage=read(r+'LocalFoliage043.cs')
assert all(k in foliage for k in ['leavesPerShrub=480','mesh.SetNormals(normals)','stage.TrackMesh(mesh)','ShadowCastingMode.Off'])
assert 'Front reference hedge' not in read(r+'SurveyPoplarHouse.cs')
assert 'LocalFoliage043.Hedge' in read(r+'SurveyPoplarHouse.cs')
assert 'if(EdisonDetail043.TryPlace(s,r))return;' in read(r+'SurveyWaterfront.cs')
assert 'else if(i==3){SurveyWaterfront.Edison(s,art,r);}' in read(r+'SurveyLocations.cs')
assert 'Harbor043/Approved/EdisonDetail/Statue' in read(r+'EdisonDetail043.cs')
assert 'ValidBounds(f.sharedMesh.bounds)' in read(r+'EdisonDetail043.cs')
imp=read(e+'EdisonDetail043Importer.cs')
assert all(k in imp for k in ['Install detailed Edison statue','Disable detailed Edison statue','LoadMesh(Source+"/EdisonMesh.bytes",125000)','LoadMesh(Source+"/EdisonLod.bytes",22000)','AssetDatabase.MoveAsset(Destination'])
slots=re.findall(r'"([^"]+)"',re.search(r'Slots=\{([^}]+)\}',read(e+'MobileHandoff.cs')).group(1))
assert len(slots)==len(set(slots))==50
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_043 import validate_extract
with tempfile.TemporaryDirectory() as temp:
    p=Path(temp)
    for rev in ['042.0','043.0']:
        src=p/(rev+'.zip')
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build='043',revision=rev,platform='iOS',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',unityVersion='6000.7.0f1',installedSlots=slots)))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(src,p/rev)
            except ValueError:assert rev=='042.0'
            else:assert rev=='043.0'
print('043 source integration and iOS handoff fixtures passed; Unity play test required.')
