"""Convert pinned original TIGER lines to a reproducible, playable graph.
Source reference coordinates are north-down; transform to Unity +Z north.
No new survey accuracy, grade separation, footprints or elevations are inferred.
"""
import json, math
from pathlib import Path
root=Path(__file__).resolve().parents[1]
source=json.loads((root/'Assets/TBC/Data/PortHuronSurveySource.json').read_text())
SCALE=.4
def world(p): return ((p['x']-3280)*SCALE,(3301-p['y'])*SCALE)
def sub(a,b):return a[0]-b[0],a[1]-b[1]
def cross(a,b):return a[0]*b[1]-a[1]*b[0]
def dot(a,b):return a[0]*b[0]+a[1]*b[1]
def lerp(a,b,t):return (a[0]+t*(b[0]-a[0]),a[1]+t*(b[1]-a[1]))
def width(name):
    s=name.lower()
    if any(v in s for v in ['i-','interstate','freeway','expy','west belt','lapeer con']): return 10.
    if any(v in s for v in ['huron ave','military st','pine grove ave','lapeer ave','lapeer rd','24th st','10th st','gratiot ave','electric ave','water st']):return 7.6
    if 'ct' in s.split() or 'pl' in s.split() or 'alley' in s:return 4.7
    return 6.0
segments=[]
for row in source['roads']:
    for a,b in zip(row['points'],row['points'][1:]):
        a,b=world(a),world(b)
        if math.dist(a,b)>.15: segments.append([a,b,row['name'],[0.,1.]])
# Split proper crossings and near-endpoint T-junctions, including collinear aliases.
for i,(a,b,_,cuts) in enumerate(segments):
    r=sub(b,a); rr=dot(r,r)
    for c,d,_,other in segments[i+1:]:
        if max(a[0],b[0])+.5<min(c[0],d[0]) or max(c[0],d[0])+.5<min(a[0],b[0]) or max(a[1],b[1])+.5<min(c[1],d[1]) or max(c[1],d[1])+.5<min(a[1],b[1]):continue
        s=sub(d,c); ss=dot(s,s); denom=cross(r,s)
        if abs(denom)>1e-8:
            t=cross(sub(c,a),s)/denom;u=cross(sub(c,a),r)/denom
            if -1e-8<=t<=1+1e-8 and -1e-8<=u<=1+1e-8:cuts.append(min(1,max(0,t)));other.append(min(1,max(0,u)))
        for p in (c,d):
            t=dot(sub(p,a),r)/rr
            if 0<t<1 and math.dist(p,lerp(a,b,t))<.3:cuts.append(t)
        for p in (a,b):
            u=dot(sub(p,c),s)/ss
            if 0<u<1 and math.dist(p,lerp(c,d,u))<.3:other.append(u)
nodes=[];grid={};edges=[];seen={}
def node(p):
    k=(round(p[0]*4),round(p[1]*4))
    for i in range(-1,2):
        for j in range(-1,2):
            n=grid.get((k[0]+i,k[1]+j))
            if n is not None and math.dist(p,(nodes[n]['x'],nodes[n]['z']))<.35:return n
    idx=len(nodes);grid[k]=idx;nodes.append(dict(x=round(p[0],3),z=round(p[1],3)));return idx
for a,b,name,cuts in segments:
    cuts=sorted(set(round(t,8) for t in cuts))
    for l,r in zip(cuts,cuts[1:]):
        p,q=lerp(a,b,l),lerp(a,b,r)
        if math.dist(p,q)<.15:continue
        x,y=node(p),node(q)
        if x==y:continue
        key=tuple(sorted((x,y)))
        if key in seen:
            e=edges[seen[key]]
            if width(name)>e['width']:e.update(name=name,width=width(name))
            continue
        seen[key]=len(edges);edges.append(dict(a=x,b=y,name=name,width=width(name)))
banks=[{'points':[dict(x=round(world(p)[0],3),z=round(world(p)[1],3)) for p in ring['points']]} for ring in source['banks']]
payload=dict(source=source['source'],scale=SCALE,originalLines=len(source['roads']),nodes=nodes,edges=edges,banks=banks)
out=root/'Assets/TBC/Resources/Geography/PortHuronRoads.json'
out.write_text(json.dumps(payload,separators=(',',':'))+'\n')
print('Road graph:',len(nodes),'nodes,',len(edges),'edges from',len(source['roads']),'source lines')
