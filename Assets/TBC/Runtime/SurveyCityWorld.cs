using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    // Native mesh chunks, no thousands of individual road/marking/building GameObjects.
    // All building shapes, widths, streetlights and vegetation are conceptual, not source footprints.
    public sealed class SurveyCityWorld : IDisposable
    {
        const float Tile=160f;
        sealed class Batch {
            readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> tri=new List<int>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float tile=4){
                int i=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                uv.Add(Vector2.zero);uv.Add(new Vector2(Vector3.Distance(a,b)/tile,0));uv.Add(new Vector2(Vector3.Distance(a,b)/tile,Vector3.Distance(b,c)/tile));uv.Add(new Vector2(0,Vector3.Distance(a,d)/tile));
                tri.Add(i);tri.Add(i+1);tri.Add(i+2);tri.Add(i);tri.Add(i+2);tri.Add(i+3);
            }
            public void Triangle(Vector3 a,Vector3 b,Vector3 c){int i=v.Count;v.Add(a);v.Add(b);v.Add(c);uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);tri.Add(i);tri.Add(i+1);tri.Add(i+2);}
            public void Strip(Vector3 a,Vector3 b,float width,float y){
                var d=b-a;d.y=0;if(d.sqrMagnitude<.001f)return;var side=Vector3.Cross(Vector3.up,d.normalized)*width*.5f;
                a.y=b.y=y;Quad(a-side,b-side,b+side,a+side);
            }
            public void Box(Vector3 center,Vector3 size,Quaternion rotation){
                Vector3 h=size*.5f;
                Vector3 P(float x,float y,float z)=>center+rotation*new Vector3(x*h.x,y*h.y,z*h.z);
                // Winding is outward.
                Quad(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1));
                Quad(P(1,-1,1),P(1,1,1),P(-1,1,1),P(-1,-1,1));
                Quad(P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1));
                Quad(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1));
                Quad(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1));
                Quad(P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1),P(1,-1,1));
            }
            public void Crown(Vector3 center,Vector3 radii){
                const int sides=8,rings=4;
                Vector3 P(int ring,int side){
                    float a=ring*Mathf.PI/rings,b=side*Mathf.PI*2/sides;
                    return center+new Vector3(Mathf.Sin(a)*Mathf.Cos(b)*radii.x,Mathf.Cos(a)*radii.y,Mathf.Sin(a)*Mathf.Sin(b)*radii.z);
                }
                for(int j=0;j<rings;j++)for(int i=0;i<sides;i++)Quad(P(j,i),P(j,i+1),P(j+1,i+1),P(j+1,i));
            }
            public Mesh Finish(string name){
                if(v.Count==0)return null;var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
            }
        }
        sealed class Chunk {
            public readonly Batch[] b=new Batch[12];public Transform root;public Vector2Int key;
            public Chunk(Vector2Int key){this.key=key;for(int i=0;i<b.Length;i++)b[i]=new Batch();}
        }
        readonly Vector3[] reserved;
        readonly SurveyRoadNetwork net;readonly PreviewStage stage;readonly DowntownArt art;readonly Transform root;
        readonly Dictionary<Vector2Int,Chunk> chunks=new Dictionary<Vector2Int,Chunk>();
        readonly List<Mesh> meshes=new List<Mesh>();readonly List<Vector3> buildings=new List<Vector3>(),poles=new List<Vector3>(),trees=new List<Vector3>();
        readonly List<Light> lights=new List<Light>();readonly List<Chunk> all=new List<Chunk>();
        readonly Material[] mats;
        readonly System.Random random=new System.Random(29412);
        readonly float[] lightDistances=new float[4];readonly Vector3[] lightPositions=new Vector3[4];float lastLighting=-10;bool lastQuality;
        Vector3 lastStream=new Vector3(9999,0,9999);
        public int PoleCount=>poles.Count;public int BuildingCount=>buildings.Count;
        public SurveyCityWorld(SurveyRoadNetwork net,PreviewStage stage,DowntownArt art,Vector3[] reserved){
            this.reserved=reserved;
            this.net=net;this.stage=stage;this.art=art;root=stage.Group("Port Huron streamed street meshes",Vector3.zero);
            mats=new[]{
                art.SurveyMaterial("asphalt",new Color(.16f,.18f,.19f),.37f),
                art.SurveyMaterial("pavers",new Color(.56f,.58f,.56f)),
                stage.Paint(new Color(.93f,.77f,.32f)),stage.Paint(new Color(.83f,.85f,.80f)),
                art.SurveyMaterial("brick",new Color(.57f,.34f,.26f)),
                art.SurveyMaterial("siding",new Color(.68f,.71f,.72f)),
                art.SurveyMaterial("roof",new Color(.22f,.24f,.26f),.42f),
                art.SurveyMaterial("glass",new Color(.11f,.21f,.28f),.90f),
                stage.Paint(new Color(.18f,.22f,.24f)),art.SurveyMaterial("light",new Color(.82f,.68f,.35f)),stage.Paint(new Color(.30f,.23f,.15f)),stage.Paint(new Color(.20f,.36f,.19f))
            };
            var terrainCenter=new Vector3((net.Min.x+net.Max.x)*.5f,-.37f,(net.Min.y+net.Max.y)*.5f);
            art.Surface("Concept flat land",terrainCenter,new Vector3(net.Max.x-net.Min.x,.74f,net.Max.y-net.Min.y),new Color(.23f,.32f,.23f),"grass",true,null,new Vector2(350,650));
            CreateWater();
            for(int i=0;i<net.Edges.Length;i++)BuildEdge(net.Edges[i],i);
            for(int n=0;n<net.Nodes.Length;n++)if(net.Links[n].Count>1)Junction(n);
            foreach(var c in chunks.Values)Finish(c);
            for(int i=0;i<4;i++){
                var l=new GameObject("Pooled nearby street light").AddComponent<Light>();l.transform.SetParent(root,false);l.type=LightType.Point;l.range=12;l.intensity=2.6f;l.color=new Color(1,.73f,.41f);l.shadows=LightShadows.None;l.enabled=false;lights.Add(l);
            }
            Debug.Log($"Build 012 survey: {net.Edges.Length} road edges, {all.Count} mesh chunks, {buildings.Count} concept buildings, {poles.Count} clearance-checked streetlights.");
        }
        Chunk Get(Vector3 p){
            var k=new Vector2Int(Mathf.FloorToInt(p.x/Tile),Mathf.FloorToInt(p.z/Tile));
            if(!chunks.TryGetValue(k,out var c)){c=new Chunk(k);chunks[k]=c;}return c;
        }
        void BuildEdge(SurveyRoadNetwork.Edge e,int index){
            Vector3 a=net.Nodes[e.a].Position,b=net.Nodes[e.b].Position,d=b-a;float length=d.magnitude;
            if(length<.1f)return;var f=d/length;var side=Vector3.Cross(Vector3.up,f);
            int pieces=Mathf.Max(1,Mathf.CeilToInt(length/40));
            for(int i=0;i<pieces;i++){
                var p=Vector3.Lerp(a,b,(float)i/pieces);var q=Vector3.Lerp(a,b,(float)(i+1)/pieces);var mid=(p+q)*.5f;var batch=Get(mid).b;
                batch[0].Strip(p,q,e.width,.055f);
                // Roadside surfaces only where neither another road nor river crosses their footprint.
                foreach(float sign in new[]{-1f,1f}){
                    var offset=side*sign*(e.width*.5f+.95f);
                    if(net.Clearance(mid+offset)>.45f&&!net.InWater(mid+offset))batch[1].Strip(p+offset,q+offset,1.55f,.047f);
                    if(net.InWater(mid)&&net.Clearance(mid+side*sign*(e.width*.5f+.23f))>-.12f){
                        var rail=mid+side*sign*(e.width*.5f+.20f)+Vector3.up*.75f;
                        batch[8].Box(rail,new Vector3(.12f,.13f,(q-p).magnitude),Quaternion.LookRotation(f));
                    }
                }
            }
            // Keep painted stripes out of junction mouths. Nearby crossing roads suppress marks.
            for(float t=5;t<length-5;t+=8){
                var p=a+f*t;var c=Get(p).b;
                if(e.width>=5.7f)c[2].Strip(p-f*1.15f,p+f*1.15f,.10f,.071f);
                if(e.width>=7.5f)foreach(float sign in new[]{-1f,1f}){
                    var offset=side*sign*(e.width*.5f-.18f);
                    c[3].Strip(p+offset-f*3.3f,p+offset+f*3.3f,.09f,.070f);
                }
            }
            if(length<13||e.name.IndexOf("Lapeer Con",StringComparison.OrdinalIgnoreCase)>=0)return;
            // Sample along measured road centerlines, then reject ALL crossings, not just current street.
            for(float t=11;t<length-9;t+=35){
                var p=a+f*t;float sign=((index+(int)t)%2==0?1:-1);var pos=p+side*sign*(e.width*.5f+1.55f);
                if(FarFrom(reserved,pos,11)&&net.Clearance(pos)>1.1f&&!net.InWater(pos)&&net.InBounds(pos)&&FarFrom(poles,pos,14)){
                    poles.Add(pos);var c=Get(pos).b;
                    var q=Quaternion.LookRotation(f);
                    c[8].Box(pos+Vector3.up*2.3f,new Vector3(.15f,4.6f,.15f),q);
                    c[8].Box(pos+Vector3.up*.16f,new Vector3(.32f,.32f,.32f),q);
                    c[8].Box(pos-side*sign*.55f+Vector3.up*4.55f,new Vector3(1.3f,.10f,.12f),q);
                    c[9].Box(pos-side*sign*1.1f+Vector3.up*4.48f,new Vector3(.52f,.10f,.22f),q);
                }
            }
            for(float t=17;t<length-9;t+=32){
                var pos=a+f*t+side*((index%2==0?1:-1)*(e.width*.5f+3.4f));
                if(trees.Count<1000&&net.Clearance(pos)>2.7f&&!net.InWater(pos)&&FarFrom(reserved,pos,13)&&FarFrom(poles,pos,4)&&FarFrom(trees,pos,9)&&FarFrom(buildings,pos,5)){
                    trees.Add(pos);var bch=Get(pos).b;
                    bch[10].Box(pos+Vector3.up*1.35f,new Vector3(.22f,2.7f,.22f),Quaternion.identity);
                    bch[11].Crown(pos+Vector3.up*3.2f,new Vector3(1.55f,1.85f,1.55f));
                    bch[11].Crown(pos+Vector3.up*3.65f+side*.55f,new Vector3(1.1f,1.35f,1.1f));
                }
            }
            for(float t=12;t<length-10;t+=24){
                if(buildings.Count>=1600)break;
                var p=a+f*t;
                foreach(float sign in new[]{-1f,1f}){
                    if(random.NextDouble()<.26)continue;
                    float w=5.4f+(float)random.NextDouble()*4,depth=6f+(float)random.NextDouble()*5;
                    var location=p+side*sign*(e.width*.5f+3.7f+depth*.5f);
                    bool downtown=Vector3.Distance(location,Vector3.zero)<220f;
                    float height=downtown?6+(float)random.NextDouble()*14:3.5f+(float)random.NextDouble()*3;
                    float radius=Mathf.Sqrt(w*w+depth*depth)*.5f;
                    if(!FarFrom(reserved,location,20)||!FarFrom(trees,location,radius+1.5f)||!net.InBounds(location)||net.InWater(location)||net.Clearance(location)<radius+.9f||!FarFrom(buildings,location,radius+5f))continue;
                    // Conservative footprint checks also protect bends and adjacent streets.
                    bool safe=true;foreach(float x in new[]{-1f,1f})foreach(float z in new[]{-1f,1f}){
                        var corner=location+f*x*w*.5f+side*z*depth*.5f;
                        if(net.InWater(corner)||net.Clearance(corner)<1.4f)safe=false;
                    }
                    if(!safe)continue;buildings.Add(location);
                    Building(location,Quaternion.LookRotation(side*sign),w,depth,height,downtown);
                }
            }
        }
        static bool FarFrom(IEnumerable<Vector3> list,Vector3 p,float radius){float sqr=radius*radius;foreach(var v in list)if((v-p).sqrMagnitude<sqr)return false;return true;}
        void Building(Vector3 p,Quaternion q,float w,float d,float h,bool downtown){
            var b=Get(p).b;int wall=downtown?4:5;
            b[wall].Box(p+Vector3.up*h*.5f,new Vector3(w,h,d),q);
            b[6].Box(p+Vector3.up*(h+.15f),new Vector3(w+.35f,.32f,d+.35f),q);
            if(downtown)b[6].Box(p+Vector3.up*(h-.6f),new Vector3(w+.18f,.23f,d+.18f),q);
            for(int level=0;level<Mathf.Min(6,Mathf.FloorToInt(h/2.9f));level++){
                float y=1.65f+level*2.9f;
                for(float x=-w*.5f+1.15f;x<w*.5f-.6f;x+=2.25f){
                    foreach(float sign in new[]{-1f,1f})b[7].Box(p+q*new Vector3(x,y,sign*(d*.5f+.03f)),new Vector3(1.28f,1.45f,.07f),q);
                }
                if(downtown)for(float z=-d*.5f+1.3f;z<d*.5f-.7f;z+=2.6f)foreach(float sign in new[]{-1f,1f})
                    b[7].Box(p+q*new Vector3(sign*(w*.5f+.03f),y,z),new Vector3(.07f,1.35f,1.32f),q);
            }
            b[8].Box(p+q*new Vector3(0,1.15f,-d*.5f-.06f),new Vector3(1.1f,2.2f,.11f),q);
        }
        void Junction(int n){
            var p=net.Nodes[n].Position+Vector3.up*.060f;float r=0;
            foreach(int i in net.Links[n])r=Mathf.Max(r,net.Edges[i].width*.5f);
            var b=Get(p).b[0];for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6,c=(i+1)*Mathf.PI/6;
                b.Triangle(p,p+new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r),p+new Vector3(Mathf.Sin(c)*r,0,Mathf.Cos(c)*r));
            }
        }
        void CreateWater(){
            // Render exact source ring via scanline strips; no new shoreline is invented.
            var b=new Batch();foreach(var ring in net.Banks){
                var points=ring.points;float lo=float.MaxValue,hi=float.MinValue;foreach(var p in points){lo=Mathf.Min(lo,p.z);hi=Mathf.Max(hi,p.z);}
                for(float z=lo;z<hi;z+=1.5f){
                    var hits=new List<float>();float sample=z+.75f;
                    for(int i=0,j=points.Length-1;i<points.Length;j=i++){
                        var a=points[i];var c=points[j];if((a.z>sample)!=(c.z>sample))hits.Add(a.x+(c.x-a.x)*(sample-a.z)/(c.z-a.z));
                    }
                    hits.Sort();for(int i=1;i<hits.Count;i+=2){
                        float x=hits[i-1],q=hits[i];b.Quad(new Vector3(x,.025f,z),new Vector3(x,.025f,z+1.5f),new Vector3(q,.025f,z+1.5f),new Vector3(q,.025f,z));
                    }
                }
            }
            var m=b.Finish("Black River water from source ring");
            if(m){var obj=stage.Group("Black River water mesh",Vector3.zero,root);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=m;obj.gameObject.AddComponent<MeshRenderer>().sharedMaterial=art.SurveyMaterial("glass",new Color(.055f,.24f,.33f),.92f);meshes.Add(m);}
        }
        void Finish(Chunk c){
            c.root=stage.Group($"Survey tile {c.key.x},{c.key.y}",Vector3.zero,root);
            for(int i=0;i<c.b.Length;i++){
                var m=c.b[i].Finish("Grouped city mesh "+i);c.b[i]=null;if(!m)continue;
                meshes.Add(m);var obj=stage.Group("City material batch "+i,Vector3.zero,c.root);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                var renderer=obj.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mats[i];renderer.shadowCastingMode=i>=4&&i!=9?ShadowCastingMode.On:ShadowCastingMode.Off;
                if(i==4||i==5){var col=obj.gameObject.AddComponent<MeshCollider>();col.sharedMesh=m;}
            }
            c.root.gameObject.SetActive(false);all.Add(c);
        }
        public void Tick(Vector3 focus,bool night,bool quality){
            var flat=new Vector3(focus.x,0,focus.z);float radius=quality?470:310;
            if((flat-lastStream).sqrMagnitude>25*25||quality!=lastQuality){lastQuality=quality;
                lastStream=flat;
                foreach(var c in all){
                    Vector3 mid=new Vector3((c.key.x+.5f)*Tile,0,(c.key.y+.5f)*Tile);
                    c.root.gameObject.SetActive((mid-flat).sqrMagnitude<radius*radius);
                }
            }
            // Four nearest lamp pools rather than hundreds of dynamic lights.
            if(Time.time-lastLighting<.4f)return;lastLighting=Time.time;
            for(int i=0;i<lights.Count;i++)lights[i].enabled=false;
            if(night&&quality){
                var dist=lightDistances;var positions=lightPositions;for(int i=0;i<4;i++)dist[i]=float.MaxValue;
                foreach(var p in poles){float d=(p-flat).sqrMagnitude;if(d>80*80)continue;for(int i=0;i<4;i++)if(d<dist[i]){for(int j=3;j>i;j--){dist[j]=dist[j-1];positions[j]=positions[j-1];}dist[i]=d;positions[i]=p;break;}}
                for(int i=0;i<lights.Count;i++)if(dist[i]<float.MaxValue){lights[i].enabled=true;lights[i].transform.position=positions[i]+Vector3.up*4.5f;}
            }
        }
        public void Dispose(){foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);}
    }
}
