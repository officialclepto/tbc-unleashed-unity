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
def water(pos):
    for ring in p['banks']:
        pts=[(n['x'],n['z']) for n in ring['points']];inside=False
        for a,b in zip(pts,pts[-1:]+pts[:-1]):
            if (a[1]>pos[1])!=(b[1]>pos[1]) and pos[0]<(b[0]-a[0])*(pos[1]-a[1])/(b[1]-a[1])+a[0]:inside=not inside
        if inside:return True
    return False
lots=[]
for street,approx,size in [('Huron Ave',(0,40),12),('Huron Ave',(0,-45),13),('Poplar St',(-277,412),15),('Thomas Edison Pkwy',(-72,681),10),('Pine Grove Park Dr',(-79,201),12),('Military St',(3,-305),10),('24th St',(-900,-793),12),('Gratiot Ave',(-86,759),11),('Poplar St',(-350,1190),15)]:
    e=min((e for e in edges if e['a'] in main and e['name']==street),key=lambda e:math.dist(closest(e,approx),approx))
    a,b=nodes[e['a']],nodes[e['b']];road=((a[0]+b[0])/2,(a[1]+b[1])/2)
    lot=None
    for radius in range(10,76,3):
        for i in range(24):
            angle=i*math.pi/12;q=(road[0]+math.sin(angle)*radius,road[1]+math.cos(angle)*radius)
            if not (-1330<q[0]<185 and -1670<q[1]<1340) or water(q) or clearance(q)<size or any(math.dist(q,l)<26 for l in lots):continue
            lot=q;break
        if lot is not None:break
    assert lot is not None,street
    lots.append(lot)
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
assert 'new[]{SurveyScenePath,ScenePath,EdisonScenePath}' in editor and 'Open Build 012' in editor
scene=(root/'Assets/Scenes/Build012PortHuron.unity').read_text()
guid=(root/'Assets/TBC/Runtime/SurveyCityPreview.cs.meta').read_text().split()[-1]
assert guid in scene and '0ac3a65f32f1f68f88179385969c1cab' not in scene
all_meta=list((root/'Assets').rglob('*.meta'))
for f in ('SurveyRoadNetwork','SurveyCityWorld','SurveyNativeCar','SurveyMap','SurveyTraffic','SurveyLocations','SurveyCityPreview','Crowd'):
    path=root/'Assets/TBC/Runtime'/f'{f}.cs.meta'
    guid=path.read_text().split()[-1];assert len(guid)==32 and sum(guid in other.read_text(errors='ignore') for other in all_meta)==1
print(f'Build 012 graph QA: {len(raw["roads"])} source lines, {len(nodes)} nodes, {len(edges)} edges, {len(main)} connected main nodes; 9 dry/clear concept lots; {len(poles)} lamp candidates passed, {rejected} rejected. Unity compile/runtime/device QA pending.')
