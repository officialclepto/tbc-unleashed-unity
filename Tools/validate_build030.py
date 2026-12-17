"""Run city/range regression checks, and optionally validate the owner's local art pack."""
from pathlib import Path
import hashlib, json, math, re, struct, subprocess, sys, tempfile, zipfile
from unittest.mock import patch

root=Path(__file__).resolve().parents[1]
def read(name): return (root/name).read_text(encoding='utf8')
subprocess.run([sys.executable,'Tools/validate_build027.py'],cwd=root,check=True)
for f in ('Assets/Scenes/Build030PortHuron.unity','Assets/TBC/Runtime/CrossfireView.cs','Assets/TBC/Editor/CrossfireImport.cs'):
    assert re.search(r'^guid: [0-9a-f]{32}$',read(f+'.meta'),re.M)
assert read('Assets/Scenes/Build030PortHuron.unity').replace('Build 030 - Crossfire','Build 027 - Afterglow')==read('Assets/Scenes/Build027PortHuron.unity')
assert 'Build030PortHuron.unity' in read('Assets/TBC/Editor/Build001Tools.cs')
assert '/Crossfire030/' in read('Assets/TBC/Resources/.gitignore')
assert '2L*1024*1024*1024' in read('Assets/TBC/Editor/MobileHandoff.cs')
controls=read('Assets/TBC/Runtime/PreviewControls.cs')
ui=read('Assets/TBC/Runtime/PortInterface.cs')
assert 'i==4&&SurveyTheme&&Armed' in controls
step,width,height=map(int,re.search(r'card=new Rect\(x\+\(i%4\)\*(\d+),y\+\(i/4\)\*172,(\d+),(\d+)\)',ui).groups())
assert step>width and height<172
# Safe-area landscape and tablet cases. Optic center follows the camera even on asymmetrical screens.
for w,h,left,right,top,bottom in [(960,500,0,0,0,0),(1280,720,0,0,0,0),(2796,1290,126,50,0,62),(2400,1080,0,70,0,32),(2048,1536,0,0,0,48)]:
    scale=max(.35,min((w-left-right)/960,(h-top-bottom)/500))
    sx,sy=(w-left-right)/scale,(h-top-bottom)/scale
    x,y=sx/2-352,sy/2-184
    assert 0<=x and x+3*step+width<=sx and 0<=y-36 and y+349+36<=sy
    radius=min(sy*.91,sx*.6)/2
    cx,cy=(w/2-left)/scale,(h/2-top)/scale
    assert radius<=min(cx,sx-cx,cy,sy-cy)
assert 'gear.Scoped' in ui and 'gear.AdvanceRocket' in read('Assets/TBC/Runtime/SurveyCityPreview.cs')
shader=read('Assets/TBC/Resources/SurveyWeatherSurface.shader')
assert '_SourceMode>2.5' in shader and 'normalXY' in shader and 'height=details.a' in shader
assert 'needs.preflight.outputs.zip-id !=' in read('.github/workflows/build030-ios.yml')
subprocess.run(['bash','-n','Tools/ci/package_ios_030.sh'],cwd=root,check=True)
sys.path.insert(0,str(root/'Tools/ci'))
from validate_ios_handoff_030 import validate_extract
with tempfile.TemporaryDirectory() as temp:
    directory=Path(temp)
    for build,free in [('027',20),('030',4),('030',20)]:
        src=directory/'test.zip'
        with zipfile.ZipFile(src,'w') as z:
            z.writestr('Unity-iPhone.xcodeproj/project.pbxproj','fixture')
            z.writestr('tbc-handoff.json',json.dumps(dict(build=build,platform='iOS',unityVersion='6000.7.0f1',
                bundleId='com.christopherhoffmanfilms.unleashed.unitypreview',installedSlots=[])))
        with patch('shutil.disk_usage',return_value=type('Disk',(),{'free':free*1024**3})()):
            try:validate_extract(src,directory/(build+str(free)))
            except ValueError as err:
                assert (build=='027' and 'Wrong build' in str(err)) or (free==4 and 'disk space' in str(err))
            else:assert build=='030' and free==20

if len(sys.argv)==2:
    src=Path(sys.argv[1])
    importer=read('Assets/TBC/Editor/CrossfireImport.cs')
    assert hashlib.sha256(src.read_bytes()).hexdigest()==re.search(r'Digest="([0-9a-f]{64})"',importer)[1]
    with zipfile.ZipFile(src) as z:
        names=['asphaltColor','asphaltRelief','grassColor','grassRelief']
        for label,expected in [('Handgun',14500),('Rifle',24500),('Launcher',18500)]:
            names += [label+'Base',label+'Detail']
            data=z.read(label+'.tbm')
            magic,n,count=struct.unpack_from('<4sII',data)
            assert magic==b'TBM1' and 3<=n<65535 and count==3*expected and len(data)==12+n*32+count*4
            assert max(struct.unpack_from(f'<{count}I',data,12+n*32))<n
            assert all(math.isfinite(x) for x in struct.unpack_from(f'<{n*8}f',data,12))
        for name in names:
            data=z.read(name+'.rgba')
            assert name in importer and len(data)==4*1024*1024 and len(set(data[0::64]))>2
        assert z.testzip() is None
        print('Owner art passed SHA-256, CRC, 10 texture buffers and 57,500 triangle checks.')
print('Build 030 scene, layout, shader wiring and export fixtures passed. Unity playtest pending.')

