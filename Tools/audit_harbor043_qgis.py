"""QGIS geometry audit for compressed in-game coordinates; not a real-world cadastral survey.
Run with QGIS-enabled Python. Does not modify the graph.
"""
import json
from pathlib import Path
from qgis.core import QgsGeometry,QgsPointXY
p=json.loads((Path(__file__).resolve().parents[1]/'Assets/TBC/Resources/Geography/PortHuronRoads.json').read_text())
for name,(x,z) in [('Omar St',(1,1091)),('Water St',(14,-330)),('Thomas Edison Pkwy',(-39,735)),('Huron Ave',(0,40)),('Huron Ave',(0,-45))]:
    point=QgsGeometry.fromPointXY(QgsPointXY(x,z))
    distances=[]
    for e in p['edges']:
        if e['name']!=name: continue
        a,b=[p['nodes'][e[k]] for k in ('a','b')]
        line=QgsGeometry.fromPolylineXY([QgsPointXY(a['x'],a['z']),QgsPointXY(b['x'],b['z'])])
        distances.append(line.distance(point))
    assert distances and min(distances)<3,(name,distances)
    print(f'{name}: named road is {min(distances):.2f} game units from requested anchor')
