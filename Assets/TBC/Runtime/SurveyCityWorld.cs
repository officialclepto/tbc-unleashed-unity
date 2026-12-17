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
            readonly List<Vector2> lane=new List<Vector2>();readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> tri=new List<int>();
            readonly float uvTile;
            public Batch(float uvTile=4){this.uvTile=uvTile;}
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float tile=0,float halfLane=0){
                if(tile<=0)tile=uvTile;
                int i=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                if(halfLane>0){
                    while(lane.Count<i)lane.Add(Vector2.zero);
                    lane.Add(new Vector2(-halfLane,halfLane));lane.Add(new Vector2(-halfLane,halfLane));
                    lane.Add(new Vector2(halfLane,halfLane));lane.Add(new Vector2(halfLane,halfLane));
                }
                uv.Add(Vector2.zero);uv.Add(new Vector2(Vector3.Distance(a,b)/tile,0));uv.Add(new Vector2(Vector3.Distance(a,b)/tile,Vector3.Distance(b,c)/tile));uv.Add(new Vector2(0,Vector3.Distance(a,d)/tile));
                tri.Add(i);tri.Add(i+1);tri.Add(i+2);tri.Add(i);tri.Add(i+2);tri.Add(i+3);
            }
            public void Triangle(Vector3 a,Vector3 b,Vector3 c){int i=v.Count;v.Add(a);v.Add(b);v.Add(c);uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);tri.Add(i);tri.Add(i+1);tri.Add(i+2);}
            public void Strip(Vector3 a,Vector3 b,float width,float y,bool road=false){
                var d=b-a;d.y=0;if(d.sqrMagnitude<.001f)return;var side=Vector3.Cross(Vector3.up,d.normalized)*width*.5f;
                a.y=b.y=y;Quad(a-side,b-side,b+side,a+side,0,road?width*.5f:0);
            }
            public void Box(Vector3 center,Vector3 size,Quaternion rotation){
                Vector3 h=size*.5f;
                Vector3 P(float x,float y,float z)=>center+rotation*new Vector3(x*h.x,y*h.y,z*h.z);
                // Winding is outward.
                Quad(P(1,-1,-1),P(-1,-1,-1),P(-1,1,-1),P(1,1,-1));
                Quad(P(-1,-1,1),P(1,-1,1),P(1,1,1),P(-1,1,1));
                Quad(P(-1,-1,-1),P(-1,-1,1),P(-1,1,1),P(-1,1,-1));
                Quad(P(1,-1,1),P(1,-1,-1),P(1,1,-1),P(1,1,1));
                Quad(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1));
                Quad(P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1),P(1,-1,1));
            }
            public void Crown(Vector3 center,Vector3 radii,int sides=8,int rings=4){
                Vector3 P(int ring,int side){
                    float a=ring*Mathf.PI/rings,b=side*Mathf.PI*2/sides;
                    return center+new Vector3(Mathf.Sin(a)*Mathf.Cos(b)*radii.x,Mathf.Cos(a)*radii.y,Mathf.Sin(a)*Mathf.Sin(b)*radii.z);
                }
                for(int j=0;j<rings;j++)for(int i=0;i<sides;i++)Quad(P(j,i),P(j,i+1),P(j+1,i+1),P(j+1,i));
            }
            public Mesh Finish(string name){
                if(v.Count==0)return null;var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetUVs(0,uv);
                if(lane.Count>0){while(lane.Count<v.Count)lane.Add(Vector2.zero);m.SetUVs(1,lane);}m.SetTriangles(tri,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
            }
        }
        sealed class Chunk {
            public readonly Batch[] b=new Batch[21];public Transform root;public Vector2Int key;public int trees,buildings;
            public Chunk(Vector2Int key){this.key=key;for(int i=0;i<b.Length;i++)b[i]=new Batch((i==4||i==14) ? .80f : (i==5||i==12||i==13) ? 1.34f : (i==6||i==17) ? 1.8f : i==1 ? 2.5f : 4f);}
        }
        readonly Vector3[] reserved;
        readonly SurveyRoadNetwork net;readonly PreviewStage stage;readonly DowntownArt art;readonly Transform root;
        readonly Dictionary<Vector2Int,Chunk> chunks=new Dictionary<Vector2Int,Chunk>();
        readonly List<Mesh> meshes=new List<Mesh>();readonly List<Vector3> buildings=new List<Vector3>(),poles=new List<Vector3>(),trees=new List<Vector3>();
        readonly List<Light> lights=new List<Light>();readonly List<Chunk> all=new List<Chunk>();
        readonly Material[] mats;MeshRenderer blackRiver;
        public void UseRiverMaterial(Material material){if(blackRiver&&material)blackRiver.sharedMaterial=material;}
        readonly System.Random random=new System.Random(29412);
        readonly float[] lightDistances=new float[4];readonly Vector3[] lightPositions=new Vector3[4];float lastLighting=-10;bool lastQuality;
        Vector3 lastStream=new Vector3(9999,0,9999);
        public int PoleCount=>poles.Count;public int BuildingCount=>buildings.Count;
        public SurveyCityWorld(SurveyRoadNetwork net,PreviewStage stage,DowntownArt art,Vector3[] reserved){
            this.reserved=reserved;
            this.net=net;this.stage=stage;this.art=art;root=stage.Group("Port Huron streamed street meshes",Vector3.zero);
            mats=new[]{
                art.SurveyMaterial("asphalt",new Color(.31f,.323f,.338f),.34f),
                art.SurveyMaterial("pavers",new Color(.56f,.58f,.56f)),
                art.SurveyMaterial("paint",new Color(.94f,.68f,.19f)),art.SurveyMaterial("paint",new Color(.87f,.88f,.83f)),
                art.SurveyMaterial("brick",new Color(.57f,.34f,.26f)),
                art.SurveyMaterial("siding",new Color(.68f,.71f,.72f)),
                art.SurveyMaterial("roof",new Color(.22f,.24f,.26f),.42f),
                art.SurveyMaterial("glass",new Color(.11f,.21f,.28f),.90f),
                stage.Paint(new Color(.18f,.22f,.24f)),art.SurveyMaterial("light",new Color(.82f,.68f,.35f)),stage.Paint(new Color(.30f,.23f,.15f)),stage.Paint(new Color(.20f,.36f,.19f)),
                art.SurveyMaterial("siding",new Color(.61f,.70f,.65f)), // 12 sage siding
                art.SurveyMaterial("siding",new Color(.77f,.69f,.57f)), // 13 warm siding
                art.SurveyMaterial("brick",new Color(.71f,.57f,.42f)), // 14 sandstone brick
                stage.Paint(new Color(.83f,.78f,.65f)), // 15 limestone trim
                art.SurveyMaterial("glass",new Color(.34f,.48f,.53f),.84f), // 16 lighter window glass
                art.SurveyMaterial("roof",new Color(.35f,.23f,.19f),.31f), // 17 warm shingle
                stage.Paint(new Color(.12f,.28f,.12f)), // shadow foliage
                stage.Paint(new Color(.33f,.48f,.17f)), // sunlit foliage
                art.SurveyMaterial("light",new Color(1f,.77f,.36f)) // downtown festoon lights
            };
            var terrainCenter=new Vector3((net.Min.x+net.Max.x)*.5f,-.37f,(net.Min.y+net.Max.y)*.5f);
            art.Surface("Concept flat land",terrainCenter,new Vector3(net.Max.x-net.Min.x,.74f,net.Max.y-net.Min.y),new Color(.23f,.32f,.23f),"grass",true,null,new Vector2(350,650));
            CreateWater();
            for(int i=0;i<net.Edges.Length;i++)BuildEdge(net.Edges[i],i);
            for(int n=0;n<net.Nodes.Length;n++)if(net.Links[n].Count>1)Junction(n);
            PlaceStreetSigns();
            BuildStreetFurniture();
            BuildFestoonLights();
            foreach(var c in chunks.Values)Finish(c);
            for(int i=0;i<4;i++){
                var l=new GameObject("Pooled nearby street light").AddComponent<Light>();l.transform.SetParent(root,false);l.type=LightType.Point;l.range=12;l.intensity=2.6f;l.color=new Color(1,.73f,.41f);l.shadows=LightShadows.None;l.enabled=false;lights.Add(l);
            }
            Debug.Log($"Build 030 survey: {net.Edges.Length} road edges, {all.Count} mesh chunks, {buildings.Count} concept buildings, {poles.Count} clearance-checked streetlights.");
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
                batch[0].Strip(p,q,e.width,.055f,true);
                // Roadside surfaces only where neither another road nor river crosses their footprint.
                foreach(float sign in new[]{-1f,1f}){
                    var offset=side*sign*(e.width*.5f+.95f);
                    if(net.Clearance(mid+offset)>.45f&&!net.InWater(mid+offset)){
                        batch[1].Strip(p+offset,q+offset,1.55f,.068f);
                        var curb=side*sign*(e.width*.5f+.28f);
                        // Thin, non-colliding curb, never on the asphalt; segment midpoint and ends tested.
                        if(net.Clearance(p+curb)>.08f&&net.Clearance(q+curb)>.08f)
                            batch[15].Strip(p+curb,q+curb,.20f,.079f);
                    }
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
                var treeTile=Get(pos);
                if(treeTile.trees<19&&trees.Count<1600&&net.Clearance(pos)>2.7f&&!net.InWater(pos)&&FarFrom(reserved,pos,13)&&FarFrom(poles,pos,4)&&FarFrom(trees,pos,9)&&FarFrom(buildings,pos,5)){
                    trees.Add(pos);treeTile.trees++;var bch=treeTile.b;
                    // Branching mixed-height canopy with overlapping asymmetric crowns; batched, not per-tree objects.
                    float h=4.4f+(float)random.NextDouble()*3.4f;
                    if(index%5==0){
                        bch[10].Box(pos+Vector3.up*h*.45f,new Vector3(.26f,h*.9f,.26f),Quaternion.identity);
                        for(int layer=0;layer<4;layer++){float k=1-layer*.19f;bch[layer%2==0?18:11].Crown(pos+Vector3.up*(h*(.50f+layer*.14f)),new Vector3(h*.28f*k,h*.18f,h*.28f*k),8,3);}
                        continue;
                    }
                    bch[10].Box(pos+Vector3.up*h*.34f,new Vector3(.23f,h*.68f,.23f),Quaternion.identity);
                    for(int c=0;c<7;c++){
                        float angle=c*2.39996f+(float)random.NextDouble()*.3f;
                        var off=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(c==0?0:h*.22f);
                        var branch=pos+Vector3.up*h*.52f;var tip=pos+off+Vector3.up*(h*(c==0?.98f:.76f+(c%3)*.09f));
                        var delta=tip-branch;
                        bch[10].Box((branch+tip)*.5f,new Vector3(.095f,.095f,delta.magnitude),Quaternion.LookRotation(delta));
                        int leaf=c%3==0?18:c%3==1?19:11;
                        bch[leaf].Crown(tip,new Vector3(h*.26f,h*.31f,h*.25f),6,3);
                        if(c%2==0)bch[leaf].Crown(tip+off*.3f+Vector3.up*.38f,new Vector3(h*.16f,h*.19f,h*.17f),6,3);
                    }
                }
            }
            for(float t=12;t<length-10;t+=24){
                if(buildings.Count>=3000)break;
                var p=a+f*t;
                foreach(float sign in new[]{-1f,1f}){
                    if(random.NextDouble()<.26)continue;
                    float w=5.4f+(float)random.NextDouble()*4,depth=6f+(float)random.NextDouble()*5;
                    var location=p+side*sign*(e.width*.5f+3.7f+depth*.5f);
                    bool downtown=Vector3.Distance(location,Vector3.zero)<290f;
                    var block=Get(location);if(block.buildings>=32)continue;
                    float height=downtown?6+(float)random.NextDouble()*14:3.5f+(float)random.NextDouble()*3;
                    float radius=Mathf.Sqrt(w*w+depth*depth)*.5f;
                    if(!FarFrom(reserved,location,Mathf.Max(20,radius+16))||!FarFrom(trees,location,radius+1.5f)||!net.InBounds(location)||net.InWater(location)||net.Clearance(location)<radius+.9f||!FarFrom(buildings,location,radius+5f))continue;
                    // Conservative footprint checks also protect bends and adjacent streets.
                    bool safe=true;foreach(float x in new[]{-1f,1f})foreach(float z in new[]{-1f,1f}){
                        var corner=location+f*x*w*.5f+side*z*depth*.5f;
                        if(net.InWater(corner)||net.Clearance(corner)<1.4f)safe=false;
                    }
                    if(!safe)continue;buildings.Add(location);block.buildings++;
                    Building(location,Quaternion.LookRotation(side*sign),w,depth,height,downtown);
                }
            }
        }
        static bool FarFrom(IEnumerable<Vector3> list,Vector3 p,float radius){float sqr=radius*radius;foreach(var v in list)if((v-p).sqrMagnitude<sqr)return false;return true;}
        void Building(Vector3 p,Quaternion q,float w,float d,float h,bool downtown){
            var b=Get(p).b;int variant=random.Next(4);
            int wall=downtown?(variant%2==0?4:14):new[]{5,12,13,4}[variant];
            int roof=variant==2?17:6;float foundation=downtown?.14f:.28f;
            void Box(int m,Vector3 local,Vector3 size,Quaternion rot)=>b[m].Box(p+q*local,size,q*rot);
            void Piece(int m,float x,float y,float z,float wx,float hy,float dz)=>Box(m,new Vector3(x,y,z),new Vector3(wx,hy,dz),Quaternion.identity);
            Piece(wall,0,h*.5f,0,w,h,d);Piece(15,0,foundation*.5f,0,w+.11f,foundation,d+.11f);
            if(downtown){
                Piece(roof,0,h+.23f,0,w+.5f,.45f,d+.5f);
                Piece(15,0,h-.33f,0,w+.28f,.16f,d+.28f);
                Piece(15,0,3.2f,0,w+.16f,.19f,d+.16f);
                // Rooftop mechanical housings, cornices, shop windows and recessed dark bands.
                Piece(8,w*.22f,h+.95f,d*.13f,w*.31f,1.2f,d*.32f);
                for(float x=-w*.5f+1.03f;x<w*.5f-.5f;x+=2.13f){
                    Piece(15,x,1.64f,-d*.5f-.05f,1.89f,2.52f,.10f);
                    Piece(16,x,1.64f,-d*.5f-.12f,1.64f,2.26f,.065f);
                    Piece(8,x,1.64f,-d*.5f-.16f,.07f,2.28f,.05f);
                    Piece(8,x,2.12f,-d*.5f-.16f,1.65f,.075f,.05f);
                }
                Piece(variant==1?17:8,0,3.44f,-d*.5f-.27f,w+.10f,.53f,.55f);
                // Metal awning is shallow enough to stay within vetted clearance.
                Piece(roof,0,3.06f,-d*.5f-.38f,w+.14f,.12f,.78f);
                Piece(15,0,3.73f,-d*.5f-.03f,w-.25f,.085f,.10f);
            }else{
                // Real roof slope and gable ends instead of identical flat boxes.
                float rise=w*(variant==3?.18f:.27f);
                for(int side=-1;side<=1;side+=2){
                    var angle=Mathf.Atan2(rise,w*.5f)*Mathf.Rad2Deg;
                    Box(roof,new Vector3(side*w*.25f,h+rise*.5f,0),new Vector3(Mathf.Sqrt(w*w*.25f+rise*rise)+.38f,.18f,d+.59f),Quaternion.Euler(0,0,-side*angle));
                    float z=side*d*.5f;var a=p+q*new Vector3(-w*.5f,h,z);var c=p+q*new Vector3(w*.5f,h,z);var tip=p+q*new Vector3(0,h+rise,z);
                    if(side<0)b[wall].Triangle(a,tip,c);else b[wall].Triangle(c,tip,a);
                    Piece(15,0,h+.18f,z+side*.025f,w+.07f,.12f,.075f);
                    Piece(8,0,h+rise*.37f,z+side*.045f,.48f,.44f,.10f);
                }
                Piece(4,w*.29f,h+rise*.74f,d*.27f,.7f,1.6f,.76f);
                // Small porch/steps under a shallow canopy. Front faces the measured street.
                Piece(15,0,.17f,-d*.5f-.36f,2.75f,.28f,.76f);
                Piece(roof,0,2.80f,-d*.5f-.39f,2.9f,.15f,.83f);
                foreach(float x in new[]{-1.22f,1.22f})Piece(15,x,1.5f,-d*.5f-.69f,.12f,2.45f,.12f);
            }
            int floors=Mathf.Clamp(Mathf.FloorToInt(h/2.7f),1,6);
            for(int level=0;level<floors;level++){
                float y=1.65f+level*2.7f;if(y+.78f>h)continue;
                for(float x=-w*.5f+1.15f;x<w*.5f-.6f;x+=2.25f){
                    foreach(float sign in new[]{-1f,1f}){
                        if(downtown&&level==0&&sign<0)continue;
                        float z=sign*(d*.5f+.055f);
                        Piece(15,x,y,z,1.52f,1.62f,.10f);
                        Piece((level+(int)(x+w)+variant)%4==0?16:7,x,y,z+sign*.065f,1.23f,1.34f,.048f);
                        Piece(15,x,y,z+sign*.103f,.065f,1.36f,.055f);
                        Piece(15,x,y-.16f,z+sign*.103f,1.24f,.062f,.055f);
                        Piece(15,x,y-.80f,z+sign*.12f,1.58f,.13f,.21f);
                    }
                }
                if(downtown)for(float z=-d*.5f+1.3f;z<d*.5f-.7f;z+=2.6f)foreach(float sign in new[]{-1f,1f}){
                    Piece(15,sign*(w*.5f+.045f),y,z,.10f,1.52f,1.52f);
                    Piece(7,sign*(w*.5f+.11f),y,z,.06f,1.30f,1.29f);
                }
            }
            Piece(15,0,1.2f,-d*.5f-.078f,1.30f,2.36f,.12f);
            Piece(8,0,1.2f,-d*.5f-.155f,1.06f,2.18f,.075f);
            Piece(16,0,1.73f,-d*.5f-.202f,.77f,.69f,.025f);
            // Trim is intentionally shallow; all decorative geometry remains at the checked footprint.
        }
        void Junction(int n){
            var p=net.Nodes[n].Position+Vector3.up*.060f;float r=0;
            foreach(int i in net.Links[n])r=Mathf.Max(r,net.Edges[i].width*.5f);
            var b=Get(p).b[0];for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6,c=(i+1)*Mathf.PI/6;
                b.Triangle(p,p+new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r),p+new Vector3(Mathf.Sin(c)*r,0,Mathf.Cos(c)*r));
            }
            if(net.Links[n].Count>=3&&Vector3.Distance(p,Vector3.zero)<480){
                foreach(int ei in net.Links[n]){
                    var e=net.Edges[ei];var next=net.Nodes[net.Other(ei,n)].Position;var dir=next-net.Nodes[n].Position;
                    if(dir.magnitude<15||e.width<5.6f)continue;
                    dir.Normalize();var side=Vector3.Cross(Vector3.up,dir);
                    var spot=net.Nodes[n].Position+dir*(r+2.2f);
                    // Paint only on the incident road. Skip tiny strips and short links.
                    for(float x=-e.width*.5f+.55f;x<e.width*.5f-.35f;x+=.90f)
                        Get(spot).b[3].Strip(spot+side*x-dir*.95f,spot+side*x+dir*.95f,.37f,.076f);
                }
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
            if(m){var obj=stage.Group("Black River water mesh",Vector3.zero,root);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=m;blackRiver=obj.gameObject.AddComponent<MeshRenderer>();blackRiver.sharedMaterial=art.SurveyMaterial("glass",new Color(.055f,.24f,.33f),.92f);meshes.Add(m);}
        }
        void BuildFestoonLights(){
            var spans=new List<Vector3>();
            foreach(var e in net.Edges){
                if(!string.Equals(e.name,"Huron Ave",StringComparison.OrdinalIgnoreCase))continue;
                var a=net.Nodes[e.a].Position;var b=net.Nodes[e.b].Position;var delta=b-a;float length=delta.magnitude;
                if(length<14)continue;var f=delta/length;var side=Vector3.Cross(Vector3.up,f);
                for(float t=7;t<length-6;t+=12){
                    var p=a+f*t;if(p.z<-255||p.z>48||!FarFrom(spans,p,8))continue;
                    var left=p-side*(e.width*.5f+1.45f);var right=p+side*(e.width*.5f+1.45f);
                    if(net.Clearance(left)<1.05f||net.Clearance(right)<1.05f||net.InWater(left)||net.InWater(right)||!FarFrom(poles,left,1.4f)||!FarFrom(poles,right,1.4f))continue;
                    spans.Add(p);var batch=Get(p).b;
                    foreach(var basePos in new[]{left,right}){
                        batch[8].Box(basePos+Vector3.up*3.35f,new Vector3(.13f,6.7f,.13f),Quaternion.identity);
                        batch[15].Box(basePos+Vector3.up*.10f,new Vector3(.26f,.2f,.26f),Quaternion.identity);
                    }
                    Vector3 prev=left+Vector3.up*6.65f;
                    for(int j=1;j<=14;j++){
                        float u=j/14f;var next=Vector3.Lerp(left,right,u)+Vector3.up*(6.65f-.65f*Mathf.Sin(u*Mathf.PI));
                        var d=next-prev;
                        batch[8].Box((prev+next)*.5f,new Vector3(.035f,.035f,d.magnitude),Quaternion.LookRotation(d));
                        var bulb=(prev+next)*.5f-Vector3.up*.10f;
                        batch[20].Crown(bulb,new Vector3(.10f,.14f,.10f));prev=next;
                    }
                    // Existing light pool illuminates nearby pavement at night.
                    poles.Add(left);poles.Add(right);
                }
            }
        }
        void PlaceStreetSigns(){
            var signs=new List<Vector3>();
            for(int n=0;n<net.Nodes.Length&&signs.Count<85;n++){
                if(net.Links[n].Count<3)continue;
                var point=net.Nodes[n].Position;
                if(Vector3.Distance(point,Vector3.zero)>1600)continue;
                string first=net.Edges[net.Links[n][0]].name,second=null;
                foreach(int ei in net.Links[n])if(net.Edges[ei].name!=first){second=net.Edges[ei].name;break;}
                if(string.IsNullOrWhiteSpace(first)||string.IsNullOrWhiteSpace(second))continue;
                for(int i=0;i<16;i++){
                    float angle=i*Mathf.PI/8;var pos=point+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*7.8f;
                    if(net.Clearance(pos)<1.65f||net.InWater(pos)||!net.InBounds(pos)||!FarFrom(signs,pos,30)||!FarFrom(poles,pos,2)||!FarFrom(buildings,pos,9)||!FarFrom(reserved,pos,20))continue;
                    art.StreetSign(pos,first.ToUpperInvariant(),second.ToUpperInvariant());signs.Add(pos);break;
                }
            }
        }
        void BuildStreetFurniture(){
            // Only low-profile decorative benches and planters, checked against all roads and existing footprints.
            var placed=new List<Vector3>();
            for(int i=0;i<net.Edges.Length&&placed.Count<140;i+=3){
                var e=net.Edges[i];var a=net.Nodes[e.a].Position;var b=net.Nodes[e.b].Position;var f=(b-a).normalized;
                if(Vector3.Distance(a,b)<25)continue;
                var side=Vector3.Cross(Vector3.up,f);var p=(a+b)*.5f+side*(e.width*.5f+3.0f);
                if(net.Clearance(p)<2.5f||net.InWater(p)||!net.InBounds(p)||!FarFrom(reserved,p,16)||!FarFrom(trees,p,3)||!FarFrom(poles,p,3)||!FarFrom(buildings,p,13)||!FarFrom(placed,p,21))continue;
                bool safe=true;foreach(float x in new[]{-1.1f,1.1f})foreach(float z in new[]{-.5f,.5f}){var q=p+side*x+f*z;if(net.Clearance(q)<1.4f||net.InWater(q))safe=false;}
                if(!safe)continue;
                placed.Add(p);var c=Get(p).b;var rot=Quaternion.LookRotation(side);
                // slatted bench, steel legs, planter box and mixed foliage
                c[10].Box(p+Vector3.up*.52f,new Vector3(1.7f,.12f,.46f),rot);
                c[10].Box(p+side*.19f+Vector3.up*.84f,new Vector3(1.7f,.45f,.09f),rot);
                foreach(float x in new[]{-.62f,.62f})c[8].Box(p+f*x+Vector3.up*.25f,new Vector3(.10f,.5f,.38f),rot);
                var planter=p+f*1.6f;if(net.Clearance(planter)>2.1f&&!net.InWater(planter)&&FarFrom(poles,planter,2)&&FarFrom(trees,planter,2)&&FarFrom(buildings,planter,12)){
                    c[14].Box(planter+Vector3.up*.25f,new Vector3(.7f,.5f,.7f),rot);
                    c[18].Crown(planter+Vector3.up*.64f,new Vector3(.41f,.41f,.41f),7,3);
                }
            }
        }
        void Finish(Chunk c){
            c.root=stage.Group($"Survey tile {c.key.x},{c.key.y}",Vector3.zero,root);
            for(int i=0;i<c.b.Length;i++){
                var m=c.b[i].Finish("Grouped city mesh "+i);c.b[i]=null;if(!m)continue;
                meshes.Add(m);var obj=stage.Group("City material batch "+i,Vector3.zero,c.root);obj.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                var renderer=obj.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mats[i];renderer.shadowCastingMode=i>=4&&i!=9&&i!=20&&!(Application.isMobilePlatform&&(i==10||i==11||i==18||i==19))?ShadowCastingMode.On:ShadowCastingMode.Off;
                if(i==4||i==5||i==12||i==13||i==14){var col=obj.gameObject.AddComponent<MeshCollider>();col.sharedMesh=m;}
                else m.UploadMeshData(true);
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
