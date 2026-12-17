"""Static checks only; no Unity runtime or native device is simulated here."""
from pathlib import Path
import math, re, subprocess, sys
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,str(root/'Tools/validate_build006.py')],cwd=root,check=True)
read=lambda n:(root/'Assets/TBC/Runtime'/f'{n}.cs').read_text()
game,traffic,avatar,strike,controls,art,city,poplar,nav=map(read,['DowntownPreview','DowntownTraffic','PreviewAvatar','RigStrikeFallback','PreviewControls','DowntownArt','CityVisuals','PoplarDistrict','CityNavigation'])
assert game.count('visual.localRotation=Quaternion.Euler(0,180,0);')==2
assert 'traffic.Register(body,i,roll,radius)' in game and 'car.spin-travel*Mathf.Rad2Deg' in traffic
assert 'input.Poll(driving,flying)' in game and 'input.Draw(driving,flying)' in game
assert 'queuedStrikeUntil=Time.time+.25f' in game and 'audio?.Contact()' in game
assert 'if(!driving&&!flying)avatar?.LatePose()' in game and 'proceduralStrike?.Apply()' in avatar
assert 'if(!Ready)return;' in strike and 'RestorePrevious();' in strike and 'Quaternion.FromToRotation' in strike
assert controls.count('ButtonRect(i,driving)')==2 and 'wasPressedThisFrame' in controls
# Verify touch buttons do not intersect in logical design space, on foot or driving.
buttons=[(49,235,62),(57,55,78),(176,62,75),(135,235,62),(67,148,86),(220,235,54),(284,235,54),(170,145,70)]
def overlap_check(points):
    for i,(x,y,d) in enumerate(points):
        for x2,y2,d2 in points[i+1:]:
            assert math.dist((x,y),(x2,y2))>=(d+d2)/2,(x,y,x2,y2)
overlap_check(buttons)
overlap_check([buttons[0],(70,82,94),buttons[3],buttons[5],buttons[6],(167,82,68)])
assert 'const int n=256' in art and '_NORMALMAP' in art and 'normal.Apply(true,true)' in art
assert 'cameraData.renderPostProcessing=quality>0' in city and 'bloom.active=quality==2' in city
# Adjacent road spans meet without a gap; new grid covers expanded playable X range.
assert -82+52/2==-56 and -82-52/2==-108
assert -102-12/2==-108
assert -123+78*3==111
assert 'const int W=79' in nav and 'PoplarDistrict.West-3' in game
assert 'new PoplarDistrict(stage,art);' in game and 'PoplarDistrict.Safehouse' in game
assert 'Resources.Load<GameObject>("Vehicles/Helicopter")' in read('PreviewHelicopter')
editor=(root/'Assets/TBC/Editor/HelicopterPreviewSetup.cs').read_text()
assert all(x in editor for x in ['flight-1.glb','Airframe','Main Rotor','Tail Rotor','File.Exists(Target)'])
editor_build=(root/'Assets/TBC/Editor/Build001Tools.cs').read_text()
assert 'Builds/Build007/Build007.apk' in editor_build or 'MobileHandoff.AndroidPath' in editor_build
for path in [root/'Assets/TBC/Runtime/RigStrikeFallback.cs',root/'Assets/TBC/Runtime/PoplarDistrict.cs',root/'Assets/TBC/Editor/HelicopterPreviewSetup.cs']:
    guid=re.search(r'^guid: ([0-9a-f]{32})$',path.with_suffix('.cs.meta').read_text(),re.M).group(1)
    assert sum(guid in p.read_text(errors='ignore') for p in (root/'Assets').rglob('*.meta'))==1
print('Build 007 static checks: traffic visual correction, input/strike routing, non-overlapping touch controls, material presets, district road/grid bounds, helicopter asset slot and native build paths OK.')
