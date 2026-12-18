"""Build 046 Character Performance: static wiring and motion-math fixtures.
Source and math checks only. Unity compile, Play and device QA are still required."""
from pathlib import Path
import math, re
root=Path(__file__).resolve().parents[1]
def read(p):return (root/p).read_text()
r='Assets/TBC/Runtime/'
e='Assets/TBC/Editor/'
avatar=read(r+'PreviewAvatar.cs');perf=read(r+'Performance046.cs');maths=read(r+'PerformanceMath046.cs')
loco=read(r+'LocomotionSet044.cs');window=read(e+'PerformanceDirector046.cs');tools=read(e+'Build001Tools.cs')

# 1. Opt-in: no settings asset or layers off means exact 045.1 behavior.
assert 'Resources.Load<Performance046>(Performance046.Slot)' in perf and 'if(!s)return null;' in perf
assert 'public bool On=>!Bypass&&settings.enabledForPlayer;' in perf
assert 'GaitLean=>On&&settings.lean?Quaternion.Euler(pitch,0,-roll):Quaternion.identity' in perf
assert 'Transitions?PerformanceMath046.BlendSeconds' in perf and ':0;' in perf
assert 'public bool enabledForPlayer;' in perf and 'enabledForPlayer=true' not in perf
assert 'perf046!=null?perf046.GaitLean:Quaternion.identity' in avatar
assert 'if(perf046!=null&&perf046.SeedGait)locomotion044.Seed(walkSpeed044);' in avatar

# 2. The 045.1 protected pipeline is unchanged and still runs first.
for token in ('bool drawn=locomotion044.Draw(walkSpeed044,motionDt041);','motion045.Gait(walkSpeed044,motionDt041,locomotion044.Cycle)',
              'foot045?.Restore();motion045?.Restore();','foot045?.Reset();motion045?.Reset();locomotion044?.Stop();','if(motion045==null||motion045.FootAssist)foot045?.Apply'):
    assert token in avatar,token
late=avatar.split('public void LatePose(){',1)[1].split('MotionSource046 LatePoseSource(){',1)[0]
assert late.index('perf046?.Begin(')<late.index('LatePoseSource()')<late.index('perf046?.End(')
body=avatar.split('MotionSource046 LatePoseSource(){',1)[1].split('void SetFloat(',1)[0]
assert 'return;' not in body
assert body.count('return MotionSource046.')==8
assert body.index('locomotion044.Seed(')<body.index('bool drawn=locomotion044.Draw(')
assert body.index('motion045.Gait(')<body.index('perf046.GaitLean')<body.index('foot045?.Apply(')
assert 'perf046=PlayerPerformance046.Create(animator,Root,visual);' in avatar
assert avatar.count('PlayerPerformance046.Create(')==1  # Clepto rig only
seed=loco.split('public void Seed(float speed){',1)[1].split('}',1)[0]
assert 'graph.IsValid()' in seed and 'Ready' in seed and 'Draw' not in seed

# 3. The pose pass only blends same-rig poses, after everything else, and restores.
for token in ('GetComponentsInChildren<SkinnedMeshRenderer>(true)','b.IsChildOf(a.transform)','set.Count<128','Quaternion.Angle(bones[i].localRotation,written[i])<.05f',
              'Quaternion.Slerp(target,carry[i],w)','float.IsNaN(q.x)','Array.Copy(last,carry,last.Length)'):
    assert token in perf,token
assert 'ModelImporter' not in perf+window and 'AssetDatabase.DeleteAsset' not in window and 'SaveAsPrefabAsset' not in window
assert 'Avatar' not in perf.replace('PreviewAvatar','') and 'HumanBodyBones' not in perf
# Teleports, pauses and vehicle exits never blend from a stale pose.
assert 'frame==lastFrame+1' in perf and '(root.position-lastPos).sqrMagnitude>4f' in perf
# Hot keys and file reports are desktop QA tools only.
assert '#if UNITY_EDITOR || DEVELOPMENT_BUILD' in perf and 'f6Key' in perf and 'f7Key' in perf
assert perf.index('#if UNITY_EDITOR || DEVELOPMENT_BUILD\n            var k=Keyboard.current;')>0
assert 'Path.Combine(Application.persistentDataPath,"TBC046")' in perf

