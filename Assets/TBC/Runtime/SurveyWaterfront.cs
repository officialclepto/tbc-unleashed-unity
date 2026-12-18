using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TBC.Preview
{
    // Original owner-game landmark interpretations, built from the former shore.js design.
    // Positions are concept lots beside source roads, NOT surveyed footprints. Both crossings return via a fictional overlook.
    public sealed class SurveyWaterfront : IDisposable
    {
        static readonly Color Brick=new Color(.56f,.27f,.19f),Red=new Color(.65f,.22f,.16f),
            Green=new Color(.12f,.30f,.23f),Cream=new Color(.81f,.76f,.63f),Stone=new Color(.63f,.63f,.59f),
            Steel=new Color(.45f,.56f,.60f),Dark=new Color(.13f,.19f,.22f),Glass=new Color(.14f,.27f,.36f),
            Roof=new Color(.22f,.27f,.27f),Wood=new Color(.37f,.24f,.14f);
        Texture2D currents;readonly Material water;readonly bool customWater;public Material RiverMaterial=>water;readonly List<Mesh> meshes=new List<Mesh>();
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
            var restaurant=s.Group("Freighters river-view restaurant",new Vector3(8,0,-7.8f),r);
            art.Surface("Restaurant masonry",new Vector3(0,1.65f,0),new Vector3(8,3.3f,6.2f),Brick,"brick",true,restaurant,new Vector2(4,2));
            Gable(s,art,restaurant,new Vector3(0,3.3f,0),8.5f,6.7f,1.25f,Cream);
            for(float x=-2.8f;x<3;x+=1.8f){
                art.Surface("Warm restaurant glass",new Vector3(x,1.72f,-3.16f),new Vector3(1.42f,1.95f,.07f),Glass,"glass",false,restaurant,Vector2.one,.85f);
                Box(s,restaurant,"Window framing",new Vector3(x,1.72f,-3.24f),new Vector3(.06f,1.95f,.06f),Dark);
            }
            Box(s,restaurant,"Restaurant fascia",new Vector3(0,3,-3.31f),new Vector3(7.6f,.64f,.16f),Wood);
            Sign(s,restaurant,"FREIGHTERS",new Vector3(0,3,-3.43f),.50f,Cream);
            for(int i=0;i<3;i++){var table=new Vector3(4.9f,0,-2+i*2);Box(s,restaurant,"Patio table",table+Vector3.up*.72f,new Vector3(.90f,.14f,.90f),Wood);Box(s,restaurant,"Patio pedestal",table+Vector3.up*.36f,new Vector3(.12f,.72f,.12f),Dark);}
            art.Surface("Hotel lawn",new Vector3(0,.033f,-7.0f),new Vector3(14,.066f,7),new Color(.33f,.56f,.24f),"grass",false,r,new Vector2(6,4));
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
        public static void Edison(PreviewStage s,DowntownArt art,Transform r){
            // Original low-poly commemorative silhouette; stylized patinated bronze, not a scan.
            var bronze=new Color(.19f,.35f,.30f);
            art.Surface("Granite pedestal",new Vector3(0,.61f,0),new Vector3(1.72f,1.22f,1.38f),Stone,"pavers",true,r);
            Box(s,r,"Plinth lip",new Vector3(0,1.24f,0),new Vector3(1.91f,.14f,1.54f),Stone);
            Box(s,r,"Inscription plaque",new Vector3(0,.72f,-.706f),new Vector3(1.28f,.43f,.035f),bronze);
            Sign(s,r,"THOMAS A. EDISON",new Vector3(0,.73f,-.736f),.20f,Cream);
            var figure=s.Group("Young inventor bronze figure",new Vector3(0,1.32f,0),r);
            void Form(string n,Vector3 pos,Vector3 size,Vector3 rot){var o=s.Part(n,PrimitiveType.Sphere,pos,size,bronze,false,figure);o.transform.localEulerAngles=rot;}
            Form("Coat",new Vector3(0,1.10f,0),new Vector3(.55f,.81f,.34f),Vector3.zero);
            Form("Head",new Vector3(0,1.67f,-.02f),new Vector3(.30f,.38f,.30f),Vector3.zero);
            Form("Cap",new Vector3(0,1.84f,-.04f),new Vector3(.39f,.15f,.36f),Vector3.zero);
            Form("Cap bill",new Vector3(0,1.81f,-.18f),new Vector3(.30f,.05f,.21f),Vector3.zero);
            Form("Left leg",new Vector3(-.15f,.43f,-.04f),new Vector3(.22f,.86f,.22f),new Vector3(8,0,4));
            Form("Right leg",new Vector3(.15f,.42f,.07f),new Vector3(.23f,.87f,.22f),new Vector3(-8,0,-5));
            Form("Boot left",new Vector3(-.16f,.09f,-.13f),new Vector3(.25f,.18f,.43f),Vector3.zero);
            Form("Boot right",new Vector3(.16f,.09f,.02f),new Vector3(.25f,.18f,.42f),Vector3.zero);
            Form("Left sleeve",new Vector3(-.33f,1.05f,-.02f),new Vector3(.20f,.67f,.21f),new Vector3(0,0,-14));
            Form("Right sleeve",new Vector3(.32f,1.06f,0),new Vector3(.20f,.67f,.21f),new Vector3(0,0,16));
            var caseObject=s.Box("Newspaper satchel",new Vector3(-.42f,.68f,-.06f),new Vector3(.34f,.35f,.17f),bronze,false,figure);caseObject.transform.localEulerAngles=new Vector3(0,0,-18);
            foreach(float x in new[]{-2.4f,2.4f})Shrub(s,r,new Vector3(x,0,1),1.15f);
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
            waterRoot.gameObject.layer=2; // excluded from local reflection captures
            if(customWater){
                // Periodic fBm sampled on two scrolling scales. One small bake for both rivers.
                const int size=128;
                var pixels=new Color32[size*size];var noise=new FastNoiseLite(731);
                noise.SetFrequency(.057f);noise.SetFractalType(FastNoiseLite.FractalType.FBm);noise.SetFractalOctaves(4);
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    float u=Mathf.SmoothStep(0,1,x/(float)size),v=Mathf.SmoothStep(0,1,y/(float)size);
                    float Row(int row)=>Mathf.Lerp(noise.GetNoise(x,row),noise.GetNoise(x-size,row),u);
                    byte h=(byte)(Mathf.Clamp01(.5f+Mathf.Lerp(Row(y),Row(y-size),v)*.85f)*255);
                    pixels[y*size+x]=new Color32(h,h,h,255);
                }
                currents=new Texture2D(size,size,TextureFormat.RGBA32,true,true){name="St Clair current",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
                currents.SetPixels32(pixels);currents.Apply(true,true);water.SetTexture("_Current",currents);
            }
            // Denser near shore. Split the mesh so far-off reaches can be frustum culled.
            for(int start=-2650;start<2600;start+=250){
                var verts=new List<Vector3>();var uvs=new List<Vector2>();var tris=new List<int>();
                const int cells=60;
                for(int z=start;z<=start+250;z+=5){
                    float edge=SurveyRoadNetwork.CoastX(z);
                    for(int k=0;k<=cells;k++){
                        float u=k/(float)cells;float offset=(930-edge)*u*u;
                        int i=verts.Count;verts.Add(new Vector3(edge+offset,.045f,z));
                        uvs.Add(new Vector2(offset,-1));
                        if(k==0||z==start)continue;
                        int a=i-cells-2;
                        tris.Add(a);tris.Add(i-1);tris.Add(i);tris.Add(a);tris.Add(i);tris.Add(a+1);
                    }
                }
                var waterMesh=new Mesh{name="St Clair / "+start};waterMesh.SetVertices(verts);waterMesh.SetUVs(0,uvs);waterMesh.SetTriangles(tris,0);waterMesh.RecalculateNormals();waterMesh.RecalculateTangents();meshes.Add(waterMesh);
                var tile=s.Group("Current",Vector3.zero,waterRoot);tile.gameObject.layer=2;
                tile.gameObject.AddComponent<MeshFilter>().sharedMesh=waterMesh;tile.gameObject.AddComponent<MeshRenderer>().sharedMaterial=water;
            }
            var shore=s.Group("Riverwalk and waterfront park",Vector3.zero);
            for(int z=180;z<970;z+=5){
                var a=new Vector3(SurveyRoadNetwork.CoastX(z)-5,0,z);var b=new Vector3(SurveyRoadNetwork.CoastX(z+5)-5,0,z+5);
                if(net.Clearance((a+b)*.5f)<3.3f)continue;
                var seg=s.Group("Riverwalk segment",(a+b)*.5f,shore);seg.rotation=Quaternion.LookRotation(b-a);
                float length=Vector3.Distance(a,b)+.16f;
                art.Surface("Riverside paved promenade",Vector3.up*.06f,new Vector3(6,.12f,length),Stone,"pavers",false,seg,new Vector2(3,length/2));
                foreach(float y in new[]{.43f,.83f,1.18f})Box(s,seg,"Boardwalk rail",new Vector3(3.1f,y,0),new Vector3(.09f,.085f,length),Steel);
                Box(s,seg,"Rail post",new Vector3(3.1f,.63f,0),new Vector3(.12f,1.26f,.12f),Dark);
                Box(s,seg,"Shore curb",new Vector3(3.0f,.11f,0),new Vector3(.26f,.23f,length),Stone);
                if((z-180)%25==0){
                    Bench(s,seg,new Vector3(1.2f,0,0));Box(s,seg,"Riverwalk bollard",new Vector3(-2.75f,.80f,0),new Vector3(.13f,1.60f,.13f),Dark);
                    Beam(s,seg,new Vector3(-2.75f,1.1f,0),new Vector3(-2.75f,3.4f,0),.12f,Dark);
                    Beam(s,seg,new Vector3(-2.75f,3.4f,0),new Vector3(-2.3f,3.65f,0),.10f,Dark);
                    Beam(s,seg,new Vector3(-2.3f,3.65f,0),new Vector3(-1.95f,3.38f,0),.10f,Dark);
                    art.Surface("Warm harbor lantern",new Vector3(-1.95f,3.28f,0),new Vector3(.34f,.25f,.34f),new Color(1,.76f,.40f),"light",false,seg);
                }
            }
            // Beach north of the bridge: follow the same coast surface, keep street lanes clear.
            for(int z=970;z<1130;z+=5){
                float x=SurveyRoadNetwork.CoastX(z)-8;var p=new Vector3(x,.07f,z);
                if(net.Clearance(p)<8||net.InWater(p))continue;
                art.Surface("Lighthouse Beach sand",p,new Vector3(15,.14f,5.2f),new Color(.78f,.70f,.51f),"sand",false,shore,new Vector2(4,2));
                if(z%30==0)Bench(s,shore,new Vector3(x-5,.15f,z));
            }
            var bridge=s.Group("Blue Water twin bridges",new Vector3(72,0,742));
            var custom=Resources.Load<GameObject>("Landmarks/BlueWaterBridge");
            if(!custom){var imported=s.Group("Owner bridge visual",new Vector3(155,0,0),bridge);if(HarborLandmark043.Place("BlueWaterBridge",imported,new Vector3(310,49,27),false,true))custom=imported.gameObject;}
            else {var model=UnityEngine.Object.Instantiate(custom,bridge,false);foreach(var c in model.GetComponentsInChildren<Collider>(true))c.enabled=false;}
            Crossing(s,art,bridge,net,-6.85f,true);
            Crossing(s,art,bridge,net,6.85f,false);
            // Local turnaround over the river, deliberately no connection to a real border.
            art.Surface("Return plaza",new Vector3(349,27,0),new Vector3(78,1.4f,60),Dark,"asphalt",true,bridge,new Vector2(16,12));
            foreach(int side in new[]{-1,1}){
                Box(s,bridge,"Overlook wall",new Vector3(349,28.27f,side*29.72f),new Vector3(78,1.14f,.55f),Stone,true);
                Box(s,bridge,"End wall",new Vector3(310.24f,28.27f,side*21.55f),new Vector3(.48f,1.14f,17),Stone,true);
                for(int j=0;j<3;j++)Box(s,bridge,"Plaza piling",new Vector3(318+j*30,13.3f,side*18),new Vector3(5,26.6f,5),Stone);
            }
            Box(s,bridge,"Back rail",new Vector3(387.68f,28.27f,0),new Vector3(.64f,1.14f,60),Stone,true);
            Box(s,bridge,"Island",new Vector3(337,28.05f,0),new Vector3(54,.7f,1.6f),Stone,true);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/11;
                var dash=s.Box("Return lane",new Vector3(359+Mathf.Sin(a)*15,27.72f,-Mathf.Cos(a)*14),new Vector3(2.4f,.02f,.23f),Cream,false,bridge);
                dash.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);
            }
            var sign=s.Group("Turnaround",new Vector3(385,0,0),bridge);sign.localRotation=Quaternion.Euler(0,90,0);
            Box(s,sign,"Direction board",new Vector3(0,30,0),new Vector3(9,2,.18f),Green);
            Sign(s,sign,"PORT HURON   /   RETURN",new Vector3(0,30,-.11f),.85f,Color.white);
            if(!custom)BatchScenery(bridge);
            BatchScenery(shore);
            void Crossing(PreviewStage st,DowntownArt surface,Transform parent,SurveyRoadNetwork roads,float z,bool arch){
                float w=arch?12.3f:9.8f;
                var r=st.Group(arch?"1997 tied arch":"1938 cantilever truss",new Vector3(0,0,z),parent);
                surface.Surface("Road deck",new Vector3(155,27,0),new Vector3(310,1.4f,w),Dark,"asphalt",true,r,new Vector2(65,3));
                // Anchor the inclined slab at its TOP edge for a flush WheelCollider transition.
                var slope=st.Group("10th Avenue approach",new Vector3(-378,.06f,0),r);
                slope.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(27.64f,378)*Mathf.Rad2Deg);
                float length=Mathf.Sqrt(378*378+27.64f*27.64f);
                surface.Surface("Elevated approach",new Vector3(length*.5f,-.61f,0),new Vector3(length,1.22f,w),Dark,"asphalt",true,slope,new Vector2(78,3));
                surface.Surface("Ramp access",new Vector3(-388.4f,.016f,0),new Vector3(21,.084f,w),Dark,"asphalt",true,r,new Vector2(4,3));
                for(float x=4;x<length;x+=8)foreach(float lane in new[]{-w/6,w/6})
                    Box(st,slope,"Approach paint",new Vector3(x,.022f,lane),new Vector3(3.55f,.022f,.13f),Cream);
                foreach(float side in new[]{-1f,1f}){
                    float edge=side*(w*.46f-.28f);
                    Box(st,r,"Deck barrier",new Vector3(155,28.19f,edge),new Vector3(310,1,.42f),Stone,true);
                    Box(st,slope,"Ramp barrier",new Vector3(length*.5f,.49f,edge),new Vector3(length,1,.42f),Stone,true);
                    Box(st,slope,"Guardrail",new Vector3(length*.5f,1.08f,edge),new Vector3(length,.13f,.18f),Steel);
                    Box(st,r,"Guardrail",new Vector3(155,28.78f,edge),new Vector3(310,.13f,.18f),Steel);
                    if((side<0)==arch)for(float lx=-357;lx<310;lx+=29){
                        bool incline=lx<0;var carrier=incline?slope:r;
                        float along=incline?length*(1+lx/378):lx;
                        var foot=new Vector3(along,incline?0:27.7f,edge);
                        Box(st,carrier,"Lamp shaft",foot+Vector3.up*2.92f,new Vector3(.12f,5.84f,.12f),Steel);
                        Beam(st,carrier,foot+Vector3.up*5.32f,foot+new Vector3(0,5.95f,-side*1.36f),.105f,Steel);
                        surface.Surface("Bridge lamp",foot+new Vector3(0,5.88f,-side*1.55f),new Vector3(.34f,.13f,1.1f),new Color(1,.77f,.41f),"light",false,carrier,Vector2.one);
                    }
                    for(float x=7;x<length;x+=14){
                        Box(st,slope,"Reflector",new Vector3(x,.77f,edge-side*.22f),new Vector3(.55f,.14f,.04f),surfaceMarker);
                        if(x<310)Box(st,r,"Reflector",new Vector3(x,28.45f,edge-side*.22f),new Vector3(.55f,.14f,.04f),surfaceMarker);
                    }
                }
                for(float x=46;x<377;x+=26){
                    var q=r.TransformPoint(new Vector3(x-378,0,0));float h=.06f+27.64f*x/378-1.1f;
                    if(roads.Clearance(q)>5.8f){
                        Box(st,r,"Approach pier",new Vector3(x-378,h*.5f,0),new Vector3(2.6f,h,5),Stone);
                        Box(st,r,"Flared pier cap",new Vector3(x-378,h-.48f,0),new Vector3(3.4f,.96f,w-.8f),Steel);
                    }
                }
                if(!custom)Span(st,r,arch,w);
            }
        }
        static readonly Color surfaceMarker=new Color(1,.66f,.15f);
        void Span(PreviewStage s,Transform r,bool arch,float width){
            const float len=310,deck=27;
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
                    if(i%2==0&&side==1){
                        if(TopY(x)>deck+6&&TopY(next)>deck+6){
                            Beam(s,r,Top(x),new Vector3(next,TopY(next),-edge),.19f,steel);
                            Beam(s,r,new Vector3(x,TopY(x),-edge),Top(next),.19f,steel);
                        }
                        if(TopY(x)>deck+6)Beam(s,r,new Vector3(x,TopY(x),-width*.46f),new Vector3(x,TopY(x),width*.46f),.37f,steel);
                        Beam(s,r,new Vector3(x,deck-1.25f,-width*.50f),new Vector3(x,deck-1.25f,width*.50f),.43f,steel);
                    }
                }
                Beam(s,r,Bottom(len),Top(len),.32f,steel);
                // Narrow deck parapets and repeated side rails.
                Box(s,r,"Deck crash parapet",new Vector3(len*.5f,deck+.54f,edge),new Vector3(len,.75f,.25f),steel);
            }
            for(float x=4;x<len;x+=8)foreach(float lane in new[]{-width/6,width/6})
                Box(s,r,"Bridge lane paint",new Vector3(x,deck+.714f,lane),new Vector3(3.4f,.025f,.12f),new Color(.81f,.80f,.70f));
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
        public void Dispose(){if(currents)UnityEngine.Object.Destroy(currents);foreach(var mesh in meshes)if(mesh)UnityEngine.Object.Destroy(mesh);if(customWater&&water)UnityEngine.Object.Destroy(water);}
    }
}
