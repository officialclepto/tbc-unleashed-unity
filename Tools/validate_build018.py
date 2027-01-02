"""Static source/data/geometry checks, not Unity compilation or a gameplay simulation."""
from pathlib import Path
import hashlib, json, math, re, subprocess, sys
from collections import defaultdict
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,str(root/'Tools/validate_build009.py')],check=True,cwd=root)
resource=root/'Assets/TBC/Resources/Geography/PortHuronRoads.json'
before=resource.read_bytes()
subprocess.run([sys.executable,str(root/'Tools/build_port_huron_graph.py')],check=True,cwd=root)
assert before==resource.read_bytes(),'Graph build is not reproducible'
raw=json.loads((root/'Assets/TBC/Data/PortHuronSurveySource.json').read_text())
p=json.loads(before);nodes=[(n['x'],n['z']) for n in p['nodes']];edges=p['edges']
assert len(raw['roads'])==p['originalLines']==405
assert len(nodes)==1587 and len(edges)==2137 and p['scale']==.4 and len(p['banks'][0]['points'])==137
assert len({tuple(sorted((e['a'],e['b']))) for e in edges})==len(edges)
assert all(-1330<x<185 and -1670<z<1340 for x,z in nodes)
g=defaultdict(list);cells=defaultdict(list)
for i,e in enumerate(edges):
    a,b=nodes[e['a']],nodes[e['b']]
    assert 4.7<=e['width']<=10 and math.dist(a,b)>.1
    g[e['a']].append(e['b']);g[e['b']].append(e['a'])
    m=e['width']/2+1
    for x in range(math.floor((min(a[0],b[0])-m)/32),math.floor((max(a[0],b[0])+m)/32)+1):
        for z in range(math.floor((min(a[1],b[1])-m)/32),math.floor((max(a[1],b[1])+m)/32)+1):cells[x,z].append(i)
seen=set();components=[]
for n in range(len(nodes)):
    if n in seen:continue
    q=[n];seen.add(n)
    for i in q:
        for j in g[i]:
            if j not in seen:seen.add(j);q.append(j)
    components.append(q)
main=set(max(components,key=len))
assert len(main)==1478 and len(main)/len(nodes)>.93
def closest(e,p):
    a,b=nodes[e['a']],nodes[e['b']];dx,dy=b[0]-a[0],b[1]-a[1]
    t=max(0,min(1,((p[0]-a[0])*dx+(p[1]-a[1])*dy)/(dx*dx+dy*dy)))
    return(a[0]+dx*t,a[1]+dy*t)
def clearance(p):
    x,z=math.floor(p[0]/32),math.floor(p[1]/32)
    return min([44.8]+[math.dist(p,closest(edges[i],p))-edges[i]['width']/2 for a in range(x-1,x+2) for b in range(z-1,z+2) for i in cells[a,b]])
def coast(z):
    if z<580:return -38
    if z<700:return -38+(z-580)*90/120
    if z<920:return 52
    if z<1000:return 52+(z-920)*48/80
    return 100
def water(pos):
    if pos[1]>=300 and pos[0]>=coast(pos[1]):return True
    for ring in p['banks']:
        pts=[(n['x'],n['z']) for n in ring['points']];inside=False
        for a,b in zip(pts,pts[-1:]+pts[:-1]):
            if (a[1]>pos[1])!=(b[1]>pos[1]) and pos[0]<(b[0]-a[0])*(pos[1]-a[1])/(b[1]-a[1])+a[0]:inside=not inside
        if inside:return True
    return False
def intersection(one,two):
    at=defaultdict(set)
    for e in edges:
        for k in ('a','b'):at[e[k]].add(e['name'])
    ids=[i for i,names in at.items() if {one,two}<=names]
    assert len(ids)==1,(one,two,ids)
    return nodes[ids[0]]
