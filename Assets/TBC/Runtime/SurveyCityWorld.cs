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
            public void Leaves(Vector3 center,Vector3 wide,Vector3 up){
                int i=v.Count;
                v.Add(center-wide-up);v.Add(center+wide-up);v.Add(center+wide+up);v.Add(center-wide+up);
                uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
                tri.Add(i);tri.Add(i+1);tri.Add(i+2);tri.Add(i);tri.Add(i+2);tri.Add(i+3);
            }
            public void Disc(Vector3 center,float radius){
                if(radius<.1f)return;
                int i=v.Count;v.Add(center);uv.Add(Vector2.one*.5f);
                const int n=12;
                for(int j=0;j<n;j++){
                    float angle=j*Mathf.PI*2/n;var offset=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                    v.Add(center+new Vector3(offset.x,0,offset.y)*radius);uv.Add(offset*.5f+Vector2.one*.5f);
                }
                for(int j=0;j<n;j++){tri.Add(i);tri.Add(i+1+j);tri.Add(i+1+(j+1)%n);}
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
        struct TreePlacement {public Vector3 p;public float scale,yaw;}
        sealed class Chunk {
            public readonly Batch[] b=new Batch[23];public readonly List<TreePlacement> realTrees=new List<TreePlacement>();public Transform root;public Vector2Int key;public int trees,buildings;
            public Chunk(Vector2Int key){this.key=key;for(int i=0;i<b.Length;i++)b[i]=new Batch((i==4||i==14) ? .80f : (i==5||i==12||i==13) ? 1.34f : (i==6||i==17) ? 1.8f : i==1 ? 2.5f : 4f);}
        }
        readonly Vector3[] reserved;
        readonly SurveyRoadNetwork net;readonly PreviewStage stage;readonly DowntownArt art;readonly Transform root;
        readonly Dictionary<Vector2Int,Chunk> chunks=new Dictionary<Vector2Int,Chunk>();
        readonly List<Mesh> meshes=new List<Mesh>();readonly List<Vector3> buildings=new List<Vector3>(),poles=new List<Vector3>(),trees=new List<Vector3>();
        readonly List<Light> lights=new List<Light>();readonly List<Chunk> all=new List<Chunk>();
        readonly Material[] mats;MeshRenderer blackRiver;
        readonly GameObject realTree;readonly Material forestFloor;
        readonly List<Vector3> facadeLights=new List<Vector3>();
        readonly List<Vector3> festoonCenters044=new List<Vector3>();
        Light festoonLight044;
        readonly List<Light> houseLights=new List<Light>();int realTreeCount;
        public void UseRiverMaterial(Material material){if(blackRiver&&material)blackRiver.sharedMaterial=material;}
        readonly System.Random random=new System.Random(29412);
        readonly float[] lightDistances=new float[4];readonly Vector3[] lightPositions=new Vector3[4];float lastLighting=-10;bool lastQuality;
        Vector3 lastStream=new Vector3(9999,0,9999);
        public int PoleCount=>poles.Count;public int BuildingCount=>buildings.Count;
        public SurveyCityWorld(SurveyRoadNetwork net,PreviewStage stage,DowntownArt art,Vector3[] reserved){
            this.reserved=reserved;
            this.net=net;this.stage=stage;this.art=art;root=stage.Group("Port Huron streamed street meshes",Vector3.zero);
            realTree=Resources.Load<GameObject>("Atmosphere036/Tree036");
            forestFloor=Resources.Load<Material>("Atmosphere036/ForestFloor");
            forest.SetFrequency(.009f);forest.SetFractalType(FastNoiseLite.FractalType.FBm);forest.SetFractalOctaves(3);
            mats=new[]{
                art.SurveyMaterial("asphalt",new Color(.31f,.323f,.338f),.34f),
                art.SurveyMaterial("pavers",new Color(.56f,.58f,.56f)),
                art.SurveyMaterial("paint",new Color(.94f,.68f,.19f)),art.SurveyMaterial("paint",new Color(.87f,.88f,.83f)),
                art.SurveyMaterial("brick",new Color(.57f,.34f,.26f)),
                art.SurveyMaterial("siding",new Color(.68f,.71f,.72f)),
                art.SurveyMaterial("roof",new Color(.22f,.24f,.26f),.42f),
                art.SurveyMaterial("glass",new Color(.11f,.21f,.28f),.90f),
                stage.Paint(new Color(.18f,.22f,.24f)),art.SurveyMaterial("light",new Color(.82f,.68f,.35f)),art.SurveyMaterial("cedar",new Color(.35f,.27f,.18f)),stage.Paint(new Color(.20f,.36f,.19f)),
                art.SurveyMaterial("siding",new Color(.61f,.70f,.65f)), // 12 sage siding
                art.SurveyMaterial("siding",new Color(.77f,.69f,.57f)), // 13 warm siding
                art.SurveyMaterial("brick",new Color(.71f,.57f,.42f)), // 14 sandstone brick
                stage.Paint(new Color(.83f,.78f,.65f)), // 15 limestone trim
                art.SurveyMaterial("glass",new Color(.34f,.48f,.53f),.84f), // 16 lighter window glass
                art.SurveyMaterial("roof",new Color(.35f,.23f,.19f),.31f), // 17 warm shingle
                stage.Paint(new Color(.12f,.28f,.12f)), // shadow foliage
                stage.Paint(new Color(.33f,.48f,.17f)), // sunlit foliage
                art.SurveyMaterial("light",new Color(1f,.77f,.36f)), // downtown festoon lights
                Foliage(),forestFloor?forestFloor:stage.Paint(new Color(.21f,.16f,.095f))
            };
            var terrainCenter=new Vector3((net.Min.x+net.Max.x)*.5f,-.37f,(net.Min.y+net.Max.y)*.5f);
            art.Surface("Concept flat land",terrainCenter,new Vector3(net.Max.x-net.Min.x,.74f,net.Max.y-net.Min.y),new Color(.31f,.52f,.23f),"grass",true,null,new Vector2(760,1140));
            CreateWater();
            for(int i=0;i<net.Edges.Length;i++)BuildEdge(net.Edges[i],i);
            for(int n=0;n<net.Nodes.Length;n++)if(net.Links[n].Count>1)Junction(n);
            PlaceStreetSigns();
            BuildStreetFurniture();
            // Dedicated material, not a shared global light/window tint.
            mats[20]=new Material(mats[20]);mats[20].EnableKeyword("_EMISSION");mats[20].SetColor("_EmissionColor",new Color(1,.69f,.30f)*.08f);
            BuildFestoonLights();
            if(festoonCenters044.Count>0){
                festoonLight044=new GameObject("Pooled downtown overhead glow").AddComponent<Light>();festoonLight044.transform.SetParent(root,false);
                festoonLight044.type=LightType.Point;festoonLight044.range=12;festoonLight044.intensity=2.3f;festoonLight044.color=new Color(1,.76f,.48f);festoonLight044.shadows=LightShadows.None;festoonLight044.enabled=false;
            }
            foreach(var c in chunks.Values)Finish(c);
            for(int i=0;i<4;i++){
                var l=new GameObject("Pooled nearby street light").AddComponent<Light>();l.transform.SetParent(root,false);l.type=LightType.Point;l.range=12;l.intensity=2.6f;l.color=new Color(1,.73f,.41f);l.shadows=LightShadows.None;l.enabled=false;lights.Add(l);
            }
            for(int i=0;i<3;i++){
                var l=new GameObject("Pooled porch and shop warm light").AddComponent<Light>();
                l.transform.SetParent(root,false);l.type=LightType.Point;l.range=7;l.intensity=2.1f;l.color=new Color(1,.70f,.38f);l.shadows=LightShadows.None;l.enabled=false;houseLights.Add(l);
            }
            Debug.Log("Build 036 local optimized trees: "+realTreeCount+"; facade glow anchors: "+facadeLights.Count);
            Debug.Log($"Build 033 survey: {net.Edges.Length} road edges, {all.Count} mesh chunks, {buildings.Count} concept buildings, {poles.Count} clearance-checked streetlights, {trees.Count} trees.");
        }
        Chunk Get(Vector3 p){
            var k=new Vector2Int(Mathf.FloorToInt(p.x/Tile),Mathf.FloorToInt(p.z/Tile));
            if(!chunks.TryGetValue(k,out var c)){c=new Chunk(k);chunks[k]=c;}return c;
        }
        readonly List<RiverBridge040> riverBridges=new List<RiverBridge040>();
        void BuildEdge(SurveyRoadNetwork.Edge e,int index){
            Vector3 a=net.Nodes[e.a].Position,b=net.Nodes[e.b].Position,d=b-a;float length=d.magnitude;
            if(length<.1f)return;var f=d/length;var side=Vector3.Cross(Vector3.up,f);
            if(RiverBridge040.TrySpan(net,e,out float lo,out float hi)){
                var left=Vector3.Lerp(a,b,lo);var right=Vector3.Lerp(a,b,hi);
                if(lo>.001f)Get((a+left)*.5f).b[0].Strip(a,left,e.width,.055f,true);
                if(hi<.999f)Get((right+b)*.5f).b[0].Strip(right,b,e.width,.055f,true);
                riverBridges.Add(new RiverBridge040(stage,art,net,e.name,left,right,e.width,root));
                return;
            }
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
                        // Original closed bascule-span silhouettes on the named Black River crossings.
                        if(e.name=="Erie St"||e.name=="10th St"||e.name=="Military St"||e.name=="Huron Ave"){
                            var bridgeSide=mid+side*sign*(e.width*.5f+.44f);
                            float span=(q-p).magnitude;
                            batch[8].Box(bridgeSide+Vector3.up*2.35f,new Vector3(.27f,.27f,span),Quaternion.LookRotation(f));
                            batch[8].Box(bridgeSide+Vector3.up*1.28f,new Vector3(.18f,2.55f,.18f),Quaternion.LookRotation(f));
                            for(float along=-span*.32f;along<span*.39f;along+=4.5f){
                                var basePos=bridgeSide+f*along;
                                batch[8].Box(basePos+Vector3.up*1.40f,new Vector3(.13f,2.75f,.13f),Quaternion.LookRotation(f));
                            }
                            if(sign>0){
                                batch[8].Box(mid+Vector3.up*5.8f,new Vector3(e.width+1.0f,.35f,.40f),Quaternion.LookRotation(f));
                                foreach(float end in new[]{-1f,1f})batch[8].Box(mid+side*end*(e.width*.5f+.39f)+Vector3.up*3.02f,new Vector3(.40f,5.7f,.45f),Quaternion.LookRotation(f));
                            }
                        }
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
            if(index>=net.SurveyCount){Outskirts(e,index,a,f,side,length);return;}
            if(length<13||e.name.IndexOf("Lapeer Con",StringComparison.OrdinalIgnoreCase)>=0)return;
            // Sample along measured road centerlines, then reject ALL crossings, not just current street.
            for(float t=11;t<length-9;t+=35){
                var p=a+f*t;float sign=((index+(int)t)%2==0?1:-1);var pos=p+side*sign*(e.width*.5f+1.55f);
                if(!SurveyRoadNetwork.BridgeCorridor(pos)&&FarFrom(reserved,pos,11)&&net.Clearance(pos)>1.1f&&!net.InWater(pos)&&net.InBounds(pos)&&FarFrom(poles,pos,14)){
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
                if(!SurveyRoadNetwork.BridgeCorridor(pos)&&treeTile.trees<19&&trees.Count<1600&&net.Clearance(pos)>2.7f&&!net.InWater(pos)&&FarFrom(reserved,pos,13)&&FarFrom(poles,pos,4)&&FarFrom(trees,pos,9)&&FarFrom(buildings,pos,5)){
                    Plant(pos,treeTile,index,false);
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
                    if(SurveyRoadNetwork.BridgeCorridor(location)||!FarFrom(reserved,location,Mathf.Max(20,radius+16))||!FarFrom(trees,location,radius+1.5f)||!net.InBounds(location)||net.InWater(location)||net.Clearance(location)<radius+.9f||!FarFrom(buildings,location,radius+5f))continue;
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
        readonly FastNoiseLite forest=new FastNoiseLite(4389);
        Texture2D leafMask;Material leaves;
        Material Foliage(){
            var shader=Resources.Load<Shader>("SurveyLeaves");
            if(!shader||!shader.isSupported)return stage.Paint(new Color(.21f,.33f,.12f));
            const int n=256;
            var noise=new FastNoiseLite(991);noise.SetFrequency(.047f);
            noise.SetFractalType(FastNoiseLite.FractalType.FBm);noise.SetFractalOctaves(4);
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float u=(x+.5f)/n*2-1,v=(y+.5f)/n*2-1;
                float cluster=noise.GetNoise(x,y),leaf=noise.GetNoise(x*4.7f,y*5.1f);
                float edge=.74f+.38f*cluster+.24f*leaf-Mathf.Sqrt(u*u+v*v);
                float gaps=.34f+leaf+.36f*cluster;
                byte a=(byte)(255*Mathf.Clamp01(.5f+9*Mathf.Min(edge,gaps)));
                byte l=(byte)(255*Mathf.Clamp01(.53f+v*.22f+.4f*leaf+.24f*cluster));
                pixels[y*n+x]=new Color32(l,l,l,a);
            }
            leafMask=new Texture2D(n,n,TextureFormat.RGBA32,true,true){name="Summer leaves",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            leafMask.SetPixels32(pixels);leafMask.Apply(true,true);
            leaves=new Material(shader);leaves.SetTexture("_Leaves",leafMask);return leaves;
        }
        void Plant(Vector3 pos,Chunk treeTile,int index,bool wild){
            treeTile.trees++;trees.Add(pos);var b=treeTile.b;
            bool pine=index%5==0||wild&&index%2==0;
            float h=(pine?8.2f:5.5f)+(float)random.NextDouble()*(wild?5:2.75f);
            // Distribute the actual optimized tree through the road network, rather than
            // duplicating the original multi-million-triangle model.
            if(realTree&&!pine&&realTreeCount<320&&index%3!=1){
                treeTile.realTrees.Add(new TreePlacement{p=pos,scale=h/4.56f,yaw=index*137.5f});realTreeCount++;
                if(forestFloor)b[22].Disc(pos+Vector3.up*.018f,Mathf.Min(1.35f,net.Clearance(pos)-.25f));
                return;
            }
            float trunk=h*(pine?.88f:.56f);
            // Tapered bark and actual forked limbs anchor several angled silhouettes.
            for(int i=0;i<6;i++){
                Vector3 Side(int k)=>Quaternion.Euler(0,k*60,0)*Vector3.right*h*.023f;
                var top=pos+Vector3.up*trunk;
                b[10].Quad(pos+Side(i),pos+Side(i+1),top+Side(i+1)*.36f,top+Side(i)*.36f);
            }
            int limbs=pine?5:6;
            for(int i=0;i<limbs;i++){
                float theta=index*17+i*137.5f;
                var q=Quaternion.Euler(0,theta,0);
                var offset=q*Vector3.forward*(pine?0:i==0?0:h*.205f);
                var tip=pos+offset+Vector3.up*h*(pine?.37f+i*.151f:i==0?.93f:.68f+.075f*(i%3));
                float size=h*(pine?.328f-i*.045f:.31f);
                if(!pine){
                    var fork=pos+Vector3.up*(trunk*.77f);var d=tip-fork;
                    b[10].Box((tip+fork)*.5f,new Vector3(.10f,.10f,d.magnitude),Quaternion.LookRotation(d));
                }
                if(!leaves){b[11].Crown(tip,Vector3.one*size*.8f,5,3);continue;}
                for(int k=0;k<(wild?3:4);k++){
                    var turn=q*Quaternion.Euler(0,k*(wild?60:45),0);
                    var lift=turn*new Vector3(0,pine?.69f:.91f,k==2?.64f:-.34f);
                    b[21].Leaves(tip,turn*Vector3.right*size,lift*size);
                }
            }
        }
        void Outskirts(SurveyRoadNetwork.Edge e,int index,Vector3 a,Vector3 axis,Vector3 side,float length){
            // Low-density road frontage in the new areas, with wider gaps for fields.
            for(int k=0;k<6;k++){
                float sign=k%2==0?1:-1;
                var pos=a+axis*(length*(.18f+.30f*(k/2)))+side*sign*(13+7*(index%3)+k*2);
                float cover=forest.GetNoise(pos.x,pos.z);
                if(!net.InBounds(pos)||net.InWater(pos)||!FarFrom(reserved,pos,27)||net.Clearance(pos)<4)continue;
                var tile=Get(pos);
                if(k==0&&cover<-.04f&&index%3!=1&&net.Clearance(pos)>11&&FarFrom(buildings,pos,23)&&FarFrom(trees,pos,11)){
                    buildings.Add(pos);tile.buildings++;
                    var q=Quaternion.LookRotation(side*sign);var b=tile.b;
                    void Piece(int m,float x,float y,float z,float w,float h,float d)=>b[m].Box(pos+q*new Vector3(x,y,z),new Vector3(w,h,d),q);
                    bool depot=pos.z<-1700||index%4==0;
                    float w=depot?14:10,h=depot?6:3.65f;
                    Piece(depot?4:12,0,h*.5f,0,w,h,10);
                    Piece(6,0,h+.14f,0,w+.54f,.28f,10.6f);
                    Piece(8,-w*.23f,h*.4f,-5.06f,w*.34f,h*.8f,.16f);
                    for(int j=0;j<3;j++)Piece(7,.9f+j*w*.13f,2.15f,-5.08f,w*.1f,1.34f,.15f);
                    Piece(15,0,h-.32f,-5.18f,w+.15f,.19f,.42f);
                }else if((cover>-.12f||k==1)&&tile.trees<22&&FarFrom(buildings,pos,12)&&FarFrom(trees,pos,6)){
                    Plant(pos,tile,index+k,true);
                }
            }
        }
        static bool FarFrom(IEnumerable<Vector3> list,Vector3 p,float radius){float sqr=radius*radius;foreach(var v in list)if((v-p).sqrMagnitude<sqr)return false;return true;}
        void Building(Vector3 p,Quaternion q,float w,float d,float h,bool downtown){
            var b=Get(p).b;int variant=random.Next(4);
            int wall=downtown?new[]{4,14,12,13}[variant]:new[]{5,12,13,4}[variant];
            int roof=variant==2?17:6;float foundation=downtown?.14f:.28f;
            void Box(int m,Vector3 local,Vector3 size,Quaternion rot)=>b[m].Box(p+q*local,size,q*rot);
            void Piece(int m,float x,float y,float z,float wx,float hy,float dz)=>Box(m,new Vector3(x,y,z),new Vector3(wx,hy,dz),Quaternion.identity);
            Piece(wall,0,h*.5f,0,w,h,d);Piece(15,0,foundation*.5f,0,w+.11f,foundation,d+.11f);
            if(downtown){
                // Ground floor merchandising recess and framing, distinct store facade rhythm.
                Piece(8,0,1.58f,-d*.5f-.022f,w-.5f,2.75f,.08f);
                Piece(15,0,3.08f,-d*.5f-.13f,w+.10f,.12f,.24f);
                facadeLights.Add(p+q*new Vector3(0,2.77f,-d*.5f-.72f));
                Piece(roof,0,h+.23f,0,w+.5f,.45f,d+.5f);
                Piece(15,0,h-.33f,0,w+.28f,.16f,d+.28f);
                Piece(15,0,h-.64f,-d*.5f-.11f,w+.24f,.12f,.24f);
                for(float x=-w*.5f+.36f;x<w*.5f-.16f;x+=.68f)Piece(15,x,h-.53f,-d*.5f-.17f,.17f,.26f,.29f);
                foreach(float x in new[]{-w*.5f+.23f,w*.5f-.23f})Piece(15,x,(h+3.8f)*.5f,-d*.5f-.08f,.26f,Mathf.Max(.15f,h-3.8f),.16f);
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
                // Front stoop, entry canopy, eaves and corner boards cast real architectural shadows.
                facadeLights.Add(p+q*new Vector3(.81f,2.12f,-d*.5f-.67f));
                foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
                    Piece(15,sx*(w*.5f-.07f),h*.5f,sz*(d*.5f+.035f),.15f,h,.08f);
                foreach(float sx in new[]{-1f,1f}){
                    Piece(8,sx*(w*.5f+.08f),h-.01f,0,.135f,.14f,d+.58f);
                    Piece(15,sx*(w*.5f+.07f),h*.5f,d*.5f-.23f,.10f,h,.10f);
                }
                // A deeper stepped front entry, shutters and porch light fixture.
                Piece(15,0,.07f,-d*.5f-.69f,2.75f,.14f,.42f);
                Piece(15,0,.13f,-d*.5f-.48f,2.75f,.25f,.43f);
                Piece(8,.81f,2.22f,-d*.5f-.18f,.19f,.27f,.20f);
                Piece(16,.81f,2.20f,-d*.5f-.30f,.14f,.18f,.045f);
                if(variant%2==0)foreach(float sx in new[]{-1f,1f})
                    Piece(15,sx*.98f,1.65f,-d*.5f-.094f,.22f,1.40f,.14f);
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
                        if(downtown&&level>0&&variant!=1){
                            Piece(15,x,y+.86f,z+sign*.04f,1.72f,.17f,.19f);
                            Piece(wall,x,y+.70f,z+sign*.09f,.95f,.18f,.08f);
                        }
                        Piece((level+(int)(x+w)+variant)%4==0?16:7,x,y,z+sign*.065f,1.23f,1.34f,.048f);
                        Piece(15,x,y,z+sign*.103f,.065f,1.36f,.055f);
                        Piece(15,x,y-.16f,z+sign*.103f,1.24f,.062f,.055f);
                        Piece(15,x,y-.80f,z+sign*.12f,1.58f,.13f,.21f);
                    }
                }
                if(downtown||level==0)for(float z=-d*.5f+1.3f;z<d*.5f-.7f;z+=2.6f)foreach(float sign in new[]{-1f,1f}){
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
            if(m){var obj=stage.Group("Black River water mesh",Vector3.zero,root);obj.gameObject.layer=2;obj.gameObject.AddComponent<MeshFilter>().sharedMesh=m;blackRiver=obj.gameObject.AddComponent<MeshRenderer>();blackRiver.sharedMaterial=art.SurveyMaterial("glass",new Color(.055f,.24f,.33f),.92f);meshes.Add(m);}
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
                    spans.Add(p);festoonCenters044.Add(p+Vector3.up*5.85f);var batch=Get(p).b;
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
                        batch[8].Box(bulb+Vector3.up*.10f,new Vector3(.075f,.16f,.075f),Quaternion.identity);
                        batch[20].Crown(bulb,new Vector3(.13f,.16f,.13f));prev=next;
                    }
                    // Existing light pool illuminates nearby pavement at night.
                    poles.Add(left);poles.Add(right);
                }
            }
        }
        void PlaceStreetSigns(){
            var signs=new List<Vector3>();
            for(int iNode=0;iNode<net.Nodes.Length&&signs.Count<145;iNode++){
                int n=(iNode*997)%net.Nodes.Length;
                if(net.Links[n].Count<3)continue;
                var point=net.Nodes[n].Position;
                if(SurveyRoadNetwork.BridgeCorridor(point))continue;
                string first=net.Edges[net.Links[n][0]].name,second=null;
                foreach(int ei in net.Links[n])if(net.Edges[ei].name!=first){second=net.Edges[ei].name;break;}
                if(string.IsNullOrWhiteSpace(first)||string.IsNullOrWhiteSpace(second))continue;
                for(int i=0;i<16;i++){
                    float angle=i*Mathf.PI/8;var pos=point+new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(i<8?8.3f:12.7f);
                    if(net.Clearance(pos)<1.65f||net.InWater(pos)||!net.InBounds(pos)||!FarFrom(signs,pos,30)||!FarFrom(poles,pos,2)||!FarFrom(buildings,pos,9)||!FarFrom(reserved,pos,20))continue;
                    var tangent=net.Nodes[net.Other(net.Links[n][0],n)].Position-point;
                    art.StreetSign(pos,first.ToUpperInvariant(),second.ToUpperInvariant(),Mathf.Atan2(tangent.x,tangent.z)*Mathf.Rad2Deg-90);signs.Add(pos);break;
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
                if(SurveyRoadNetwork.BridgeCorridor(p)||net.Clearance(p)<2.5f||net.InWater(p)||!net.InBounds(p)||!FarFrom(reserved,p,16)||!FarFrom(trees,p,3)||!FarFrom(poles,p,3)||!FarFrom(buildings,p,13)||!FarFrom(placed,p,21))continue;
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
                var renderer=obj.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=mats[i];renderer.shadowCastingMode=i>=4&&i!=9&&i!=20&&i!=21&&i!=22?ShadowCastingMode.On:ShadowCastingMode.Off;
                if(i==4||i==5||i==12||i==13||i==14){var col=obj.gameObject.AddComponent<MeshCollider>();col.sharedMesh=m;}
                else m.UploadMeshData(true);
            }
            if(realTree)foreach(var plant in c.realTrees){
                var t=UnityEngine.Object.Instantiate(realTree,c.root,false).transform;
                t.localPosition=plant.p;t.localRotation=Quaternion.Euler(0,plant.yaw,0);t.localScale=Vector3.one*plant.scale;
                // A capsule only around the main trunk, not the canopy/cards.
                var trunk=t.gameObject.AddComponent<CapsuleCollider>();trunk.center=Vector3.up*.85f;trunk.height=1.7f;trunk.radius=.15f;
            }
            c.realTrees.Clear();c.root.gameObject.SetActive(false);all.Add(c);
        }
        public bool CrossingUnsafe(Vector3 p){foreach(var bridge in riverBridges)if(bridge.Unsafe(p))return true;return false;}
        public void Tick(Vector3 focus,bool night,bool quality){
            foreach(var bridge in riverBridges)bridge.Tick(focus,Mathf.Min(Time.deltaTime,.06f));
            var flat=new Vector3(focus.x,0,focus.z);float radius=quality?470:310;
            if((flat-lastStream).sqrMagnitude>25*25||quality!=lastQuality){lastQuality=quality;
                lastStream=flat;
                foreach(var c in all){
                    Vector3 mid=new Vector3((c.key.x+.5f)*Tile,0,(c.key.y+.5f)*Tile);
                    c.root.gameObject.SetActive((mid-flat).sqrMagnitude<radius*radius);
                }
            }
            // Build 047 (opt-in): dusk lamp ramp and fading light pools. Off = 045.1 path below.
            CityLook047.Poll();
            if(CityLook047.On){Tick047(flat,night,quality);return;}
            if(look047){look047=false;lights047?.Hide();lastLighting=-10;}
            // Four nearest lamp pools rather than hundreds of dynamic lights.
            if(Time.time-lastLighting<.4f)return;lastLighting=Time.time;
            mats[20].SetColor("_EmissionColor",new Color(1,.69f,.30f)*(night?3.4f:.08f));
            if(festoonLight044){
                festoonLight044.enabled=false;
                if(night&&quality){
                    float best=26*26;
                    foreach(var p in festoonCenters044){float distance=(p-flat).sqrMagnitude;if(distance>=best)continue;best=distance;festoonLight044.transform.position=p;festoonLight044.enabled=true;}
                }
            }
            for(int i=0;i<lights.Count;i++)lights[i].enabled=false;
            foreach(var l in houseLights)l.enabled=false;
            if(night&&quality){
                // Three nearest building fixtures illuminate the ground and walls; every
                // occupied window uses shader emission instead of an individual Light.
                for(int i=0;i<houseLights.Count;i++){
                    float best=42*42;Vector3 nearest=Vector3.zero;
                    foreach(var p in facadeLights){
                        float d=(p-flat).sqrMagnitude;if(d>=best)continue;
                        bool duplicate=false;for(int j=0;j<i;j++)if(houseLights[j].enabled&&(houseLights[j].transform.position-p).sqrMagnitude<1)duplicate=true;
                        if(!duplicate){nearest=p;best=d;}
                    }
                    if(best<42*42){houseLights[i].transform.position=nearest;houseLights[i].enabled=true;}
                }
                var dist=lightDistances;var positions=lightPositions;for(int i=0;i<4;i++)dist[i]=float.MaxValue;
                foreach(var p in poles){float d=(p-flat).sqrMagnitude;if(d>80*80)continue;for(int i=0;i<4;i++)if(d<dist[i]){for(int j=3;j>i;j--){dist[j]=dist[j-1];positions[j]=positions[j-1];}dist[i]=d;positions[i]=p;break;}}
                for(int i=0;i<lights.Count;i++)if(dist[i]<float.MaxValue){lights[i].enabled=true;lights[i].transform.position=positions[i]+Vector3.up*4.5f;}
            }
        }
        CityLights047 lights047;bool look047;
        public int Lit047=>lights047!=null&&look047?lights047.Lit:0;
        void Tick047(Vector3 flat,bool night,bool quality){
            var s=CityLook047.Settings;if(!s)return;
            if(!look047){
                look047=true;if(lights047==null)lights047=new CityLights047(root,festoonCenters044.Count>0);
                if(festoonLight044)festoonLight044.enabled=false;foreach(var l in lights)l.enabled=false;foreach(var l in houseLights)l.enabled=false;lastLighting=-10;
            }
            float level=s.duskLamps?CityLook047.LampLevel:(night?1f:0f);
            lights047.Tick(level,s.softLightPools?s.poolFadeSeconds:.05f,Time.deltaTime);
            if(Time.time-lastLighting<.4f)return;lastLighting=Time.time;
            mats[20].SetColor("_EmissionColor",new Color(1,.69f,.30f)*Mathf.Lerp(.08f,3.4f,level));
            lights047.Plan(flat,quality&&level>.001f,s.softLightPools?s:null,poles,facadeLights,festoonCenters044);
        }
        public void Dispose(){if(mats[20])UnityEngine.Object.Destroy(mats[20]);if(leaves)UnityEngine.Object.Destroy(leaves);if(leafMask)UnityEngine.Object.Destroy(leafMask);foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);}
    }
}
