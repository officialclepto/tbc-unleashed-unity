"""Source wiring checks; optional real art ZIP verification. Not a Unity playtest."""
from pathlib import Path
import hashlib,json,sys,zipfile
root=Path(__file__).resolve().parents[1]
r=root/'Assets/TBC/Runtime'
def read(n):return (r/n).read_text()
menu=read('SurveyFrontEnd.cs')
assert all(s in menu for s in ('FREE ROAM','STORY MODE','TBC ROYAL','DEADSHOT','DA GYM','BABY DRIVER','Brand/Menu','Brand/Logo'))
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
