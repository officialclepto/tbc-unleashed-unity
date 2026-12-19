"""Build 047 City Look: static wiring and lighting/grade math fixtures.
Source and math checks only. Unity compile, Play, screenshots and iPhone profiling are still required."""
from pathlib import Path
import re
root=Path(__file__).resolve().parents[1]
def read(p):return (root/p).read_text(encoding='utf-8')
r='Assets/TBC/Runtime/'
e='Assets/TBC/Editor/'
look=read(r+'Look047.cs');maths=read(r+'LookMath047.cs');world=read(r+'SurveyCityWorld.cs');visuals=read(r+'CityVisuals.cs')
hooks=read(r+'SurveyCityPreview047.cs');window=read(e+'CityLookDirector047.cs');tools=read(e+'Build001Tools.cs')

# 1. Opt-in: no settings asset, the look off, or F8 bypass means the 045.1 path.
assert 'public bool enabledForCity;' in look and 'enabledForCity=true' not in look
assert 'Resources.Load<Look047>(Look047.Slot)' in look
assert 'public static bool On{get{var s=Settings;return s&&s.enabledForCity&&!Bypass;}}' in look
tick=world.split('public void Tick(Vector3 focus,bool night,bool quality){',1)[1].split('public void Dispose()',1)[0]
assert tick.index('if(CityLook047.On){Tick047(flat,night,quality);return;}')<tick.index('// Four nearest lamp pools rather than hundreds of dynamic lights.')
assert 'if(look047){look047=false;lights047?.Hide();lastLighting=-10;}' in tick
# The original 045.1 lamp code is still there, unchanged, after the 047 branch.
for token in ('mats[20].SetColor("_EmissionColor",new Color(1,.69f,.30f)*(night?3.4f:.08f));','for(int i=0;i<lights.Count;i++)lights[i].enabled=false;',
              'if(best<42*42){houseLights[i].transform.position=nearest;houseLights[i].enabled=true;}'):
    assert token in world,token
assert 'bool look=s&&CityLook047.On&&s.grading;' in visuals
assert 'whiteBalance047=postProfile.Add<WhiteBalance>(false);whiteBalance047.active=false;' in visuals
assert 'tone047=postProfile.Add<ShadowsMidtonesHighlights>(false);tone047.active=false;' in visuals
assert 'if(survey){whiteBalance047' in visuals  # downtown/Edison previews untouched
# Grade overrides run after the 045.1 overrides, so turning 047 off restores them next refresh.
sa=visuals.split('public void SetAtmosphere(',1)[1].split('public void Dispose()',1)[0]
assert sa.index('grading.postExposure.Override(Mathf.Lerp(.55f,.12f,day))')<sa.index('ApplyLook047(day,twilight);')

# 2. Mobile safety: no shadows on pooled lights, no extra lights on Performance, bounded pools.
assert 'l.shadows=LightShadows.None;' in look and 'LightShadows.Soft' not in look and 'LightShadows.Hard' not in look
assert 'bool high=s&&CityLook047.HighQuality;int streetCount=quality?(high?s.qualityStreetPools:4):0,shopCount=quality?(high?s.qualityShopPools:3):0;' in look
assert 'CityLook047.HighQuality=quality==2;' in visuals
assert 'public const int MaxStreetPools=8,MaxShopPools=4;' in look and 'MaxStreet=Look047.MaxStreetPools' in look
assert 'lights047.Plan(flat,quality&&level>.001f' in world
assert 'new CityLights047(' in world and world.count('new CityLights047(')==1

# 3. Nothing touches project assets, scenes, URP settings or models.
for src,name in ((look,'Look047'),(maths,'LookMath047'),(hooks,'hooks'),(window,'window')):
    for bad in ('AssetDatabase.DeleteAsset','ModelImporter','SaveAsPrefabAsset','EditorSceneManager','renderScale','GraphicsSettings','QualitySettings','PlayerSettings','InputActionAsset'):
        assert bad not in src,(name,bad)
