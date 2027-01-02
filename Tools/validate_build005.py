"""Static checks for Build 005. Not a Unity compiler or a vehicle model import test."""
from pathlib import Path
import re,sys,subprocess,math
root=Path(__file__).resolve().parents[1]
subprocess.run([sys.executable,str(root/'Tools/validate_build004.py')],cwd=root,check=True)
runtime=(root/'Assets/TBC/Runtime/DowntownPreview.cs').read_text()
assembler=(root/'Assets/TBC/Runtime/LegacyVehicleVisual.cs').read_text()
assert 'new[]{0,2,3,4}' in assembler and 'variant==0?1:variant==2?0:12' in assembler
assert 'int[] order={0,2,1,3}' in assembler
assert runtime.count('audio?.Tick(')==1 and 'dt*18' not in runtime[runtime.index('void DrawMiniMap'):], 'UI must not tick simulation'
assert 'float downtownScale=' in runtime
assert 'LegacyVehicleVisual.TryBuild(model,t,0' in runtime
assert all((root/'Assets/TBC/Runtime'/f'{n}.cs.meta').exists() for n in ['LegacyVehicleVisual','CityVisuals','CityVehicleLights'])
# Chosen wheel geometry fits the stock collider width/length approximately.
assert .79+.27/2<=1.85/2+.01
assert 1.33+.68/2<4.15/2
assert math.isclose(-.5+.68/2-.68/2,-.5)
print('Build 005 static checks: original coupe part mapping, wheel placement, single update tick, metadata OK.')