lyon=intersection('Poplar St','Lyon St');mansfield=intersection('Poplar St','Mansfield St')
scott=intersection('Poplar St','Scott Ave')
poplar_anchor=((scott[0]+mansfield[0])/2,(scott[1]+mansfield[1])/2)
lots=[]
for street,approx,size in [('Huron Ave',(0,40),12),('Huron Ave',(0,-45),13),('Poplar St',poplar_anchor,19),('Thomas Edison Pkwy',(-72,681),10),('Pine Grove Park Dr',(-79,201),12),('Military St',(3,-305),10),('24th St',(-900,-793),12),('Gratiot Ave',(-86,759),11),('Poplar St',(-350,1190),15),('Thomas Edison Pkwy',(-93,638),19),('Thomas Edison Pkwy',(-41,719),14),('Thomas Edison Pkwy',(-20,781),12)]:
    e=min((e for e in edges if e['a'] in main and e['name']==street),key=lambda e:math.dist(closest(e,approx),approx))
    a,b=nodes[e['a']],nodes[e['b']];road=((a[0]+b[0])/2,(a[1]+b[1])/2)
    if len(lots)==2:road=poplar_anchor
    lot=None
    if len(lots)==2:
        f=((b[0]-a[0]),(b[1]-a[1]));length=math.hypot(*f);axis=(f[1]/length,-f[0]/length)
        best=999
        for sign in (1,-1):
            away=(axis[0]*sign,axis[1]*sign);right=(away[1],-away[0])
            for off in range(16,26):
                q=(road[0]+away[0]*off,road[1]+away[1]*off)
                if clearance(q)<=9:continue
                samples=[(q[0]+right[0]*x+away[0]*z,q[1]+right[1]*x+away[1]*z) for x in range(-8,8,3) for z in range(-11,11,3)]
                if all(clearance(v)>=1 and not water(v) for v in samples) and off<best:best=off;lot=q
        assert lot is not None
    for radius in range(10,76,3):
        if lot is not None:break
        for i in range(24):
            angle=i*math.pi/12;q=(road[0]+math.sin(angle)*radius,road[1]+math.cos(angle)*radius)
            if not (-1330<q[0]<185 and -1670<q[1]<1340) or water(q) or clearance(q)<size or any(math.dist(q,l)<26 for l in lots) or (len(lots)>=9 and q[0]<road[0]+2):continue
            lot=q;break
        if lot is not None:break
    assert lot is not None,street
    lots.append(lot)
    print(street, tuple(round(x,1) for x in lot), "clearance",round(clearance(lot),1))
# Re-evaluate every proposed lamp base against all source-derived road buffers.
poles=[];rejected=0
for i,e in enumerate(edges):
    a,b=nodes[e['a']],nodes[e['b']];length=math.dist(a,b)
    if length<13 or 'lapeer con' in e['name'].lower():continue
    f=((b[0]-a[0])/length,(b[1]-a[1])/length);side=(f[1],-f[0])
    for t in range(11,math.ceil(length-9),35):
        sign=1 if (i+t)%2==0 else -1
        pos=(a[0]+f[0]*t+side[0]*sign*(e['width']/2+1.55),a[1]+f[1]*t+side[1]*sign*(e['width']/2+1.55))
        if clearance(pos)<=1.1 or water(pos) or not (-1330<pos[0]<185 and -1670<pos[1]<1340) or any(math.dist(pos,l)<=11 for l in lots) or any(math.dist(pos,l)<14 for l in poles):rejected+=1;continue
        poles.append(pos)
        assert min(math.dist(pos,closest(other,pos))-other['width']/2 for other in edges)>1.09
