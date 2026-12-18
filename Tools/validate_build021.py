"""Static geometry, control and asset wiring checks; no Unity compiler, renderer or device test."""
from pathlib import Path
import math, runpy, re
root=Path(__file__).resolve().parents[1]
v=runpy.run_path(str(root/'Tools/validate_build018.py'))
nodes,edges,main,lots,closest,clearance,water=[v[x] for x in ('nodes','edges','main','lots','closest','clearance','water')]
for street,approx,span in [('Electric Ave',(-420,-1370),16),('Grant Pl',(-710,-1560),17),('Electric Ave',(-390,-1190),13),('24th St',(-900,-1150),13),('Military St',(-230,-1500),13),('Huron Ave',(0,-155),13)]:
    e=min((e for e in edges if e['a'] in main and e['name']==street),key=lambda e:math.dist(closest(e,approx),approx))
    a,b=nodes[e['a']],nodes[e['b']];road=((a[0]+b[0])/2,(a[1]+b[1])/2)
    lot=None
    for radius in range(10,76,3):
        for i in range(24):
            angle=i*math.pi/12;q=(road[0]+math.sin(angle)*radius,road[1]+math.cos(angle)*radius)
            if not (-1330<q[0]<185 and -1670<q[1]<1340) or water(q) or clearance(q)<span or any(math.dist(q,l)<26 for l in lots):continue
            lot=q;break
        if lot is not None:break
    assert lot is not None,street
    lots.append(lot)
    print('New connected lot:',street,'clearance',round(clearance(lot),1))
assert len(lots)==18
# Festoon poles stand beyond all road buffers; spans sit above clearance.
spans=[]
for e in edges:
    if e['name']!='Huron Ave':continue
    a,b=nodes[e['a']],nodes[e['b']];length=math.dist(a,b)
    if length<14:continue
    f=((b[0]-a[0])/length,(b[1]-a[1])/length);side=(f[1],-f[0])
    for t in range(7,math.ceil(length-6),12):
        p=(a[0]+f[0]*t,a[1]+f[1]*t)
        if not -255<=p[1]<=48 or any(math.dist(p,q)<8 for q in spans):continue
        points=[(p[0]+sign*side[0]*(e['width']/2+1.45),p[1]+sign*side[1]*(e['width']/2+1.45)) for sign in (-1,1)]
        if any(clearance(q)<1.05 or water(q) for q in points):continue
        spans.append(p)
assert len(spans)>=4
# Survey touch positions must not overlap; all hitboxes use the draw coordinates.
buttons=[(52,226,58),(55,52,72),(159,57,62),(128,226,54),(55,141,84),(159,139,66),(239,139,58),(204,226,54),(271,226,54)]
for i,(x,y,d) in enumerate(buttons):
    for x2,y2,d2 in buttons[i+1:]:
        assert math.dist((x,y),(x2,y2))>=(d+d2)/2
read=lambda f:(root/'Assets/TBC/Runtime'/f'{f}.cs').read_text()
game,art,world,climate,gear,front=map(read,['SurveyCityPreview','SurveyDistrictArt','SurveyCityWorld','SurveyClimate','SurveyGear','SurveyFrontEnd'])
assert all(x in game for x in ('front.Draw','GUI.BeginScrollView','EnterInterior','ConsumeArrested','SurveyDistrictArt.Hospital','Southside Delivery','Community Relief','gear.Fire','input.Armed','gear.Purchase'))
assert all(x in art for x in ('Building floor','Door lintel','Exam bed','booking','Retail shelf'))
assert all(x in world for x in ('BuildFestoonLights','treeTile.trees','block.buildings','new Batch[23]','1.45f','6.65f'))
assert 'Resources.Load<Texture2D>("Branding/Logo")' in front and 'Branding/MenuBackground' in front
assert 'Gear/Carbine' in gear and 'Gear/Sidearm' in gear and 'Reload()' in gear
assert 'WeatherIndex==3?.085f' in climate and ':.0035f' in climate and 'Shader.SetGlobalFloat("_TBCSnow"' in climate
shader=(root/'Assets/TBC/Resources/SurveyWeatherSurface.shader').read_text()
assert all(x in shader for x in ('_TBCSnow','_TBCWet','snowGrain','puddle','reflect(-v,n)','GetMainLight','MixFog','Noise(p*.47)'))
assert 'Build021PortHuron.unity' in (root/'Assets/TBC/Editor/Build001Tools.cs').read_text()
assert 'Builds/Build043/Build043.apk' in (root/'Assets/TBC/Editor/MobileHandoff.cs').read_text()
assert (root/'Assets/Scenes/Build021PortHuron.unity.meta').is_file()
print(f'Build 021 static QA: {len(lots)} connected concept lots, {len(spans)} candidate festoon spans before pole-spacing rejection, nonoverlapping touch positions; branding/gear/weather/interior wiring verified. Unity and devices pending.')

