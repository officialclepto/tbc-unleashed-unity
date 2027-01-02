"""Rebuild the fictional hinterland separately from the frozen survey network."""
import json
from pathlib import Path
from math import ceil,dist,pi,sin
from random import Random

ROOT=Path(__file__).resolve().parents[1]/"Assets/TBC/Resources/Geography"

def generate(core):
    r=Random(33)
    pts=[(p['x'],p['z']) for p in core['nodes']]
    base=len(pts)
    edges=[]
    def add(x,z):
        pts.append((round(x,1),round(z,1)))
        return len(pts)-1
    def connect(name,chain,width=9):
        for a,b in zip(chain,chain[1:]):
            x,z=pts[a]
            dx,dz=pts[b][0]-x,pts[b][1]-z
            length=dist(pts[a],pts[b])
            count=ceil(length/76)
            bow=r.uniform(-.08,.08)
            last=a
            for i in range(1,count+1):
                f=i/count
                k=bow*sin(pi*f)
                dest=b if i==count else add(x+dx*f+dz*k,z+dz*f-dx*k)
                edges.append(dict(a=last,b=dest,name=name,width=width))
                last=dest
    west=[343,61,331,1485,1390,1566,800,1006]
    cols=[[] for _ in range(4)]
    def row(z):
        line=[add(x+r.uniform(-64,64),z+r.uniform(-34,34)) for x in (-2530,-2160,-1800,-1480)]
        for c,i in zip(cols,line):c.append(i)
        return line
    def ends(anchors,zs,names,connectors):
        lines=[[a] for a in anchors]
        for z,name in zip(zs,names):
            line=row(z)
            for col in lines:
                i=add(pts[col[0]][0]+r.uniform(-19,19),z+r.uniform(-22,22))
                col.append(i)
                line.append(i)
            connect(name,line,12 if z==zs[-1] else 9)
        for name,col in zip(connectors,lines):connect(name,col,10)
    ends([1581,560,1423,77],[1540,1910,2190,2480],
         ["Fir Bend","Beacon Way","Watch Hill Rd","Northlight Pkwy"],
         ["Juniper Spur","Evergreen Trail","Lookout Ln","Bluff Dr"])
    for a,name in zip(west,["Links Dr","Foundry Pike","Grove Way","Freight Rd","Westgate Ave","Malt House Rd","Orchard Trace","Salt Mill Ln"]):
        connect(name,row(pts[a][1])+[a],12 if a in (61,1485,800) else 9)
    ends([542,102,94,1260,561],[-1850,-2150,-2510],
         ["Coal Yard Rd","Switch St","South Basin Dr"],
         ["Anchor Spur","Grain Ave","Turntable Way","Slate St","Dry Dock Dr"])
    for col,name in zip(cols,["Frontier Hwy","Windmill Rd","Cedar Cut","West Belt"]):
        connect(name,sorted(col,key=lambda i:pts[i][1]),13 if col in (cols[0],cols[-1]) else 9)
    return dict(source="Breakline fictional roads, in game metres. Not GIS.",originalLines=base,
                nodes=[dict(x=x,z=z) for x,z in pts[base:]],edges=edges)

if __name__=='__main__':
    core=json.loads((ROOT/'PortHuronRoads.json').read_text())
    data=generate(core)
    (ROOT/'OuterRoads.json').write_text(json.dumps(data,separators=(',',':'))+'\n')
    print(len(data['nodes']),len(data['edges']))
