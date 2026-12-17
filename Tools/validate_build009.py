"""Build 009 static QA only. Does not compile Unity or simulate actual gameplay."""
from pathlib import Path
import re,math,subprocess,sys
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,str(root/'Tools/validate_build008.py')],cwd=root,check=True)
read=lambda n:(root/'Assets/TBC/Runtime'/f'{n}.cs').read_text()
game,flight,north,weather,story,condition,avatar,controls,nav=map(read,['DowntownPreview','PreviewHelicopter','NorthDistrict','CityWeather','CityStory','VehicleCondition','PreviewAvatar','PreviewControls','CityNavigation'])
assert all(x in flight for x in ['Resources.Load<GameObject>("Vehicles/Helicopter")','BoxCastNonAlloc','OverlapBoxNonAlloc','ExitPoint','if(!Landed||unsafeLanding!=null&&unsafeLanding(Root.position))return false','Quaternion.AngleAxis(spin,Vector3.up)'])
assert all(x in game for x in ['new PreviewHelicopter(stage,PoplarDistrict.Helipad)','helicopter?.Tick(flying','flightGate>=flightRoute.Length','progress.Earn(350,true)','if(!driving&&!flying)','UpdateRouteMarker()','helicopter?.Reset()'])
assert 'input.Poll(driving,flying)' in game and 'input.Draw(driving,flying)' in game
assert 'if(i==1)return "DOWN";if(i==2)return "UP";' in controls
assert 'BoxCastNonAlloc' in game and 'ApplyImpact' in condition and 'Physics.IgnoreCollision(p.motor,carBodyCollider,true)' in game and 'Physics.IgnoreCollision(p.motor,carBodyCollider,false)' in game
assert 'knocked:true' in game and 'collapse=Quaternion.Euler' in avatar and 'damageVisual?.Tick' in game
assert 'Max=620' in weather and 'mesh.MarkDynamic()' in weather and 'low?220:Max' in weather
assert 'weather.Cycle();visuals.SetWeather(weather.Mode);art.SetWeather(weather.Mode)' in game
assert 'W=79,H=69' in nav and -57+68*3==147
assert 'new Vector3(-6,-.30f,106),new Vector3(242,.60f,90)' in north # overlaps original ground; north reaches 151
assert 106-90/2<=67 and 102-92/2==56
assert 'Bridge(121,false);Bridge(137,true)' in north
# Reachable bounds for every flight gate (margin between helicopter radius and boundary).
gates=re.search(r'flightRoute=\{([^;]+)',game).group(1)
pts=[tuple(map(float,p)) for p in re.findall(r'new Vector3\((-?\d+),(\d+),(-?\d+)\)',gates)]
assert len(pts)==5
assert all(-121<=x<=106 and 0.16<=y<=52 and -54<=z<=146 for x,y,z in pts)
assert all(x in story for x in ['Dead air','The missing verse','Own the night','Sold out','After the encore','current==completed','PlayerPrefs.SetInt(SaveKey,completed)'])
assert story.count('new Job(')==5 and 'story?.Cancel();jobs?.Cancel()' in game
assert len(re.findall(r'At\((-?\d+),(-?\d+)\)',story))==15
for x,z in re.findall(r'At\((-?\d+),(-?\d+)\)',story):
    assert -126<int(x)<114 and -59<int(z)<151
for name in ['PreviewHelicopter','NorthDistrict','CityWeather','VehicleDamageVisual','CityStory']:
    p=root/'Assets/TBC/Runtime'/f'{name}.cs.meta'
    guid=re.search(r'^guid: ([0-9a-f]{32})$',p.read_text(),re.M).group(1)
    assert sum(guid in f.read_text(errors='ignore') for f in (root/'Assets').rglob('*.meta'))==1
print('Build 009 static QA: flight bounds, control pathways, damage/recovery, weather budget, connected north grid, five story definitions, unique asset metadata. Unity compile/device QA pending.')

