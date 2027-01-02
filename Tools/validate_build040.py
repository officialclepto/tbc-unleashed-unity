"""Build 040 regression checks (source wiring, GIS intersections and handoff fixtures)."""
from pathlib import Path
import math,json,sys,tempfile,zipfile,hashlib,subprocess
from unittest.mock import patch
root=Path(__file__).resolve().parents[1]
def read(p):return (root/p).read_text()
r='Assets/TBC/Runtime/'
e='Assets/TBC/Editor/'
data=json.loads(read('Assets/TBC/Resources/Geography/PortHuronRoads.json'))
nodes=[(n['x'],n['z']) for n in data['nodes']]
rings=[[(p['x'],p['z']) for p in b['points']] for b in data['banks']]
def wet(p):
    x,z=p
    for ring in rings:
        inside=False
        for (a,b),(c,d) in zip(ring,ring[-1:]+ring[:-1]):
            if (b>z)!=(d>z) and x<(c-a)*(z-b)/(d-b)+a:inside=not inside
        if inside:return True
    return False
crossings=[]
for edge in data['edges']:
    if edge['name'] not in ('Military St','Erie St','10th St','Huron Ave'):continue
    a,b=nodes[edge['a']],nodes[edge['b']]
    wet_t=[k/100 for k in range(101) if wet(tuple(x+(y-x)*k/100 for x,y in zip(a,b)))]
    if wet_t and (max(wet_t)-min(wet_t))*math.dist(a,b)>=5:
        crossings.append((edge['name'],round((max(wet_t)-min(wet_t))*math.dist(a,b),1)))
assert sorted(n for n,_ in crossings)==['10th St','Erie St','Military St'],crossings
print('Three source-ring crossings:',crossings)
city=read(r+'SurveyCityPreview.cs');bridge=read(r+'RiverBridge040.cs')
assert all(x in bridge for x in ['OverlapBoxNonAlloc','phase==1','phase==2','phase==3','gateA','vessel','leafA.localRotation'])
assert 'CrossingUnsafe(focus)' in city
assert all(x in city for x in ['people.Resist','people.ConsumeOfficerShot','traffic.ShotContact','TryRefuel043()','BeginHockey040()','EnterHome040()','contacts.Interact','BeginBaseball()','TickSignalDeployment(dt)'])
assert all(x in read(r+'Crowd.cs') for x in ('ConsumeArrested','Restrained','escapeGrace','armedIncident'))
assert 'Mathf.Max(92,damage)' in read(r+'SurveyGear.cs')
assert 'Shatter(candidate.point)' in read(r+'SurveyGear.cs')
assert 'Fuel=Mathf.Max(0' in read(r+'SurveyNativeCar.cs')
assert all(x in read(r+'CityActivities040.cs') for x in ('PlayerPrefs.Save()','HomeSaved040','hockeyShots040>=10','EndHockey040','CloseHome040'))
assert all(x in read(r+'SurveyLocations.cs') for x in ('River National Bank','Twin Bridge Fuel','Delhut east','Delhut west'))
assert all(x in read(e+'MobileHandoff.cs') for x in ('Builds/Build045/iOS','Builds/Build045/Build045.apk','Cast040/TP','Cast040/BigBudBilly','Cast040/MrNobodyPerfect','Atmosphere036/Tree036','Calibrated036'))
assert '0.45.1' in read(e+'Build001Tools.cs')
assert 'workflow_dispatch:' in read('.github/workflows/build040-ios.yml') and 'push:' not in read('.github/workflows/build040-ios.yml')
subprocess.run(['bash','-n',str(root/'Tools/ci/package_ios_040.sh')],check=True)
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_040 import validate_extract
with tempfile.TemporaryDirectory() as work:
    base=Path(work)
    for build,rev,slots,ok in [('036','036',17,False),('040','036',20,False),('040','040',21,False),('040','040',20,True)]:
        name=f'{build}-{rev}-{slots}';p=base/(name+'.zip')
        with zipfile.ZipFile(p,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build=build,revision=rev,platform='iOS',unityVersion='6000.7.0f1',bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',installedSlots=['slot'+str(i) for i in range(slots)])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':20*1024**3})()):
            try:validate_extract(p,base/name)
            except ValueError:assert not ok,name
            else:assert ok,name
if len(sys.argv)>1:
    with zipfile.ZipFile(sys.argv[1]) as z:
        assert z.testzip() is None
        manifest=json.loads(z.read('SHA256.json'))
        assert len(manifest)==13
        for n,h in manifest.items():assert hashlib.sha256(z.read(n)).hexdigest()==h,n
        for name in ('TP','BigBudBilly','MrNobodyPerfect'):
            for f in ('Actor.fbx','BaseColor.png','Normal.png','MetalSmooth.png'):assert name+'/'+f in manifest
    print('Three cast filesets: ZIP CRC and 13 SHA256 entries verified.')
print('Build 040 checks passed. Engine compile, animations, physics and mobile FPS are not validated here.')
