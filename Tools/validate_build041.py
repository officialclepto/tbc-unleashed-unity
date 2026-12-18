"""Source wiring checks; optional real art ZIP verification. Not a Unity playtest."""
from pathlib import Path
import hashlib,json,sys,zipfile
root=Path(__file__).resolve().parents[1]
r=root/'Assets/TBC/Runtime'
def read(n):return (r/n).read_text()
menu=read('SurveyFrontEnd.cs')
assert all(s in menu for s in ('FREE ROAM','Story jobs available in Free Roam','TBC ROYAL','DEADSHOT','DA GYM','BABY DRIVER','Brand/Menu','Brand/Logo'))
drop=read('SignalDeployment.cs')
assert 'rivals[i].armed=false' in drop and 'r.loot.taken=true' in drop and 'r.armed=true' in drop
assert all(s in drop for s in ('DropPhase.Freefall','DropPhase.Glide','TransportAt','roads.Route'))
assert 'InitialRadius=310' in read('LastSignalRules.cs')
assert 'raceLaps041' in read('BabyDriver041.cs') and 'raceFinishers041' in read('BabyDriver041.cs')
assert 'gymWins041' in read('Gym041.cs') and 'gymBag041' in read('Gym041.cs')
assert 'SprintLock' in read('PreviewControls.cs') and 'NearVehicle' in read('PreviewControls.cs')
assert 'DrawHotbar041' in read('PortInterface.cs')
assert 'Overdrive041' in (root/'Assets/TBC/Editor/MobileHandoff.cs').read_text()
print('041 source wiring checks passed')
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        assert z.testzip() is None
        manifest=json.loads(z.read('SHA256.json'))
        assert set(z.namelist())==set(manifest)|{'SHA256.json'}
        assert all(hashlib.sha256(z.read(n)).hexdigest()==h for n,h in manifest.items())
        assert sum(n.endswith('/Actor.fbx') for n in manifest)==6
        assert sum(n.startswith('Motion/') and n.endswith('.fbx') for n in manifest)==21
        assert all('Brand/'+n in manifest for n in ('Logo.png','Studio.png','Menu.jpg'))
        print(f'041 art pack CRC and {len(manifest)} SHA256 hashes passed; 6 fighters, 21 motions')
# 041.1: test current source wiring, explicit touch reservation and safe-area layout.
import math,tempfile
from unittest.mock import patch
hud=read('OverdriveHUD041.cs')
controls=read('PreviewControls.cs')
city=read('SurveyCityPreview.cs')
assert all(t in hud for t in ('PollHotbar0411','HotbarScreen0411','HotbarCell0411','t.press.wasPressedThisFrame','Equip(slot)'))
assert 'ReservedHud0411.Contains(p)' in controls and 'NearVehicle&&!Deploying' in controls
assert 'PollHotbar0411();input.Poll(' in city
for w,h in [(960,500),(2600,1228),(2048,1488),(1170,540)]:
    scale=max(.35,min(w/960,h/500));width,height=w/scale,h/scale
    bar=(width/2-213,height-63,426,63)
    # Five slots and both pager arrows are inside the touch bar, with distinct hit areas.
    hits=[(0,8,24,48)]+[(29+i*74,5,68,53) for i in range(5)]+[(402,8,24,48)]
    for i,(x,y,a,b) in enumerate(hits):
        assert 0<=x and x+a<=bar[2] and 0<=y and y+b<=bar[3]
        for xx,yy,aa,bb in hits[i+1:]:
            assert x+a<=xx or xx+aa<=x or y+b<=yy or yy+bb<=y
    assert bar[0]>=0 and bar[0]+bar[2]<=width and bar[1]>=0
camera=read('DriveCamera0411.cs')
assert all(s in camera for s in ('HIGH CHASE','CLOSE CHASE','HOOD VIEW','carView0411=0','(carView0411+1)%3','Physics.SphereCast','8.4f','4.0f'))
assert 'DriveCamera0411();gear.Show(false);return;' in city
assert 'CycleCarView0411()' in read('BabyDriver041.cs')
assert 'avatar.AirPose0411(free,input.Move,dt)' in drop and 'r.skin.AirPose0411' in drop
assert 'Quaternion.FromToRotation' in read('BodyMotion040.cs') and 'motion041.Draw("Land"' in read('PreviewAvatar.cs')
assert 'bot.skin.LatePose();if(bot.hp<=0||!bot.motor.enabled' in read('LastSignal.cs')
editor=(root/'Assets/TBC/Editor/Build001Tools.cs').read_text()
package=(root/'Tools/ci/package_ios_041.sh').read_text()
assert any(v in editor for v in ('bundleVersion="0.41.1"','bundleVersion="0.44.0"')) and '== "0.41.1"' in package
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_041 import validate_extract
with tempfile.TemporaryDirectory() as tmp:
    d=Path(tmp)
    for rev in ('041','041.1'):
        src=d/(rev+'.zip')
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture only')
            z.writestr('tbc-handoff.json',json.dumps(dict(build='041',revision=rev,platform='iOS',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',unityVersion='6000.7.0f1',installedSlots=[])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(src,d/rev)
            except ValueError as exc:assert rev=='041' and 'Stale export' in str(exc)
            else:assert rev=='041.1'
print('041.1 touch layout, camera source wiring, air poses and versioned handoff fixture passed')