assert 'PathName=>"Assets/TBC/Resources/"+Look047.Slot+".asset"' in window
assert 'ScreenCapture.CaptureScreenshot(Path.Combine(Folder,name));' in window
assert 'CityLook047.Bypass=c.bypass;' in window and 'SetHour(c.startHour)' in window
assert 'f8Key' in look and '#if UNITY_EDITOR || DEVELOPMENT_BUILD' in look
assert 'public SurveyClimate Climate047=>climate;' in hooks and 'set;' not in hooks and 'set{' not in hooks
assert '[MenuItem("TBC Tools/Open Build 047 - City Look",priority=0)]' in tools
assert 'using UnityEngine' not in maths  # pure math, compiled by Tools/Checks

# 4. Math mirror.
def clamp(v,lo,hi):return lo if v<lo else hi if v>hi else v
def smooth(a,b,x):
    t=clamp((x-a)/(b-a),0,1);return t*t*(3-2*t)
def lamp(h,on=17.35,full=18.35,os=5.6,of=6.5):
    h=h%24
    return smooth(on,full,h) if h>=12 else 1-smooth(os,of,h)
assert lamp(12)==0 and lamp(16)==0 and lamp(19)==1 and lamp(23.9)==1 and lamp(3)==1 and lamp(7)==0
assert .3<lamp(17.8)<.8, 'the 17:48 dusk preset now has lamps fading on'
assert lamp(18.0)>.5
prev=-1
for i in range(200):
    v=lamp(16.5+i*.01);assert v>=prev;prev=v
# 045.1 lamps: off until 19:00, so an hour of dark streets after the 18:00 sunset.
old=lambda h:1 if (h<6.05 or h>19.0) else 0
assert old(18.5)==0 and lamp(18.5)==1
def fade(c,t,full,sec,dt):
    step=full/max(.05,sec)*min(dt,.25)
    return min(t,c+step) if c<t else max(t,c-step)
for fps in (30,60,120):
    x,n=0,0
    while x<2.6 and n<2000:x=fade(x,2.6,2.6,.45,1/fps);n+=1
    assert abs(n/fps-.45)<.05,(fps,n)
def lerp(a,b,t):return a+(b-a)*clamp(t,0,1)
def grade(day,tw,cloud,wet,snow,st,ne):
    clear=1-cloud*.7
    exp=lerp(ne,.10,day)+tw*.06-snow*day*.14
    temp=(lerp(-12,3,day)+13*tw*clear)*st
    return exp,temp
assert grade(0,0,0,0,0,1,.3)[0]==.3<.55
assert grade(0,0,0,0,0,1,.3)[1]<0<grade(.6,.9,0,0,0,1,.3)[1]
assert grade(.6,.9,0,0,0,0,.3)[1]==0
assert grade(1,0,0,0,1,1,.3)[0]<grade(1,0,0,0,0,1,.3)[0]

# 5. GUIDs unique and docs present.
guids={}
for meta in (root/'Assets').rglob('*.meta'):
    m=re.search(r'^guid: ([0-9a-f]{32})',meta.read_text(encoding='utf-8',errors='ignore'),re.M)
    if m:
        assert m.group(1) not in guids,(meta,guids.get(m.group(1)));guids[m.group(1)]=meta
for f in ('LookMath047.cs','Look047.cs','SurveyCityPreview047.cs'):assert (root/(r+f+'.meta')).exists(),f
assert (root/(e+'CityLookDirector047.cs.meta')).exists()
assert '047' in read('CHANGELOG.md') and (root/'BUILD047_TEST.md').exists()
print('047 city look is opt-in; 045.1 lamp path and grade restored when off; mobile pools stay shadowless and bounded.')
print('Lamp ramp, light fade (30/60/120 FPS) and grade fixtures passed.')
