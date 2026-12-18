"""Combat 035 source + output separation; requires real Unity/device testing after import."""
from pathlib import Path
from unittest.mock import patch
import math,json,re,sys,tempfile,zipfile,subprocess
root=Path(__file__).resolve().parents[1]
def read(p):return (root/p).read_text()
run='Assets/TBC/Runtime/'
data=json.loads(read('Assets/TBC/Resources/Combat035/WeaponBalance.json'))['weapons']
assert [d['slot'] for d in data]==list(range(1,8))
for d in data:
    assert 1<=d['magazine']<=100 and 60<=d['rpm']<=1000 and 0<d['farDamage']<=1
    assert d['headMultiplier']>=1 and 25<=d['aimFov']<=60 and .05<=d['sprintDelay']<=.5
    assert d['range']>0 and d['damage']>0
gear=read(run+'SurveyGear.cs');city=read(run+'SurveyCityPreview.cs')
assert all(s in gear for s in ['CombatTuning.Load()','state.DamageAt','HeadHit','sprintRelease','AimOnTarget','TargetInView','InstallLocalModel','localMuzzles'])
assert all(s in city for s in ['input.Pressed(11)','gear.Stance','gear.DamageFor(contact)','gear.FireStyle','gear.AimOnTarget','avatar.CombatState','meadow.Tick'])
assert 'kinetic' not in str(data).lower()  # illustrative game balance only
loot=read(run+'SignalDeployment.cs')
assert '1+i%(PortArsenal.Catalog.Length-1)' in loot and 'kit==-1' in loot
motion=read(run+'CombatMotionSet.cs')
assert 'animator.avatar.isValid' in motion and 'AnimationMixerPlayable' in motion and 'AnimatorControllerPlayable' in motion and 'next.humanMotion' in motion
importer=read('Assets/TBC/Editor/Combat035Importer.cs')
for path in ['Pistol_1.fbx','AssaultRifle_1.fbx','Shotgun_1.fbx','SniperRifle_1.fbx','W1_Stand_Fire_Single.fbx','walk crouching forward.fbx','idle aiming.fbx']:
    assert path in importer
assert 'Path.GetFileName(e.Name)' in importer and 'LocalCombat035' in read('Assets/TBC/.gitignore')
assert 'shadowCascadeCount=quality==2?4' in read(run+'CityVisuals.cs')
assert 'Concept flat land' in read(run+'NearFieldGrass.cs')
assert 'GetMainLight(TransformWorldToShadowCoord(i.world))' in read('Assets/TBC/Resources/Combat035/Meadow.shader')
assert 'unity-build035-handoff' in read('.github/workflows/build035-ios.yml')
assert 'macos-26-intel' in read('.github/workflows/build035-ios.yml')
assert '0.45.0' in read('Assets/TBC/Editor/Build001Tools.cs')
subprocess.run(['bash','-n',str(root/'Tools/ci/package_ios_035.sh')],check=True)
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_035 import validate_extract
with tempfile.TemporaryDirectory() as tmp:
    base=Path(tmp)
    for build,rev in [('033','033.1'),('034','034'),('035','035')]:
        src=base/(build+'.zip')
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build=build,revision=rev,platform='iOS',unityVersion='6000.7.0f1',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',installedSlots=[])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(src,base/(build+'out'))
            except ValueError:assert build!='035'
            else:assert build=='035'
print('Build 035 weapon JSON, combat wiring, model/animation importer, grass/shadows and iOS handoff fixtures passed. Unity API binding and real device test pending.')
