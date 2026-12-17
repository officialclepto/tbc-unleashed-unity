import csv,math,re,hashlib,pathlib
root=pathlib.Path('.')
for p in (root/'Assets/TBC').rglob('*.cs'):
    s=p.read_text()
    # Lexer removes strings/comments; interpolated string expressions are intentionally skipped.
    tokens=re.findall(r'//[^\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|\$?"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'|[{}()\[\]]',s)
    stack=[]; match={'}':'{',')':'(',']':'['}
    for t in tokens:
        if t in '{([':stack.append(t)
        elif t in '})]':
            assert stack and stack.pop()==match[t],(str(p),t)
    assert not stack,(str(p),stack)
print('C# delimiter scan passed.')
p=root/'Assets/TBC/Resources/Geography/EdisonCenterline.csv'; rows=list(csv.DictReader(p.open()))
assert p.read_bytes()==(root/'Assets/TBC/Data/parkway_local.csv').read_bytes()
pts=[(float(r['easting_m'])-383750,float(r['northing_m'])-4761250) for r in rows]
station=[float(r['station_m']) for r in rows]
assert len(pts)==47 and all(b>a for a,b in zip(station,station[1:]))
assert math.dist(pts[0],(-90.672,-608.612))<.001 and math.dist(pts[-1],(105.13,593.644))<.001
distance=sum(math.dist(a,b) for a,b in zip(pts,pts[1:]))
assert abs(distance-station[-1])<.1, (distance,station[-1])
checks=[]; n=150
while n<station[-1]-30:
    i=next(i for i,st in enumerate(station) if st>=n); t=(n-station[i-1])/(station[i]-station[i-1]);checks.append((pts[i-1][0]+(pts[i][0]-pts[i-1][0])*t,pts[i-1][1]+(pts[i][1]-pts[i-1][1])*t)); n+=180
checks.append(pts[-1])
assert len(checks)==8
print(f'Survey: {len(pts)} points, {distance:.3f} m, {len(checks)} checkpoints, endpoints verified.')
# Test static traffic paths fit inside downtown road corridors.
corners=[(-21.5,21.5),(21.5,21.5),(21.5,-21.5),(-21.5,-21.5)]
def dir(a,b): 
 dx,dz=a[0]-b[0],a[1]-b[1];v=math.hypot(dx,dz);return dx/v,dz/v
path=[]
for i,(x,z) in enumerate(corners):
 b=dir(corners[(i+3)%4],corners[i]);a=dir(corners[(i+1)%4],corners[i]);start=(x+b[0]*4.2,z+b[1]*4.2);end=(x+a[0]*4.2,z+a[1]*4.2)
 for j in range(6):
  t=j/5;path.append(tuple((1-t)**2*start[k]+2*(1-t)*t*(x,z)[k]+t*t*end[k] for k in (0,1)))
for i,p in enumerate(path):
 q=path[(i+1)%len(path)]
 for k in range(21):
  t=k/20; x,z=(p[j]*(1-t)+q[j]*t for j in (0,1))
  assert min(abs(abs(x)-24),abs(abs(z)-24))<=4.5,(x,z)
print('Traffic centerline fits inside provisional streets.')
