"""Static integration and bounded motion/math/handoff fixtures; Unity Play required."""
from pathlib import Path
from unittest.mock import patch
import json, math, tempfile, zipfile, sys, re
root=Path(__file__).resolve().parents[1]
def read(p):return (root/p).read_text()
r='Assets/TBC/Runtime/'
e='Assets/TBC/Editor/'
studio=read(e+'MotionStudio045.cs')
for token in ('NewPreviewScene','ClosePreviewScene','AvatarBuilder.BuildHumanAvatar','avatar.isValid','avatar.isHuman','HumanTrait.RequiredBone','GetBoneTransform','CalculateTransformPath','graph.Destroy()','MotionBank045','Bake gait candidate (does not enable)','bank.gaitEnabled=false','bank.actionsEnabled=false','Copy rig diagnostics'):
    assert token in studio,token
assert not any(t in studio for t in ('SaveAsPrefabAsset','ModelImporter','AssetDatabase.DeleteAsset','AssetDatabase.MoveAsset'))
bank=read(r+'MotionBank045.cs')
for token in ('actor==source','controller==a.runtimeAnimatorController','frames<=241','paths.Length<=64','ProtectedGaitReady','SafeLegIndices','!gaitEnabled','bank.actionsEnabled','Quaternion.Slerp','nativeCycle','Restore()'):
    assert token in bank,token
foot=read(r+'FootPlant045.cs')
for token in ('Physics.Raycast','QueryTriggerInteraction.Ignore','delta>.13f','speed>4.2f','hit.normal.y<.82f','upper+lower-.006f','RestoreLeg','Quaternion.FromToRotation'):
    assert token in foot,token
avatar=read(r+'PreviewAvatar.cs'); city=read(r+'SurveyCityPreview.cs')
assert all(k in avatar for k in ['foot045?.Restore()','motion045?.Restore()','locomotion044?.Stop()','motion045.ReadyGait','motion045?.Action','grounded045','landingAge045'])
assert 'casual045=!Competitive&&mode==Mode.Foot&&inside<0' in city
assert 'WalkState044(!Competitive' in city and 'avatar.Stance045(!Competitive' in city
assert 'LODGroup' in read(r+'LocalFoliage043.cs') and 'i+=72' in read(r+'LocalFoliage043.cs')
assert 'ddx(grainUV)' in read('Assets/TBC/Resources/SurveyWeatherSurface.shader')
for path in [r+'MotionBank045.cs',r+'FootPlant045.cs',e+'MotionStudio045.cs']:
    assert re.search(r'guid: [0-9a-f]{32}',read(path+'.meta'))
# Sequential blend yields intended idle/walk/run convex weights.
for i in range(101):
    for j in range(101):
        move,fast=i/100,j/100;w=move*(1-fast);run=move*fast
        walk=w/max(.001,1-run)
        assert 0<=walk<=1+1e-10
        assert abs((1-run)*walk-w)<.0011
        assert abs((1-run)*(1-walk)-(1-move))<.0011
for d in (.2,.4,.6,.8):
    a,b=.45,.43;along=(a*a+d*d-b*b)/(2*d);h=math.sqrt(max(0,a*a-along*along))
    assert abs(math.hypot(along,h)-a)<1e-9
    assert abs(math.hypot(d-along,h)-b)<1e-9
handoff=read(e+'MobileHandoff.cs')
assert 'BuildId="045",Revision="045.1"' in handoff and 'yield return MotionBank045.Slot' in handoff
assert 'Builds/Build045/Build045.apk' in handoff
assert 'bundleVersion="0.45.1"' in read(e+'Build001Tools.cs') and 'buildNumber="451"' in read(e+'Build001Tools.cs')
assert 'unity-build045-handoff' in read('.github/workflows/build045-ios.yml')
assert '== "0.45.1"' in read('Tools/ci/package_ios_045.sh') and '== "451"' in read('Tools/ci/package_ios_045.sh')
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_045 import validate_extract
with tempfile.TemporaryDirectory() as temp:
    p=Path(temp)
    for i,(build,rev,n,ok) in enumerate([('044','044.0',54,False),('045','044.0',55,False),('045','045.0',55,False),('045','045.1',56,False),('045','045.1',55,True)]):
        src=p/(str(i)+'.zip')
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build=build,revision=rev,platform='iOS',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',unityVersion='6000.7.0f1',installedSlots=[str(x) for x in range(n)])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(src,p/str(i))
            except ValueError:assert not ok
            else:assert ok
# Regression: the protected path must evaluate native gait first, must never apply
# the full-body candidate, and must check both complete leg chains before changing any joint.
assert 'bool drawn=locomotion044.Draw' in avatar and 'motion045.Gait(walkSpeed044,motionDt041,locomotion044.Cycle)' in avatar
section=bank.split('public bool Gait(',1)[1].split('public bool Action(',1)[0]
assert 'Apply(' not in section and 'i<6' in section and 'difference>MaxLegDifference' in section and 'move*.45f' in section
assert section.index('difference>MaxLegDifference')<section.index('Save(t)')
assert 'gaitSafetyRevision!=ProtectedGaitRevision' in bank and 'allowActions=a.isHuman' in bank
assert 'Enable protected 045 leg gait' in studio and 'native.Compatible(animator,actor)' in studio
# Mirror the strict role allowlist and the angular guard as test fixtures.
roles=[['leftupleg','leftupperleg','leftthigh'],['leftleg','leftlowerleg','leftshin','leftcalf'],['leftfoot','leftankle'],['rightupleg','rightupperleg','rightthigh'],['rightleg','rightlowerleg','rightshin','rightcalf'],['rightfoot','rightankle']]
def role(path):
    n=re.sub(r'[:_ -]','',path.rsplit('/',1)[-1].lower().replace('mixamorig',''))
    for i,names in enumerate(roles):
        if any(n.endswith(x) for x in names):return i
    return -1
assert [role('Skeleton/mixamorig:'+x) for x in ('LeftUpLeg','LeftLeg','LeftFoot','RightUpLeg','RightLeg','RightFoot')]==list(range(6))
assert all(role(x)==-1 for x in ('Hips','Spine','LeftArm','RightShoulder','LeftForeArm','RightHand','Head','LeftToeBase'))
assert .45*48 < 22
print('045.1 protected gait: six leg roles only, native idle/upper body, reject large mismatch before writes.')
print('045 isolated retargeting, foot contact/math, foliage and handoff source checks passed. Unity and device QA still required.')