# 4. Tools and docs exist; mobile identity is untouched (046 has no new export yet).
assert '[MenuItem("TBC Tools/Assets/046 Performance Director")]' in window
assert '[MenuItem("TBC Tools/Open Build 046 - Character Performance",priority=0)]' in tools
assert 'bundleVersion="0.45.1"' in tools and 'buildNumber="451"' in tools
assert 'BuildId="045",Revision="045.1"' in read(e+'MobileHandoff.cs')
assert '046' in read('CHANGELOG.md').split('\n',5)[0]+read('CHANGELOG.md')[:400]
assert (root/'BUILD046_TEST.md').exists()
assert 'PerformanceMath046.cs' in read('Tools/Checks/PreviewChecks.csproj') and 'PerformanceMath();' in read('Tools/Checks/Program.cs')
for path in (r+'Performance046.cs',r+'PerformanceMath046.cs',e+'PerformanceDirector046.cs'):
    guid=re.search(r'guid: ([0-9a-f]{32})',read(path+'.meta')).group(1)
    hits=[m for m in root.joinpath('Assets').rglob('*.meta') if guid in m.read_text(errors='ignore')]
    assert len(hits)==1,(path,hits)
assert 'using UnityEngine' not in maths

# 5. Python mirror of PerformanceMath046 (kept in step with the C# by token checks).
for token in ('*.35f','(speed-MinLeanSpeed)/3f','accel*.55f','maxPitch*.45f','dt/.016f','1f-t*t*(3f-2f*t)','Math.Min(.05f,configured)','limitDegPerSec=1500f','maxDegreesThisFrame>8f','Clamp(yawRateDeg,-540f,540f)'):
    assert token in maths,token
def clamp(v,a,b):return a if v<a else b if v>b else v
def finite(v):return not(math.isnan(v) or math.isinf(v))
def damp(c,t,rate,dt):
    if not finite(c):c=0
    if not finite(t) or not finite(dt) or dt<=0:return c
    dt=clamp(dt,0,.1);return t+(c-t)*math.exp(-clamp(rate,0,60)*dt)
def delta(a,b):
    d=math.fmod(b-a,360)
    if d>180:d-=360
    if d<-180:d+=360
    return d
def lean(rate,speed,mx):
    if not(finite(rate) and finite(speed)) or speed<.6 or mx<=0:return 0
    w=math.radians(clamp(rate,-540,540));l=math.degrees(math.atan(speed*w/9.81))*.35
    return clamp(l*clamp((speed-.6)/3,0,1),-mx,mx)
def pitch(acc,mx,run):return clamp(clamp(acc*.55,-mx,mx)+clamp(run,0,1)*mx*.45,-mx,mx)
def spring(x,v,t,f,z,dt):
    dt=clamp(dt,0,.1);w=2*math.pi*clamp(f,.1,12);z=clamp(z,.2,2);n=max(1,math.ceil(dt/.016));h=dt/n
    for _ in range(n):
        v+=(w*w*(t-x)-2*z*w*v)*h;x+=v*h
    return x,v
def carry(age,dur):
    if dur<=1e-4:return 0
    t=clamp(age/dur,0,1);return 1-t*t*(3-2*t)
assert lean(90,.3,7)==0 and lean(180,5.8,7)>0 and abs(lean(180,5.8,7)+lean(-180,5.8,7))<1e-9
assert lean(9999,99,7)<=7 and lean(float('nan'),5,7)==0
assert abs(delta(350,10)-20)<1e-9 and abs(delta(10,350)+20)<1e-9 and abs(delta(-170,170)+20)<1e-9
assert carry(0,.16)==1 and carry(.16,.16)==0 and carry(1,0)==0
ws=[carry(i*.008,.16) for i in range(21)];assert all(a>=b for a,b in zip(ws,ws[1:]))
assert -4.5<=pitch(-30,4.5,0)<=4.5 and pitch(30,4.5,1)<=4.5
for fps in (30,60,120):
    x=v=peak=0
    for _ in range(fps*3):x,v=spring(x,v,4,2.2,.73,1/fps);peak=max(peak,x)
    assert abs(x-4)<.05 and peak<5,(fps,x,peak)
    d=0
    for _ in range(fps):d=damp(d,1,10,1/fps)
    assert abs(d-1)<1e-3
x,v=spring(0,0,4,12,.2,.1);assert finite(x) and abs(x)<20
# Settle-bounce range used by the tuning slider (damping 1.0 .. 0.45) never overshoots past 25%.
for z in (1.0,.73,.45):
    x=v=peak=0
    for _ in range(180):x,v=spring(x,v,4.5,2.2,z,1/60);peak=max(peak,x)
    assert peak<4.5*1.25,(z,peak)
# Realistic lean magnitudes for the current controller (turn rate ~13/s exponential, sprint 5.8 m/s).
assert 3<lean(120,5.8,6)<=6 and 2<lean(45,2.85,6)<4 and lean(20,1.4,6)<.6
print('046 performance layers are opt-in; 045.1 protected gait order preserved; 8 motion sources classified.')
print('046 lean/blend/settle math fixtures passed at 30/60/120 FPS. Unity compile, Play and iPhone QA still required.')