assert len(poles)>150 and rejected>100
read=lambda name:(root/'Assets/TBC/Runtime'/f'{name}.cs').read_text()
world,car,game,traffic,map_src,network,locations=map(read,['SurveyCityWorld','SurveyNativeCar','SurveyCityPreview','SurveyTraffic','SurveyMap','SurveyRoadNetwork','SurveyLocations'])
assert all(s in world for s in ['net.Clearance(pos)>1.1f','MeshCollider','RecalculateTangents','SetActive','FarFrom(reserved','c.b[i]=null'])
assert 'WheelCollider[4]' in car and 'motorTorque=' in car and 'brakeTorque=' in car and 'GetWorldPose' in car and 'suspensionSpring' in car
assert 'linearVelocity=' not in car[car.index('public void Tick'):car.index('public void VisualTick')]
assert 'roads.Route(' in game and 'roads.Unsafe(focus)' in game and 'SurveyNativeCar' in game and 'Mode.Parachute' in game and 'NextJob()' in game
assert 'LegacyVehicleVisual.TryBuild' in car and 'LegacyVehicleVisual.TryBuild' in traffic and 'net.Links[current]' in traffic
assert 'net.Edges' in map_src and 'net.Banks' in map_src
assert 'ClearRoadObstructions' in read('DowntownPreview')
assert 'Landmarks/'+'' in locations
editor=(root/'Assets/TBC/Editor/Build001Tools.cs').read_text()
assert 'new[]{SurveyScenePath,ScenePath,EdisonScenePath}' in editor and 'Open Build 018' in editor
scene=(root/'Assets/Scenes/Build018PortHuron.unity').read_text()
guid=(root/'Assets/TBC/Runtime/SurveyCityPreview.cs.meta').read_text().split()[-1]
assert guid in scene and '0ac3a65f32f1f68f88179385969c1cab' not in scene
all_meta=list((root/'Assets').rglob('*.meta'))
for f in ('SurveyRoadNetwork','SurveyCityWorld','SurveyNativeCar','SurveyMap','SurveyTraffic','SurveyLocations','SurveyCityPreview','Crowd','SurveyWaterfront','SurveyPoplarHouse','SurveyClimate'):
    path=root/'Assets/TBC/Runtime'/f'{f}.cs.meta'
    guid=path.read_text().split()[-1];assert len(guid)==32 and sum(guid in other.read_text(errors='ignore') for other in all_meta)==1
# New shore must not cover any source roadway endpoints or sampled road centerline.
for e in edges:
    a,b=nodes[e['a']],nodes[e['b']]
    for i in range(21):
        t=i/20;q=(a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t)
        if q[1]>=300:assert coast(q[1])-q[0]-e['width']/2>10
assert len(lots)==12
# Fixed-size buildable lot radii cover the handmade landmark footprints.
assert clearance(lots[9])>=19 and clearance(lots[10])>=14 and clearance(lots[11])>=12
waterfront=read('SurveyWaterfront');crowd=read('Crowd');controls=read('PreviewControls')
assert all(t in waterfront for t in ['1997 tied arch','1938 cantilever truss','THOMAS EDISON DEPOT','DOUBLETREE','BlueWaterBridge','BatchScenery','SetTextureOffset'])
assert all(t in crowd for t in ['MaintainLock','Acquire','victim.hostile=true','TargetHealth','StartSparring','EndSparring','health<=0','Visible(player,victim.root)','r.attackMove'])
assert all(t in game for t in ['Key.T','people.Acquire','people.Target','ConsumeSparringWin','Riverfront Runner','new[]{9,10,11}','climate.Tick','world.UseRiverMaterial'])
assert 'case 8:' in controls and 'i!=8' in controls
# Source-correct block, not a surveyed house footprint.
assert lyon[1]<scott[1]<poplar_anchor[1]<mansfield[1] and clearance(lots[2])>9 and math.dist(lots[2],poplar_anchor)<=25
house=read('SurveyPoplarHouse');climate=read('SurveyClimate');visual=read('CityVisuals')
assert all(x in house for x in ['Gray clapboard two-story house','Cedar gable band','Covered front porch','Detached left garage','DrivewayPark','LocalFoliage043.Hedge'])
assert all(x in climate for x in ['SUNNY','CLOUDY','RAIN','SNOW','Mathf.Repeat','NextTime','SetAtmosphere','SetClimate'])
assert all(x in visual for x in ['Resources.Load<Shader>("SurveySky")','DynamicGI.UpdateEnvironment','sun.transform.rotation','HorizonColor'])
river=(root/'Assets/TBC/Resources/SurveyRiver.shader').read_text()
sky=(root/'Assets/TBC/Resources/SurveySky.shader').read_text()
assert all(x in river for x in ['GetMainLight','GetCameraPositionWS','fresnel','_Weather','spec'])
assert all(x in sky for x in ['_SunDir','_Cloud','noise','disc'])
assert 'Materials/City/' in read('DowntownArt')
assert 'Builds/Build045/Build045.apk' in (root/'Assets/TBC/Editor/MobileHandoff.cs').read_text()
print(f'Build 018 graph QA: {len(raw["roads"])} source lines, {len(nodes)} nodes, {len(edges)} edges, {len(main)} connected main nodes; 12 dry/clear concept lots; {len(poles)} lamp candidates passed, {rejected} rejected. Unity compile/runtime/device QA pending.')

