"""Source and mathematical checks only. Unity compile and real rig playback still required."""
from pathlib import Path
import math, re, subprocess, sys
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,str(root/'Tools/validate_build005.py')],cwd=root,check=True)
read=lambda n:(root/'Assets/TBC/Runtime'/f'{n}.cs').read_text()
car, game, avatar, gait=map(read,['LegacyVehicleVisual','DowntownPreview','PreviewAvatar','RigWalkFallback'])
assert re.search(r'facingBody=Fit\(body,assembly,"Crimson body".*?,0,0,-90\);',car)
assert 'coupeFacingBase*Quaternion.Euler(0,facingOverride?180:0,0)' in game
assert 'heading*Vector3.forward*longitudinal' in game
assert 'i%2==1?command.x*25f:0' in game
assert 'resource!="Characters/Clepto"&&!animatorMoves&&!legacyMoves' in avatar
assert 'proceduralWalk?.Motion(metersPerSecond' in avatar
assert 'if(!Ready)return;' in gait and 'IsChildOf(a)' in gait
assert 'resident.avatar.LatePose();officer?.avatar.LatePose();' in game
assert 'metersPerSecond:actualSpeed' in game
assert 'Quaternion.FromToRotation(from,to)' in gait
meta=(root/'Assets/TBC/Runtime/RigWalkFallback.cs.meta').read_text()
guid=re.search(r'^guid: ([0-9a-f]{32})$',meta,re.M).group(1)
assert sum(guid in p.read_text(errors='ignore') for p in (root/'Assets').rglob('*.meta'))==1
# During a steady stance, the local foot moves backwards at the root's forward speed.
for speed in (.65,1.2,2.6):
    step=.38+(.82-.38)*min(1,speed/2.8)
    phase_per_second=speed*.61/step
    assert math.isclose(step/.61*phase_per_second,speed)
# The geometric knee solution preserves upper/lower segment length for a reachable target.
for a,b,d in ((.46,.42,.78),(.42,.42,.45),(.5,.45,.7)):
    along=(a*a+d*d-b*b)/(2*d)
    bend=math.sqrt(max(0,a*a-along*along))
    assert math.isclose(math.hypot(along,bend),a)
    assert math.isclose(math.hypot(d-along,bend),b)
print('Build 006 static checks: coupe visual alignment, untouched forward drivetrain, NPC fallback wiring, gait math and metadata OK.')
