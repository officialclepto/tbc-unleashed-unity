"""Build 048 source and optional private model data checks. Not Unity compilation or Play QA."""
import argparse, hashlib, json, math, struct
from pathlib import Path

root=Path(__file__).resolve().parents[1]
def read(p):return (root/p).read_text(encoding='utf-8')
runtime=read('Assets/TBC/Runtime/BridgeDetail048.cs')
editor=read('Assets/TBC/Editor/BridgeDetail048Importer.cs')
world=read('Assets/TBC/Runtime/SurveyWaterfront.cs')
look=read('Assets/TBC/Runtime/Look047.cs')
assert 'BridgeDetail048.Load(true)' in world and 'BridgeDetail048.Load(false)' in world
assert 'if(arch ? !ownerArch : !ownerTruss)Span(st,r,arch,w);' in world
assert world.index('BatchScenery(bridge)')<world.index('BridgeDetail048.Place(ownerArch,bridge,-6.85f)')
assert 'BridgeDetail048.Place(ownerTruss,bridge,6.85f)' in world
cross=world.split('void Crossing(',1)[1].split('void Span(',1)[0]
for label in ('Road deck','Elevated approach','Ramp access','Deck barrier','Ramp barrier','Bridge lane paint'):
    assert label in cross,label
assert cross.index('Bridge lane paint')>cross.index('if(arch ? !ownerArch : !ownerTruss)Span(')
assert 'GetComponentsInChildren<Collider>(true).Length!=0' in runtime
assert 'GetComponentsInChildren<MonoBehaviour>(true).Length!=0' in runtime
assert 'lod.lodCount!=2' in runtime and 'ShadowCastingMode.Off' in runtime
assert '26.27f' in editor and '33.45f' in editor and 'Width(arch)*.41f' in editor
assert 'Universal Render Pipeline/Lit' in editor and '_MetallicGlossMap' in editor
assert 'AssetDatabase.MoveAsset' in editor and 'AssetDatabase.DeleteAsset' not in editor
assert 'SubsystemRegistration' in look and 'static void ResetSession()' in look
assert 'System.Array.Clear(taken,0,taken.Length)' in look
for stem in ('Assets/TBC/Runtime/BridgeDetail048.cs','Assets/TBC/Editor/BridgeDetail048Importer.cs'):
    assert (root/(stem+'.meta')).exists()
assert '/LocalLandmarks043/' in read('Assets/TBC/.gitignore')
assert '/Harbor043/' in read('Assets/TBC/Resources/.gitignore')
print('048 source wiring: approved visual slots; fallback per span; original deck, markings, approach, barriers retained; local-only data.')
print('047 source: reset persistent Play-mode state; reusable light assignment buffers.')

def intersects(a,b,c,lane):
    return max(a[1],b[1],c[1])>26.27 and min(a[1],b[1],c[1])<33.45 and min(a[2],b[2],c[2])<lane and max(a[2],b[2],c[2])>-lane
assert intersects((0,28,0),(1,28,0),(1,29,1),4)
assert not intersects((0,25,0),(1,25,0),(1,26,1),4)
assert not intersects((0,28,5),(1,28,5),(1,29,6),4)
parser=argparse.ArgumentParser()
parser.add_argument('--pack',type=Path,help='Path to private Bridge048 folder')
args=parser.parse_args()
if args.pack:
    report=json.loads((args.pack/'FitReport.json').read_text())
    for arch,width,near_budget,far_budget in [(True,12.3,54000,14000),(False,9.8,78000,19000)]:
        for near,budget in [(True,near_budget),(False,far_budget)]:
            name=('Arch' if arch else 'Truss')+('Near' if near else 'Distance')+'.bytes'
            data=(args.pack/name).read_bytes()
            m,n,i=struct.unpack_from('<Iii',data)
            assert m==0x31434254 and 3<=n<=240000 and i%3==0 and 0<i//3<=budget
            assert len(data)==12+32*n+4*i
            verts=list(struct.iter_unpack('<8f',data[12:12+32*n]))
            inds=[a for a, in struct.iter_unpack('<I',data[12+32*n:])]
            assert all(all(math.isfinite(v) and abs(v)<=1000 for v in row) and .90<=sum(v*v for v in row[3:6])<=1.1 for row in verts)
            assert max(inds)<n
            lo=[min(v[k] for v in verts) for k in range(3)];hi=[max(v[k] for v in verts) for k in range(3)]
            e=width*.5+1.04
            assert -.1<=lo[0]<3 and 307<hi[0]<=310.1 and -.2<=lo[1]<3 and 40<hi[1]<60
            assert -e<=lo[2]<-width*.43 and width*.43<hi[2]<=e
            assert not any(intersects(verts[inds[k]],verts[inds[k+1]],verts[inds[k+2]],width*.41) for k in range(0,i,3))
            rec=report['derived'][name]
            assert rec['triangles']==i//3 and rec['vertices']==n and rec['clearance_intersections']==0
            assert hashlib.sha256(data).hexdigest()==rec['sha256']
            print(name,i//3,'triangles; bounds, normals, index, clearance, SHA-256 PASS')
    for name in ('Color.png','Normal.png','MetalSmooth.png'):
        b=(args.pack/name).read_bytes()
        assert b[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack_from('>II',b,16)==(2048,2048)
    print('Private pack: all four meshes and three 2K texture headers PASS.')
else:
    print('Private asset absent from source checks by design; run separately using --pack.')
