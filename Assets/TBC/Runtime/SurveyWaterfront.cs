using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    // Original owner-game landmark interpretations, built from the former shore.js design.
    // Positions are concept lots beside source roads, NOT surveyed footprints. The bridges are scenic.
    public sealed class SurveyWaterfront : IDisposable
    {
        static readonly Color Brick=new Color(.56f,.27f,.19f),Red=new Color(.65f,.22f,.16f),
            Green=new Color(.12f,.30f,.23f),Cream=new Color(.81f,.76f,.63f),Stone=new Color(.63f,.63f,.59f),
            Steel=new Color(.45f,.56f,.60f),Dark=new Color(.13f,.19f,.22f),Glass=new Color(.14f,.27f,.36f),
            Roof=new Color(.22f,.27f,.27f),Wood=new Color(.37f,.24f,.14f);
        readonly Material water;readonly bool customWater;public Material RiverMaterial=>water;readonly List<Mesh> meshes=new List<Mesh>();
        static void Box(PreviewStage s,Transform r,string name,Vector3 p,Vector3 size,Color c,bool solid=false)=>s.Box(name,p,size,c,solid,r);
        static void Beam(PreviewStage s,Transform r,Vector3 a,Vector3 b,float w,Color c){
            var o=s.Box("Steel member",(a+b)*.5f,new Vector3(w,w,Vector3.Distance(a,b)),c,false,r);
            if((b-a).sqrMagnitude>.001f)o.transform.localRotation=Quaternion.LookRotation(b-a);
        }
        static void Sign(PreviewStage s,Transform r,string text,Vector3 p,float size,Color c,bool front=true){
            var sign=s.Sign(text,p,new Vector3(0,front?0:180,0),1,c,r);
            var bounds=sign.GetComponent<Renderer>().localBounds.size;
            if(bounds.x>.001f&&bounds.y>.001f)sign.transform.localScale=Vector3.one*Mathf.Min(6.4f/bounds.x,size/bounds.y);
        }
        static void Gable(PreviewStage s,DowntownArt art,Transform r,Vector3 p,float w,float d,float rise,Color c){
            // Fill the roof with stacked tapered wall panels; two properly angled shingles.
            for(int i=0;i<8;i++)Box(s,r,"Gable end volume",p+Vector3.up*(rise*(i+.5f)/8),new Vector3(w*(1-(i+.5f)/8),rise/8+.02f,d),c);
            float slope=Mathf.Atan2(rise,w*.5f)*Mathf.Rad2Deg;
            foreach(float side in new[]{-1f,1f}){
                var roof=art.Surface("Shingled roof",p+new Vector3(side*w*.25f,rise*.5f,0),new Vector3(Mathf.Sqrt(w*w*.25f+rise*rise)+.44f,.18f,d+.58f),Roof,"roof",false,r,new Vector2(2,4));
                roof.transform.localRotation=Quaternion.Euler(0,0,-side*slope);
            }
        }
        static void Window(PreviewStage s,Transform r,Vector3 p,float w,float h,Color trim,float sign=-1f){
            Box(s,r,"Window trim",p,new Vector3(w+.18f,h+.18f,.13f),trim);
            Box(s,r,"Window glazing",p+Vector3.forward*sign*.085f,new Vector3(w,h,.05f),Glass);
            Box(s,r,"Window mullion",p+Vector3.forward*sign*.13f,new Vector3(.07f,h,.075f),trim);
            Box(s,r,"Window transom",p+Vector3.forward*sign*.13f,new Vector3(w,.07f,.075f),trim);
        }
        static void Bench(PreviewStage s,Transform r,Vector3 p){
            Box(s,r,"Seating slats",p+new Vector3(0,.48f,0),new Vector3(1.65f,.11f,.48f),Wood);
            Box(s,r,"Bench back",p+new Vector3(0,.77f,.20f),new Vector3(1.65f,.50f,.07f),Wood);
            foreach(float x in new[]{-.65f,.65f})Box(s,r,"Bench foot",p+new Vector3(x,.24f,0),new Vector3(.11f,.48f,.48f),Dark);
        }
        static void Shrub(PreviewStage s,Transform r,Vector3 p,float size=1){
            s.Part("Landscaping",PrimitiveType.Sphere,p+Vector3.up*size*.4f,new Vector3(size,size*.8f,size),new Color(.21f,.36f,.21f),false,r);
        }
        public static void Home(PreviewStage s,DowntownArt art,Transform lot,GameObject prefab){
            var r=s.Group("Poplar house exterior (owner model slot)",new Vector3(5,0,8.0f),lot);
            if(prefab){
                var model=UnityEngine.Object.Instantiate(prefab,r,false);foreach(var col in model.GetComponentsInChildren<Collider>(true))col.enabled=false;
                var colRoot=r.gameObject.AddComponent<BoxCollider>();colRoot.center=Vector3.up*1.5f;colRoot.size=new Vector3(7.6f,3,7);
                return;
            }
            // Placeholder until Chris supplies his reference photography. Keep garage gameplay independent.
            var siding=new Color(.70f,.73f,.65f);var trim=new Color(.90f,.85f,.73f);
            art.Surface("Temporary home siding",new Vector3(0,2,0),new Vector3(8,3.8f,7),siding,"siding",true,r,new Vector2(4,2));
            Box(s,r,"Raised foundation",new Vector3(0,.23f,0),new Vector3(8.1f,.46f,7.1f),Stone,true);
            Gable(s,art,r,new Vector3(0,3.90f,0),8.15f,7.2f,1.85f,siding);
            foreach(float x in new[]{-2.45f,2.45f})Window(s,r,new Vector3(x,1.95f,-3.58f),1.45f,1.28f,trim);
            Box(s,r,"Door casing",new Vector3(0,1.51f,-3.59f),new Vector3(1.25f,2.22f,.15f),trim);
            Box(s,r,"Door",new Vector3(0,1.51f,-3.70f),new Vector3(1.04f,2.06f,.08f),Dark);
            Box(s,r,"Chimney",new Vector3(2.45f,4.55f,1.5f),new Vector3(.65f,2,.65f),Brick);
            Box(s,r,"Porch slab",new Vector3(0,.17f,-4.0f),new Vector3(2.35f,.30f,.88f),Stone);
            Box(s,r,"Entry canopy",new Vector3(0,2.8f,-4.03f),new Vector3(2.55f,.18f,1),Roof);
        }
        public static void Hotel(PreviewStage s,DowntownArt art,Transform r){
            // Ported the owner's riverfront wing/gable/balcony concept; distinct brick base and cream upper stories.
            void Wing(Vector3 origin,float w,float d){
                var wing=s.Group("Riverfront hotel wing",origin,r);
                art.Surface("Brick hotel podium",new Vector3(0,2.75f,0),new Vector3(w,5.5f,d),Brick,"brick",true,wing,new Vector2(w/3,3));
                art.Surface("Upper cream facade",new Vector3(0,7.1f,0),new Vector3(w,3.2f,d),Cream,"siding",true,wing,new Vector2(w/3,2));
                Gable(s,art,wing,new Vector3(0,8.7f,0),w+.18f,d+.12f,2.15f,Cream);
                for(float y=1.55f;y<8.4f;y+=2.8f)for(float x=-w*.5f+1.45f;x<w*.5f-.8f;x+=2.9f){
                    Window(s,wing,new Vector3(x,y,-d*.5f-.08f),1.68f,1.73f,Cream);
                    Window(s,wing,new Vector3(x,y,d*.5f+.08f),1.68f,1.73f,Cream,1);
                    Box(s,wing,"River view balcony slab",new Vector3(x,y-1.0f,d*.5f+.65f),new Vector3(2.5f,.15f,1.35f),Stone);
                    Box(s,wing,"Balcony railing",new Vector3(x,y-.12f,d*.5f+1.28f),new Vector3(2.5f,.11f,.08f),Dark);
                    for(int j=-2;j<=2;j++)Box(s,wing,"Balcony baluster",new Vector3(x+j*.52f,y-.57f,d*.5f+1.28f),new Vector3(.055f,.90f,.06f),Steel);
                }
                for(float y=2;y<8;y+=2.8f)for(float z=-d*.5f+1.7f;z<d*.5f-1;z+=3.3f){
                    foreach(float side in new[]{-1f,1f})Box(s,wing,"Side window",new Vector3(side*(w*.5f+.08f),y,z),new Vector3(.12f,1.7f,1.9f),Glass);
                }
            }
            Wing(new Vector3(-4.5f,0,0),10,22);Wing(new Vector3(6,0,5),10,12);
            Box(s,r,"Entrance canopy",new Vector3(-4.5f,3.5f,-12.7f),new Vector3(9,.35f,4.1f),Dark);
            foreach(float x in new[]{-8.6f,-.6f})Box(s,r,"Hotel canopy column",new Vector3(x,1.65f,-14.1f),new Vector3(.38f,3.3f,.38f),Stone,true);
            Box(s,r,"Hotel sign fascia",new Vector3(-4.5f,4,-14.72f),new Vector3(8.5f,.85f,.17f),Dark);
            Sign(s,r,"DOUBLETREE",new Vector3(-4.5f,4,-14.83f),.70f,Cream);
            for(int i=0;i<5;i++){Shrub(s,r,new Vector3(-9+i*3,0,-11.9f),.9f);Bench(s,r,new Vector3(3+i%2*2,0,-7+i*2));}
        }
        public static void Depot(PreviewStage s,DowntownArt art,Transform r){
            // Identifying cues: red clapboard, green casing, round attic glazing, chimney, and rail coach.
            art.Surface("Depot red clapboard",new Vector3(-3,2.05f,0),new Vector3(8,4.1f,13.6f),Red,"siding",true,r,new Vector2(4,3));
            Gable(s,art,r,new Vector3(-3,4.1f,0),8.8f,14.4f,2.2f,Red);
            Box(s,r,"Depot chimney",new Vector3(-4.8f,5.4f,3.0f),new Vector3(.61f,2.7f,.65f),Brick);
            foreach(float x in new[]{-5.45f,-3f,-.55f})Window(s,r,new Vector3(x,1.95f,-6.89f),1.45f,2.22f,Green);
            var attic=s.Part("Circular attic casing",PrimitiveType.Cylinder,new Vector3(-3,4.88f,-6.89f),new Vector3(1.05f,.09f,1.05f),Green,false,r);
            attic.transform.localRotation=Quaternion.Euler(90,0,0);
            var inset=s.Part("Round attic glass",PrimitiveType.Cylinder,new Vector3(-3,4.88f,-7.0f),new Vector3(.78f,.04f,.78f),Glass,false,r);inset.transform.localRotation=Quaternion.Euler(90,0,0);
            Box(s,r,"Covered depot platform",new Vector3(2.7f,3.35f,0),new Vector3(3.2f,.18f,14.3f),Green);
            Box(s,r,"Platform surface",new Vector3(2.55f,.17f,0),new Vector3(3.3f,.28f,14.7f),Wood);
            for(int i=0;i<4;i++){Box(s,r,"Platform post",new Vector3(4,1.69f,-5.8f+i*3.8f),new Vector3(.14f,3.13f,.14f),Green);Bench(s,r,new Vector3(1.7f,0,-4.7f+i*3.1f));}
            // Preserved railway coach next to platform.
            Box(s,r,"Coach underframe",new Vector3(7.0f,.65f,0),new Vector3(2.8f,.7f,12.4f),Dark,true);
            art.Surface("Historic green coach",new Vector3(7,2.02f,0),new Vector3(2.8f,2.60f,12.5f),Green,"siding",true,r,new Vector2(2,3));
            Box(s,r,"Coach dark roof",new Vector3(7,3.43f,0),new Vector3(3.15f,.29f,12.85f),Dark);
            foreach(float side in new[]{-1f,1f}){
                for(float z=-5.1f;z<5.2f;z+=1.8f)Box(s,r,"Coach window",new Vector3(7+side*1.43f,2.37f,z),new Vector3(.07f,1.10f,1.35f),Glass);
                Box(s,r,"Rail",new Vector3(7+side*.78f,.13f,0),new Vector3(.12f,.18f,18.0f),Steel);
            }
            for(int j=-9;j<=9;j++)Box(s,r,"Rail sleeper",new Vector3(7,.055f,j*.95f),new Vector3(2.3f,.11f,.25f),Wood);
            Box(s,r,"Depot sign board",new Vector3(-3,3.00f,-7.04f),new Vector3(6.6f,.65f,.13f),Green);
            Sign(s,r,"THOMAS EDISON DEPOT",new Vector3(-3,3,-7.13f),.55f,Cream);
            foreach(float x in new[]{-7.7f,-5.1f,-.7f})Shrub(s,r,new Vector3(x,0,-7.4f),.85f);
        }
        public static void Lookout(PreviewStage s,DowntownArt art,Transform r,bool bridge=true){
            art.Surface("Bridge overlook plaza",new Vector3(0,.08f,0),new Vector3(12,.16f,12),Stone,"pavers",false,r,new Vector2(6,6));
            for(int i=-1;i<=1;i++){Bench(s,r,new Vector3(i*3.5f,0,4.4f));Shrub(s,r,new Vector3(i*4,0,-4.5f),1);}
            Box(s,r,"Bridge overlook sign",new Vector3(0,1.25f,4.8f),new Vector3(6,.88f,.17f),Dark);
            Sign(s,r,bridge?"BLUE WATER BRIDGE WALK":"PINE GROVE PARK",new Vector3(0,1.25f,4.69f),.57f,Cream);
        }
        public SurveyWaterfront(PreviewStage s,DowntownArt art,SurveyRoadNetwork net,SurveyLocations locations){
            // Concept water east of every north survey street, no imported mapping imagery.
            var shader=Resources.Load<Shader>("SurveyRiver");
            customWater=shader&&shader.isSupported;
            water=customWater?new Material(shader){name="TBC physical sun river"}:art.SurveyMaterial("water",new Color(.17f,.39f,.47f),.91f);
            var waterRoot=s.Group("St Clair River concept surface",Vector3.zero);
            // Curved, continuous mesh following the explicitly illustrative shore. Texture coordinates are world-scaled.
            var verts=new List<Vector3>();var uvs=new List<Vector2>();var tris=new List<int>();
            for(float z=300;z<1340;z+=5){
                float next=Mathf.Min(1340,z+5);int i=verts.Count;
                verts.Add(new Vector3(SurveyRoadNetwork.CoastX(z),.045f,z));verts.Add(new Vector3(SurveyRoadNetwork.CoastX(next),.045f,next));
                verts.Add(new Vector3(550,.045f,next));verts.Add(new Vector3(550,.045f,z));
                for(int j=0;j<4;j++){var v=verts[i+j];uvs.Add(new Vector2(v.x/14,v.z/14));}
                tris.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            var waterMesh=new Mesh{name="Concept north shore water"};waterMesh.SetVertices(verts);waterMesh.SetUVs(0,uvs);waterMesh.SetTriangles(tris,0);waterMesh.RecalculateNormals();waterMesh.RecalculateTangents();meshes.Add(waterMesh);
            waterRoot.gameObject.AddComponent<MeshFilter>().sharedMesh=waterMesh;waterRoot.gameObject.AddComponent<MeshRenderer>().sharedMaterial=water;
            var shore=s.Group("Riverwalk and waterfront park",Vector3.zero);
            for(int z=575;z<825;z+=5){
                var a=new Vector3(SurveyRoadNetwork.CoastX(z)-5,0,z);var b=new Vector3(SurveyRoadNetwork.CoastX(z+5)-5,0,z+5);
                var seg=s.Group("Riverwalk segment",(a+b)*.5f,shore);seg.rotation=Quaternion.LookRotation(b-a);
                float length=Vector3.Distance(a,b)+.16f;
                art.Surface("Riverside paved promenade",Vector3.up*.06f,new Vector3(6,.12f,length),Stone,"pavers",false,seg,new Vector2(3,length/2));
                foreach(float y in new[]{.43f,.83f,1.18f})Box(s,seg,"Boardwalk rail",new Vector3(3.1f,y,0),new Vector3(.09f,.085f,length),Steel);
                Box(s,seg,"Rail post",new Vector3(3.1f,.63f,0),new Vector3(.12f,1.26f,.12f),Dark);
                if((z-575)%20==0){
                    Bench(s,seg,new Vector3(1.2f,0,0));Box(s,seg,"Riverwalk bollard",new Vector3(-2.75f,.80f,0),new Vector3(.13f,1.60f,.13f),Dark);
                    s.Part("Riverwalk light",PrimitiveType.Sphere,new Vector3(-2.75f,1.62f,0),new Vector3(.22f,.22f,.22f),Cream,false,seg);
                }
            }
            var bridge=s.Group("Blue Water twin bridges (scenic)",new Vector3(72,0,742));
            var custom=Resources.Load<GameObject>("Landmarks/BlueWaterBridge");
            if(custom){var model=UnityEngine.Object.Instantiate(custom,bridge,false);foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;}
            else{
                // Original cantilever has peaked truss towers / suspended middle.
                // Newer tied arch has a single smooth arcing chord. Both sit side-by-side, not duplicate arches.
                Span(s,bridge,-6.85f,false,net);Span(s,bridge,6.85f,true,net);
                BatchScenery(bridge);
            }
            BatchScenery(shore);
        }
        void Span(PreviewStage s,Transform root,float z,bool arch,SurveyRoadNetwork net){
            const float len=310,deck=27;
            float width=arch?12.3f:9.8f;
            var r=s.Group(arch?"1997 tied arch":"1938 cantilever truss",new Vector3(0,0,z),root);
            Box(s,r,"Road deck",new Vector3(len*.5f,deck,0),new Vector3(len,1.4f,width),Dark);
            float[] towers={34f,276f};
            foreach(float x in towers){
                Box(s,r,"Concrete pier footing",new Vector3(x,1.8f,0),new Vector3(10,3.6f,width+3),Stone);
                foreach(float side in new[]{-1f,1f})Box(s,r,"Concrete pier column",new Vector3(x,deck*.48f,side*width*.27f),new Vector3(5.0f,deck*.96f,4.4f),Stone);
                Box(s,r,"Concrete pier cap",new Vector3(x,deck-1.9f,0),new Vector3(7.7f,2.6f,width+2.2f),Stone);
            }
            Color steel=arch?new Color(.65f,.70f,.69f):new Color(.42f,.51f,.54f);
            // Original angular cantilever panel points: high at main towers, lower suspended center.
            float[] station={0,.11f,.20f,.32f,.43f,.57f,.68f,.80f,.89f,1};
            float[] height={4,18,35,23,12,12,23,35,18,4};
            float Truss(float t){
                for(int k=1;k<station.Length;k++)if(t<=station[k])return Mathf.Lerp(height[k-1],height[k],Mathf.InverseLerp(station[k-1],station[k],t));
                return height[height.Length-1];
            }
            float TopY(float x){float t=Mathf.Clamp01(x/len);return deck+2.1f+(arch?38*4*t*(1-t):Truss(t));}
            const int divisions=44;
            for(int side=-1;side<=1;side+=2){
                float edge=side*width*.46f;
                Vector3 Bottom(float x)=>new Vector3(x,deck-.25f,edge);
                Vector3 Top(float x)=>new Vector3(x,TopY(x),edge);
                for(int i=0;i<divisions;i++){
                    float x=len*i/divisions,next=len*(i+1)/divisions;
                    Beam(s,r,Top(x),Top(next),arch?1.0f:.78f,steel);
                    Beam(s,r,Bottom(x),Bottom(next),.56f,steel);
                    Beam(s,r,Bottom(x),Top(x),arch?.16f:.42f,steel);
                    if(!arch){
                        Beam(s,r,i%2==0?Top(x):Bottom(x),i%2==0?Bottom(next):Top(next),.38f,steel);
                        if(i%3==0)Beam(s,r,Top(x),Bottom(next),.23f,steel);
                    }
                    if(i%2==0){
                        Beam(s,r,new Vector3(x,TopY(x),-width*.46f),new Vector3(x,TopY(x),width*.46f),.37f,steel);
                        Beam(s,r,new Vector3(x,deck-1.25f,-width*.50f),new Vector3(x,deck-1.25f,width*.50f),.43f,steel);
                    }
                }
                Beam(s,r,Bottom(len),Top(len),.32f,steel);
                // Narrow deck parapets and repeated side rails.
                Box(s,r,"Deck crash parapet",new Vector3(len*.5f,deck+.54f,edge),new Vector3(len,.75f,.25f),steel);
            }
            for(float x=4;x<len;x+=8)foreach(float lane in new[]{-width/6,width/6})
                Box(s,r,"Bridge lane paint",new Vector3(x,deck+.714f,lane),new Vector3(3.4f,.025f,.12f),new Color(.81f,.80f,.70f));
            // Elevated land approach remains scenic; preserve source-road collision and no invented border route.
            var approach=s.Box("Elevated approach",new Vector3(-46,(deck+8)*.5f,0),new Vector3(94,1.2f,width),Dark,false,r);
            approach.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(deck-8,92)*Mathf.Rad2Deg);
            foreach(float x in new[]{-75f,-45f,-15f})if(net.Clearance(r.TransformPoint(new Vector3(x,0,0)))>4.2f)Box(s,r,"Approach pier",new Vector3(x,(8+(x+92)/92*(deck-8))*.5f,0),new Vector3(2.5f,8+(x+92)/92*(deck-8),6.5f),Stone);
        }
        void BatchScenery(Transform r){
            // Combine only noncollidable, non-text static pieces by material to reduce mobile draw calls.
            var groups=new Dictionary<Material,List<CombineInstance>>();
            var originals=new List<GameObject>();
            foreach(var filter in r.GetComponentsInChildren<MeshFilter>()){
                var mr=filter.GetComponent<MeshRenderer>();var col=filter.GetComponent<Collider>();
                if(!mr||!filter.sharedMesh||(col&&col.enabled)||!mr.sharedMaterial)continue;
                if(!groups.TryGetValue(mr.sharedMaterial,out var list)){list=new List<CombineInstance>();groups.Add(mr.sharedMaterial,list);}
                list.Add(new CombineInstance{mesh=filter.sharedMesh,transform=r.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                mr.enabled=false;originals.Add(filter.gameObject);
            }
            foreach(var pair in groups){
                var mesh=new Mesh{name="Batched landmark scenery",indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(pair.Value.ToArray(),true,true);meshes.Add(mesh);
                var o=new GameObject("Landmark material batch");o.transform.SetParent(r,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
            foreach(var o in originals)UnityEngine.Object.Destroy(o);
        }
        public void Tick(float t,Color sky,Color horizon,float storm,float sunStrength){
            if(!water)return;
            if(customWater){water.SetColor("_SkyColor",sky);water.SetColor("_HorizonColor",horizon);water.SetFloat("_Weather",storm);water.SetFloat("_SunStrength",sunStrength);}
            else{water.SetTextureOffset("_BaseMap",new Vector2(t*.008f,t*.018f));water.SetTextureOffset("_BumpMap",new Vector2(t*.008f,t*.018f));}
        }
        public void Dispose(){foreach(var mesh in meshes)if(mesh)UnityEngine.Object.Destroy(mesh);if(customWater&&water)UnityEngine.Object.Destroy(water);}
    }
}
